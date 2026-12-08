using System.Collections.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using FloatFrameCam.Core.Camera;
using FloatFrameCam.Core.Geometry;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.App.Settings;

internal sealed record Choice<T>(T Value, string Label);
internal sealed record ShortcutRow(string Label, string AutomationId, ShortcutChord? Chord,
    PlayerAction? Action = null, Guid? SceneId = null)
{
    public string BindingLabel => Chord?.Display() ?? "Sem atalho";
}

internal sealed partial class SettingsViewModel : ObservableObject, IDisposable
{
    private readonly SettingsSession _session;
    private SizeD? _source;
    private CameraState _state;
    private CornerTarget _cornerTarget = CornerTarget.All;
    private Guid? _selectedSceneId;
    private string? _resolvedDeviceKey;
    private IReadOnlyList<Choice<string?>> _devices = [new(null, "Automática")];

    public SettingsViewModel(SettingsSession session)
    {
        _session = session;
        CameraAdjustmentGroups = CreateCameraAdjustmentGroups();
        _session.Changed += OnSettingsChanged;
        _session.NoticeChanged += OnNoticeChanged;
    }

    private AppSettings Value => _session.Value;
    public string Notice => _session.Notice;
    public Task ExportAsync(string path) => _session.ExportAsync(path, CancellationToken.None);

    public event Action? FullscreenRequested;
    public bool Fullscreen
    {
        get => Value.Window.Fullscreen;
        set
        {
            if (value != Value.Window.Fullscreen)
                FullscreenRequested?.Invoke();
        }
    }
    public bool IsFloatingPlayer => !Fullscreen;
    public IReadOnlyList<PlayerScene> Scenes => Value.Scenes;
    public bool HasScenes => Value.Scenes.Length > 0;

    public PlayerScene? SelectedScene
    {
        get => Scenes.FirstOrDefault(scene => scene.Id == _selectedSceneId) ?? Scenes.FirstOrDefault();
        set
        {
            if (value is not null && SetProperty(ref _selectedSceneId, value.Id))
                OnPropertyChanged(nameof(SelectedScene));
        }
    }

    private static readonly (PlayerAction Action, string Label)[] PlayerActions =
    [
        (PlayerAction.OpenSettings, "Abrir configurações"),
        (PlayerAction.ToggleCamera, "Pausar ou retomar o player"),
        (PlayerAction.ToggleTopmost, "Alternar sempre no topo"),
        (PlayerAction.HidePlayer, "Ocultar o player"),
        (PlayerAction.ToggleFullscreen, "Alternar tela inteira")
    ];

    public IReadOnlyList<ShortcutRow> PlayerShortcuts => PlayerActions
        .Select(item => new ShortcutRow(item.Label, $"Bind{item.Action}", Value.Shortcuts.For(item.Action), item.Action))
        .ToArray();

    public IReadOnlyList<ShortcutRow> SceneShortcuts => Scenes
        .Select(scene => new ShortcutRow(scene.Name, $"BindScene{scene.Id:N}", scene.Shortcut, SceneId: scene.Id))
        .ToArray();

    public IReadOnlyList<Choice<ResizeShortcut>> ResizeShortcuts { get; } =
    [
        new(ResizeShortcut.Ctrl, "Ctrl + roda"),
        new(ResizeShortcut.Shift, "Shift + roda"),
        new(ResizeShortcut.Alt, "Alt + roda"),
        new(ResizeShortcut.Disabled, "Desativado")
    ];

    public Choice<ResizeShortcut> ResizeBinding
    {
        get => ResizeShortcuts.First(choice => choice.Value == Value.Shortcuts.Resize);
        set
        {
            if (value is not null)
                Edit(settings => settings with { Shortcuts = settings.Shortcuts with { Resize = value.Value } });
        }
    }

    public bool SetShortcut(ShortcutRow target, ShortcutChord? chord)
    {
        if (chord is not null && (!chord.IsValid() ||
            PlayerShortcuts.Concat(SceneShortcuts).Any(row => row.AutomationId != target.AutomationId && row.Chord == chord)))
            return false;

        if (target.Action is { } action)
            Edit(s => s with { Shortcuts = s.Shortcuts with { Bindings = s.Shortcuts.Bindings.SetItem(action, chord) } });
        else if (Scenes.FirstOrDefault(scene => scene.Id == target.SceneId) is { } selected)
            Edit(s => s with { Scenes = s.Scenes.Replace(selected, selected with { Shortcut = chord }) });
        return true;
    }

    public void RestorePlayerShortcuts()
    {
        Edit(settings =>
        {
            var defaults = new ShortcutSettings();
            var scenes = settings.Scenes.Select(scene => scene.Shortcut is { } chord &&
                PlayerActions.Any(action => defaults.For(action.Action) == chord)
                    ? scene with { Shortcut = null } : scene)
                .ToImmutableArray();
            return settings with { Shortcuts = defaults, Scenes = scenes };
        });
    }

    public void SaveScene(PlayerScene scene)
    {
        var previous = Scenes.FirstOrDefault(entry => entry.Id == scene.Id);
        _selectedSceneId = scene.Id;
        Edit(s => s with { Scenes = previous is null ? s.Scenes.Add(scene) : s.Scenes.Replace(previous, scene) });
    }

    public void DeleteScene(PlayerScene scene) => Edit(s => s with { Scenes = s.Scenes.Remove(scene) });

    public bool SceneNameAvailable(string name, Guid? except) =>
        Scenes.All(scene => scene.Id == except || !string.Equals(scene.Name, name, StringComparison.OrdinalIgnoreCase));

    public IReadOnlyList<Choice<CameraShape>> Shapes { get; } =
    [
        new(CameraShape.RoundedRectangle, "Retangular"),
        new(CameraShape.Circle, "Circular"),
        new(CameraShape.Square, "Quadrado"),
        new(CameraShape.Oval, "Oval"),
        new(CameraShape.Capsule, "Cápsula"),
        new(CameraShape.Hexagon, "Hexágono"),
        new(CameraShape.Diamond, "Losango"),
        new(CameraShape.CustomRectangle, "Retângulo customizado")
    ];

    public IReadOnlyList<Choice<RectangleAspect>> Aspects { get; } =
    [
        new(RectangleAspect.Portrait4x5, "4:5 · Retrato"),
        new(RectangleAspect.Portrait3x4, "3:4 · Retrato"),
        new(RectangleAspect.Portrait9x16, "9:16 · Retrato"),
        new(RectangleAspect.Landscape4x3, "4:3 · Paisagem"),
        new(RectangleAspect.Landscape16x10, "16:10 · Paisagem"),
        new(RectangleAspect.Landscape16x9, "16:9 · Paisagem"),
        new(RectangleAspect.Landscape21x9, "21:9 · Ultrawide")
    ];

    public IReadOnlyList<Choice<string?>> Devices => _devices;

    public Choice<string?>? Device
    {
        get => Devices.FirstOrDefault(item => item.Value == Value.Camera.DeviceKey);
        set { if (value is not null) Edit(s => s with { Camera = s.Camera with { DeviceKey = value.Value } }); }
    }

    public IReadOnlyList<Choice<PreviewResolution>> PreviewModes { get; } =
        Enum.GetValues<PreviewResolution>()
            .Select(mode => new Choice<PreviewResolution>(mode, mode == PreviewResolution.Automatic
                ? "Automática (resolução da fonte)" : $"{(int)mode}p"))
            .ToArray();

    private string? PreviewDeviceKey => Value.Camera.DeviceKey ?? _resolvedDeviceKey;
    public bool CanSetPreviewMode => PreviewDeviceKey is not null;

    private PreviewResolution RequestedPreviewMode => PreviewDeviceKey is { } key
        ? Value.Camera.PreviewResolutions.GetValueOrDefault(key) : PreviewResolution.Automatic;

    public Choice<PreviewResolution> PreviewMode
    {
        get => PreviewModes.First(mode => mode.Value == RequestedPreviewMode);
        set
        {
            if (value is null || PreviewDeviceKey is not { } key || value.Value == RequestedPreviewMode)
                return;

            Camera(camera => camera with
            {
                PreviewResolutions = value.Value == PreviewResolution.Automatic
                    ? camera.PreviewResolutions.Remove(key)
                    : camera.PreviewResolutions.SetItem(key, value.Value)
            });
        }
    }

    public Choice<CameraShape> Shape
    {
        get => Shapes.First(choice => choice.Value == Value.Appearance.Shape);
        set { if (value is not null) Appearance(a => a with { Shape = value.Value }); }
    }

    public Choice<RectangleAspect> Aspect
    {
        get => Aspects.First(choice => choice.Value == Value.Appearance.RectangleAspect);
        set { if (value is not null) Appearance(a => a with { RectangleAspect = value.Value }); }
    }

    public bool CanEditAspect => Value.Appearance.HasAdjustableAspect();
    public bool IsCustomRectangle => Value.Appearance.Shape == CameraShape.CustomRectangle;
    public double Size { get => Value.Appearance.FloatingSize(); set => Appearance(a => a.ResizeTo(value)); }
    public double CustomWidth { get => Value.Appearance.CustomWidth; set => Appearance(a => a with { CustomWidth = value }); }
    public double CustomHeight { get => Value.Appearance.CustomHeight; set => Appearance(a => a with { CustomHeight = value }); }
    public void ResetSize() => Size = AppearanceSettings.DefaultSize;

    public bool PerspectiveEnabled { get => Value.Appearance.Perspective.Enabled; set => Perspective(p => p with { Enabled = value }); }
    public double PerspectiveYaw { get => Value.Appearance.Perspective.Yaw; set => Perspective(p => p with { Yaw = value }); }
    public double PerspectivePitch { get => Value.Appearance.Perspective.Pitch; set => Perspective(p => p with { Pitch = value }); }
    public double PerspectiveRoll { get => Value.Appearance.Perspective.Roll; set => Perspective(p => p with { Roll = value }); }
    public double PerspectiveStrength
    {
        get => Value.Appearance.Perspective.Strength;
        set => Perspective(p => p with { Strength = value });
    }

    public void ResetPerspective() => Perspective(p => new PerspectiveSettings(Enabled: p.Enabled));
    public bool CanEditCorners => Value.Appearance.Shape is CameraShape.RoundedRectangle or CameraShape.CustomRectangle or CameraShape.Square;
    public IReadOnlyList<Choice<CornerTarget>> CornerTargets { get; } =
    [
        new(CornerTarget.All, "Todos os cantos"),
        new(CornerTarget.Top, "Lado superior"),
        new(CornerTarget.Right, "Lado direito"),
        new(CornerTarget.Bottom, "Lado inferior"),
        new(CornerTarget.Left, "Lado esquerdo"),
        new(CornerTarget.TopLeft, "Canto superior esquerdo"),
        new(CornerTarget.TopRight, "Canto superior direito"),
        new(CornerTarget.BottomRight, "Canto inferior direito"),
        new(CornerTarget.BottomLeft, "Canto inferior esquerdo")
    ];

    public Choice<CornerTarget> SelectedCornerTarget
    {
        get => CornerTargets.First(choice => choice.Value == _cornerTarget);
        set
        {
            if (value is null || _cornerTarget == value.Value)
                return;
            _cornerTarget = value.Value;
            OnPropertyChanged(nameof(SelectedCornerTarget));
            OnPropertyChanged(nameof(TargetRadius));
            OnPropertyChanged(nameof(TargetRadiusLabel));
        }
    }

    public double TargetRadius
    {
        get => Value.Appearance.CornersForShape().Values(_cornerTarget).Average();
        set
        {
            if (!CanEditCorners)
                return;
            Appearance(appearance =>
            {
                var corners = appearance.CornersForShape().Set(_cornerTarget, value);
                return appearance.Shape == CameraShape.Square
                    ? appearance with { SquareCorners = corners }
                    : appearance with
                    {
                        RectangleCorners = corners,
                        CornerRadius = _cornerTarget == CornerTarget.All ? value : appearance.CornerRadius
                    };
            });
        }
    }

    public string TargetRadiusLabel
    {
        get
        {
            var values = Value.Appearance.CornersForShape().Values(_cornerTarget).Distinct().Take(2).ToArray();
            return values.Length == 1 ? $"{values[0]:0.#} DIP" : "Valores diferentes";
        }
    }
    public bool Mirror { get => Value.Camera.Mirror; set => Camera(c => c with { Mirror = value }); }
    public double Zoom { get => Value.Camera.Zoom; set => Camera(c => c with { Zoom = value }); }
    public double PanX { get => Value.Camera.PanX; set => Camera(c => c with { PanX = value }); }
    public double PanY { get => Value.Camera.PanY; set => Camera(c => c with { PanY = value }); }
    public bool PanXEnabled => Crop?.CanPanX == true;
    public bool PanYEnabled => Crop?.CanPanY == true;

    public bool ShadowEnabled { get => Value.Appearance.Shadow.Enabled; set => Shadow(s => s with { Enabled = value }); }
    public string ShadowColor { get => Value.Appearance.Shadow.Color; set => Shadow(s => s with { Color = value }); }
    public double ShadowOpacity { get => Value.Appearance.Shadow.Opacity; set => Shadow(s => s with { Opacity = value }); }
    public double ShadowBlur { get => Value.Appearance.Shadow.BlurRadius; set => Shadow(s => s with { BlurRadius = value }); }
    public double ShadowOffsetX { get => Value.Appearance.Shadow.OffsetX; set => Shadow(s => s with { OffsetX = value }); }
    public double ShadowOffsetY { get => Value.Appearance.Shadow.OffsetY; set => Shadow(s => s with { OffsetY = value }); }

    public bool BorderEnabled { get => Value.Appearance.Border.Enabled; set => Border(b => b with { Enabled = value }); }
    public IReadOnlyList<Choice<BorderPreset>> BorderPresets { get; } =
    [
        new(BorderPreset.Custom, "Personalizada"),
        new(BorderPreset.InstagramStories, "Instagram Stories"),
        new(BorderPreset.CloseFriends, "Melhores amigos"),
        new(BorderPreset.BrilliantWhite, "Branco brilhante"),
        new(BorderPreset.Cyberpunk, "Cyberpunk"),
        new(BorderPreset.Aurora, "Aurora"),
        new(BorderPreset.Sunset, "Pôr do sol"),
        new(BorderPreset.Gold, "Ouro"),
        new(BorderPreset.Ice, "Gelo"),
        new(BorderPreset.Ruby, "Rubi"),
        new(BorderPreset.Ocean, "Oceano"),
        new(BorderPreset.Amethyst, "Ametista"),
        new(BorderPreset.Flame, "Chama"),
        new(BorderPreset.Rainbow, "Arco-íris"),
        new(BorderPreset.Copper, "Cobre")
    ];

    public Choice<BorderPreset> SelectedBorderPreset
    {
        get => BorderPresets.First(choice => choice.Value == Value.Appearance.Border.Preset);
        set
        {
            if (value is not null)
                Border(b => b with { Preset = value.Value });
        }
    }

    public bool IsCustomBorder => Value.Appearance.Border.Preset == BorderPreset.Custom;
    public bool HasBorderPreset => !IsCustomBorder;
    public bool AnimateBorderPreset { get => Value.Appearance.Border.AnimatePreset; set => Border(b => b with { AnimatePreset = value }); }
    public string BorderColor { get => Value.Appearance.Border.Color; set => Border(b => b with { Color = value }); }
    public double BorderThickness { get => Value.Appearance.Border.Thickness; set => Border(b => b with { Thickness = value }); }
    public bool NeonEnabled { get => Value.Appearance.Border.Neon.Enabled; set => Neon(n => n with { Enabled = value }); }
    public double NeonOpacity { get => Value.Appearance.Border.Neon.Opacity; set => Neon(n => n with { Opacity = value }); }
    public double NeonBlur { get => Value.Appearance.Border.Neon.BlurRadius; set => Neon(n => n with { BlurRadius = value }); }
    public bool AlwaysOnTop
    {
        get => Value.Window.AlwaysOnTop;
        set => Edit(s => s with { Window = s.Window with { AlwaysOnTop = value } });
    }

    public string CameraStatus => _state switch
    {
        CameraState.Running when Fullscreen && _source is { } size =>
            $"Em exibição · {size.Width} × {size.Height} · resolução da fonte",
        CameraState.Running when _source is { } size && (int)RequestedPreviewMode > size.Height =>
            $"Em exibição · {size.Width} × {size.Height} · limite da fonte",
        CameraState.Running when _source is { } size => $"Em exibição · {size.Width} × {size.Height}",
        CameraState.Starting => "Abrindo câmera…",
        CameraState.Paused => "Câmera pausada",
        CameraState.NoDevice => "Nenhuma câmera compatível encontrada",
        CameraState.PermissionDenied => "Acesso à câmera bloqueado pelo Windows",
        CameraState.Disconnected => "Câmera desconectada ou sem sinal",
        CameraState.Busy => "A câmera selecionada pode estar em uso",
        CameraState.Error => "Não foi possível exibir a câmera",
        _ => "Câmera desligada"
    };

    private VideoCrop? Crop => _source is { } size && !Fullscreen
        ? VideoCrop.Calculate(size, ShapeLayout.Calculate(Value.Appearance, new SizeD(640, 640)).Body, Value.Camera)
        : null;

    public void SetDevices(IReadOnlyList<CameraDevice> devices)
    {
        var choices = new List<Choice<string?>> { new(null, "Automática") };
        choices.AddRange(devices.Select(device => new Choice<string?>(device.Key, device.DisplayName)));
        if (Value.Camera.DeviceKey is { } key && !choices.Any(choice => choice.Value == key))
            choices.Add(new(key, "Câmera selecionada indisponível"));

        _devices = choices;
        OnPropertyChanged(nameof(Devices));
        OnPropertyChanged(nameof(Device));
    }

    public void SetCameraStatus(CameraState state, SizeD? source, string? resolvedDeviceKey)
    {
        if (_resolvedDeviceKey != resolvedDeviceKey)
        {
            _resolvedDeviceKey = resolvedDeviceKey;
            OnPropertyChanged(nameof(PreviewMode));
            OnPropertyChanged(nameof(CanSetPreviewMode));
        }
        if (_state == state && _source == source)
            return;
        _state = state;
        _source = source;
        OnPropertyChanged(nameof(CameraStatus));
        OnPropertyChanged(nameof(PanXEnabled));
        OnPropertyChanged(nameof(PanYEnabled));
    }

    private void Edit(Func<AppSettings, AppSettings> edit) => _session.Update(edit);
    private void Appearance(Func<AppearanceSettings, AppearanceSettings> edit) =>
        Edit(s => s with { Appearance = edit(s.Appearance) });
    private void Camera(Func<CameraSettings, CameraSettings> edit) => Edit(s => s with { Camera = edit(s.Camera) });
    private void Perspective(Func<PerspectiveSettings, PerspectiveSettings> edit) =>
        Appearance(a => a with { Perspective = edit(a.Perspective) });
    private void Shadow(Func<ShadowSettings, ShadowSettings> edit) => Appearance(a => a with { Shadow = edit(a.Shadow) });
    private void Border(Func<BorderSettings, BorderSettings> edit) => Appearance(a => a with { Border = edit(a.Border) });
    private void Neon(Func<NeonSettings, NeonSettings> edit) => Border(b => b with { Neon = edit(b.Neon) });

    private void OnSettingsChanged(AppSettings previous, bool restorePlacement)
    {
        UpdateCameraAdjustmentRows(previous.Camera.Adjustments);
        if (previous.Avatar.Images != Value.Avatar.Images)
            _avatarPhotos = null;
        if (previous.ImportedLuts != Value.ImportedLuts)
        {
            _lutChoices = null;
            OnPropertyChanged(nameof(LutChoices));
        }
        OnPropertyChanged(string.Empty);
    }
    private void OnNoticeChanged() => OnPropertyChanged(nameof(Notice));

    public void Dispose()
    {
        _session.Changed -= OnSettingsChanged;
        _session.NoticeChanged -= OnNoticeChanged;
    }
}
