using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows.Threading;

namespace WorkPartner.Services.Implementations
{
    public class TimerService : ITimerService
    {
        private readonly DispatcherTimer _timer;
        private readonly Stopwatch _stopwatch;
        private AppSettings _settings;

        public event Action<TimeSpan> Tick;

        public TimerService()
        {
            _stopwatch = new Stopwatch();
            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _timer.Tick += Timer_Tick;

            LoadSettings();
            DataManager.SettingsUpdated += LoadSettings;
        }

        private void LoadSettings()
        {
            _settings = DataManager.LoadSettings();
            Debug.WriteLine("TimerService: Settings reloaded.");
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            Tick?.Invoke(_stopwatch.Elapsed);
            CheckActiveWindow();
        }

        private void CheckActiveWindow()
        {
            if (_settings == null) return;

            string activeProcessName = ActiveWindowHelper.GetActiveProcessName()?.ToLower();
            if (string.IsNullOrEmpty(activeProcessName))
            {
                Pause();
                return;
            }

            if (_settings.DistractionProcesses.Any(p => activeProcessName == p))
            {
                Pause();
                return;
            }

            if (_settings.WorkProcesses.Any(p => activeProcessName == p))
            {
                if (IsPaused) Resume();
                return;
            }

            string activeUrl = ActiveWindowHelper.GetActiveBrowserTabUrl()?.ToLower();
            if (!string.IsNullOrEmpty(activeUrl))
            {
                if (_settings.DistractionProcesses.Any(p => activeUrl.Contains(p)))
                {
                    Pause();
                    return;
                }
            }
            Pause();
        }

        public bool IsRunning => _timer.IsEnabled;
        public bool IsPaused { get; private set; }

        public void Start()
        {
            if (!IsRunning)
            {
                _stopwatch.Start();
                _timer.Start();
                IsPaused = false;
            }
        }

        public void Stop()
        {
            _stopwatch.Reset();
            _timer.Stop();
            IsPaused = false;
            Tick?.Invoke(TimeSpan.Zero);
        }

        public void Pause()
        {
            if (IsRunning && !IsPaused)
            {
                _stopwatch.Stop();
                IsPaused = true;
            }
        }

        public void Resume()
        {
            if (IsRunning && IsPaused)
            {
                _stopwatch.Start();
                IsPaused = false;
            }
        }
    }
}