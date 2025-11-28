using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LiveCharts;
using LiveCharts.Wpf;
using System.Diagnostics;
using WorkPartner.AI;
using System.Windows.Media;

namespace WorkPartner
{
    public partial class AnalysisPage : UserControl, INotifyPropertyChanged
    {
        // --- 멤버 변수 ---
        private readonly string _timeLogFilePath = DataManager.TimeLogFilePath;
        private readonly string _tasksFilePath = DataManager.TasksFilePath;
        private IEnumerable<TimeLogEntry> _allTimeLogs; 
        private bool _isDataLoaded = false;
        private PredictionService _predictionService;

        private SeriesCollection _hourAnalysisSeries;
        public SeriesCollection HourAnalysisSeries
        {
            get => _hourAnalysisSeries;
            set => SetProperty(ref _hourAnalysisSeries, value);
        }

        private string[] _hourLabels;
        public string[] HourLabels
        {
            get => _hourLabels;
            set => SetProperty(ref _hourLabels, value);
        }

        public Func<double, string> YFormatter { get; set; }

        private SeriesCollection _focusDistributionSeries;
        public SeriesCollection FocusDistributionSeries
        {
            get => _focusDistributionSeries;
            set => SetProperty(ref _focusDistributionSeries, value);
        }

        private string[] _focusDistributionLabels;
        public string[] FocusDistributionLabels
        {
            get => _focusDistributionLabels;
            set => SetProperty(ref _focusDistributionLabels, value);
        }

        private SeriesCollection _hourlyTimeSeries;
        public SeriesCollection HourlyTimeSeries
        {
            get => _hourlyTimeSeries;
            set => SetProperty(ref _hourlyTimeSeries, value);
        }

        public Func<double, string> YFormatterInt { get; set; }

        private ViewModels.DashboardViewModel _viewModel;


        private bool _isModelTrained = false;
        public bool IsModelTrained
        {
            get => _isModelTrained;
            set => SetProperty(ref _isModelTrained, value);
        }

        // --- 생성자 ---
        public AnalysisPage()
        {
            InitializeComponent();
            _allTimeLogs = new List<TimeLogEntry>();
            _predictionService = new PredictionService();

            HourAnalysisSeries = new SeriesCollection();
            FocusDistributionSeries = new SeriesCollection();
            HourlyTimeSeries = new SeriesCollection();

            YFormatter = value => value.ToString("N1"); 
            YFormatterInt = value => ((int)value).ToString();

            DataContext = this;
            InitializePredictionUI();
            this.Loaded += AnalysisPage_Loaded;
        }

        private void InitializePredictionUI()
        {
            DayOfWeekPredictionComboBox.ItemsSource = Enum.GetValues(typeof(DayOfWeek)).Cast<DayOfWeek>().Select(d => ToKoreanDayOfWeek(d));
            HourPredictionComboBox.ItemsSource = Enumerable.Range(0, 24).Select(h => $"{h:00}시");

            DayOfWeekPredictionComboBox.SelectedItem = ToKoreanDayOfWeek(DateTime.Today.DayOfWeek);
            HourPredictionComboBox.SelectedItem = $"{DateTime.Now.Hour:00}시";
        }

        public async Task LoadAndAnalyzeData()
        {
            await LoadDataAsync();
            UpdateAllAnalyses();
        }

        private async void AnalysisPage_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is true && _isDataLoaded)
            {
                await LoadDataAsync();
                UpdateAllAnalyses();
            }
        }

        private void UpdatePredictionUIState()
        {
            IsModelTrained = File.Exists(DataManager.UserModelFilePath);

            if (IsModelTrained)
            {
                PredictionResultTextBlock.Text = "예측할 과목, 요일, 시간을 선택하세요.";
            }
            else
            {
                PredictionResultTextBlock.Text = "AI 예측을 사용하려면 먼저 '모델 훈련하기' 버튼을 눌러주세요.";
            }
        }

        private void AnalysisPage_Loaded(object sender, RoutedEventArgs e)
        {
            if (!_isDataLoaded)
            {
                _ = this.Dispatcher.InvokeAsync(async () =>
                {
                    await LoadAndAnalyzeData();
                    UpdatePredictionUIState();
                    _isDataLoaded = true;
                }, System.Windows.Threading.DispatcherPriority.Background);
            }
        }


        private async Task LoadDataAsync()
        {
            if (_viewModel != null)
            {
                _allTimeLogs = _viewModel.TimeLogEntries; 

                var tasks = _viewModel.TaskItems.ToList();
                TaskPredictionComboBox.ItemsSource = tasks.Select(t => t.Text);
                if (tasks.Any()) TaskPredictionComboBox.SelectedIndex = 0;
            }
            else
            {
                _allTimeLogs = new List<TimeLogEntry>();
                MessageBox.Show("데이터를 불러오는 데 실패했습니다. (ViewModel 누락)");
            }

            await Task.CompletedTask;
        }

        private void UpdateAllAnalyses()
        {
            UpdateTotalStudyTime();
            UpdateTaskFocusAnalysis();
            UpdateHourlyAnalysis(); 
            GenerateWorkRestPatternSuggestion();
        }

        private void UpdateTotalStudyTime()
        {
            TimeSpan totalDuration = TimeSpan.FromSeconds(_allTimeLogs.Sum(log => log.Duration.TotalSeconds));
            int days = (int)totalDuration.TotalDays;
            int hours = totalDuration.Hours;
            int minutes = totalDuration.Minutes;
            int seconds = totalDuration.Seconds;
            TotalStudyTimeTextBlock.Text = $"총 학습 시간: {days}일 {hours}시간 {minutes}분 {seconds}초";
        }


        private void UpdateTaskFocusAnalysis() 
        {
            var validLogs = _allTimeLogs.Where(log => log.FocusScore > 0).ToList();

            double overallAvgFocus = validLogs.Any() ? validLogs.Average(log => log.FocusScore) : 0;
            AverageFocusScoreTextBlock.Text = overallAvgFocus.ToString("F1");


            var focusCounts = validLogs
                .GroupBy(log => log.FocusScore)
                .Select(g => new { Score = g.Key, Count = g.Count() })
                .OrderBy(x => x.Score)
                .ToList();

            var distributionValues = new ChartValues<double>();
            var distributionLabels = new List<string>();

            for (int score = 1; score <= 5; score++)
            {
                var data = focusCounts.FirstOrDefault(c => c.Score == score);
                distributionValues.Add(data?.Count ?? 0);
                distributionLabels.Add($"{score}점");
            }

            var columnSeries = new ColumnSeries
            {
                Title = "횟수",
                Values = distributionValues,
                DataLabels = true
            };

            columnSeries.SetResourceReference(Series.FillProperty, "AccentColorBrush");
            columnSeries.SetResourceReference(Series.ForegroundProperty, "AccentColorBrush");
            
            var localFocusDistributionSeries = new SeriesCollection { columnSeries };

            FocusDistributionSeries = localFocusDistributionSeries; 

            FocusDistributionLabels = distributionLabels.ToArray();

            var taskFocusAnalysis = validLogs
                .GroupBy(log => log.TaskText)
                .Select(group => new TaskFocusAnalysisResult
                {
                    TaskName = group.Key,
                    AverageFocusScore = group.Average(log => log.FocusScore),
                    TotalTime = TimeSpan.FromSeconds(group.Sum(l => l.Duration.TotalSeconds))
                })
                .OrderByDescending(item => item.AverageFocusScore)
                .ToList();
            TaskFocusGrid.ItemsSource = taskFocusAnalysis;
        }

        private void UpdateHourlyAnalysis() 
        {
            var hourlyFocus = _allTimeLogs
                .Where(log => log.FocusScore > 0)
                .GroupBy(log => log.StartTime.Hour)
                .Select(g => new { Hour = g.Key, AvgFocus = g.Average(l => l.FocusScore) })
                .OrderBy(x => x.Hour)
                .ToList();

            var focusChartValues = new ChartValues<double>();
            var labels = new List<string>(); 

            for (int i = 0; i < 24; i++)
            {
                var focusData = hourlyFocus.FirstOrDefault(h => h.Hour == i);
                focusChartValues.Add(focusData?.AvgFocus ?? 0);
                labels.Add($"{i}시");
            }

            var lineSeries = new LineSeries
            {
                Title = "평균 집중도",
                Values = focusChartValues,
                PointGeometry = null
            };

            lineSeries.SetResourceReference(Series.StrokeProperty, "AccentColorBrush");

            lineSeries.SetResourceReference(Series.FillProperty, "AccentColorFillBrush");

            var localHourAnalysisSeries = new SeriesCollection { lineSeries };

            HourAnalysisSeries = localHourAnalysisSeries;

            HourLabels = labels.ToArray();

            var hourlyTime = _allTimeLogs
                .GroupBy(log => log.StartTime.Hour)
                .Select(g => new { Hour = g.Key, TotalMinutes = g.Sum(l => l.Duration.TotalMinutes) })
                .OrderBy(x => x.Hour)
                .ToList();

            var timeChartValues = new ChartValues<double>();

            for (int i = 0; i < 24; i++)
            {
                var timeData = hourlyTime.FirstOrDefault(h => h.Hour == i);
                timeChartValues.Add(timeData?.TotalMinutes ?? 0);
            }

            var rowSeries = new RowSeries
            {
                Title = "학습 시간(분)",
                Values = timeChartValues,
                DataLabels = true,
                LabelPoint = (chartPoint) => ((int)chartPoint.X).ToString()
            };
            rowSeries.SetResourceReference(Series.FillProperty, "AccentColorBrush");

            rowSeries.SetResourceReference(Series.ForegroundProperty, "AccentColorBrush");

            var localHourlyTimeSeries = new SeriesCollection { rowSeries };
            HourlyTimeSeries = localHourlyTimeSeries; 
        }

        private void GenerateWorkRestPatternSuggestion() 
        {
            if (_allTimeLogs.Count() < 10) 
            {
                WorkRestPatternSuggestionTextBlock.Text = "데이터가 더 필요합니다. 최소 10개 이상의 학습 기록이 쌓이면 분석을 제공합니다."; return;
            }

            var sessions = new List<WorkRestPattern>();
            var sortedLogs = _allTimeLogs.OrderBy(l => l.StartTime).ToList();

            for (int i = 0; i < sortedLogs.Count - 1; i++)
            {
                var currentLog = sortedLogs[i];
                var nextLog = sortedLogs[i + 1];

                if (currentLog.FocusScore > 0 && nextLog.FocusScore > 0) 
                {
                    var restTime = nextLog.StartTime - currentLog.EndTime;
                    if (restTime.TotalMinutes > 1 && restTime.TotalHours < 2)
                    {
                        sessions.Add(new WorkRestPattern
                        {
                            WorkDurationMinutes = (int)currentLog.Duration.TotalMinutes,
                            RestDurationMinutes = (int)restTime.TotalMinutes,
                            NextSessionFocusScore = nextLog.FocusScore
                        });
                    }
                }
            }

            if (!sessions.Any())
            {
                WorkRestPatternSuggestionTextBlock.Text = "패턴을 분석할 충분한 휴식 데이터가 없습니다.";
                return;
            }

            var bestPattern = sessions
                .GroupBy(p => new { Work = RoundToNearest(p.WorkDurationMinutes, 10), Rest = RoundToNearest(p.RestDurationMinutes, 5) })
                .Select(g => new
                {
                    Pattern = g.Key,
                    AvgFocus = g.Average(p => p.NextSessionFocusScore),
                    Count = g.Count()
                })
                .Where(p => p.Count > 2)
                .OrderByDescending(p => p.AvgFocus)
                .FirstOrDefault();

            if (bestPattern != null)
            {
                WorkRestPatternSuggestionTextBlock.Text = $"가장 효과적인 패턴은 약 {bestPattern.Pattern.Work}분 학습 후 {bestPattern.Pattern.Rest}분 휴식하는 것입니다. (평균 집중도: {bestPattern.AvgFocus:F1}점, 빈도: {bestPattern.Count}회)";
            }
            else
            {
                WorkRestPatternSuggestionTextBlock.Text = "뚜렷한 최적의 패턴을 찾지 못했습니다. 꾸준히 기록을 추가해주세요.";
            }
        }

        private int RoundToNearest(int number, int nearest)
        {
            return (int)(Math.Round(number / (double)nearest) * nearest);
        }

        private string ToKoreanDayOfWeek(DayOfWeek day)
        {
            switch (day)
            {
                case DayOfWeek.Sunday: return "일요일";
                case DayOfWeek.Monday: return "월요일";
                case DayOfWeek.Tuesday: return "화요일";
                case DayOfWeek.Wednesday: return "수요일";
                case DayOfWeek.Thursday: return "목요일";
                case DayOfWeek.Friday: return "금요일";
                case DayOfWeek.Saturday: return "토요일";
                default: return "";
            }
        }

        private DayOfWeek FromKoreanDayOfWeek(string day)
        {
            switch (day)
            {
                case "일요일": return DayOfWeek.Sunday;
                case "월요일": return DayOfWeek.Monday;
                case "화요일": return DayOfWeek.Tuesday;
                case "수요일": return DayOfWeek.Wednesday;
                case "목요일": return DayOfWeek.Thursday;
                case "금요일": return DayOfWeek.Friday;
                case "토요일": return DayOfWeek.Saturday;
                default: throw new ArgumentException("Invalid day of week");
            }
        }

        private void PredictButton_Click(object sender, RoutedEventArgs e)
        {
            if (!IsModelTrained)
            {
                PredictionResultTextBlock.Text = "❌ 예측 실패: 모델이 훈련되지 않았습니다.\n먼저 '모델 훈련하기' 버튼을 눌러주세요.";
                return;
            }

            if (TaskPredictionComboBox.SelectedItem == null ||
                DayOfWeekPredictionComboBox.SelectedItem == null ||
                HourPredictionComboBox.SelectedItem == null)
            {
                PredictionResultTextBlock.Text = "예측을 위해 과목, 요일, 시간을 모두 선택해주세요.";
                return;
            }

            try
            {
                var input = new ModelInput
                {
                    TaskName = TaskPredictionComboBox.SelectedItem as string ?? "",
                    DayOfWeek = (float)FromKoreanDayOfWeek(DayOfWeekPredictionComboBox.SelectedItem as string),
                    Hour = (float)HourPredictionComboBox.SelectedIndex, 
                    Duration = 60 
                };

                float prediction = _predictionService.Predict(input);
                prediction = Math.Max(0, Math.Min(5, prediction));

                PredictionResultTextBlock.Text = $"✅ 예측 집중도 점수: {prediction:F2} / 5.0";
            }
            catch (Exception ex)
            {
                PredictionResultTextBlock.Text = $"❌ 예측 중 오류 발생: {ex.Message}";
                Debug.WriteLine($"[AnalysisPage Error] Predict logic failed: {ex.Message}");
                Debug.WriteLine($"[StackTrace] {ex.StackTrace}");
            }
        }

        private async void RetrainButton_Click(object sender, RoutedEventArgs e)
        {
            if (_allTimeLogs == null || !_allTimeLogs.Any(log => log.FocusScore > 0))
            {
                MessageBox.Show("훈련에 사용할 데이터가 부족합니다.\n먼저 대시보드에서 학습 기록에 1~5점의 집중도 점수를 매겨주세요.", "훈련 데이터 부족");
                return;
            }

            if (MessageBox.Show("현재까지 기록된 모든 데이터를 바탕으로 AI 모델을 새로 훈련시킵니다.\n이 작업은 데이터 양에 따라 몇 초 정도 소요될 수 있습니다.\n\n계속하시겠습니까?", "AI 모델 재학습", MessageBoxButton.YesNo) == MessageBoxResult.No)
            {
                return;
            }

            PredictionResultTextBlock.Text = "모델 훈련 중... 잠시만 기다려주세요...";

            bool success = await Task.Run(() => _predictionService.TrainModel(_allTimeLogs.ToList()));
            if (success)
            {
                PredictionResultTextBlock.Text = "✅ 모델 훈련이 완료되었습니다! 이제 예측 기능이 더 정확해집니다.";
                MessageBox.Show("AI 모델 훈련이 성공적으로 완료되었습니다.", "훈련 완료");
            }
            else
            {
                PredictionResultTextBlock.Text = "❌ 모델 훈련 중 오류가 발생했습니다.";
                MessageBox.Show("모델 훈련에 실패했습니다. (데이터가 10개 미만이거나 오류 발생)", "훈련 실패");
            }
        }

        private void HandlePreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (!e.Handled)
            {
                e.Handled = true;
                var eventArg = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta);
                eventArg.RoutedEvent = UIElement.MouseWheelEvent;
                eventArg.Source = sender;
                if (sender is UIElement parent) 
                {
                    parent.RaiseEvent(eventArg);
                }
            }
        }


        #region INotifyPropertyChanged 구현
        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void NotifyPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false; 
            field = value; 
            NotifyPropertyChanged(propertyName); 
            return true;
        }
        #endregion

        public void SetViewModel(ViewModels.DashboardViewModel vm)
        {
            _viewModel = vm;
        }

    }
    public class TaskAnalysisResult { public string TaskName { get; set; } public TimeSpan TotalTime { get; set; } public string TotalTimeFormatted => $"{(int)TotalTime.TotalHours} 시간 {TotalTime.Minutes} 분"; }
    public class WorkRestPattern { public int WorkDurationMinutes { get; set; } public int RestDurationMinutes { get; set; } public int NextSessionFocusScore { get; set; } }
    public class TaskFocusAnalysisResult { public string TaskName { get; set; } public double AverageFocusScore { get; set; } public TimeSpan TotalTime { get; set; } public string TotalTimeFormatted => $"{(int)TotalTime.TotalHours}시간 {TotalTime.Minutes}분"; }

} 