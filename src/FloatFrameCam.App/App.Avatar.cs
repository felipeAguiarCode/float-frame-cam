using FloatFrameCam.App.Avatar;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.App;

public partial class App
{
    private AvatarFileStore _avatarFiles = null!;
    private AvatarPlayer? _avatarPlayer;
    private bool _avatarPaused;
    private bool _sessionLocked;
    private bool _suspended;

    private bool UsesAvatar => _settings.Value.Avatar.Mode != AvatarMode.Camera;

    private void UpdateAvatarPlayback()
    {
        var avatar = UsesAvatar;
        _overlay.IsAvatarSource = avatar;
        _overlay.IsPaused = avatar ? _avatarPaused : _settings.Value.Privacy.ManuallyPaused;
        UpdateTray();
        var active = avatar && _visible && !_avatarPaused && !_sessionLocked && !_suspended;
        _avatarPlayer?.Update(_settings.Value.Avatar, active);
        if (avatar && !active)
            _overlay.SetAvatarPlaceholder(_avatarPaused ? "Avatar pausado" : "Avatar indisponível", _avatarPaused);
    }

    private async Task UpdatePlaybackSourceAsync()
    {
        if (UsesAvatar)
        {
            await _camera.SetEnabledAsync(false);
            return;
        }

        await UpdateCaptureSelectionAsync();
        if (!_exiting && !UsesAvatar)
            await _camera.SetEnabledAsync(true);
    }

    private Task UpdateSessionLockAsync(bool locked)
    {
        _sessionLocked = locked;
        UpdateAvatarPlayback();
        return _camera.SetLockedAsync(locked);
    }

    private Task UpdateSuspendedAsync(bool suspended)
    {
        _suspended = suspended;
        UpdateAvatarPlayback();
        return _camera.SetSuspendedAsync(suspended);
    }
}
