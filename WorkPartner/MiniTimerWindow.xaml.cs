using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System;

namespace WorkPartner
{
    public partial class MiniTimerWindow : Window
    {
        private readonly SolidColorBrush _runningBrush = new SolidColorBrush(Color.FromRgb(0, 122, 255)) { Opacity = 0.6 };
        private readonly SolidColorBrush _stoppedBrush = new SolidColorBrush(Colors.Black) { Opacity = 0.6 };

        public MiniTimerWindow()
        {
            InitializeComponent();
            (this.Content as Border).Background = _stoppedBrush;
            LoadSettings();

            MiniCharacterDisplay.ForceHideBackground = true;

            BackgroundCharacterDisplay.ForceShowOnlyBackground = true;
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        public void UpdateData(AppSettings settings, string taskName, string time)
        {
            TimeTextBlock.Text = time;
            TaskTextBlock.Text = taskName;
            UsernameLevelTextBlock.Text = $"{settings.Username} (Lv.{settings.Level})";
            CoinAmountTextBlock.Text = settings.Coins.ToString("N0");

            ApplySettings(settings);

            if (settings.MiniTimerShowCharacter)
            {
                MiniCharacterDisplay.UpdateCharacter(settings);
            }

            if (settings.MiniTimerShowBackground)
            {
                BackgroundCharacterDisplay.UpdateCharacter(settings);
            }

            if (settings.MiniTimerShowBackground)
            {
                BackgroundCharacterDisplay.UpdateCharacter(settings);
            }
        }

        public void SetRunningStyle()
        {
            (this.Content as Border).Background = _runningBrush;
        }

        public void SetStoppedStyle()
        {
            (this.Content as Border).Background = _stoppedBrush;
        }

        public void LoadSettings()
        {
            var settings = DataManager.LoadSettings();
            ApplySettings(settings); 
        }

        private void ApplySettings(AppSettings settings)
        {

            if (settings.MiniTimerShowBackground)
            {
                BackgroundCharacterDisplay.Visibility = Visibility.Visible;
                TimerBorder.Background = Brushes.Transparent;
            }
            else
            {
                BackgroundCharacterDisplay.Visibility = Visibility.Collapsed;
                SetStoppedStyle();
            }

            MiniCharacterContainer.Visibility = settings.MiniTimerShowCharacter ? Visibility.Visible : Visibility.Collapsed;

            bool showInfo = settings.MiniTimerShowInfo;
            bool showChar = settings.MiniTimerShowCharacter;

            var infoVisibility = showInfo ? Visibility.Visible : Visibility.Collapsed;
            TaskTextBlock.Visibility = infoVisibility;
            UsernameLevelTextBlock.Visibility = infoVisibility;
            CoinStackPanel.Visibility = infoVisibility;

            if (!showInfo && !showChar)
            {
                Grid.SetColumnSpan(InfoStackPanel, 2);
                InfoStackPanel.HorizontalAlignment = HorizontalAlignment.Center;
                TimeTextBlock.HorizontalAlignment = HorizontalAlignment.Center;
                InfoStackPanel.Margin = new Thickness(0);
                TimeTextBlock.FontSize = 32;
            }
            else
            {
                Grid.SetColumnSpan(InfoStackPanel, 1);
                InfoStackPanel.HorizontalAlignment = HorizontalAlignment.Left;
                TimeTextBlock.HorizontalAlignment = HorizontalAlignment.Left;
                InfoStackPanel.Margin = new Thickness(10, 0, 10, 0);
                TimeTextBlock.FontSize = 20;
            }
        }
    }
}