using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using FloatFrameCam.App.Settings;
using FloatFrameCam.App.Windows;
using FloatFrameCam.Core.Camera;
using FloatFrameCam.Core.Settings;
using Microsoft.Win32;

namespace FloatFrameCam.App;

public partial class App
{
    private void CreateTray()
    {
        try
        {
            using var icon = GetResourceStream(new Uri("Resources/app.ico", UriKind.Relative)).Stream;
            _tray = new TrayService(icon,
                () => PostToUi(() => Run(ShowPlayerAsync)),
                () => PostToUi(() => Run(_visible ? HidePlayerAsync : ShowPlayerAsync)),
                () => PostToUi(() => Run(TogglePauseAsync)),
                () => PostToUi(OpenSettings),
                () => PostToUi(() => Run(() => ExitAsync())));
            _overlay.CanHide = true;
            UpdateTray();
        }
        catch (Exception ex)
        {
            _log.Write("WARN", "TrayUnavailable", ex.HResult);
            MessageBox.Show(_overlay, "A bandeja está indisponível. O player ficará visível até você sair.",
                "Float Frame Cam", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void UpdateTray() => _tray?.Update(_visible, _overlay.IsPaused, UsesAvatar);

    private void OpenSettings()
    {
        if (_settingsWindow is not null)
        {
            if (_settingsWindow.WindowState == WindowState.Minimized)
                _settingsWindow.WindowState = WindowState.Normal;
            _settingsWindow.Activate();
            Run(RefreshDevicesAsync);
            return;
        }

        var window = new SettingsWindow(_settingsModel) { AvatarFiles = _avatarFiles };
        _settingsWindow = window;
        if (_visible)
            window.Owner = _overlay;
        window.RefreshRequested += () => Run(RefreshDevicesAsync);
        window.RetryRequested += () => Run(RetryCameraAsync);
        window.PrivacyRequested += OpenPrivacy;
        window.ResetRequested += () => Run(_settings.ResetAsync);
        window.SceneSaveRequested += SaveScene;
        window.SceneApplyRequested += ApplyScene;
        window.ImportSettingsRequested += ImportSettingsAsync;
        window.Closed += (_, _) => _settingsWindow = null;
        _placement.PositionSettings(window);
        window.Show();
        window.Activate();
        Run(RefreshDevicesAsync);
    }

    private async Task<bool> ImportSettingsAsync(AppSettings imported)
    {
        IReadOnlyList<CameraDevice> devices = [];
        try { devices = await _capture.GetDevicesAsync(CancellationToken.None); }
        catch (CameraFailure ex) { _log.Write("WARN", ex.Operation, ex.Code); }

        var current = _settings.Value;
        var automaticKey = _camera.AutomaticDeviceKey ?? devices.FirstOrDefault()?.Key;
        var adapted = SettingsTransfer.ForImport(imported, current, devices.Select(device => device.Key).ToHashSet(), automaticKey);
        return await _settings.ImportAsync(adapted, CancellationToken.None);
    }

    private async Task RefreshDevicesAsync()
    {
        if (_refreshing)
            return;
        _refreshing = true;
        try
        {
            var devices = await _capture.GetDevicesAsync(CancellationToken.None);
            _settingsModel.SetDevices(devices);
        }
        catch (CameraFailure ex)
        {
            _settingsModel.SetDevices([]);
            _log.Write("WARN", ex.Operation, ex.Code);
        }
        finally { _refreshing = false; }
    }

    private Task RetryCameraAsync() => Task.WhenAll(_camera.RetryAsync(), RefreshDevicesAsync());

    private void OpenPrivacy()
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("ms-settings:privacy-webcam") { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            _log.Write("WARN", "PrivacySettings", ex.HResult);
            MessageBox.Show("Abra Configurações > Privacidade e segurança > Câmera e permita o acesso para aplicativos da área de trabalho.",
                "Float Frame Cam", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void SessionChanged(object sender, SessionSwitchEventArgs e) => PostToUi(() =>
    {
        switch (e.Reason)
        {
            case SessionSwitchReason.SessionLock:
            case SessionSwitchReason.ConsoleDisconnect:
            case SessionSwitchReason.RemoteDisconnect:
            case SessionSwitchReason.SessionLogoff:
                Run(() => UpdateSessionLockAsync(true));
                break;
            case SessionSwitchReason.SessionUnlock:
                Run(() => UpdateSessionLockAsync(false));
                break;
            case SessionSwitchReason.ConsoleConnect:
            case SessionSwitchReason.RemoteConnect:
                Run(() => UpdateSessionLockAsync(!SessionDesktop.IsAvailable()));
                break;
        }
    });

    private void PowerChanged(object sender, PowerModeChangedEventArgs e) => PostToUi(() =>
    {
        if (e.Mode == PowerModes.Suspend)
            Run(() => UpdateSuspendedAsync(true));
        else if (e.Mode == PowerModes.Resume)
            Run(() => UpdateSuspendedAsync(false));
    });

    private void DisplaysChanged(object? sender, EventArgs e) => PostToUi(() =>
    {
        _overlay.CancelDrag();
        _placement.Restore(_settings.Value.Appearance, _settings.Value.Window);
        RepositionAfterMove();
    });
}
