using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace WorkPartner
{
    public class HueShiftEffect : ShaderEffect
    {
        public static readonly DependencyProperty InputProperty =
            RegisterPixelShaderSamplerProperty("Input", typeof(HueShiftEffect), 0);

        // DependencyProperty for HueShift value
        public static readonly DependencyProperty HueShiftProperty =
            DependencyProperty.Register("HueShift", typeof(double), typeof(HueShiftEffect),
                new UIPropertyMetadata(0.0, PixelShaderConstantCallback(0)));


        private static bool _isShaderLoadedSuccessfully = false;
        private static PixelShader _sharedPixelShader; 

        public HueShiftEffect()
        {
            try
            {
                if (_sharedPixelShader == null && !_isShaderLoadedSuccessfully)
                {
                    _sharedPixelShader = new PixelShader { UriSource = new Uri("pack://application:,,,/WorkPartner;component/shaders/HueShift.fx") };

                    _sharedPixelShader.Freeze(); 
                    _isShaderLoadedSuccessfully = true;
                    Debug.WriteLine("HueShift.fx loaded successfully.");
                }

                if (_isShaderLoadedSuccessfully)
                {
                    this.PixelShader = _sharedPixelShader;
                    UpdateShaderValue(InputProperty);
                    UpdateShaderValue(HueShiftProperty);
                }
                else
                {
                    this.PixelShader = null;
                    Debug.WriteLine("HueShiftEffect disabled due to previous loading failure.");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"!!! Critical Error loading PixelShader 'HueShift.fx': {ex.Message}");
                Debug.WriteLine($"StackTrace: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    Debug.WriteLine($"--- Inner Exception: {ex.InnerException.Message}");
                    Debug.WriteLine($"--- Inner StackTrace: {ex.InnerException.StackTrace}");
                }
                this.PixelShader = null;
                _isShaderLoadedSuccessfully = false;
                _sharedPixelShader = null;

            }
        }
        public Brush Input
        {
            get => (Brush)GetValue(InputProperty);
            set => SetValue(InputProperty, value);
        }

        public double HueShift
        {
            get => (double)GetValue(HueShiftProperty);
            set
            {
                double normalizedValue = (value % 360.0) / 360.0;
                SetValue(HueShiftProperty, normalizedValue);
            }
        }
    }
}