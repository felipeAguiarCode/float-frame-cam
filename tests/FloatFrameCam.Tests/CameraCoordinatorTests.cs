using System.Collections.Immutable;
using FloatFrameCam.Core.Camera;

namespace FloatFrameCam.Tests;

public sealed class CameraCoordinatorTests
{
    [Fact]
    public async Task InitializeAsync_WhenAllowed_ShouldWaitForFirstValidFrame()
    {
        var capture = new Capture();
        await using var camera = new CameraCoordinator(capture);

        await camera.InitializeAsync(null, paused: false);
        var afterStart = camera.State;
        capture.Emit();
        using var frame = await camera.PollAsync();

        Assert.Equal(CameraState.Starting, afterStart);
        Assert.Equal(CameraState.Running, camera.State);
        Assert.NotNull(frame);
        Assert.Equal(["A"], capture.Started);
    }

    [Fact]
    public async Task SetEnabledAsync_WhenSwitchingSources_ShouldNeverCaptureInAvatarModeOrOverridePause()
    {
        var capture = new Capture();
        await using var camera = new CameraCoordinator(capture);
        await camera.InitializeAsync("A", paused: false, enabled: false);
        Assert.Empty(capture.Started);
        await camera.SetEnabledAsync(true);
        var oldFrame = capture.OnFrame!;

        await camera.SetEnabledAsync(false);
        var stale = new CameraFrame(2, 2);
        oldFrame(stale);
        await camera.SelectAsync("B");
        await camera.RetryAsync();
        await camera.SetPausedAsync(true);
        await camera.SetEnabledAsync(true);

        Assert.False(camera.CaptureRequested);
        Assert.Equal(1, capture.Stops);
        Assert.Equal(["A"], capture.Started);
        Assert.Null(await camera.PollAsync());
        Assert.Throws<ObjectDisposedException>(() => stale.Pixels);
    }

    [Fact]
    public async Task SetVisibleAsync_WhenManuallyPaused_ShouldNeverStartOnShowOrUnlock()
    {
        var capture = new Capture();
        await using var camera = new CameraCoordinator(capture);
        await camera.InitializeAsync(null, paused: false);

        await camera.SetPausedAsync(true);
        await camera.SetVisibleAsync(false);
        await camera.SetLockedAsync(true);
        await camera.SelectAsync("B");
        await camera.SetVisibleAsync(true);
        await camera.SetLockedAsync(false);

        Assert.Equal(CameraState.Paused, camera.State);
        Assert.Equal(1, capture.Stops);
        Assert.Equal(["A"], capture.Started);

        await camera.SetPausedAsync(false);

        Assert.Equal(["A", "B"], capture.Started);
    }

    [Fact]
    public async Task SetSuspendedAsync_WhenLocked_ShouldWaitUntilBothRestrictionsLift()
    {
        var capture = new Capture();
        await using var camera = new CameraCoordinator(capture);
        await camera.InitializeAsync("B", paused: false, locked: true);

        await camera.SetSuspendedAsync(true);
        await camera.SetLockedAsync(false);
        Assert.Empty(capture.Started);
        await camera.SetSuspendedAsync(false);
        await camera.SetSuspendedAsync(true);

        Assert.Equal(["B"], capture.Started);
        Assert.Equal(1, capture.Stops);
        Assert.Equal(CameraState.Stopped, camera.State);
    }

    [Fact]
    public async Task RetryAsync_WhenAutomaticSourceDisappears_ShouldNotOpenAnotherSource()
    {
        var capture = new Capture();
        await using var camera = new CameraCoordinator(capture);
        await camera.InitializeAsync(null, paused: false);
        capture.Devices = [new CameraDevice("B", "Other")];

        await camera.RetryAsync();
        var beforeChoice = camera.State;
        await camera.SelectAsync("B");

        Assert.Equal(CameraState.Disconnected, beforeChoice);
        Assert.Equal(["A", "B"], capture.Started);
        Assert.Equal(1, capture.Stops);
    }

    [Fact]
    public async Task SelectAsync_WhenOldCallbackArrives_ShouldDisposeItAndKeepNewFrame()
    {
        var capture = new Capture();
        await using var camera = new CameraCoordinator(capture);
        await camera.InitializeAsync("A", paused: false);
        var oldFrame = capture.OnFrame!;
        var oldFault = capture.OnFault!;

        await camera.SelectAsync("B");
        var stale = new CameraFrame(2, 2);
        oldFrame(stale);
        oldFault(new CameraFailure(CameraState.Disconnected, "Old"));
        capture.Emit();
        using var recent = await camera.PollAsync();

        Assert.Throws<ObjectDisposedException>(() => stale.Pixels);
        Assert.NotNull(recent);
        Assert.Equal(CameraState.Running, camera.State);
        Assert.Equal("B", camera.ActiveDeviceKey);
    }

    [Fact]
    public async Task PollAsync_WhenReaderFaults_ShouldStopAndRequireRetry()
    {
        var capture = new Capture();
        await using var camera = new CameraCoordinator(capture);
        await camera.InitializeAsync("A", paused: false);
        capture.Emit();
        using var frame = await camera.PollAsync();

        capture.OnFault!(new CameraFailure(CameraState.PermissionDenied, "Policy"));
        using var next = await camera.PollAsync();
        await camera.PollAsync();

        Assert.Null(next);
        Assert.Equal(CameraState.PermissionDenied, camera.State);
        Assert.Equal(1, capture.Stops);
        Assert.Equal(["A"], capture.Started);
    }

    [Theory]
    [InlineData(false, CameraState.Error)]
    [InlineData(true, CameraState.Disconnected)]
    public async Task PollAsync_WhenNoRecentFrame_ShouldStopAtWatchdog(bool firstFrame, CameraState expected)
    {
        var capture = new Capture();
        var clock = new Clock();
        await using var camera = new CameraCoordinator(capture, clock);
        await camera.InitializeAsync("A", paused: false);
        if (firstFrame)
        {
            capture.Emit();
            using var frame = await camera.PollAsync();
        }

        clock.Now = 5000;
        using var expired = await camera.PollAsync();

        Assert.Null(expired);
        Assert.Equal(expected, camera.State);
        Assert.Equal(1, capture.Stops);
    }

    [Fact]
    public async Task DisposeAsync_WhenStartIsPending_ShouldWaitForCleanupAndRejectFrames()
    {
        var capture = new Capture { Blocked = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        var camera = new CameraCoordinator(capture);
        var starting = camera.InitializeAsync("A", paused: false);

        var exiting = camera.DisposeAsync().AsTask();
        var stale = new CameraFrame(4, 4);
        capture.OnFrame!(stale);
        Assert.False(exiting.IsCompleted);
        capture.Blocked.SetResult();
        await Task.WhenAll(starting, exiting);

        Assert.Equal(1, capture.Stops);
        Assert.True(capture.Disposed);
        Assert.Equal(CameraState.Stopped, camera.State);
        Assert.Throws<ObjectDisposedException>(() => stale.Pixels);
    }

    [Fact]
    public async Task SelectAsync_WhenNewerChoiceArrivesDuringStart_ShouldOnlyStartNewestPendingChoice()
    {
        var capture = new Capture { Blocked = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        await using var camera = new CameraCoordinator(capture);
        var starting = camera.InitializeAsync("A", paused: false);

        var missing = camera.SelectAsync("absent");
        var selecting = camera.SelectAsync("B");
        capture.Blocked.SetResult();
        await Task.WhenAll(starting, missing, selecting);

        Assert.Equal(["A", "B"], capture.Started);
        Assert.Equal(1, capture.Stops);
        Assert.Equal("B", camera.ActiveDeviceKey);
    }

    [Fact]
    public async Task InitializeAsync_WhenNoDevices_ShouldExposeRecoverableState()
    {
        var capture = new Capture { Devices = [] };
        await using var camera = new CameraCoordinator(capture);

        await camera.InitializeAsync(null, paused: false);

        Assert.Equal(CameraState.NoDevice, camera.State);
        Assert.Empty(capture.Started);
    }

    [Fact]
    public async Task SelectAsync_WhenPreviewModeChanges_ShouldReuseReaderUntilDeviceChanges()
    {
        var capture = new Capture();
        await using var camera = new CameraCoordinator(capture);
        var initial = ImmutableDictionary<string, PreviewResolution>.Empty.Add("A", PreviewResolution.P1080);
        await camera.InitializeAsync(null, paused: false, resolutions: initial);

        var otherChanged = initial.Add("B", PreviewResolution.P720);
        await camera.SelectAsync(null, otherChanged);
        Assert.Equal(PreviewResolution.P1080, capture.CurrentPreviewMode);
        await camera.SelectAsync(null, otherChanged.SetItem("A", PreviewResolution.P480));
        Assert.Equal(PreviewResolution.P480, capture.CurrentPreviewMode);
        await camera.SelectAsync("B");

        Assert.Equal(["A", "B"], capture.Started);
        Assert.Equal([PreviewResolution.P1080, PreviewResolution.P720], capture.PreviewModes);
        Assert.Equal(1, capture.Stops);
    }

    [Fact]
    public async Task SelectAsync_WhenPaused_ShouldDeferPreviewModeUntilResume()
    {
        var capture = new Capture();
        await using var camera = new CameraCoordinator(capture);
        await camera.InitializeAsync("A", paused: true);
        var settings = ImmutableDictionary<string, PreviewResolution>.Empty.Add("A", PreviewResolution.P720);

        await camera.SelectAsync("A", settings);
        Assert.Empty(capture.Started);
        await camera.SetPausedAsync(false);

        Assert.Equal(["A"], capture.Started);
        Assert.Equal([PreviewResolution.P720], capture.PreviewModes);
    }

    [Fact]
    public async Task SelectAsync_WhenFullscreenToggles_ShouldKeepDeliveringFromTheSameSession()
    {
        var capture = new Capture();
        await using var camera = new CameraCoordinator(capture);
        var modes = ImmutableDictionary<string, PreviewResolution>.Empty.Add("A", PreviewResolution.P720);
        await camera.InitializeAsync("A", paused: false, resolutions: modes);
        capture.Emit();
        using var first = await camera.PollAsync();
        var handler = capture.OnFrame;
        var changes = new List<CameraState>();
        camera.Changed += () => changes.Add(camera.State);

        await camera.SelectAsync("A", nativePreview: true);
        Assert.Equal(PreviewResolution.Automatic, capture.CurrentPreviewMode);
        capture.Emit();
        using var second = await camera.PollAsync();
        await camera.SelectAsync("A", modes.SetItem("A", PreviewResolution.P480), nativePreview: true);
        Assert.Equal(PreviewResolution.Automatic, capture.CurrentPreviewMode);
        await camera.SelectAsync("A", nativePreview: false);
        capture.Emit();
        using var third = await camera.PollAsync();

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.NotNull(third);
        Assert.Equal(["A"], capture.Started);
        Assert.Same(handler, capture.OnFrame);
        Assert.Equal(PreviewResolution.P480, capture.CurrentPreviewMode);
        Assert.Equal(0, capture.Stops);
        Assert.Empty(changes);
    }

    [Fact]
    public void Offer_WhenMailboxIsFull_ShouldDisposeOldAndDeliverLatest()
    {
        using var mailbox = new LatestFrame();
        var old = new CameraFrame(2, 2);
        var recent = new CameraFrame(4, 4);

        mailbox.Offer(old);
        mailbox.Offer(recent);
        using var delivered = mailbox.Take();

        Assert.Throws<ObjectDisposedException>(() => old.Pixels);
        Assert.Same(recent, delivered);
        Assert.Equal(12, delivered!.Stride);
        Assert.Equal(48, delivered.Length);
        Assert.Null(mailbox.Take());
    }

    [Fact]
    public void CameraFramePool_ShouldReuseOnlyTheCurrentFrameSize()
    {
        using var pool = new CameraFramePool();
        using var first = new CameraFrame(4, 4, pool);
        var pixels = first.Pixels;
        first.Dispose();
        using var sameSize = new CameraFrame(4, 4, pool);

        Assert.Same(pixels, sameSize.Pixels);

        using var resized = new CameraFrame(8, 4, pool);
        var resizedPixels = resized.Pixels;
        sameSize.Dispose();
        resized.Dispose();
        using var latest = new CameraFrame(8, 4, pool);

        Assert.Same(resizedPixels, latest.Pixels);
        Assert.Equal(96, latest.Pixels.Length);
        pool.Dispose();
        latest.Dispose();
        Assert.Throws<ObjectDisposedException>(() => new CameraFrame(8, 4, pool));
    }

    private sealed class Clock : TimeProvider
    {
        public long Now { get; set; }
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => Now;
    }

    private sealed class Capture : ICameraCapture
    {
        public IReadOnlyList<CameraDevice> Devices { get; set; } = [new("A", "First"), new("B", "Second")];
        public TaskCompletionSource? Blocked { get; init; }
        public List<string> Started { get; } = [];
        public List<PreviewResolution> PreviewModes { get; } = [];
        private Func<PreviewResolution>? _readPreviewResolution;
        public PreviewResolution CurrentPreviewMode => _readPreviewResolution!();
        public int Stops { get; private set; }
        public bool Disposed { get; private set; }
        public Action<CameraFrame>? OnFrame { get; private set; }
        public Action<CameraFailure>? OnFault { get; private set; }

        public Task<IReadOnlyList<CameraDevice>> GetDevicesAsync(CancellationToken cancellationToken) =>
            Task.FromResult(Devices);

        public Task StartAsync(string deviceKey, Func<PreviewResolution> readPreviewResolution, Action<CameraFrame> onFrame,
            Action<CameraFailure> onFault, CancellationToken cancellationToken)
        {
            Started.Add(deviceKey);
            _readPreviewResolution = readPreviewResolution;
            PreviewModes.Add(readPreviewResolution());
            OnFrame = onFrame;
            OnFault = onFault;
            return Blocked?.Task ?? Task.CompletedTask;
        }

        public void Emit() => OnFrame!(new CameraFrame(2, 2));

        public Task StopAsync()
        {
            Stops++;
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync()
        {
            Disposed = true;
            return ValueTask.CompletedTask;
        }
    }
}
