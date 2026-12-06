using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using FloatFrameCam.Core.Settings;
using Forms = System.Windows.Forms;

namespace FloatFrameCam.App.Settings;

public partial class ColorInput : UserControl
{
    public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(nameof(Color), typeof(string),
        typeof(ColorInput), new FrameworkPropertyMetadata("#000000", FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            (element, _) => ((ColorInput)element).ApplyColor()));

    private sealed record DialogOwner(IntPtr Handle) : Forms.IWin32Window;

    public ColorInput()
    {
        InitializeComponent();
        ApplyColor();
    }

    public string Color { get => (string)GetValue(ColorProperty); set => SetValue(ColorProperty, value); }

    private void ApplyColor()
    {
        if (Hex is null || !SettingsValidator.IsRgb(Color))
            return;
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(Color));
        brush.Freeze();
        Swatch.Background = brush;
        if (!string.Equals(Hex.Text, Color, StringComparison.OrdinalIgnoreCase))
            Hex.Text = Color;
    }

    private void ValidateColor(object sender, TextChangedEventArgs e)
    {
        if (Error is null)
            return;
        var valid = SettingsValidator.IsRgb(Hex.Text);
        Error.Visibility = valid ? Visibility.Collapsed : Visibility.Visible;
        if (valid && !string.Equals(Color, Hex.Text, StringComparison.OrdinalIgnoreCase))
            SetCurrentValue(ColorProperty, Hex.Text.ToUpperInvariant());
    }

    private void PickColor(object sender, RoutedEventArgs e)
    {
        var owner = new DialogOwner(new WindowInteropHelper(Window.GetWindow(this)).Handle);
        using var dialog = new Forms.ColorDialog
        {
            FullOpen = true,
            Color = System.Drawing.ColorTranslator.FromHtml(Color)
        };
        if (dialog.ShowDialog(owner) == Forms.DialogResult.OK)
            SetCurrentValue(ColorProperty, $"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}");
    }
}
