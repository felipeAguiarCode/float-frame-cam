using System.Windows.Input;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.App.Windows;

internal static class ShortcutInput
{
    public static ShortcutChord? Read(KeyEventArgs input)
    {
        var modifiers = Keyboard.Modifiers;
        if ((modifiers & ModifierKeys.Windows) != 0)
            return null;

        var keys = ShortcutModifiers.None;
        if ((modifiers & ModifierKeys.Control) != 0) keys |= ShortcutModifiers.Ctrl;
        if ((modifiers & ModifierKeys.Alt) != 0) keys |= ShortcutModifiers.Alt;
        if ((modifiers & ModifierKeys.Shift) != 0) keys |= ShortcutModifiers.Shift;
        var key = input.Key == Key.System ? input.SystemKey : input.Key;
        var name = key switch
        {
            Key.OemComma => "OemComma",
            Key.OemPeriod => "OemPeriod",
            _ => key.ToString()
        };
        var chord = new ShortcutChord(name, keys);
        return chord.IsValid() ? chord : null;
    }

    public static ModifierKeys ToModifier(ResizeShortcut shortcut) => shortcut switch
    {
        ResizeShortcut.Ctrl => ModifierKeys.Control,
        ResizeShortcut.Shift => ModifierKeys.Shift,
        ResizeShortcut.Alt => ModifierKeys.Alt,
        _ => ModifierKeys.None
    };
}
