using System.Numerics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using FloatFrameCam.Core.Camera;

namespace FloatFrameCam.App.Camera;

internal sealed class ColorLutEffect : ShaderEffect
{
    private static readonly PixelShader Shader = CreateShader();
    private static readonly DependencyProperty InputProperty =
        RegisterPixelShaderSamplerProperty("Input", typeof(ColorLutEffect), 0, SamplingMode.Bilinear);
    private static readonly DependencyProperty LutProperty =
        RegisterPixelShaderSamplerProperty("Lut", typeof(ColorLutEffect), 1, SamplingMode.NearestNeighbor);
    private static readonly DependencyProperty AtlasProperty = Constant("Atlas", 0, new Point4D(4, 2, 0.125, 0.25));
    private static readonly DependencyProperty DomainMinProperty = Constant("DomainMin", 1, new Point3D());
    private static readonly DependencyProperty DomainScaleProperty = Constant("DomainScale", 2, new Point3D(1, 1, 1));
    private static readonly DependencyProperty AmountProperty = Constant("Amount", 3, 0d);

    private LutPreset _preset;
    private ImportedLut? _imported;

    public ColorLutEffect()
    {
        PixelShader = Shader;
        foreach (var property in new[] { InputProperty, LutProperty, AtlasProperty, DomainMinProperty,
            DomainScaleProperty, AmountProperty })
            UpdateShaderValue(property);
    }

    public void Update(LutPreset preset, ImportedLut? imported, double amount)
    {
        if (_preset != preset || !ReferenceEquals(_imported, imported))
        {
            _preset = preset;
            _imported = imported;
            if (imported is not null)
                SetLut(imported.Size, imported.Data.Span, imported.DomainMin, imported.DomainMax);
            else
                SetLut(PresetSize, CreatePreset(preset), new(0, 0, 0), new(1, 1, 1));
        }

        SetValue(AmountProperty, amount);
    }

    private void SetLut(int size, ReadOnlySpan<byte> data, LutRgb min, LutRgb max)
    {
        var columns = (int)Math.Ceiling(Math.Sqrt(size));
        var rows = (size + columns - 1) / columns;
        var tile = size + 2;
        var width = tile * columns;
        var height = tile * rows;
        // Give each point sample a 2×2 block to tolerate cache rasterization at texel edges.
        const int texelSize = 2;
        var stride = width * texelSize * 4;
        var pixels = new byte[stride * height * texelSize];
        for (var blue = 0; blue < size; blue++)
        {
            var x = blue % columns * tile;
            var y = blue / columns * tile;
            for (var green = 0; green < tile; green++)
            {
                var target = (y + green) * texelSize * stride + x * texelSize * 4;
                var row = (blue * size + Math.Clamp(green - 1, 0, size - 1)) * size;
                for (var red = 0; red < tile; red++)
                {
                    var source = (row + Math.Clamp(red - 1, 0, size - 1)) * 3;
                    for (var repeat = 0; repeat < texelSize; repeat++, target += 4)
                    {
                        pixels[target] = data[source + 2];
                        pixels[target + 1] = data[source + 1];
                        pixels[target + 2] = data[source];
                        pixels[target + 3] = 255;
                    }
                }
                var rowOffset = (y + green) * texelSize * stride + x * texelSize * 4;
                for (var repeat = 1; repeat < texelSize; repeat++)
                    pixels.AsSpan(rowOffset, tile * texelSize * 4).CopyTo(pixels.AsSpan(rowOffset + repeat * stride));
            }
        }

        var texture = BitmapSource.Create(width * texelSize, height * texelSize, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        texture.Freeze();
        // An ImageBrush sampler is rasterized at the player's size. A cached visual
        // keeps the lookup texture independent of the preview's scaling.
        var visual = new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.NearestNeighbor);
        using (var drawing = visual.RenderOpen())
            drawing.DrawImage(texture, new Rect(0, 0, texture.PixelWidth, texture.PixelHeight));
        SetValue(LutProperty, new BitmapCacheBrush(visual) { BitmapCache = new BitmapCache(1) { SnapsToDevicePixels = true } });
        SetValue(AtlasProperty, new Point4D(tile, columns, 1d / width, 1d / height));
        SetValue(DomainMinProperty, new Point3D(min.R, min.G, min.B));
        SetValue(DomainScaleProperty, new Point3D(1d / (max.R - min.R), 1d / (max.G - min.G), 1d / (max.B - min.B)));
    }

    private const int PresetSize = 17;

    private static byte[] CreatePreset(LutPreset preset)
    {
        var data = new byte[PresetSize * PresetSize * PresetSize * 3];
        var index = 0;
        for (var b = 0; b < PresetSize; b++)
        for (var g = 0; g < PresetSize; g++)
        for (var r = 0; r < PresetSize; r++)
        {
            var rgb = new Vector3(r, g, b) / (PresetSize - 1);
            var luma = Vector3.Dot(rgb, new(0.2126f, 0.7152f, 0.0722f));
            var graded = preset switch
            {
                LutPreset.Cinema => Vector3.Lerp(new(luma), rgb, 0.83f) +
                    Vector3.Lerp(new(-0.045f, 0.035f, 0.06f), new(0.10f, 0.012f, -0.08f), luma),
                LutPreset.Amber => rgb * new Vector3(1.06f, 0.99f, 0.84f) +
                    new Vector3(0.08f, 0.037f, -0.015f) * (1 - luma),
                LutPreset.Cool => rgb * new Vector3(0.91f, 1.01f, 1.12f) + new Vector3(-0.01f, 0.02f, 0.04f),
                LutPreset.Matte => Vector3.Lerp(new(luma), rgb, 0.77f) * 0.84f + new Vector3(0.085f, 0.07f, 0.065f),
                LutPreset.Portrait => Vector3.Lerp(new(luma), rgb, 0.90f) * new Vector3(1.02f, 1.00f, 0.95f) +
                    new Vector3(0.04f, 0.025f, 0.03f) * (1 - luma),
                LutPreset.Film35 => Vector3.Lerp(rgb, rgb * rgb * (new Vector3(3) - 2 * rgb), 0.53f) *
                    new Vector3(1.04f, 1.00f, 0.95f) + new Vector3(0.018f, 0.025f, 0.035f) * (1 - luma),
                LutPreset.BleachBypass => (Vector3.Lerp(new(luma), rgb, 0.37f) - new Vector3(0.5f)) * 1.26f +
                    new Vector3(0.49f, 0.50f, 0.52f),
                LutPreset.Forest => rgb * new Vector3(0.91f, 1.04f, 0.86f) +
                    new Vector3(0.04f, 0.065f, 0.02f) * (1 - luma),
                LutPreset.Pastel => Vector3.Lerp(new(luma), rgb, 0.59f) * 0.84f +
                    new Vector3(0.16f, 0.135f, 0.15f),
                LutPreset.Midnight => rgb * new Vector3(0.65f, 0.76f, 0.98f) -
                    new Vector3(0.025f, 0.012f, -0.055f) * (1 - luma),
                LutPreset.Copper => Vector3.Lerp(new(luma), rgb, 0.57f) * new Vector3(1.13f, 0.86f, 0.69f) +
                    new Vector3(0.065f, 0.024f, -0.01f) * (1 - luma),
                LutPreset.CrossProcess => (rgb - new Vector3(0.5f)) * new Vector3(1.17f, 1.12f, 0.88f) +
                    Vector3.Lerp(new(0.47f, 0.55f, 0.42f), new(0.58f, 0.52f, 0.57f), luma),
                _ => rgb
            };
            data[index++] = ToByte(graded.X);
            data[index++] = ToByte(graded.Y);
            data[index++] = ToByte(graded.Z);
        }
        return data;
    }

    private static byte ToByte(float value) => (byte)MathF.Round(Math.Clamp(value, 0, 1) * 255);

    private static DependencyProperty Constant<T>(string name, int register, T value) where T : struct =>
        DependencyProperty.Register(name, typeof(T), typeof(ColorLutEffect),
            new UIPropertyMetadata(value, PixelShaderConstantCallback(register)));

    private static PixelShader CreateShader()
    {
        var shader = new PixelShader
        {
            UriSource = new Uri("pack://application:,,,/FloatFrameCam;component/Camera/Shaders/ColorLut.ps")
        };
        shader.Freeze();
        return shader;
    }
}
