using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using FloatFrameCam.App.Camera;
using FloatFrameCam.App.Windows;
using FloatFrameCam.Core.Camera;
using FloatFrameCam.Core.Geometry;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.App.Overlay;

public partial class OverlayWindow : Window
{
    private sealed record Transition(ShapeLayout Floating, SizeD Fullscreen);
    private static readonly CameraSettings AvatarFraming = new(Mirror: false);

    private readonly SolidColorBrush _backdrop = new();
    private readonly RotateTransform _borderRotation = new(0, 0.5, 0.5);
    private bool _isBorderRotating;
    private ShapeLayout? _layout;
    private AppearanceSettings? _appearance;
    private Transition? _transition;
    private double _fullscreenAmount;
    private CameraSettings _camera = new();
    private ImportedLut? _importedLut;
    private ColorLutEffect? _colorLut;
    private VideoLookEffect? _videoLook;
    private CameraToneEffect? _cameraTone;
    private CameraDetailEffect? _cameraDetail;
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
    internal bool IsAvatarSource { get; set; }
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
        IsVisibleChanged += (_, _) => UpdateBorderAnimation();
        SystemParameters.StaticPropertyChanged += OnSystemParameterChanged;
    }

    protected override void OnClosed(EventArgs e)
    {
        SystemParameters.StaticPropertyChanged -= OnSystemParameterChanged;
        _borderRotation.BeginAnimation(RotateTransform.AngleProperty, null);
        base.OnClosed(e);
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

        var previousBorder = _appearance?.Border;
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
        if (previousBorder != border)
            ApplyBorderStyle(border, previousBorder);
    }

    private void ApplyBorderStyle(BorderSettings border, BorderSettings? previous)
    {
        if (previous?.Preset != border.Preset || (border.Preset == BorderPreset.Custom && previous.Color != border.Color))
            BorderStroke.Stroke = Neon.Stroke = BorderBrushes.Create(border, _borderRotation);

        // The body clip retains the inner half of this centered stroke.
        BorderStroke.StrokeThickness = Neon.StrokeThickness = border.Thickness * 2;
        var neon = border.ResolveNeon();
        Neon.Effect = border.Enabled && neon.Enabled && neon.BlurRadius > 0
            ? new BlurEffect { Radius = neon.BlurRadius, KernelType = KernelType.Gaussian } : null;
    }

    private void OnSystemParameterChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SystemParameters.ClientAreaAnimation))
            UpdateBorderAnimation();
    }

    private void UpdateBorderAnimation()
    {
        var rotate = IsVisible && _fullscreenAmount < 1 &&
            _appearance?.Border is { Enabled: true, AnimatePreset: true } &&
            ReferenceEquals(BorderStroke.Stroke?.RelativeTransform, _borderRotation) &&
            SystemParameters.ClientAreaAnimation;
        if (_isBorderRotating == rotate)
            return;

        _isBorderRotating = rotate;
        var angle = _borderRotation.Angle % 360;
        if (rotate)
        {
            var animation = new DoubleAnimation(angle, angle + 360, TimeSpan.FromSeconds(4))
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            _borderRotation.BeginAnimation(RotateTransform.AngleProperty, animation);
        }
        else
        {
            _borderRotation.BeginAnimation(RotateTransform.AngleProperty, null);
            _borderRotation.Angle = angle;
        }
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
        Body.Width = VideoSurface.Width = ColorSurface.Width = bounds.Width;
        Body.Height = VideoSurface.Height = ColorSurface.Height = bounds.Height;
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
        var neon = border.ResolveNeon();
        BorderStroke.Visibility = VisibilityFor(floatingAmount > 0 && border.Enabled);
        BorderStroke.Opacity = floatingAmount;
        Neon.Visibility = VisibilityFor(floatingAmount > 0 && border.Enabled && neon.Enabled && neon.Opacity > 0);
        Neon.Opacity = neon.Opacity * floatingAmount;
        UpdateBorderAnimation();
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
        ApplyVideoLook();
    }

    internal void UpdateCamera(CameraSettings camera, ImportedLut? importedLut)
    {
        var cropChanged = camera.Mirror != _camera.Mirror || camera.Zoom != _camera.Zoom ||
            camera.PanX != _camera.PanX || camera.PanY != _camera.PanY;
        _camera = camera;
        _importedLut = importedLut;
        if (cropChanged)
            ApplyCrop();
        ApplyVideoLook();
    }

    internal void SetFrame(ImageSource source)
    {
        if (ReferenceEquals(VideoImage.Source, source))
            return;
        VideoImage.Source = source;
        Placeholder.Visibility = Visibility.Collapsed;
        ApplyCrop();
        ApplyVideoLook();
    }

    internal void SetCameraState(CameraState state, bool preserveFrame = false)
    {
        _state = state;
        if (state == CameraState.Running && preserveFrame)
            return;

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
        SetPlaceholder(label, action, state == CameraState.PermissionDenied);
    }

    internal void SetAvatarPlaceholder(string label, bool paused = false)
    {
        _state = paused ? CameraState.Paused : CameraState.Stopped;
        SetPlaceholder(label, paused ? "Retomar" : null, privacy: false);
    }

    private void SetPlaceholder(string label, string? action, bool privacy)
    {
        VideoImage.Source = null;
        ApplyVideoLook();
        Placeholder.Visibility = Visibility.Visible;
        Message.Text = label;
        Recovery.Content = action;
        Recovery.Visibility = VisibilityFor(action is not null);
        Privacy.Visibility = VisibilityFor(privacy);
    }

    private void ApplyVideoLook()
    {
        var looks = _camera.Looks;
        var hasFrame = VideoImage.Source is not null;
        ApplyCameraAdjustments(hasFrame && !IsAvatarSource);
        var floatingAmount = hasFrame ? 1 - _fullscreenAmount : 0;
        var lutIntensity = looks.LutIntensity * floatingAmount;
        if (lutIntensity > 0 && (_importedLut is not null || looks.Lut != LutPreset.None))
        {
            _colorLut ??= new ColorLutEffect();
            _colorLut.Update(looks.Lut, _importedLut, lutIntensity);
        }
        else
            _colorLut = null;
        ColorSurface.Effect = _colorLut;

        var filterIntensity = looks.FilterIntensity * floatingAmount;
        if (filterIntensity > 0 && looks.Filter != FilterPreset.None)
        {
            _videoLook ??= new VideoLookEffect();
            _videoLook.Update(looks.Filter, filterIntensity, Body.Width, Body.Height);
        }
        else
            _videoLook = null;
        VideoSurface.Effect = _videoLook;
    }

    private void ApplyCameraAdjustments(bool active)
    {
        var adjustments = _camera.Adjustments;
        if (active && adjustments.HasTone())
        {
            _cameraTone ??= new CameraToneEffect();
            _cameraTone.Update(adjustments);
        }
        else
            _cameraTone = null;
        ToneSurface.Effect = _cameraTone;

        if (active && adjustments.HasDetail())
        {
            _cameraDetail ??= new CameraDetailEffect();
            _cameraDetail.Update(adjustments, DetailSurface.Width, DetailSurface.Height);
        }
        else
            _cameraDetail = null;
        DetailSurface.Effect = _cameraDetail;
    }

    private void ApplyCrop()
    {
        if (_layout is null || VideoImage.Source is not { } source)
            return;

        var frame = new SizeD(source.Width, source.Height);
        var dest = FrameBounds(frame);
        // Keep the adjustment shaders on the visible video, including when the viewport is letterboxed.
        var left = Math.Max(0, dest.X);
        var top = Math.Max(0, dest.Y);
        Canvas.SetLeft(ToneSurface, left);
        Canvas.SetTop(ToneSurface, top);
        ToneSurface.Width = DetailSurface.Width = Math.Max(0, Math.Min(Body.Width, dest.Right) - left);
        ToneSurface.Height = DetailSurface.Height = Math.Max(0, Math.Min(Body.Height, dest.Bottom) - top);
        Canvas.SetLeft(VideoImage, dest.X - left);
        Canvas.SetTop(VideoImage, dest.Y - top);
        VideoImage.Width = dest.Width;
        VideoImage.Height = dest.Height;
        VideoImage.RenderTransform = !IsAvatarSource && _camera.Mirror ? new ScaleTransform(-1, 1) : Transform.Identity;
    }

    private RectD FrameBounds(SizeD frame)
    {
        var camera = IsAvatarSource ? AvatarFraming : _camera;
        if (_transition is not { } transition)
            return (_fullscreen
                ? VideoCrop.FitFrame(frame, _layout!.Body, camera.Mirror)
                : VideoCrop.Calculate(frame, _layout!.Body, camera)).Destination;

        var floating = VideoCrop.Calculate(frame, transition.Floating.Body, camera).Destination;
        var fullscreen = VideoCrop.FitFrame(frame, transition.Fullscreen, camera.Mirror).Destination;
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
        var verb = IsPaused ? "Retomar" : "Pausar";
        PauseAction.Header = IsAvatarSource ? $"{verb} avatar" : $"{verb} câmera";
        FullscreenAction.Header = IsAvatarSource ? "Avatar em tela inteira" : "Câmera em tela inteira";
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
