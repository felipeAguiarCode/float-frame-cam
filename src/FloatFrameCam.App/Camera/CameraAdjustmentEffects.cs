using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;
using FloatFrameCam.Core.Camera;

namespace FloatFrameCam.App.Camera;

internal abstract class CameraAdjustmentEffect : ShaderEffect
{
    private static readonly DependencyProperty InputProperty =
        RegisterPixelShaderSamplerProperty("Input", typeof(CameraAdjustmentEffect), 0, SamplingMode.Bilinear);

    protected CameraAdjustmentEffect(PixelShader shader, params DependencyProperty[] constants)
    {
        PixelShader = shader;
        UpdateShaderValue(InputProperty);
        foreach (var property in constants)
            UpdateShaderValue(property);
    }

    protected static DependencyProperty Constant<T>(Type owner, string name, int register, T value) where T : struct =>
        DependencyProperty.Register(name, typeof(T), owner,
            new UIPropertyMetadata(value, PixelShaderConstantCallback(register)));

    protected static PixelShader LoadShader(string name)
    {
        var shader = new PixelShader
        {
            UriSource = new Uri($"pack://application:,,,/FloatFrameCam;component/Camera/Shaders/{name}.ps")
        };
        shader.Freeze();
        return shader;
    }
}

internal sealed class CameraToneEffect : CameraAdjustmentEffect
{
    private static readonly PixelShader Shader = LoadShader("CameraTone");
    private static readonly DependencyProperty LightProperty =
        Constant(typeof(CameraToneEffect), "Light", 0, new Point4D(1, 0, 0, 1));
    private static readonly DependencyProperty RangesProperty =
        Constant(typeof(CameraToneEffect), "Ranges", 1, new Point4D());
    private static readonly DependencyProperty ColorProperty =
        Constant(typeof(CameraToneEffect), "Color", 2, new Point(1, 0));
    private static readonly DependencyProperty BalanceProperty =
        Constant(typeof(CameraToneEffect), "Balance", 3, new Point3D(1, 1, 1));

    public CameraToneEffect() : base(Shader, LightProperty, RangesProperty, ColorProperty, BalanceProperty) { }

    public void Update(CameraAdjustments settings)
    {
        const double scale = 1 / CameraAdjustments.Maximum;
        var warmth = settings.Warmth * scale;
        var tint = settings.Tint * scale;
        SetValue(LightProperty, new Point4D(Math.Pow(2, settings.Exposure * scale * (2 / 2.2)),
            settings.Luminosity * scale * 0.22, settings.Brightness * scale * 0.19,
            Math.Pow(2, settings.Contrast * scale)));
        SetValue(RangesProperty, new Point4D(settings.Highlights * scale * 0.25, settings.Shadows * scale * 0.25,
            -settings.BlackPoint * scale * 0.22, settings.Vignette * scale * 0.85));
        SetValue(ColorProperty, new Point(1 + settings.Saturation * scale, settings.Vibrance * scale * 0.95));
        SetValue(BalanceProperty, new Point3D(1 + 0.20 * warmth + 0.10 * tint,
            1 + 0.025 * warmth - 0.18 * tint, 1 - 0.23 * warmth + 0.09 * tint));
    }
}

internal sealed class CameraDetailEffect : CameraAdjustmentEffect
{
    private static readonly PixelShader Shader = LoadShader("CameraDetail");
    private static readonly DependencyProperty StepSizeProperty =
        Constant(typeof(CameraDetailEffect), "StepSize", 0, new Point());
    private static readonly DependencyProperty StrengthProperty =
        Constant(typeof(CameraDetailEffect), "Strength", 1, new Point3D());

    public CameraDetailEffect() : base(Shader, StepSizeProperty, StrengthProperty) { }

    public void Update(CameraAdjustments settings, double width, double height)
    {
        const double scale = 1 / CameraAdjustments.Maximum;
        SetValue(StepSizeProperty, new Point(1 / Math.Max(1, width), 1 / Math.Max(1, height)));
        SetValue(StrengthProperty, new Point3D(settings.Sharpness * scale * 0.95,
            settings.Definition * scale * 1.35, settings.NoiseReduction * scale * 0.88));
    }
}
