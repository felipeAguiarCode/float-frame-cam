using System.Collections.Immutable;

namespace FloatFrameCam.Core.Settings;

[Flags]
public enum ShortcutModifiers { None = 0, Ctrl = 1, Alt = 2, Shift = 4 }

public enum PlayerAction { OpenSettings, ToggleCamera, ToggleTopmost, HidePlayer, ToggleFullscreen }

public enum ResizeShortcut { Disabled, Ctrl, Shift, Alt }

public sealed record ShortcutChord(string Key, ShortcutModifiers Modifiers)
{
    public bool IsValid()
    {
        const ShortcutModifiers all = ShortcutModifiers.Ctrl | ShortcutModifiers.Alt | ShortcutModifiers.Shift;
        if ((Modifiers & ~all) != 0 || Key is null)
            return false;

        if (Key.Length is 2 or 3 && Key[0] == 'F' && int.TryParse(Key.AsSpan(1), out var function) &&
            function is >= 1 and <= 12 && Key == $"F{function}")
            return !(function == 10 && Modifiers == ShortcutModifiers.Shift ||
                     function == 4 && Modifiers == ShortcutModifiers.Alt);

        return Modifiers != ShortcutModifiers.None &&
            (Key is "OemComma" or "OemPeriod" ||
             Key.Length == 1 && Key[0] is >= 'A' and <= 'Z' ||
             Key.Length == 2 && Key[0] == 'D' && Key[1] is >= '0' and <= '9');
    }

    public string Display()
    {
        var prefix = string.Concat(
            Modifiers.HasFlag(ShortcutModifiers.Ctrl) ? "Ctrl + " : "",
            Modifiers.HasFlag(ShortcutModifiers.Alt) ? "Alt + " : "",
            Modifiers.HasFlag(ShortcutModifiers.Shift) ? "Shift + " : "");
        return prefix + (Key switch { "OemComma" => ",", "OemPeriod" => ".", ['D', var digit] => digit.ToString(), _ => Key });
    }
}

public sealed record ShortcutSettings
{
    private static readonly ImmutableDictionary<PlayerAction, ShortcutChord> Defaults =
        new Dictionary<PlayerAction, ShortcutChord>
        {
            [PlayerAction.OpenSettings] = new("OemComma", ShortcutModifiers.Ctrl),
            [PlayerAction.ToggleCamera] = new("P", ShortcutModifiers.Ctrl),
            [PlayerAction.ToggleTopmost] = new("T", ShortcutModifiers.Ctrl),
            [PlayerAction.HidePlayer] = new("H", ShortcutModifiers.Ctrl),
            [PlayerAction.ToggleFullscreen] = new("F11", ShortcutModifiers.None)
        }.ToImmutableDictionary();

    public ImmutableDictionary<PlayerAction, ShortcutChord?> Bindings { get; init; } =
        ImmutableDictionary<PlayerAction, ShortcutChord?>.Empty;
    public ResizeShortcut Resize { get; init; } = ResizeShortcut.Ctrl;

    public ShortcutChord? For(PlayerAction action) =>
        Bindings.TryGetValue(action, out var custom) ? custom : Defaults.GetValueOrDefault(action);
}
