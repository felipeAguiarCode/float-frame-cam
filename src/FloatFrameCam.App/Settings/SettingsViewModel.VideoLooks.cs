using FloatFrameCam.App.Camera;
using FloatFrameCam.Core.Camera;

namespace FloatFrameCam.App.Settings;

internal sealed record FilterChoice(FilterPreset Value, string Label, VideoLookEffect? Preview);

internal sealed partial class SettingsViewModel
{
    private static readonly Choice<string>[] LutPresets =
    [
        new(nameof(LutPreset.None), "Sem LUT"),
        new(nameof(LutPreset.Cinema), "Cinema"),
        new(nameof(LutPreset.Amber), "Âmbar"),
        new(nameof(LutPreset.Cool), "Tons frios"),
        new(nameof(LutPreset.Matte), "Fosco"),
        new(nameof(LutPreset.Portrait), "Retrato natural"),
        new(nameof(LutPreset.Film35), "Filme 35 mm"),
        new(nameof(LutPreset.BleachBypass), "Bleach Bypass"),
        new(nameof(LutPreset.Forest), "Floresta"),
        new(nameof(LutPreset.Pastel), "Pastel"),
        new(nameof(LutPreset.Midnight), "Meia-noite"),
        new(nameof(LutPreset.Copper), "Cobre"),
        new(nameof(LutPreset.CrossProcess), "Processo cruzado")
    ];

    private IReadOnlyList<Choice<string>>? _lutChoices;
    private IReadOnlyList<FilterChoice>? _filters;
    private VideoLooks Looks => Value.Camera.Looks;

    public IReadOnlyList<Choice<string>> LutChoices => _lutChoices ??=
        [.. LutPresets, .. Value.ImportedLuts.Select(lut => new Choice<string>(lut.Id.ToString(), $"Importado · {lut.Name}"))];

    public string SelectedLut
    {
        get => Looks.ImportedLutId?.ToString() ?? Looks.Lut.ToString();
        set
        {
            if (Guid.TryParse(value, out var id))
                EditLooks(looks => looks with { Lut = LutPreset.None, ImportedLutId = id });
            else if (Enum.TryParse<LutPreset>(value, out var preset))
                EditLooks(looks => looks with { Lut = preset, ImportedLutId = null });
        }
    }

    public bool HasLut => Looks.Lut != LutPreset.None || HasImportedLut;
    public bool HasImportedLut => Looks.ImportedLutId.HasValue;
    public bool CanImportLut => Value.ImportedLuts.Length < ImportedLut.MaximumLibrarySize;
    public double LutIntensity
    {
        get => Looks.LutIntensity;
        set => EditLooks(looks => looks with { LutIntensity = value });
    }

    public IReadOnlyList<FilterChoice> Filters => _filters ??=
    [
        Filter(FilterPreset.None, "Original"),
        Filter(FilterPreset.Fisheye, "Fisheye"),
        Filter(FilterPreset.GoldenHour, "Golden Hour"),
        Filter(FilterPreset.Noir, "Noir P&B"),
        Filter(FilterPreset.Vintage, "Vintage"),
        Filter(FilterPreset.Vivid, "Vívido"),
        Filter(FilterPreset.Soft, "Suave"),
        Filter(FilterPreset.Sepia, "Sépia"),
        Filter(FilterPreset.BlueHour, "Hora azul"),
        Filter(FilterPreset.SoftMono, "P&B suave"),
        Filter(FilterPreset.Instant, "Instantâneo"),
        Filter(FilterPreset.Neon, "Neon"),
        Filter(FilterPreset.Vignette, "Vinheta"),
        Filter(FilterPreset.Negative, "Negativo"),
        Filter(FilterPreset.HighKey, "Luz alta")
    ];

    public FilterPreset SelectedFilter
    {
        get => Looks.Filter;
        set => EditLooks(looks => looks with { Filter = value });
    }

    public bool HasFilter => Looks.Filter != FilterPreset.None;
    public double FilterIntensity
    {
        get => Looks.FilterIntensity;
        set => EditLooks(looks => looks with { FilterIntensity = value });
    }

    public bool AddLut(ImportedLut lut)
    {
        if (!CanImportLut)
            return false;

        Edit(settings => settings with
        {
            ImportedLuts = settings.ImportedLuts.Add(lut),
            Camera = settings.Camera with
            {
                Looks = Looks with { Lut = LutPreset.None, ImportedLutId = lut.Id, LutIntensity = 1 }
            }
        });
        return true;
    }

    public void RemoveLut()
    {
        if (Looks.ImportedLutId is { } id)
            Edit(settings => settings with { ImportedLuts = settings.ImportedLuts.RemoveAll(lut => lut.Id == id) });
    }

    private void EditLooks(Func<VideoLooks, VideoLooks> edit) => Edit(settings =>
        settings with { Camera = settings.Camera with { Looks = edit(settings.Camera.Looks) } });

    private static FilterChoice Filter(FilterPreset preset, string label)
    {
        if (preset == FilterPreset.None)
            return new(preset, label, null);
        var preview = new VideoLookEffect();
        preview.Update(preset, 1, 4, 3);
        preview.Freeze();
        return new(preset, label, preview);
    }
}
