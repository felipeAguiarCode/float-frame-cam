using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using FloatFrameCam.App.Avatar;
using FloatFrameCam.App.Camera;
using FloatFrameCam.App.Overlay;
using FloatFrameCam.App.Settings;
using FloatFrameCam.App.Windows;
using FloatFrameCam.Core.Camera;
using FloatFrameCam.Core.Settings;
using Microsoft.Win32;

namespace FloatFrameCam.App;

public partial class App : Application
{
    private SingleInstance? _instance;
    private TrayService? _tray;
    private LocalLog _log = null!;
    private SettingsSession _settings = null!;
    private SettingsViewModel _settingsModel = null!;
    private WinRtCameraCapture _capture = null!;
    private CameraCoordinator _camera = null!;
    private OverlayWindow _overlay = null!;
    private OverlayPlacement _placement = null!;
    private SettingsWindow? _settingsWindow;
    private bool _refreshing;
    private bool _exiting;
    private bool _visible = true;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FloatFrameCam");
        _log = new LocalLog(Path.Combine(root, "logs"));
        DispatcherUnhandledException += OnUnhandledException;
        try
        {
            _instance = new SingleInstance();
            if (!_instance.IsPrimary)
            {
                Shutdown();
                return;
            }

            var store = new JsonSettingsStore(Path.Combine(root, "settings.json"));
            var loaded = await store.LoadAsync(CancellationToken.None);
            _settings = new SettingsSession(store, loaded, _log);
            _settingsModel = new SettingsViewModel(_settings);
            _settingsModel.FullscreenRequested += ToggleFullscreen;
            _capture = new WinRtCameraCapture(_log);
            _camera = new CameraCoordinator(_capture);
            _camera.Changed += CameraChanged;
            _camera.Failure += failure => _log.Write("WARN", failure.Operation, failure.Code);
            _overlay = new OverlayWindow();
            _avatarFiles = new AvatarFileStore(Path.Combine(root, "avatars"));
            _avatarPlayer = new AvatarPlayer(_avatarFiles, image => _overlay.SetFrame(image),
                message => _overlay.SetAvatarPlaceholder(message));
            _placement = new OverlayPlacement(_overlay);
            _placement.TransitionCompleted += () => Run(UpdateCaptureSelectionAsync);
            MainWindow = _overlay;
            WireOverlay();

            _settings.Changed += SettingsChanged;
            _sessionLocked = !SessionDesktop.IsAvailable();
            UpdateWindowPreferences();
            UpdateOverlayCamera();
            _placement.Restore(_settings.Value.Appearance, _settings.Value.Window);
            _overlay.Show();
            UpdateAvatarPlayback();
            _instance.Watch(Dispatcher, () => Run(ShowPlayerAsync));

            CreateTray();
            SystemEvents.SessionSwitch += SessionChanged;
            SystemEvents.PowerModeChanged += PowerChanged;
            SystemEvents.DisplaySettingsChanged += DisplaysChanged;
            _frameTimer.Tick += async (_, _) => await PresentLatestAsync();
            _log.Write("INFO", "AppStarted");
            var camera = _settings.Value.Camera;
            await _camera.InitializeAsync(camera.DeviceKey, _settings.Value.Privacy.ManuallyPaused, _sessionLocked,
                camera.PreviewResolutions, _settings.Value.Window.Fullscreen, enabled: !UsesAvatar);
        }
        catch (Exception ex)
        {
            _log.Write("ERROR", "Startup", ex.HResult);
            MessageBox.Show("Não foi possível abrir o Float Frame Cam. Tente iniciar novamente.",
                "Float Frame Cam", MessageBoxButton.OK, MessageBoxImage.Error);
            await ExitAsync(1);
        }
    }

    private void WireOverlay()
    {
        _overlay.SettingsRequested += OpenSettings;
        _overlay.PauseRequested += () => Run(TogglePauseAsync);
        _overlay.TopRequested += () => _settings.Update(s =>
            s with { Window = s.Window with { AlwaysOnTop = !s.Window.AlwaysOnTop } });
        _overlay.HideRequested += () => Run(HidePlayerAsync);
        _overlay.ExitRequested += () => Run(() => ExitAsync());
        _overlay.RetryRequested += () => Run(RetryCameraAsync);
        _overlay.PrivacyRequested += OpenPrivacy;
        _overlay.FullscreenRequested += ToggleFullscreen;
        _overlay.ShortcutPressed += ExecuteShortcut;
        _overlay.ResizeRequested += delta => _settings.Update(s =>
            s with { Appearance = s.Appearance.ResizeTo(s.Appearance.FloatingSize() + delta) });
        _overlay.DragCompleted += RepositionAfterMove;
        _overlay.DpiChanged += (_, _) => PostToUi(() =>
        {
            if (!_overlay.IsDragging && !_placement.IsTransitioning && _visible)
            {
                if (_settings.Value.Window.Fullscreen)
                    _placement.Restore(_settings.Value.Appearance, _settings.Value.Window);
                else
                    RepositionAfterMove();
            }
        });
        _overlay.Closing += HandlePlayerClose;
    }

    private void HandlePlayerClose(object? sender, CancelEventArgs e)
    {
        if (_exiting)
            return;
        e.Cancel = true;
        Run(() => ExitAsync());
    }

    private void SettingsChanged(AppSettings previous, bool restorePlacement)
    {
        var value = _settings.Value;
        var fullscreenChanged = previous.Window.Fullscreen != value.Window.Fullscreen;
        if (fullscreenChanged)
        {
            _overlay.CancelDrag();
            _placement.Animate(value.Appearance, value.Window);
        }
        else if (restorePlacement ||
            ((value.Window.Fullscreen || _placement.IsTransitioning) && previous.Appearance != value.Appearance))
            _placement.Restore(value.Appearance, value.Window);
        else if (previous.Appearance != value.Appearance)
            RepositionAfterMove();
        if (previous.Camera != value.Camera || previous.ImportedLuts != value.ImportedLuts)
            UpdateOverlayCamera();
        if (previous.Window.AlwaysOnTop != value.Window.AlwaysOnTop || fullscreenChanged ||
            previous.Shortcuts != value.Shortcuts)
            UpdateWindowPreferences();
        if (previous.Avatar != value.Avatar || previous.Privacy != value.Privacy)
            UpdateAvatarPlayback();
        if ((previous.Avatar.Mode == AvatarMode.Camera) != (value.Avatar.Mode == AvatarMode.Camera))
            Run(UpdatePlaybackSourceAsync);
        else if (fullscreenChanged || previous.Camera.DeviceKey != value.Camera.DeviceKey ||
            previous.Camera.PreviewResolutions != value.Camera.PreviewResolutions)
            Run(UpdateCaptureSelectionAsync);
    }

    private void UpdateOverlayCamera()
    {
        var value = _settings.Value;
        var lut = value.ImportedLuts.FirstOrDefault(item => item.Id == value.Camera.Looks.ImportedLutId);
        _overlay.UpdateCamera(value.Camera, lut);
    }

    private Task UpdateCaptureSelectionAsync()
    {
        var value = _settings.Value;
        var useNativePreview = value.Window.Fullscreen || _placement.IsTransitioning;
        return _camera.SelectAsync(value.Camera.DeviceKey, value.Camera.PreviewResolutions, useNativePreview);
    }

    private void RepositionAfterMove()
    {
        if (_settings.Value.Window.Fullscreen)
            return;
        var position = _placement.PreserveCenter(_settings.Value.Appearance);
        _settings.Update(s => s with { Window = s.Window with { Position = position } });
    }

    private void UpdateWindowPreferences()
    {
        var value = _settings.Value;
        _overlay.AlwaysOnTopPreference = value.Window.AlwaysOnTop;
        _overlay.Topmost = value.Window.AlwaysOnTop || value.Window.Fullscreen || _placement.IsTransitioning;
        _overlay.Shortcuts = value.Shortcuts;
    }

    private async Task TogglePauseAsync()
    {
        if (UsesAvatar)
        {
            _avatarPaused = !_avatarPaused;
            UpdateAvatarPlayback();
            return;
        }

        var paused = !_settings.Value.Privacy.ManuallyPaused;
        _settings.Update(s => s with { Privacy = new PrivacySettings(paused) }, debounce: false);
        await Task.WhenAll(_camera.SetPausedAsync(paused), _settings.FlushAsync(CancellationToken.None));
        if (paused && _settings.Value.Privacy.ManuallyPaused && _settings.HasSaveFailure && !_exiting)
        {
            if (_tray is not null)
                _tray.ShowSaveFailure();
            else
                MessageBox.Show(_overlay, _settings.Notice, "Float Frame Cam", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async Task HidePlayerAsync()
    {
        if (_tray is null || !_visible)
            return;
        _visible = false;
        if (_settingsWindow is not null)
            _settingsWindow.Owner = null;
        _overlay.CancelDrag();
        _overlay.Hide();
        if (_placement.IsTransitioning)
            _placement.Restore(_settings.Value.Appearance, _settings.Value.Window);
        UpdateAvatarPlayback();
        await _camera.SetVisibleAsync(false);
    }

    private async Task ShowPlayerAsync()
    {
        if (!_visible)
        {
            _visible = true;
            _overlay.Show();
            UpdateAvatarPlayback();
            await _camera.SetVisibleAsync(true);
        }
        else if (!_overlay.Topmost)
        {
            _overlay.Activate();
        }
    }

    private async void Run(Func<Task> action)
    {
        if (!_exiting)
            await action();
    }

    private void PostToUi(Action action)
    {
        if (Dispatcher.HasShutdownStarted)
            return;
        Dispatcher.InvokeAsync(() =>
        {
            if (!_exiting)
                action();
        });
    }

    private async Task ExitAsync(int exitCode = 0)
    {
        if (_exiting)
            return;
        _exiting = true;
        _frameTimer.Stop();
        _avatarPlayer?.Dispose();
        _placement?.StopTransition();
        SystemEvents.SessionSwitch -= SessionChanged;
        SystemEvents.PowerModeChanged -= PowerChanged;
        SystemEvents.DisplaySettingsChanged -= DisplaysChanged;
        _tray?.Dispose();
        _settingsWindow?.Close();

        try
        {
            var stop = _camera is null ? Task.CompletedTask : _camera.DisposeAsync().AsTask();
            _overlay?.Hide();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            var save = _settings is null ? Task.CompletedTask : _settings.FlushAsync(timeout.Token);
            await Task.WhenAll(stop, save);
        }
        catch (OperationCanceledException)
        {
            _log.Write("WARN", "ExitSaveTimeout");
        }
        catch (Exception ex)
        {
            _log.Write("ERROR", "Shutdown", ex.HResult);
            exitCode = 1;
        }
        finally
        {
            _log.Write("INFO", "AppExited");
            _settingsModel?.Dispose();
            Shutdown(exitCode);
        }
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        _log.Write("ERROR", "Unhandled", e.Exception.HResult);
        MessageBox.Show("O Float Frame Cam encontrou um erro. Abra o aplicativo novamente.",
            "Float Frame Cam", MessageBoxButton.OK, MessageBoxImage.Error);
        Run(() => ExitAsync(1));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _instance?.Dispose();
        base.OnExit(e);
    }
}
