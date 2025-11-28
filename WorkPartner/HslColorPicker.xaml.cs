using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WorkPartner
{
    public partial class HslColorPicker : UserControl
    {
        public event Action<object, Color> ColorChanged;

        private bool _isUpdatingFromSetter = false;
        private bool _isDragging = false;

        public static readonly DependencyProperty SelectedColorProperty =
            DependencyProperty.Register(
                "SelectedColor",
                typeof(Color),
                typeof(HslColorPicker),
                new PropertyMetadata(Colors.Transparent));

        public Color SelectedColor
        {
            get { return (Color)GetValue(SelectedColorProperty); }
            set { SetValue(SelectedColorProperty, value); }
        }

        private double _currentHue = 0;
        private double _currentSaturation = 1;
        private double _currentValue = 1;

        public HslColorPicker()
        {
            InitializeComponent();

            this.Loaded += (s, e) => UpdateUIFromState(false);

            this.MouseLeftButtonUp += HslColorPicker_MouseLeftButtonUp;
        }

        #region 마우스 입력 및 UI 업데이트 로직

        private void HueSlider_ValueChanged(object sender, System.Windows.RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isUpdatingFromSetter) return;

            _currentHue = HueSlider.Value;
            HueBrush.Color = HsvToRgb(_currentHue, 1, 1);

            UpdateColorFromState(true);
        }

        private void ColorPlane_MouseInteraction(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                if (!_isDragging)
                {
                    _isDragging = true;
                    ColorPlaneCanvas.CaptureMouse();
                }
            }

            if (!_isDragging) return;

            Point position = e.GetPosition(ColorPlaneCanvas);

            double s = Math.Clamp(position.X / ColorPlaneCanvas.ActualWidth, 0, 1);
            double v = 1 - Math.Clamp(position.Y / ColorPlaneCanvas.ActualHeight, 0, 1); 

            _currentSaturation = s;
            _currentValue = v;

            UpdateSelectorThumbPosition();

            UpdateColorFromState(true);
        }

        private void HslColorPicker_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_isDragging)
            {
                _isDragging = false;
                ColorPlaneCanvas.ReleaseMouseCapture();
            }
        }

        private void UpdateColorFromState(bool raiseEvent)
        {
            Color rgbColor = HsvToRgb(_currentHue, _currentSaturation, _currentValue);
            PreviewBrush.Color = rgbColor;

            this.SelectedColor = rgbColor;

            if (raiseEvent && !_isUpdatingFromSetter)
            {
                ColorChanged?.Invoke(this, rgbColor);
            }
        }

        private void UpdateSelectorThumbPosition()
        {
            if (SelectorThumb == null || ColorPlaneCanvas == null) return;

            double x = _currentSaturation * ColorPlaneCanvas.ActualWidth;
            double y = (1 - _currentValue) * ColorPlaneCanvas.ActualHeight;

            if (SelectorThumb.RenderTransform is TranslateTransform transform)
            {
                transform.X = x;
                transform.Y = y;
            }
        }

        private void UpdateUIFromState(bool raiseEvent)
        {
            HueSlider.Value = _currentHue;

            HueBrush.Color = HsvToRgb(_currentHue, 1, 1);

            UpdateSelectorThumbPosition();

            UpdateColorFromState(raiseEvent);
        }

        #endregion

        #region HSL <-> HSV <-> RGB 변환 (핵심)

        public void SetHsl(double h, double s, double l)
        {
            _isUpdatingFromSetter = true;

            (double h_hsv, double s_hsv, double v_hsv) = HslToHsv(h, s, l);

            _currentHue = h_hsv;
            _currentSaturation = s_hsv;
            _currentValue = v_hsv;

            UpdateUIFromState(false); 

            _isUpdatingFromSetter = false;
        }

        public static (double H, double S, double V) HslToHsv(double h, double s, double l)
        {
            double v = l + s * Math.Min(l, 1 - l);
            double s_hsv = (v == 0) ? 0 : 2 * (1 - l / v);
            return (h, s_hsv, v);
        }

        public static (double H, double S, double L) HsvToHsl(double h, double s, double v)
        {
            double l = v * (1 - s / 2);
            double s_hsl = (l == 0 || l == 1) ? 0 : (v - l) / Math.Min(l, 1 - l);
            return (h, s_hsl, l);
        }

        public static Color HsvToRgb(double h, double s, double v)
        {
            int i = (int)Math.Floor(h / 60) % 6;
            double f = h / 60 - Math.Floor(h / 60);
            double p = v * (1 - s);
            double q = v * (1 - f * s);
            double t = v * (1 - (1 - f) * s);

            double r, g, b;
            switch (i)
            {
                case 0: r = v; g = t; b = p; break;
                case 1: r = q; g = v; b = p; break;
                case 2: r = p; g = v; b = t; break;
                case 3: r = p; g = q; b = v; break;
                case 4: r = t; g = p; b = v; break;
                default: r = v; g = p; b = q; break;
            }

            return Color.FromRgb((byte)(r * 255), (byte)(g * 255), (byte)(b * 255));
        }

        #endregion
    }
}