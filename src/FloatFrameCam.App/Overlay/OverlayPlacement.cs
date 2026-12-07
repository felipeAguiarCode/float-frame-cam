using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using FloatFrameCam.App.Windows;
using FloatFrameCam.Core.Geometry;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.App.Overlay;

internal sealed class OverlayPlacement(OverlayWindow window)
{
    private sealed record Placement(ShapeLayout Layout, RectD Body, MonitorArea Monitor, bool Fullscreen)
    {
        public RectD Bounds => new(Body.X - Layout.EffectMargin * Monitor.ScaleX,
            Body.Y - Layout.EffectMargin * Monitor.ScaleY, Body.Width + 2 * Layout.EffectMargin * Monitor.ScaleX,
            Body.Height + 2 * Layout.EffectMargin * Monitor.ScaleY);
    }

    private sealed record Transition(AppearanceSettings Appearance, Placement Target, RectD Start,
        double StartAmount, RectD Canvas, long Started)
    {
        public RectD Current { get; set; } = Start;
        public double Amount { get; set; } = StartAmount;
    }

    private const double TransitionMilliseconds = 280;
    private Transition? _transition;
    public bool IsTransitioning => _transition is not null;
    public event Action? TransitionCompleted;

    public void Restore(AppearanceSettings appearance, WindowSettings settings)
    {
        var interrupted = IsTransitioning;
        StopTransition();
        Place(appearance, Resolve(appearance, settings));
        if (interrupted)
            TransitionCompleted?.Invoke();
    }

    public void Animate(AppearanceSettings appearance, WindowSettings settings)
    {
        var target = Resolve(appearance, settings);
        var current = BodyBounds();
        if (!window.IsVisible || !SystemParameters.ClientAreaAnimation || !target.Monitor.Bounds.Contains(current.Center))
        {
            StopTransition();
            Place(appearance, target);
            return;
        }

        var fromAmount = _transition?.Amount ?? (window.IsFullscreen ? 1 : 0);
        var canvas = Enclose(MonitorService.WindowBounds(window), target.Bounds);
        var monitor = target.Monitor;
        StopTransition();
        _transition = new Transition(appearance, target, current, fromAmount, canvas, Stopwatch.GetTimestamp());
        window.BeginTransition(appearance, Layout(appearance, monitor), FullscreenSize(monitor),
            new SizeD(canvas.Width / monitor.ScaleX, canvas.Height / monitor.ScaleY), settings.Fullscreen);
        Render(_transition);
        MonitorService.Move(window, canvas.X, canvas.Y);
        CompositionTarget.Rendering += AdvanceTransition;
    }

    public void StopTransition()
    {
        if (_transition is null)
            return;
        _transition = null;
        CompositionTarget.Rendering -= AdvanceTransition;
    }

    private void AdvanceTransition(object? sender, EventArgs e)
    {
        if (_transition is not { } transition)
            return;
        var elapsed = Stopwatch.GetElapsedTime(transition.Started).TotalMilliseconds;
        if (elapsed >= TransitionMilliseconds)
        {
            StopTransition();
            Place(transition.Appearance, transition.Target);
            TransitionCompleted?.Invoke();
            return;
        }

        var time = elapsed / TransitionMilliseconds;
        var progress = time * time * (3 - 2 * time);
        transition.Current = transition.Start.Interpolate(transition.Target.Body, progress);
        transition.Amount = double.Lerp(transition.StartAmount, transition.Target.Fullscreen ? 1 : 0, progress);
        Render(transition);
    }

    private void Render(Transition transition)
    {
        var monitor = transition.Target.Monitor;
        var body = transition.Current;
        var canvas = transition.Canvas;
        window.RenderTransition(new RectD((body.X - canvas.X) / monitor.ScaleX, (body.Y - canvas.Y) / monitor.ScaleY,
            body.Width / monitor.ScaleX, body.Height / monitor.ScaleY), transition.Amount);
    }

    private Placement Resolve(AppearanceSettings appearance, WindowSettings settings)
    {
        new WindowInteropHelper(window).EnsureHandle();
        var monitors = MonitorService.All();
        var position = settings.Position;
        var saved = monitors.FirstOrDefault(m => m.Key == position?.MonitorKey);
        var monitor = saved ?? PlacementMath.Primary(monitors);
        if (settings.Fullscreen)
        {
            var fullscreen = new ShapeLayout(FullscreenSize(monitor), default, 0);
            return new Placement(fullscreen, monitor.Bounds, monitor, Fullscreen: true);
        }
        var layout = Layout(appearance, monitor);
        var body = PlacementMath.Restore(monitor, PhysicalSize(layout, monitor), saved is null ? null : position);
        return new Placement(layout, body, monitor, Fullscreen: false);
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
        StopTransition();
        Place(appearance, new Placement(layout, next, monitor, Fullscreen: false));
        return PlacementMath.Normalize(monitor, next);
    }

    public RectD BodyBounds()
    {
        if (_transition is { } motion)
            return motion.Current;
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

    private static SizeD FullscreenSize(MonitorArea monitor) =>
        new(monitor.Bounds.Width / monitor.ScaleX, monitor.Bounds.Height / monitor.ScaleY);

    private static RectD Enclose(RectD first, RectD second)
    {
        var x = Math.Floor(Math.Min(first.X, second.X));
        var y = Math.Floor(Math.Min(first.Y, second.Y));
        return new RectD(x, y, Math.Ceiling(Math.Max(first.Right, second.Right)) - x,
            Math.Ceiling(Math.Max(first.Bottom, second.Bottom)) - y);
    }

    private void Place(AppearanceSettings appearance, Placement placement)
    {
        window.ApplyAppearance(appearance, placement.Layout, placement.Fullscreen);
        var bounds = placement.Bounds;
        MonitorService.Move(window, bounds.X, bounds.Y);
        window.Topmost = placement.Fullscreen || window.AlwaysOnTopPreference;
    }
}
