using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.App.Overlay;

internal static class BorderBrushes
{
    private static readonly IReadOnlyDictionary<BorderPreset, Lazy<BitmapSource>> Textures =
        new Dictionary<BorderPreset, Lazy<BitmapSource>>
        {
            [BorderPreset.InstagramStories] = AngularTexture(
                "#FFDC80", "#FCAF45", "#F77737", "#F56040", "#E1306C", "#C13584",
                "#833AB4", "#405DE6", "#833AB4", "#C13584", "#E1306C", "#F77737"),
            [BorderPreset.Aurora] = AngularTexture("#57F4C2", "#36DFEA", "#35B8FF", "#9C61FF", "#6785FF", "#34DCBF"),
            [BorderPreset.Sunset] = AngularTexture("#FFDC71", "#FFAA54", "#FF8D48", "#F53C98", "#FF5D81", "#FFA362"),
            [BorderPreset.CloseFriends] = AngularTexture("#BAFFAB", "#74FF85", "#29E95B", "#11B947", "#169743", "#1DD250", "#43F864"),
            [BorderPreset.BrilliantWhite] = AngularTexture("#FFFFFF", "#FFFFFF", "#E1E9F5", "#BFCBDA", "#DCE4F1", "#F4F9FF"),
            [BorderPreset.Cyberpunk] = AngularTexture(
                "#00F5FF", "#23D9FF", "#2384FF", "#7A36FF", "#F02FFF",
                "#FF3192", "#F02FFF", "#7A36FF", "#2384FF", "#23D9FF"),
            [BorderPreset.Gold] = AngularTexture("#FFF4BC", "#FFD36A", "#D9952D", "#A9500F", "#CE821B", "#F9C447"),
            [BorderPreset.Ice] = AngularTexture("#F4FCFF", "#B5FFFF", "#85DCF9", "#3D83E8", "#589DFF", "#D7F8FF"),
            [BorderPreset.Ruby] = AngularTexture("#FF93A7", "#FF637E", "#D7133D", "#780E31", "#9E123A", "#ED3157"),
            [BorderPreset.Ocean] = AngularTexture("#9AFFF0", "#24E2D2", "#00A6C7", "#145BAF", "#19377E", "#146DB3", "#18CED4"),
            [BorderPreset.Amethyst] = AngularTexture("#F5CCFF", "#BD76F6", "#9343E1", "#54209E", "#762AB7", "#D98CFF"),
            [BorderPreset.Flame] = AngularTexture("#FFF5A5", "#FFE045", "#FF9618", "#FF4C13", "#CC251A", "#EF5420", "#FFC33B"),
            [BorderPreset.Rainbow] = AngularTexture("#FF3948", "#FF9431", "#FFE54D", "#5CE65A", "#23DCF4", "#4B7AFF", "#AA55FF", "#FF58BC"),
            [BorderPreset.Copper] = AngularTexture("#FFF0DE", "#F2AD87", "#CB744F", "#91432E", "#A85335", "#DC8964")
        };

    public static Brush Create(BorderSettings settings, RotateTransform rotation)
    {
        if (Textures.TryGetValue(settings.Preset, out var texture))
        {
            return new ImageBrush(texture.Value)
            {
                // Overscan keeps the corners covered at every rotation angle.
                Viewport = new Rect(-0.25, -0.25, 1.5, 1.5),
                RelativeTransform = rotation
            };
        }

        var brush = new SolidColorBrush(ParseColor(settings.Color));
        brush.Freeze();
        return brush;
    }

    private static Lazy<BitmapSource> AngularTexture(params string[] colors) => new(() => CreateAngularTexture(colors));

    private static BitmapSource CreateAngularTexture(string[] colors)
    {
        const int size = 384;
        const int stride = size * 4;
        const double center = (size - 1) / 2d;
        var palette = colors.Select(ParseColor).ToArray();
        var pixels = new byte[size * stride];

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var position = (Math.Atan2(y - center, x - center) / Math.Tau + 0.5) * palette.Length;
                var index = (int)position;
                var start = palette[index % palette.Length];
                var end = palette[(index + 1) % palette.Length];
                var mix = position - index;
                var offset = y * stride + x * 4;
                pixels[offset] = Interpolate(start.B, end.B, mix);
                pixels[offset + 1] = Interpolate(start.G, end.G, mix);
                pixels[offset + 2] = Interpolate(start.R, end.R, mix);
                pixels[offset + 3] = 255;
            }
        }

        var texture = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
        texture.Freeze();
        return texture;
    }

    private static byte Interpolate(byte start, byte end, double amount) =>
        (byte)Math.Round(start + (end - start) * amount);

    private static Color ParseColor(string hex) => (Color)ColorConverter.ConvertFromString(hex);
}
