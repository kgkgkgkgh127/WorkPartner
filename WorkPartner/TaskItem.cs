using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using System.Text.Json.Serialization;

namespace WorkPartner
{
    public class TaskItem : INotifyPropertyChanged
    {
        private string _text;
        public string Text
        {
            get => _text;
            set
            {
                if (_text != value)
                {
                    _text = value;
                    OnPropertyChanged();
                }
            }
        }

        private TimeSpan _totalTime;
        [JsonIgnore]
        public TimeSpan TotalTime
        {
            get => _totalTime;
            set
            {
                if (_totalTime != value)
                {
                    _totalTime = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(TotalTimeFormatted));
                }
            }
        }

        [JsonIgnore]
        public string TotalTimeFormatted => $"{(int)TotalTime.TotalHours:00}:{TotalTime.Minutes:00}:{TotalTime.Seconds:00}";

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public override string ToString()
        {
            return Text;
        }

        private Brush _colorBrush = Brushes.Gray;
        [JsonIgnore]
        public Brush ColorBrush
        {
            get => _colorBrush;
            set
            {
                _colorBrush = value;
                OnPropertyChanged(); 
            }
        }
    }
}