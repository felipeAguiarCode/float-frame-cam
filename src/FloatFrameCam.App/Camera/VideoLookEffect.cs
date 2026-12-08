using System.Numerics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;
using FloatFrameCam.Core.Camera;

namespace FloatFrameCam.App.Camera;

internal sealed class VideoLookEffect : ShaderEffect
{
    private static readonly PixelShader Shader = CreateShader();
    private static readonly DependencyProperty InputProperty =
        RegisterPixelShaderSamplerProperty("Input", typeof(VideoLookEffect), 0, SamplingMode.Bilinear);
    private static readonly DependencyProperty AmountsProperty = Constant("Amounts", 0, new Point3D());
    private static readonly DependencyProperty AspectProperty = Constant("Aspect", 1, new Point(1, 1));
    private static readonly DependencyProperty RedProperty = Constant("Red", 2, new Point4D(1, 0, 0, 0));
    private static readonly DependencyProperty GreenProperty = Constant("Green", 3, new Point4D(0, 1, 0, 0));
    private static readonly DependencyProperty BlueProperty = Constant("Blue", 4, new Point4D(0, 0, 1, 0));

    private FilterPreset _filter;
    private double _fisheye;
    private double _vignette;

    public VideoLookEffect()
    {
        PixelShader = Shader;
        foreach (var property in new[] { InputProperty, AmountsProperty, AspectProperty, RedProperty, GreenProperty, BlueProperty })
            UpdateShaderValue(property);
    }

    public void Update(FilterPreset filter, double amount, double width, double height)
    {
        if (_filter != filter)
            SetFilter(filter);

        var edge = Math.Max(1, Math.Min(width, height));
        SetValue(AspectProperty, new Point(width / edge, height / edge));
        SetValue(AmountsProperty, new Point3D(amount, _fisheye * amount, _vignette));
    }

    private void SetFilter(FilterPreset filter)
    {
        _filter = filter;
        var (saturation, contrast, gain, bias, vignette, fisheye) = filter switch
        {
            FilterPreset.Fisheye => (1d, 1d, Vector3.One, Vector3.Zero, 0.24, 0.65),
            FilterPreset.GoldenHour => (1.20, 1.04, new Vector3(1.16f, 1.01f, 0.80f), new Vector3(0.05f, 0.02f, -0.02f), 0.16, 0d),
            FilterPreset.Noir => (0d, 1.40, Vector3.One, new Vector3(-0.02f), 0.42, 0d),
            FilterPreset.Vintage => (0.65, 0.90, new Vector3(1.06f, 0.96f, 0.79f), new Vector3(0.06f, 0.03f, 0.02f), 0.32, 0d),
            FilterPreset.Vivid => (1.54, 1.13, Vector3.One, Vector3.Zero, 0d, 0d),
            FilterPreset.Soft => (0.82, 0.87, new Vector3(1.04f, 1f, 1.06f), new Vector3(0.04f), 0d, 0d),
            FilterPreset.Sepia => (0.08, 1.03, new Vector3(1.17f, 0.98f, 0.68f), new Vector3(0.035f, 0.01f, -0.01f), 0.12, 0d),
            FilterPreset.BlueHour => (0.85, 1.13, new Vector3(0.78f, 0.94f, 1.19f), new Vector3(-0.025f, 0.005f, 0.045f), 0.18, 0d),
            FilterPreset.SoftMono => (0d, 0.80, Vector3.One, new Vector3(0.035f), 0d, 0d),
            FilterPreset.Instant => (0.82, 0.88, new Vector3(1.09f, 0.96f, 1.03f), new Vector3(0.075f, 0.025f, 0.037f), 0.18, 0d),
            FilterPreset.Neon => (1.50, 1.19, new Vector3(1.10f, 0.79f, 1.17f), new Vector3(0.04f, -0.03f, 0.07f), 0.10, 0d),
            FilterPreset.Vignette => (1d, 1d, Vector3.One, Vector3.Zero, 0.86, 0d),
            FilterPreset.Negative => (1d, 1d, -Vector3.One, Vector3.One, 0d, 0d),
            FilterPreset.HighKey => (0.88, 0.86, new Vector3(1.19f, 1.17f, 1.13f), new Vector3(0.05f), 0d, 0d),
            _ => (1d, 1d, Vector3.One, Vector3.Zero, 0d, 0d)
        };
        _fisheye = fisheye;
        _vignette = vignette;
        var luminance = new Vector3(0.2126f, 0.7152f, 0.0722f) * (float)(1 - saturation);
        SetValue(RedProperty, ToneRow(luminance + Vector3.UnitX * (float)saturation, contrast, gain.X, bias.X));
        SetValue(GreenProperty, ToneRow(luminance + Vector3.UnitY * (float)saturation, contrast, gain.Y, bias.Y));
        SetValue(BlueProperty, ToneRow(luminance + Vector3.UnitZ * (float)saturation, contrast, gain.Z, bias.Z));
    }

    private static Point4D ToneRow(Vector3 weights, double contrast, double gain, double bias) =>
        new(weights.X * contrast * gain, weights.Y * contrast * gain, weights.Z * contrast * gain,
            (1 - contrast) * 0.5 * gain + bias);

    private static DependencyProperty Constant<T>(string name, int register, T value) where T : struct =>
        DependencyProperty.Register(name, typeof(T), typeof(VideoLookEffect),
            new UIPropertyMetadata(value, PixelShaderConstantCallback(register)));

    private static PixelShader CreateShader()
    {
        var shader = new PixelShader
        {
            UriSource = new Uri("pack://application:,,,/FloatFrameCam;component/Camera/Shaders/VideoLook.ps")
        };
        shader.Freeze();
        return shader;
    }
}
