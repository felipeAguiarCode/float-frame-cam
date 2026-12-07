using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using FloatFrameCam.App.Windows;
using FloatFrameCam.Core.Camera;
using FloatFrameCam.Core.Geometry;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.App.Overlay;

public partial class OverlayWindow : Window
{
    private sealed record Transition(ShapeLayout Floating, SizeD Fullscreen);

    private readonly SolidColorBrush _backdrop = new();
    private ShapeLayout? _layout;
    private AppearanceSettings? _appearance;
    private Transition? _transition;
    private double _fullscreenAmount;
    private CameraSettings _camera = new();
    private PointD? _dragAnchor;
    private RectD _dragBounds;
    private bool _dragging;
    private int _playerClickCount;
    private bool _fullscreen;
    private CameraState _state;
    private readonly PerspectivePresenter _perspective;

    internal event Action? SettingsRequested, PauseRequested, TopRequested, HideRequested, ExitRequested,
        RetryRequested, PrivacyRequested, DragCompleted, FullscreenRequested;
    internal event Func<ShortcutChord, bool>? ShortcutPressed;
    internal event Action<int>? ResizeRequested;
    internal bool CanHide { get; set; }
    internal bool IsPaused { get; set; }
    internal bool AlwaysOnTopPreference { get; set; }
    internal ShortcutSettings Shortcuts { get; set; } = new();
    internal bool IsDragging => _dragging;
    internal bool IsFullscreen => _fullscreen;
    internal ShapeLayout Layout => _layout!;

    public OverlayWindow()
    {
        InitializeComponent();
        Body.Background = _backdrop;
        _perspective = new PerspectivePresenter(CompositionRoot, FlatSurface, Body);
        AutomationProperties.SetName(Privacy, "Abrir configurações de privacidade da câmera");
    }

    internal void ApplyAppearance(AppearanceSettings appearance, ShapeLayout layout, bool fullscreen = false)
    {
        if (_transition is null && _layout == layout && _appearance == appearance && _fullscreen == fullscreen)
            return;

        _transition = null;
        _fullscreen = fullscreen;
        _layout = layout;
        ApplyVisualStyle(appearance);
        var (body, corners, margin) = layout;
        Width = body.Width + 2 * margin;
        Height = body.Height + 2 * margin;
        RenderBody(new RectD(margin, margin, body.Width, body.Height), corners, margin, fullscreen ? 1 : 0);
    }

    internal void BeginTransition(AppearanceSettings appearance, ShapeLayout floating, SizeD fullscreen,
        SizeD canvas, bool enteringFullscreen)
    {
        _transition = new Transition(floating, fullscreen);
        _fullscreen = enteringFullscreen;
        ApplyVisualStyle(appearance);
        Width = canvas.Width;
        Height = canvas.Height;
    }

    internal void RenderTransition(RectD body, double fullscreenAmount)
    {
        var floating = _transition!.Floating;
        var floatingAmount = 1 - fullscreenAmount;
        var corners = floating.Corners;
        var radius = new CornerRadii(corners.TopLeft * floatingAmount, corners.TopRight * floatingAmount,
            corners.BottomRight * floatingAmount, corners.BottomLeft * floatingAmount);
        RenderBody(body, radius, floating.EffectMargin * floatingAmount, fullscreenAmount);
    }

    private void ApplyVisualStyle(AppearanceSettings appearance)
    {
        if (_appearance == appearance)
            return;

        _appearance = appearance;
        var shadow = appearance.Shadow;
        var shadowBrush = new SolidColorBrush(ParseColor(shadow.Color));
        shadowBrush.Freeze();
        Shadow.Fill = shadowBrush;
        Canvas.SetLeft(Shadow, shadow.OffsetX);
        Canvas.SetTop(Shadow, shadow.OffsetY);
        Shadow.Effect = shadow.IsVisible() && shadow.BlurRadius > 0
            ? new BlurEffect { Radius = shadow.BlurRadius, KernelType = KernelType.Gaussian } : null;

        var border = appearance.Border;
        var borderBrush = new SolidColorBrush(ParseColor(border.Color));
        borderBrush.Freeze();
        BorderStroke.Stroke = borderBrush;
        // The body clip retains the inner half of this centered stroke.
        BorderStroke.StrokeThickness = border.Thickness * 2;
        Neon.Stroke = borderBrush;
        Neon.StrokeThickness = 2 * border.Thickness;
        Neon.Effect = border.Enabled && border.Neon.Enabled && border.Neon.BlurRadius > 0
            ? new BlurEffect { Radius = border.Neon.BlurRadius, KernelType = KernelType.Gaussian } : null;
    }

    private void RenderBody(RectD bounds, CornerRadii corners, double margin, double fullscreenAmount)
    {
        _fullscreenAmount = fullscreenAmount;
        var appearance = _appearance!;
        var floatingAmount = 1 - fullscreenAmount;
        var visual = new SizeD(bounds.Width + 2 * margin, bounds.Height + 2 * margin);
        CompositionRoot.Width = FlatSurface.Width = visual.Width;
        CompositionRoot.Height = FlatSurface.Height = visual.Height;
        Canvas.SetLeft(CompositionRoot, bounds.X - margin);
        Canvas.SetTop(CompositionRoot, bounds.Y - margin);
        Canvas.SetLeft(Surface, margin);
        Canvas.SetTop(Surface, margin);
        Body.Width = bounds.Width;
        Body.Height = bounds.Height;
        _backdrop.Color = Color.FromRgb((byte)(21 * floatingAmount), (byte)(23 * floatingAmount), (byte)(26 * floatingAmount));

        var shape = PlayerGeometry.Create(new SizeD(bounds.Width, bounds.Height), corners, appearance.Shape, fullscreenAmount);
        Body.Clip = shape;
        Shadow.Data = shape;
        Neon.Data = shape;
        BorderStroke.Data = shape;

        var shadow = appearance.Shadow;
        Shadow.Visibility = VisibilityFor(floatingAmount > 0 && shadow.IsVisible());
        Shadow.Opacity = shadow.Opacity * floatingAmount;
        var border = appearance.Border;
        BorderStroke.Visibility = VisibilityFor(floatingAmount > 0 && border.Enabled);
        BorderStroke.Opacity = floatingAmount;
        Neon.Visibility = VisibilityFor(floatingAmount > 0 && border.Enabled && border.Neon.Enabled && border.Neon.Opacity > 0);
        Neon.Opacity = border.Neon.Opacity * floatingAmount;
        var perspective = appearance.Perspective;
        if (perspective.Enabled && floatingAmount is > 0 and < 1)
            perspective = perspective with
            {
                Yaw = perspective.Yaw * floatingAmount,
                Pitch = perspective.Pitch * floatingAmount,
                Roll = perspective.Roll * floatingAmount
            };
        _perspective.Update(perspective, visual, fullscreenAmount == 1);
        ApplyCrop();
    }

    internal void UpdateCamera(CameraSettings camera)
    {
        _camera = camera;
        ApplyCrop();
    }

    internal void SetFrame(ImageSource source)
    {
        if (ReferenceEquals(VideoImage.Source, source))
            return;
        VideoImage.Source = source;
        Placeholder.Visibility = Visibility.Collapsed;
        ApplyCrop();
    }

    internal void SetCameraState(CameraState state, bool preserveFrame = false)
    {
        _state = state;
        if (state == CameraState.Running && preserveFrame)
            return;

        VideoImage.Source = null;
        Placeholder.Visibility = Visibility.Visible;
        var (label, action) = state switch
        {
            CameraState.Paused => ("Câmera pausada", "Retomar"),
            CameraState.NoDevice => ("Nenhuma câmera compatível encontrada", "Tentar novamente"),
            CameraState.PermissionDenied => ("Acesso à câmera bloqueado pelo Windows", "Tentar novamente"),
            CameraState.Busy => ("A câmera selecionada pode estar em uso", "Tentar novamente"),
            CameraState.Disconnected => ("Câmera desconectada ou sem sinal", "Tentar novamente"),
            CameraState.Error => ("Não foi possível exibir a câmera", "Tentar novamente"),
            CameraState.Starting or CameraState.Running => ("Abrindo câmera…", null),
            _ => ("Câmera desligada", null)
        };
        Message.Text = label;
        Recovery.Content = action;
        Recovery.Visibility = VisibilityFor(action is not null);
        Privacy.Visibility = VisibilityFor(state == CameraState.PermissionDenied);
    }

    private void ApplyCrop()
    {
        if (_layout is null || VideoImage.Source is not { } source)
            return;

        var frame = new SizeD(source.Width, source.Height);
        var dest = FrameBounds(frame);
        Canvas.SetLeft(VideoImage, dest.X);
        Canvas.SetTop(VideoImage, dest.Y);
        VideoImage.Width = dest.Width;
        VideoImage.Height = dest.Height;
        VideoImage.RenderTransform = _camera.Mirror ? new ScaleTransform(-1, 1) : Transform.Identity;
    }

    private RectD FrameBounds(SizeD frame)
    {
        if (_transition is not { } transition)
            return (_fullscreen
                ? VideoCrop.FitFrame(frame, _layout!.Body, _camera.Mirror)
                : VideoCrop.Calculate(frame, _layout!.Body, _camera)).Destination;

        var floating = VideoCrop.Calculate(frame, transition.Floating.Body, _camera).Destination;
        var fullscreen = VideoCrop.FitFrame(frame, transition.Fullscreen, _camera.Mirror).Destination;
        return floating.Interpolate(fullscreen, _fullscreenAmount);
    }

    private static Visibility VisibilityFor(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;
    private static Color ParseColor(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    private void BeginDrag(object sender, MouseButtonEventArgs e)
    {
        if (Actions.IsOpen || IsButton(e.OriginalSource as DependencyObject))
            return;
        Body.Focus();
        _playerClickCount = e.ClickCount == 2 && _playerClickCount == 1 ? 2 : 1;
        _dragAnchor = MonitorService.Cursor();
        if (!_fullscreen && _transition is null)
            _dragBounds = MonitorService.WindowBounds(this);
        Mouse.Capture(Body);
    }

    private static bool IsButton(DependencyObject? element)
    {
        while (element is Visual)
        {
            if (element is ButtonBase)
                return true;
            element = VisualTreeHelper.GetParent(element);
        }
        return false;
    }

    private void ContinueDrag(object sender, MouseEventArgs e)
    {
        if (_dragAnchor is not { } anchor || e.LeftButton != MouseButtonState.Pressed || Actions.IsOpen)
            return;
        var cursor = MonitorService.Cursor();
        var dpi = VisualTreeHelper.GetDpi(this);
        var dx = cursor.X - anchor.X;
        var dy = cursor.Y - anchor.Y;
        if (!_dragging && Math.Abs(dx) < SystemParameters.MinimumHorizontalDragDistance * dpi.DpiScaleX &&
            Math.Abs(dy) < SystemParameters.MinimumVerticalDragDistance * dpi.DpiScaleY)
            return;

        if (_fullscreen || _transition is not null)
        {
            CancelDrag();
            return;
        }

        _dragging = true;
        MonitorService.Move(this, _dragBounds.X + dx, _dragBounds.Y + dy);
        e.Handled = true;
    }

    private void EndDrag(object sender, MouseButtonEventArgs e)
    {
        var clickCount = _dragAnchor is not null && !_dragging ? _playerClickCount : 0;
        CancelDrag();
        _playerClickCount = clickCount;
        if (clickCount == 2)
        {
            e.Handled = true;
            FullscreenRequested?.Invoke();
        }
    }

    private void LoseDrag(object sender, MouseEventArgs e) => CancelDrag();

    internal void CancelDrag()
    {
        _dragAnchor = null;
        _playerClickCount = 0;
        var moved = _dragging;
        _dragging = false;
        if (Mouse.Captured == Body)
            Mouse.Capture(null);
        if (moved)
            DragCompleted?.Invoke();
    }

    private void HandleKeys(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && (_dragAnchor is not null || _fullscreen))
        {
            if (_fullscreen)
                FullscreenRequested?.Invoke();
            else
                CancelDrag();
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Apps || (e.Key is Key.F10 || e.SystemKey == Key.F10) &&
            Keyboard.Modifiers == ModifierKeys.Shift)
        {
            Actions.Placement = PlacementMode.Center;
            Actions.PlacementTarget = Body;
            Actions.IsOpen = true;
            e.Handled = true;
            return;
        }
        if (!e.IsRepeat && ShortcutInput.Read(e) is { } chord && ShortcutPressed?.Invoke(chord) == true)
            e.Handled = true;
    }

    protected override void OnContextMenuOpening(ContextMenuEventArgs e)
    {
        base.OnContextMenuOpening(e);
        if (IsDragging)
        {
            e.Handled = true;
            return;
        }
        Actions.Placement = PlacementMode.MousePoint;
    }

    private void CloseWithEscape(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape)
            return;
        Actions.IsOpen = false;
        Body.Focus();
        e.Handled = true;
    }

    private void ResizeWithWheel(object sender, MouseWheelEventArgs e)
    {
        if (_fullscreen || _transition is not null || Shortcuts.Resize == ResizeShortcut.Disabled ||
            Keyboard.Modifiers != ShortcutInput.ToModifier(Shortcuts.Resize))
            return;
        ResizeRequested?.Invoke(Math.Sign(e.Delta) * 16);
        e.Handled = true;
    }

    private void UpdateMenu(object sender, RoutedEventArgs e)
    {
        PauseAction.Header = IsPaused ? "Retomar câmera" : "Pausar câmera";
        TopAction.IsChecked = AlwaysOnTopPreference;
        FullscreenAction.IsChecked = _fullscreen;
        HideAction.IsEnabled = CanHide;
        SettingsAction.InputGestureText = Shortcuts.For(PlayerAction.OpenSettings)?.Display() ?? "";
        PauseAction.InputGestureText = Shortcuts.For(PlayerAction.ToggleCamera)?.Display() ?? "";
        TopAction.InputGestureText = Shortcuts.For(PlayerAction.ToggleTopmost)?.Display() ?? "";
        HideAction.InputGestureText = Shortcuts.For(PlayerAction.HidePlayer)?.Display() ?? "";
        FullscreenAction.InputGestureText = Shortcuts.For(PlayerAction.ToggleFullscreen)?.Display() ?? "";
    }

    private void OpenSettings(object sender, RoutedEventArgs e) => SettingsRequested?.Invoke();
    private void TogglePause(object sender, RoutedEventArgs e) => PauseRequested?.Invoke();
    private void ToggleTop(object sender, RoutedEventArgs e) => TopRequested?.Invoke();
    private void ToggleFullscreen(object sender, RoutedEventArgs e) => FullscreenRequested?.Invoke();
    private void HidePlayer(object sender, RoutedEventArgs e) => HideRequested?.Invoke();
    private void ExitApp(object sender, RoutedEventArgs e) => ExitRequested?.Invoke();
    private void OpenPrivacy(object sender, RoutedEventArgs e) => PrivacyRequested?.Invoke();
    private void Recover(object sender, RoutedEventArgs e)
    {
        if (_state == CameraState.Paused)
            PauseRequested?.Invoke();
        else
            RetryRequested?.Invoke();
    }
}
