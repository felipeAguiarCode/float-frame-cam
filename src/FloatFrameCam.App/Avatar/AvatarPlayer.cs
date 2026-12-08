using System.Diagnostics;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.App.Avatar;

internal sealed class AvatarPlayer : IDisposable
{
    private readonly AvatarFileStore _files;
    private readonly Action<BitmapSource> _show;
    private readonly Action<string> _placeholder;
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Background);
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly HashSet<Guid> _unavailable = [];
    private AvatarSettings _settings = new();
    private CancellationTokenSource? _load;
    private AvatarMedia? _media;
    private Guid? _currentId;
    private int _frame;
    private bool _active;
    private TimeSpan _frameAt = TimeSpan.MaxValue;
    private TimeSpan _switchAt = TimeSpan.MaxValue;

    public AvatarPlayer(AvatarFileStore files, Action<BitmapSource> show, Action<string> placeholder)
    {
        _files = files;
        _show = show;
        _placeholder = placeholder;
        _timer.Tick += Tick;
    }

    public void Update(AvatarSettings settings, bool active)
    {
        var previous = _settings;
        _settings = settings;
        if (!active)
        {
            Stop();
            return;
        }

        var libraryChanged = previous.Images != settings.Images &&
            (_unavailable.Count > 0 || !previous.Images.SequenceEqual(settings.Images));
        var restart = !_active || previous.Mode != settings.Mode || libraryChanged ||
            (settings.Mode == AvatarMode.Photo && previous.SelectedImageId != settings.SelectedImageId);
        if (restart)
        {
            Stop();
            _active = true;
            if (settings.Images.Length == 0)
                _placeholder("Adicione uma imagem em Configurações > Avatar.");
            else
            {
                _placeholder("Carregando avatar…");
                LoadNextAsync();
            }
        }
        else if (settings.Mode == AvatarMode.Collection && _media is not null &&
            (previous.Timing != settings.Timing || previous.FixedSeconds != settings.FixedSeconds ||
                previous.MinimumRandomSeconds != settings.MinimumRandomSeconds ||
                previous.MaximumRandomSeconds != settings.MaximumRandomSeconds))
        {
            ScheduleSwitch();
            ArmTimer();
        }
    }

    private async void LoadNextAsync()
    {
        using var request = new CancellationTokenSource();
        _load = request;
        _switchAt = TimeSpan.MaxValue;
        try
        {
            while (_settings.NextImage(_currentId, _unavailable, Random.Shared) is { } image)
            {
                if (image.Id == _currentId && _media is not null)
                    return;

                try
                {
                    var media = await _files.LoadAsync(image, request.Token);
                    if (request.IsCancellationRequested)
                        return;

                    _media = media;
                    _currentId = image.Id;
                    _frame = 0;
                    _show(media.Frames[0].Image);
                    _frameAt = media.Frames.Count == 1 ? TimeSpan.MaxValue : _clock.Elapsed + media.Frames[0].Duration;
                    return;
                }
                catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
                {
                    if (request.IsCancellationRequested)
                        return;
                    _unavailable.Add(image.Id);
                }
            }
            _media = null;
            _frameAt = TimeSpan.MaxValue;
            _placeholder("Imagem do avatar indisponível. Confira a coleção em Configurações > Avatar.");
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        finally
        {
            if (ReferenceEquals(_load, request))
            {
                _load = null;
                ScheduleSwitch();
                ArmTimer();
            }
        }
    }

    private void Tick(object? sender, EventArgs e)
    {
        _timer.Stop();
        var now = _clock.Elapsed;
        if (_load is null && now >= _switchAt)
            LoadNextAsync();

        if (_media is { } media && now >= _frameAt)
        {
            var skipped = 0;
            while (now >= _frameAt && skipped++ < media.Frames.Count)
            {
                _frame = (_frame + 1) % media.Frames.Count;
                _frameAt += media.Frames[_frame].Duration;
            }
            if (now >= _frameAt)
                _frameAt = now + media.Frames[_frame].Duration;
            _show(media.Frames[_frame].Image);
        }
        ArmTimer();
    }

    private void ScheduleSwitch()
    {
        _switchAt = _settings.Mode == AvatarMode.Collection && _media is not null &&
            _settings.Images.Length - _unavailable.Count > 1
            ? _clock.Elapsed + _settings.NextInterval(Random.Shared)
            : TimeSpan.MaxValue;
    }

    private void ArmTimer()
    {
        _timer.Stop();
        var due = _frameAt < _switchAt ? _frameAt : _switchAt;
        if (!_active || due == TimeSpan.MaxValue)
            return;
        var delay = due - _clock.Elapsed;
        _timer.Interval = delay > TimeSpan.Zero ? delay : TimeSpan.FromMilliseconds(1);
        _timer.Start();
    }

    private void Stop()
    {
        _active = false;
        _timer.Stop();
        _load?.Cancel();
        _load = null;
        _media = null;
        _currentId = null;
        _unavailable.Clear();
        _frameAt = _switchAt = TimeSpan.MaxValue;
    }

    public void Dispose()
    {
        Stop();
        _timer.Tick -= Tick;
    }
}
