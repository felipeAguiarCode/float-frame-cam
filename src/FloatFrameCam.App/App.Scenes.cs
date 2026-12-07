using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.App;

public partial class App
{
    private void ToggleFullscreen()
    {
        var saved = _settings.Value.Window;
        var position = saved.Fullscreen || _placement.IsTransitioning ? saved.Position : _placement.SnapshotPosition();
        _settings.Update(s => s with { Window = saved with { Position = position, Fullscreen = !saved.Fullscreen } });
    }

    private void ApplyScene(PlayerScene scene) => _settings.Update(scene.Apply, restorePlacement: true);

    private void SaveScene(PlayerScene scene)
    {
        var value = _settings.Value;
        var location = value.Window.Fullscreen || _placement.IsTransitioning ? value.Window.Position : _placement.SnapshotPosition();
        var snapshot = scene.Snapshot(value with { Window = value.Window with { Position = location } }, _camera.ResolvedDeviceKey);
        _settingsModel.SaveScene(snapshot);
    }

    private bool ExecuteShortcut(ShortcutChord chord)
    {
        var settings = _settings.Value;
        foreach (var action in Enum.GetValues<PlayerAction>())
        {
            if (settings.Shortcuts.For(action) != chord)
                continue;
            switch (action)
            {
                case PlayerAction.OpenSettings:
                    OpenSettings();
                    break;
                case PlayerAction.ToggleCamera:
                    Run(TogglePauseAsync);
                    break;
                case PlayerAction.ToggleTopmost:
                    _settings.Update(s => s with { Window = s.Window with { AlwaysOnTop = !s.Window.AlwaysOnTop } });
                    break;
                case PlayerAction.HidePlayer:
                    Run(HidePlayerAsync);
                    break;
                case PlayerAction.ToggleFullscreen:
                    ToggleFullscreen();
                    break;
            }
            return true;
        }

        if (settings.Scenes.FirstOrDefault(scene => scene.Shortcut == chord) is not { } selected)
            return false;
        ApplyScene(selected);
        return true;
    }
}
