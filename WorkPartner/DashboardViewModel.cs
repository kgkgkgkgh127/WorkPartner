using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Media.Animation;
using WorkPartner.Services;

namespace WorkPartner.ViewModels
{
    public class DashboardViewModel : INotifyPropertyChanged
    {
        #region --- 서비스 및 멤버 변수 선언 ---

        private readonly ITimerService _timerService;
        private readonly ISettingsService _settingsService;
        private readonly ITaskService _taskService;
        private readonly ITimeLogService _timeLogService;

        private readonly IDialogService _dialogService;
        private DateTime _lastFocusNagTime = DateTime.MinValue;

        private readonly Stopwatch _stopwatch;
        private AppSettings _settings;

        private bool _isInGracePeriod = false;
        private DateTime _gracePeriodStartTime;
        private const int GracePeriodSeconds = 120; 

        private TaskItem _currentWorkingTask;
        private DateTime _sessionStartTime;
        private bool _isPausedForIdle = false;
        private DateTime _idleStartTime;
        private const int IdleGraceSeconds = 10;

        public ObservableCollection<TimeLogEntry> TimeLogEntries { get; private set; }
        public event Action<string> TimeUpdated;
        public event Action<string> CurrentTaskChanged;
        public event Action<bool> IsRunningChanged;
        public event Action TaskStoppedAndSaved;

        private Dictionary<string, TimeSpan> _dailyTaskTotals = new Dictionary<string, TimeSpan>();
        private TimeSpan _totalTimeTodayFromLogs;
        public event EventHandler TimerStoppedAndSaved;

        #endregion

        #region --- UI와 바인딩될 속성 ---

        private string _mainTimeDisplayText = "00:00:00";
        public string MainTimeDisplayText
        {
            get => _mainTimeDisplayText;
            set => SetProperty(ref _mainTimeDisplayText, value);
        }

        public string _totalTimeTodayDisplayText = "총3 작업 시간 | 00:00:00";
        public string TotalTimeTodayDisplayText
        {
            get => _totalTimeTodayDisplayText;
            set => SetProperty(ref _totalTimeTodayDisplayText, value);
        }

        private string _currentTaskDisplayText = "없음";
        public string CurrentTaskDisplayText
        {
            get => _currentTaskDisplayText;
            set => SetProperty(ref _currentTaskDisplayText, value);
        }

        public ObservableCollection<TaskItem> TaskItems { get; private set; }

        private TaskItem _selectedTaskItem;
        public TaskItem SelectedTaskItem
        {
            get => _selectedTaskItem;
            set
            {
                if (SetProperty(ref _selectedTaskItem, value))
                {
                    OnSelectedTaskChanged(value);
                }
            }
        }

        #endregion

        public DashboardViewModel(ITaskService taskService, IDialogService dialogService, ISettingsService settingsService, ITimerService timerService, ITimeLogService timeLogService)
        {
            _taskService = taskService;
            _dialogService = dialogService;
            _settingsService = settingsService;
            _timerService = timerService;
            _timeLogService = timeLogService;

            _stopwatch = new Stopwatch();
            TaskItems = new ObservableCollection<TaskItem>();
            TimeLogEntries = new ObservableCollection<TimeLogEntry>();

            _timerService.Tick += OnTimerTick;

            DataManager.SettingsUpdated += OnSettingsUpdated;

            LoadInitialDataAsync();
        }

        private void OnSettingsUpdated()
        {
            _settings = _settingsService.LoadSettings();
            System.Diagnostics.Debug.WriteLine("DashboardViewModel: Settings reloaded.");
        }



        private async void LoadInitialDataAsync()
        {
            _settings = _settingsService.LoadSettings();

            var loadedTasks = await _taskService.LoadTasksAsync();
            foreach (var task in loadedTasks) TaskItems.Add(task);

            var loadedLogs = await _timeLogService.LoadTimeLogsAsync();
            foreach (var log in loadedLogs) TimeLogEntries.Add(log);

            RecalculateDailyTotals();
            UpdateLiveTimeDisplays();
            _timerService.Start();
        }

        private void RecalculateDailyTotals()
        {
            _dailyTaskTotals.Clear();
            var todayLogs = TimeLogEntries.Where(log => log.StartTime.Date == DateTime.Today);

            _totalTimeTodayFromLogs = new TimeSpan(todayLogs.Sum(log => log.Duration.Ticks));

            _dailyTaskTotals = todayLogs
                .GroupBy(log => log.TaskText)
                .ToDictionary(g => g.Key, g => new TimeSpan(g.Sum(l => l.Duration.Ticks)));
        }

        private void OnSelectedTaskChanged(TaskItem newSelectedTask)
        {
            CurrentTaskDisplayText = newSelectedTask?.Text ?? "없음";
            CurrentTaskChanged?.Invoke(CurrentTaskDisplayText);
            UpdateLiveTimeDisplays();

            if (_currentWorkingTask != newSelectedTask)
            {
                if (_stopwatch.IsRunning)
                {
                    LogWorkSession();
                }
                _currentWorkingTask = newSelectedTask;
            }
        }

        private void OnTimerTick(TimeSpan ignored)
        {
            HandleStopwatchMode();
            UpdateLiveTimeDisplays();
        }

        private void CheckTagRules(string activeTitle, string activeUrl)
        {
            if (_settings.TagRules == null || _settings.TagRules.Count == 0) return;

            string combinedText = (activeTitle + " " + activeUrl).ToLower();

            foreach (var rule in _settings.TagRules)
            {
                string keyword = rule.Key.ToLower();
                if (combinedText.Contains(keyword))
                {
                    string targetTaskName = rule.Value;

                    if (SelectedTaskItem == null || !SelectedTaskItem.Text.Equals(targetTaskName, StringComparison.OrdinalIgnoreCase))
                    {
                        var foundTask = TaskItems.FirstOrDefault(t => t.Text.Equals(targetTaskName, StringComparison.OrdinalIgnoreCase));
                        if (foundTask != null)
                        {
                            SelectedTaskItem = foundTask;
                            Debug.WriteLine($"AI Tag Rule applied: '{rule.Key}' -> '{targetTaskName}'");
                            break;
                        }
                    }
                }
            }
        }


        private void HandleStopwatchMode()
        {
            if (_settings == null) return;

            string activeProcess = ActiveWindowHelper.GetActiveProcessName().ToLower();
            string activeUrl = ActiveWindowHelper.GetActiveBrowserTabUrl()?.ToLower() ?? string.Empty;
            string activeTitle = ActiveWindowHelper.GetActiveWindowTitle()?.ToLower() ?? string.Empty;

            CheckTagRules(activeTitle, activeUrl);

            bool isWorkApp = _settings.WorkProcesses.Any(p =>
                activeProcess.Contains(p) ||
                (!string.IsNullOrEmpty(activeUrl) && activeUrl.Contains(p)) ||
                (!string.IsNullOrEmpty(activeTitle) && activeTitle.Contains(p))
            );
            bool isPassiveApp = _settings.PassiveProcesses.Any(p =>
                activeProcess.Contains(p) ||
                (!string.IsNullOrEmpty(activeUrl) && activeUrl.Contains(p)) ||
                (!string.IsNullOrEmpty(activeTitle) && activeTitle.Contains(p))
            );

            bool isCurrentlyIdle = false;

            if (!isPassiveApp)
            {
                isCurrentlyIdle = ActiveWindowHelper.GetIdleTime().TotalSeconds >= 10;
            }

            bool isWorkState = (isWorkApp || isPassiveApp) && !isCurrentlyIdle;

            if (isWorkState)
            {
                if (_isInGracePeriod)
                {
                    _isInGracePeriod = false;
                    _stopwatch.Start();
                }
                else if (!_stopwatch.IsRunning)
                {
                    _currentWorkingTask = SelectedTaskItem ?? TaskItems.FirstOrDefault();
                    if (_currentWorkingTask != null)
                    {
                        _sessionStartTime = DateTime.Now;
                        _stopwatch.Start();
                        IsRunningChanged?.Invoke(true);
                        CurrentTaskDisplayText = _currentWorkingTask.Text;
                        CurrentTaskChanged?.Invoke(CurrentTaskDisplayText);
                    }
                }
            }

            else
            {
                bool isDistraction = _settings.DistractionProcesses.Any(p =>
                    activeProcess.Contains(p) ||
                    (!string.IsNullOrEmpty(activeUrl) && activeUrl.Contains(p)) ||
                    (!string.IsNullOrEmpty(activeTitle) && activeTitle.Contains(p))
                );
                if (_stopwatch.IsRunning)
                {
                    _stopwatch.Stop();
                    _isInGracePeriod = true;
                    _gracePeriodStartTime = DateTime.Now;
                }
                else if (_isInGracePeriod)
                {
                    if ((DateTime.Now - _gracePeriodStartTime).TotalSeconds > GracePeriodSeconds)
                    {
                        LogWorkSession();
                        IsRunningChanged?.Invoke(false);
                        _isInGracePeriod = false;
                    }
                    if (isDistraction && _settings.IsFocusModeEnabled)
                    {
                        var elapsedSinceLastNag = (DateTime.Now - _lastFocusNagTime).TotalSeconds;
                        if (elapsedSinceLastNag > _settings.FocusModeNagIntervalSeconds)
                        {
                            _lastFocusNagTime = DateTime.Now;
                            _dialogService.ShowAlert(_settings.FocusModeNagMessage, "집중 모드 경고");
                        }
                    }
                }
                else
                {
                    if (isDistraction && _settings.IsFocusModeEnabled)
                    {
                        var elapsedSinceLastNag = (DateTime.Now - _lastFocusNagTime).TotalSeconds;
                        if (elapsedSinceLastNag > _settings.FocusModeNagIntervalSeconds)
                        {
                            _lastFocusNagTime = DateTime.Now;
                            _dialogService.ShowAlert(_settings.FocusModeNagMessage, "집중 모드 경고");
                        }
                    }
                }
            }
        }

        private void LogWorkSession(DateTime? endTime = null)
        {
            if (_currentWorkingTask == null || _stopwatch.Elapsed.TotalSeconds < 1)
            {
                _stopwatch.Reset();
                return;
            }


            var entry = new TimeLogEntry
            {
                StartTime = _sessionStartTime,
                EndTime = endTime ?? _sessionStartTime.Add(_stopwatch.Elapsed),
                TaskText = _currentWorkingTask.Text
            };
            GrantExperience(_stopwatch.Elapsed);

            TimeLogEntries.Insert(0, entry);
            _timeLogService.SaveTimeLogsAsync(TimeLogEntries);

            TaskStoppedAndSaved?.Invoke();

            var duration = entry.Duration;
            if (_dailyTaskTotals.ContainsKey(entry.TaskText))
            {
                _dailyTaskTotals[entry.TaskText] += duration;
            }
            else
            {
                _dailyTaskTotals[entry.TaskText] = duration;
            }
            _totalTimeTodayFromLogs += duration;
            TimerStoppedAndSaved?.Invoke(this, EventArgs.Empty);

            _stopwatch.Reset();
            DataManager.SaveTimeLogsImmediately(TimeLogEntries);
        }


        private void UpdateLiveTimeDisplays()
        {
            var totalTimeToday = _totalTimeTodayFromLogs;
            if (_stopwatch.IsRunning || _isInGracePeriod)
            {
                totalTimeToday += _stopwatch.Elapsed;
            }
            TotalTimeTodayDisplayText = $"총 작업 시간 | {totalTimeToday:hh\\:mm\\:ss}";

            foreach (var task in TaskItems)
            {
                if (_dailyTaskTotals.TryGetValue(task.Text, out var storedTime))
                {
                    task.TotalTime = storedTime;
                }
                else
                {
                    task.TotalTime = TimeSpan.Zero;
                }
            }

            if ((_stopwatch.IsRunning || _isInGracePeriod) && _currentWorkingTask != null)
            {
                var liveTask = TaskItems.FirstOrDefault(t => t.Text == _currentWorkingTask.Text);
                if (liveTask != null)
                {
                    liveTask.TotalTime = liveTask.TotalTime.Add(_stopwatch.Elapsed);
                }
            }

            var timeForSelectedTask = TimeSpan.Zero;
            if (SelectedTaskItem != null && TaskItems.FirstOrDefault(t => t.Text == SelectedTaskItem.Text) is TaskItem selectedTask)
            {
                timeForSelectedTask = selectedTask.TotalTime;
            }
            string newTime = timeForSelectedTask.ToString(@"hh\:mm\:ss");
            MainTimeDisplayText = newTime;

            TimeUpdated?.Invoke(newTime);
        }

        #region --- Public CRUD Methods for Page ---

        public void AddManualLog(TimeLogEntry newLog)
        {
            if (newLog == null) return;
            TimeLogEntries.Add(newLog);
            DataManager.SaveTimeLogsImmediately(TimeLogEntries);

            GrantExperience(newLog.Duration);

            RecalculateDailyTotals();
            UpdateLiveTimeDisplays();
        }

        public void DeleteLog(TimeLogEntry logFromPage)
        {
            if (logFromPage == null) return;

            var logInVm = TimeLogEntries.FirstOrDefault(l =>
                l.StartTime == logFromPage.StartTime &&
                l.TaskText == logFromPage.TaskText &&
                l.EndTime == logFromPage.EndTime
            );

            if (logInVm != null)
            {
                TimeLogEntries.Remove(logInVm);
                DataManager.SaveTimeLogsImmediately(TimeLogEntries);

                GrantExperience(logInVm.Duration.Negate());

                RecalculateDailyTotals();
                UpdateLiveTimeDisplays();
            }
        }

        public void UpdateLog(TimeLogEntry originalLog, TimeLogEntry updatedLog)
        {
            if (originalLog == null || updatedLog == null) return;

            var logInVm = TimeLogEntries.FirstOrDefault(l =>
                l.StartTime == originalLog.StartTime &&
                l.TaskText == originalLog.TaskText &&
                l.EndTime == originalLog.EndTime
            );

            if (logInVm != null)
            {
                var oldDuration = logInVm.Duration;
                var newDuration = updatedLog.Duration;
                var durationDifference = newDuration - oldDuration;
                logInVm.StartTime = updatedLog.StartTime;
                logInVm.EndTime = updatedLog.EndTime;
                logInVm.TaskText = updatedLog.TaskText;
                logInVm.FocusScore = updatedLog.FocusScore;

                DataManager.SaveTimeLogsImmediately(TimeLogEntries);
                GrantExperience(durationDifference);
                RecalculateDailyTotals();
                UpdateLiveTimeDisplays();
            }
        }

        #endregion

        #region --- INotifyPropertyChanged 구현 ---
        public event PropertyChangedEventHandler PropertyChanged;
        protected bool SetProperty<T>(ref T field, T newValue, [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, newValue)) return false;
            field = newValue;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            return true;
        }
        #endregion


        public void RecalculateAllTotalsFromLogs()
        {
            RecalculateDailyTotals();
            UpdateLiveTimeDisplays();
        }

        public void Shutdown()
        {
            if ((_stopwatch.IsRunning || _isInGracePeriod) && _currentWorkingTask != null)
            {
                var entry = new TimeLogEntry
                {
                    StartTime = _sessionStartTime,
                    EndTime = DateTime.Now,
                    TaskText = _currentWorkingTask.Text 
                };

                TimeLogEntries.Add(entry);

                _timeLogService?.SaveTimeLogsAsync(TimeLogEntries);

                Debug.WriteLine("VM Shutdown: Final session saved.");
            }

            _settingsService?.SaveSettings(_settings);
        }

        private void GrantExperience(TimeSpan workDuration)
        {
            try
            {
                double minutesWorked = workDuration.TotalMinutes;
                if (Math.Abs(minutesWorked) < 0.01) return;

                _settings = _settingsService.LoadSettings();

                double totalPendingMinutes = _settings.PendingWorkMinutes + minutesWorked;
                int currentLevel = _settings.Level;
                int minutesPerXpChunk = currentLevel;
                int xpPerChunk = 10;
                int xpToLevelUp = 100;
                int coinsPerLevel = 50;

                if (totalPendingMinutes >= minutesPerXpChunk)
                {
                    int chunksEarned = (int)Math.Floor(totalPendingMinutes / minutesPerXpChunk);
                    int xpGained = chunksEarned * xpPerChunk;
                    double remainingMinutes = totalPendingMinutes % minutesPerXpChunk;

                    _settings.Experience += xpGained;
                    _settings.PendingWorkMinutes = remainingMinutes;

                    bool leveledUp = false;
                    while (_settings.Experience >= xpToLevelUp)
                    {
                        _settings.Level++;
                        _settings.Experience -= xpToLevelUp;
                        _settings.Coins += coinsPerLevel;
                        leveledUp = true;
                    }

                    if (leveledUp)
                    {
                        _dialogService.ShowAlert(
                            $"🎉 축하합니다! 레벨 업! 🎉\n\n레벨 {_settings.Level}이(가) 되었습니다.\n보상으로 {coinsPerLevel}코인을 획득했습니다!",
                            "레벨 업!"
                        );
                    }
                }
                else if (totalPendingMinutes < 0)
                {
                    _settings.PendingWorkMinutes = totalPendingMinutes;
                }
                else
                {
                    _settings.PendingWorkMinutes = totalPendingMinutes;
                }

                _settingsService.SaveSettings(_settings);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Error] GrantExperience Failed: {ex.Message}");
            }
        }
    }
}