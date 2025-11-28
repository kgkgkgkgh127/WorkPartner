using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace WorkPartner
{
    public class TintColorEffect : ShaderEffect
    {
        private static PixelShader _pixelShader = new PixelShader { UriSource = new Uri("/WorkPartner;component/Shaders/TintColor.ps", UriKind.Relative) };

        public static readonly DependencyProperty TintColorProperty =
            DependencyProperty.Register("TintColor", typeof(Color), typeof(TintColorEffect),
                new PropertyMetadata(Colors.White, PixelShaderConstantCallback(0)));

        public Color TintColor
        {
            get { return (Color)GetValue(TintColorProperty); }
            set { SetValue(TintColorProperty, value); }
        }

        public static readonly DependencyProperty InputProperty =
            ShaderEffect.RegisterPixelShaderSamplerProperty("Input", typeof(TintColorEffect), 0);

        public Brush Input
        {
            get { return (Brush)GetValue(InputProperty); }
            set { SetValue(InputProperty, value); }
        }

        public TintColorEffect()
        {
            this.PixelShader = _pixelShader;
            UpdateShaderValue(TintColorProperty);
            UpdateShaderValue(InputProperty);
        }
    }
}
