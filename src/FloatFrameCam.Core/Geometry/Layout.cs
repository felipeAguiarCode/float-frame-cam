using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.Core.Geometry;

public readonly record struct SizeD(double Width, double Height);
public readonly record struct PointD(double X, double Y);
public readonly record struct RectD(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;
    public double Bottom => Y + Height;
    public PointD Center => new(X + Width / 2, Y + Height / 2);
    public bool Contains(PointD p) => p.X >= X && p.X < Right && p.Y >= Y && p.Y < Bottom;
    public RectD Interpolate(RectD target, double progress) => new(
        double.Lerp(X, target.X, progress), double.Lerp(Y, target.Y, progress),
        double.Lerp(Width, target.Width, progress), double.Lerp(Height, target.Height, progress));
}

public sealed record ShapeLayout(SizeD Body, CornerRadii Corners, double EffectMargin)
{
    public static ShapeLayout Calculate(AppearanceSettings appearance, SizeD available)
    {
        var aspect = !appearance.HasAdjustableAspect() ? 1 : appearance.RectangleAspect switch
        {
            RectangleAspect.Portrait3x4 => 3d / 4,
            RectangleAspect.Portrait9x16 => 9d / 16,
            RectangleAspect.Landscape4x3 => 4d / 3,
            RectangleAspect.Landscape16x10 => 16d / 10,
            RectangleAspect.Landscape16x9 => 16d / 9,
            RectangleAspect.Landscape21x9 => 21d / 9,
            _ => 4d / 5
        };

        var (width, height) = appearance.Shape == CameraShape.CustomRectangle
            ? (appearance.CustomWidth, appearance.CustomHeight)
            : (appearance.Size * Math.Min(1, aspect), appearance.Size / Math.Max(1, aspect));
        var scale = Math.Min(1, Math.Min(available.Width / width, available.Height / height));
        width *= scale;
        height *= scale;
        var half = Math.Max(0, Math.Min(width, height) / 2);
        var corners = appearance.Shape is CameraShape.Circle or CameraShape.Capsule
            ? CornerRadii.Uniform(half)
            : appearance.CornersForShape().Clamp(half);

        var shadow = appearance.Shadow;
        var border = appearance.Border;
        var neon = border.ResolveNeon();
        var shadowExtent = shadow.IsVisible()
            ? 2 * shadow.BlurRadius + Math.Max(Math.Abs(shadow.OffsetX), Math.Abs(shadow.OffsetY)) : 0;
        var neonExtent = border.Enabled && neon.Enabled && neon.Opacity > 0
            ? 2 * neon.BlurRadius + border.Thickness : 0;
        var extent = Math.Max(shadowExtent, neonExtent);
        var margin = extent > 0 ? Math.Ceiling(extent + 4) : 0;
        return new ShapeLayout(new SizeD(width, height), corners, margin);
    }
}

public readonly record struct VideoCrop(RectD Destination, bool Mirror, bool CanPanX, bool CanPanY)
{
    public static VideoCrop FitFrame(SizeD source, SizeD viewport, bool mirror)
    {
        var scale = Math.Min(viewport.Width / source.Width, viewport.Height / source.Height);
        var width = source.Width * scale;
        var height = source.Height * scale;
        return new VideoCrop(new RectD((viewport.Width - width) / 2, (viewport.Height - height) / 2, width, height),
            mirror, CanPanX: false, CanPanY: false);
    }

    public static VideoCrop Calculate(SizeD source, SizeD viewport, CameraSettings camera)
    {
        var scale = Math.Max(viewport.Width / source.Width, viewport.Height / source.Height) * camera.Zoom;
        var width = source.Width * scale;
        var height = source.Height * scale;
        var travelX = Math.Max(0, width - viewport.Width);
        var travelY = Math.Max(0, height - viewport.Height);
        var x = -travelX * (1 + Math.Clamp(camera.PanX, -1, 1)) / 2;
        var y = -travelY * (1 + Math.Clamp(camera.PanY, -1, 1)) / 2;

        return new VideoCrop(new RectD(x, y, width, height), camera.Mirror, travelX > 0.01, travelY > 0.01);
    }
}

public sealed record MonitorArea(string Key, RectD WorkArea, RectD Bounds, double ScaleX, double ScaleY, bool Primary);

public static class PlacementMath
{
    public static MonitorArea SelectMonitor(IReadOnlyList<MonitorArea> monitors, RectD body) =>
        monitors.FirstOrDefault(m => m.Bounds.Contains(body.Center)) ??
        monitors.Select(m => (Monitor: m, Area: Intersection(m.Bounds, body)))
            .Where(entry => entry.Area > 0).OrderByDescending(entry => entry.Area)
            .Select(entry => entry.Monitor).FirstOrDefault() ?? Primary(monitors);

    public static MonitorArea Primary(IReadOnlyList<MonitorArea> monitors) =>
        monitors.FirstOrDefault(m => m.Primary) ?? monitors[0];

    public static RectD Clamp(RectD work, RectD body) => body with
    {
        X = Math.Clamp(body.X, work.X, work.X + Travel(work.Width, body.Width)),
        Y = Math.Clamp(body.Y, work.Y, work.Y + Travel(work.Height, body.Height))
    };

    public static RectD Around(PointD center, SizeD size) =>
        new(center.X - size.Width / 2, center.Y - size.Height / 2, size.Width, size.Height);

    public static RectD Restore(MonitorArea monitor, SizeD body, WindowPosition? position)
    {
        var work = monitor.WorkArea;
        var travelX = Travel(work.Width, body.Width);
        var travelY = Travel(work.Height, body.Height);
        return new RectD(
            work.X + (position is null ? Math.Max(0, travelX - 24 * monitor.ScaleX) : travelX * position.X),
            work.Y + (position is null ? Math.Max(0, travelY - 24 * monitor.ScaleY) : travelY * position.Y),
            body.Width, body.Height);
    }

    public static WindowPosition Normalize(MonitorArea monitor, RectD body)
    {
        var work = monitor.WorkArea;
        var travelX = Travel(work.Width, body.Width);
        var travelY = Travel(work.Height, body.Height);
        return new WindowPosition(monitor.Key, Fraction(body.X - work.X, travelX), Fraction(body.Y - work.Y, travelY));
    }

    private static double Travel(double area, double size) => Math.Max(0, area - size);

    private static double Fraction(double offset, double travel) =>
        travel == 0 ? 0 : Math.Clamp(offset / travel, 0, 1);

    private static double Intersection(RectD a, RectD b) =>
        Math.Max(0, Math.Min(a.Right, b.Right) - Math.Max(a.X, b.X)) *
        Math.Max(0, Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Y, b.Y));
}
