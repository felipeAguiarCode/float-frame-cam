using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using FloatFrameCam.App.Windows;
using FloatFrameCam.Core.Geometry;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.App.Overlay;

internal sealed class OverlayPlacement(OverlayWindow window)
{
    public void Restore(AppearanceSettings appearance, WindowSettings settings)
    {
        new WindowInteropHelper(window).EnsureHandle();
        var monitors = MonitorService.All();
        var position = settings.Position;
        var saved = monitors.FirstOrDefault(m => m.Key == position?.MonitorKey);
        var monitor = saved ?? PlacementMath.Primary(monitors);
        if (settings.Fullscreen)
        {
            var screen = monitor.Bounds;
            var fullscreen = new ShapeLayout(new SizeD(screen.Width / monitor.ScaleX, screen.Height / monitor.ScaleY), default, 0);
            window.ApplyAppearance(appearance, fullscreen, fullscreen: true);
            MonitorService.Move(window, screen.X, screen.Y);
            return;
        }
        var layout = Layout(appearance, monitor);
        var body = PlacementMath.Restore(monitor, PhysicalSize(layout, monitor), saved is null ? null : position);
        Place(appearance, layout, body, monitor);
    }

    public WindowPosition SnapshotPosition()
    {
        var body = BodyBounds();
        var monitor = PlacementMath.SelectMonitor(MonitorService.All(), body);
        return PlacementMath.Normalize(monitor, body);
    }

    public WindowPosition PreserveCenter(AppearanceSettings appearance)
    {
        var body = BodyBounds();
        var monitor = PlacementMath.SelectMonitor(MonitorService.All(), body);
        var layout = Layout(appearance, monitor);
        var next = PlacementMath.Clamp(monitor.WorkArea,
            PlacementMath.Around(body.Center, PhysicalSize(layout, monitor)));
        Place(appearance, layout, next, monitor);
        return PlacementMath.Normalize(monitor, next);
    }

    public RectD BodyBounds()
    {
        var bounds = MonitorService.WindowBounds(window);
        var dpi = VisualTreeHelper.GetDpi(window);
        var x = window.Layout.EffectMargin * dpi.DpiScaleX;
        var y = window.Layout.EffectMargin * dpi.DpiScaleY;
        return new RectD(bounds.X + x, bounds.Y + y,
            window.Layout.Body.Width * dpi.DpiScaleX, window.Layout.Body.Height * dpi.DpiScaleY);
    }

    public void PositionSettings(Window settings)
    {
        new WindowInteropHelper(settings).EnsureHandle();
        var body = BodyBounds();
        var monitor = PlacementMath.SelectMonitor(MonitorService.All(), body);
        var work = monitor.WorkArea;
        var availableWidth = work.Width / monitor.ScaleX;
        var availableHeight = work.Height / monitor.ScaleY;
        settings.MinWidth = Math.Min(settings.MinWidth, availableWidth);
        settings.MinHeight = Math.Min(settings.MinHeight, availableHeight);
        settings.Width = Math.Min(settings.Width, availableWidth);
        settings.Height = Math.Min(settings.Height, availableHeight);
        var width = settings.Width * monitor.ScaleX;
        var height = settings.Height * monitor.ScaleY;
        var gap = 12 * monitor.ScaleX;
        var x = body.Right + gap + width <= work.Right ? body.Right + gap : body.X - width - gap;
        var bounds = PlacementMath.Clamp(work, new RectD(x, body.Center.Y - height / 2, width, height));
        MonitorService.Move(settings, bounds.X, bounds.Y);
    }

    private static ShapeLayout Layout(AppearanceSettings appearance, MonitorArea monitor) =>
        ShapeLayout.Calculate(appearance, new SizeD(
            monitor.WorkArea.Width / monitor.ScaleX, monitor.WorkArea.Height / monitor.ScaleY));

    private static SizeD PhysicalSize(ShapeLayout layout, MonitorArea monitor) =>
        new(layout.Body.Width * monitor.ScaleX, layout.Body.Height * monitor.ScaleY);

    private void Place(AppearanceSettings appearance, ShapeLayout layout, RectD body, MonitorArea monitor)
    {
        window.ApplyAppearance(appearance, layout);
        MonitorService.Move(window, body.X - layout.EffectMargin * monitor.ScaleX,
            body.Y - layout.EffectMargin * monitor.ScaleY);
    }
}
