using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.Tests;

public sealed class AvatarSettingsTests
{
    [Fact]
    public void NextImage_WhenCollecting_ShouldSkipPreviousAndUnavailableImages()
    {
        var first = new AvatarImage(Guid.NewGuid(), "A");
        var second = new AvatarImage(Guid.NewGuid(), "B");
        var missing = new AvatarImage(Guid.NewGuid(), "C");
        var avatar = new AvatarSettings { Mode = AvatarMode.Collection, Images = [first, second, missing] };

        var next = avatar.NextImage(first.Id, new HashSet<Guid> { missing.Id }, new Random(42));

        Assert.Equal(second, next);
    }

    [Fact]
    public void NextImage_WhenPhotoMode_ShouldAlwaysUseSelectedImage()
    {
        var first = new AvatarImage(Guid.NewGuid(), "A");
        var second = new AvatarImage(Guid.NewGuid(), "B");
        var avatar = new AvatarSettings { Mode = AvatarMode.Photo, Images = [first, second], SelectedImageId = second.Id };

        var next = avatar.NextImage(second.Id, new HashSet<Guid>(), new Random(42));

        Assert.Equal(second, next);
    }

    [Fact]
    public void NextInterval_ShouldUseFixedValueOrValuesFromRandomRange()
    {
        var avatar = new AvatarSettings { FixedSeconds = 13, MinimumRandomSeconds = 4, MaximumRandomSeconds = 7 };
        var random = new Random(42);

        var fixedInterval = avatar.NextInterval(random);
        var randomIntervals = Enumerable.Range(0, 20)
            .Select(_ => (avatar with { Timing = AvatarTiming.Random }).NextInterval(random).TotalSeconds).ToArray();

        Assert.Equal(TimeSpan.FromSeconds(13), fixedInterval);
        Assert.All(randomIntervals, interval => Assert.InRange(interval, 4, 7));
        Assert.True(randomIntervals.Distinct().Count() > 1);
    }

    [Fact]
    public void Validate_ShouldClampIntervalsAndKeepAValidSelection()
    {
        var photo = new AvatarImage(Guid.NewGuid(), " Foto ");
        var avatar = new AvatarSettings
        {
            Mode = AvatarMode.Collection, FixedSeconds = -1, MinimumRandomSeconds = 90, MaximumRandomSeconds = 20,
            Images = [photo, photo], SelectedImageId = Guid.NewGuid()
        };

        var result = SettingsValidator.Validate(new AppSettings { Avatar = avatar }).Avatar;

        Assert.Equal(1, result.FixedSeconds);
        Assert.Equal(90, result.MaximumRandomSeconds);
        Assert.Equal(photo.Id, result.SelectedImageId);
        Assert.Equal(photo with { Name = "Foto" }, Assert.Single(result.Images));
    }

    [Fact]
    public async Task LoadAsync_WhenAnAvatarModeIsInvalid_ShouldKeepWebcamDisabled()
    {
        var root = Directory.CreateTempSubdirectory("FloatFrameCam-avatar-invalid-");
        try
        {
            var path = Path.Combine(root.FullName, "settings.json");
            await File.WriteAllTextAsync(path, """{"avatar":{"mode":"unknown"}}""");

            var loaded = await new JsonSettingsStore(path).LoadAsync(CancellationToken.None);

            Assert.Equal(SettingsLoadStatus.Adjusted, loaded.Status);
            Assert.Equal(AvatarMode.Photo, loaded.Settings.Avatar.Mode);
        }
        finally { root.Delete(true); }
    }

    [Fact]
    public async Task SaveAsync_ShouldPreserveAvatarModesAndLibraryReferencesInScenes()
    {
        var root = Directory.CreateTempSubdirectory("FloatFrameCam-avatar-");
        try
        {
            var store = new JsonSettingsStore(Path.Combine(root.FullName, "settings.json"));
            var image = new AvatarImage(Guid.NewGuid(), "Retrato.gif");
            var avatar = new AvatarSettings { Mode = AvatarMode.Photo, Images = [image], SelectedImageId = image.Id };
            var snapshot = new PlayerScene(Guid.NewGuid(), "Retrato").Snapshot(new AppSettings { Avatar = avatar }, null);
            var current = new AppSettings
            {
                Avatar = avatar with { Mode = AvatarMode.Collection, Timing = AvatarTiming.Random },
                Scenes = [snapshot],
                Privacy = new PrivacySettings(true)
            };

            await store.SaveAsync(current, CancellationToken.None);
            var loaded = await JsonSettingsStore.ReadImportAsync(store.FilePath, CancellationToken.None);
            var restored = Assert.Single(loaded.Scenes).Apply(loaded);

            Assert.Equal(AvatarTiming.Random, loaded.Avatar.Timing);
            Assert.Equal(AvatarMode.Collection, loaded.Avatar.Mode);
            Assert.Equal(AvatarMode.Photo, restored.Avatar.Mode);
            Assert.Equal(image, Assert.Single(restored.Avatar.Images));
            Assert.Equal(image.Id, restored.Avatar.SelectedImageId);
            Assert.True(restored.Privacy.ManuallyPaused);
        }
        finally { root.Delete(true); }
    }
}
