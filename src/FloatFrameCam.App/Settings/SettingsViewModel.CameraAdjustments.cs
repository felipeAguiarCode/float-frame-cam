using CommunityToolkit.Mvvm.ComponentModel;
using FloatFrameCam.Core.Camera;

namespace FloatFrameCam.App.Settings;

internal sealed record CameraAdjustmentGroup(string Title, IReadOnlyList<CameraAdjustmentRow> Rows);

internal sealed class CameraAdjustmentRow(string label, string automationId, double minimum,
    Func<CameraAdjustments> settings, Func<CameraAdjustments, double> read, Action<double> write) : ObservableObject
{
    public string Label => label;
    public string AutomationId => automationId;
    public double Minimum => minimum;
    public double Maximum => CameraAdjustments.Maximum;
    public double Value { get => read(settings()); set => write(value); }

    public void Refresh(CameraAdjustments previous)
    {
        if (read(previous) != Value)
            OnPropertyChanged(nameof(Value));
    }
}

internal sealed partial class SettingsViewModel
{
    public IReadOnlyList<CameraAdjustmentGroup> CameraAdjustmentGroups { get; }
    public bool HasCameraAdjustments => Value.Camera.Adjustments.HasTone() || Value.Camera.Adjustments.HasDetail();

    public void ResetCameraAdjustments() => Camera(camera => camera with { Adjustments = new CameraAdjustments() });

    private IReadOnlyList<CameraAdjustmentGroup> CreateCameraAdjustmentGroups() =>
    [
        new("Luz",
        [
            Adjustment("Exposição", nameof(CameraAdjustments.Exposure), a => a.Exposure, (a, value) => a with { Exposure = value }),
            Adjustment("Luminosidade", nameof(CameraAdjustments.Luminosity), a => a.Luminosity, (a, value) => a with { Luminosity = value }),
            Adjustment("Altas luzes", nameof(CameraAdjustments.Highlights), a => a.Highlights, (a, value) => a with { Highlights = value }),
            Adjustment("Sombras", nameof(CameraAdjustments.Shadows), a => a.Shadows, (a, value) => a with { Shadows = value }),
            Adjustment("Contraste", nameof(CameraAdjustments.Contrast), a => a.Contrast, (a, value) => a with { Contrast = value }),
            Adjustment("Brilho", nameof(CameraAdjustments.Brightness), a => a.Brightness, (a, value) => a with { Brightness = value }),
            Adjustment("Ponto preto", nameof(CameraAdjustments.BlackPoint), a => a.BlackPoint, (a, value) => a with { BlackPoint = value })
        ]),
        new("Cor",
        [
            Adjustment("Saturação", nameof(CameraAdjustments.Saturation), a => a.Saturation, (a, value) => a with { Saturation = value }),
            Adjustment("Brilho da cor", nameof(CameraAdjustments.Vibrance), a => a.Vibrance, (a, value) => a with { Vibrance = value }),
            Adjustment("Calidez", nameof(CameraAdjustments.Warmth), a => a.Warmth, (a, value) => a with { Warmth = value }),
            Adjustment("Tonalidade", nameof(CameraAdjustments.Tint), a => a.Tint, (a, value) => a with { Tint = value })
        ]),
        new("Detalhe e vinheta",
        [
            Adjustment("Nitidez", nameof(CameraAdjustments.Sharpness), a => a.Sharpness, (a, value) => a with { Sharpness = value }, minimum: 0),
            Adjustment("Definição", nameof(CameraAdjustments.Definition), a => a.Definition, (a, value) => a with { Definition = value }, minimum: 0),
            Adjustment("Redução de ruídos", nameof(CameraAdjustments.NoiseReduction), a => a.NoiseReduction,
                (a, value) => a with { NoiseReduction = value }, minimum: 0),
            Adjustment("Vinheta", nameof(CameraAdjustments.Vignette), a => a.Vignette, (a, value) => a with { Vignette = value }, minimum: 0)
        ])
    ];

    private CameraAdjustmentRow Adjustment(string label, string propertyName,
        Func<CameraAdjustments, double> read, Func<CameraAdjustments, double, CameraAdjustments> write,
        double minimum = CameraAdjustments.SignedMinimum) =>
        new(label, $"CameraAdjustment{propertyName}", minimum, () => Value.Camera.Adjustments,
            read, value => Camera(camera => camera with { Adjustments = write(camera.Adjustments, value) }));

    private void UpdateCameraAdjustmentRows(CameraAdjustments previous)
    {
        if (previous == Value.Camera.Adjustments)
            return;

        foreach (var group in CameraAdjustmentGroups)
            foreach (var row in group.Rows)
                row.Refresh(previous);
    }
}
