using System.Collections.Immutable;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.App.Settings;

internal sealed partial class SettingsViewModel
{
    private IReadOnlyList<Choice<AvatarImage>>? _avatarPhotos;

    public IReadOnlyList<Choice<AvatarMode>> AvatarModes { get; } =
    [
        new(AvatarMode.Camera, "Webcam"),
        new(AvatarMode.Photo, "Foto fixa"),
        new(AvatarMode.Collection, "Coleção aleatória")
    ];

    public IReadOnlyList<Choice<AvatarTiming>> AvatarTimings { get; } =
    [
        new(AvatarTiming.Fixed, "Intervalo fixo"),
        new(AvatarTiming.Random, "Intervalo aleatório")
    ];

    public Choice<AvatarMode> SelectedAvatarMode
    {
        get => AvatarModes.First(choice => choice.Value == Value.Avatar.Mode);
        set
        {
            if (value is not null)
                EditAvatar(avatar => avatar with { Mode = value.Value });
        }
    }

    public Choice<AvatarTiming> SelectedAvatarTiming
    {
        get => AvatarTimings.First(choice => choice.Value == Value.Avatar.Timing);
        set
        {
            if (value is not null)
                EditAvatar(avatar => avatar with { Timing = value.Value });
        }
    }

    public IReadOnlyList<Choice<AvatarImage>> AvatarPhotos => _avatarPhotos ??=
        Value.Avatar.Images.Select(image => new Choice<AvatarImage>(image, image.Name)).ToArray();

    public Choice<AvatarImage>? SelectedAvatarPhoto
    {
        get => AvatarPhotos.FirstOrDefault(choice => choice.Value.Id == Value.Avatar.SelectedImageId);
        set
        {
            if (value is not null)
                EditAvatar(avatar => avatar with { SelectedImageId = value.Value.Id });
        }
    }

    public bool HasAvatarImages => Value.Avatar.Images.Length > 0;
    public bool IsAvatarCollection => Value.Avatar.Mode == AvatarMode.Collection;
    public bool HasFixedAvatarInterval => Value.Avatar.Timing == AvatarTiming.Fixed;
    public bool HasRandomAvatarInterval => Value.Avatar.Timing == AvatarTiming.Random;
    public int AvatarFreeSlots => AvatarSettings.MaximumImages - Value.Avatar.Images.Length;

    public int AvatarFixedSeconds
    {
        get => Value.Avatar.FixedSeconds;
        set => EditAvatar(avatar => avatar with { FixedSeconds = value });
    }

    public int AvatarMinimumSeconds
    {
        get => Value.Avatar.MinimumRandomSeconds;
        set => EditAvatar(avatar => avatar with
        {
            MinimumRandomSeconds = value,
            MaximumRandomSeconds = Math.Max(value, avatar.MaximumRandomSeconds)
        });
    }

    public int AvatarMaximumSeconds
    {
        get => Value.Avatar.MaximumRandomSeconds;
        set => EditAvatar(avatar => avatar with
        {
            MinimumRandomSeconds = Math.Min(value, avatar.MinimumRandomSeconds),
            MaximumRandomSeconds = value
        });
    }

    public void AddAvatarPhotos(IReadOnlyList<AvatarImage> images)
    {
        if (images.Count == 0)
            return;

        EditAvatar(avatar => avatar with
        {
            Images = avatar.Images.Concat(images).DistinctBy(image => image.Id)
                .Take(AvatarSettings.MaximumImages).ToImmutableArray(),
            SelectedImageId = avatar.Mode == AvatarMode.Photo || avatar.SelectedImageId is null
                ? images[0].Id : avatar.SelectedImageId
        });
    }

    public void RemoveSelectedAvatarPhoto()
    {
        if (SelectedAvatarPhoto is { } selected)
            EditAvatar(avatar => avatar with { Images = avatar.Images.Remove(selected.Value) });
    }

    private void EditAvatar(Func<AvatarSettings, AvatarSettings> edit) =>
        Edit(settings => settings with { Avatar = edit(settings.Avatar) });
}
