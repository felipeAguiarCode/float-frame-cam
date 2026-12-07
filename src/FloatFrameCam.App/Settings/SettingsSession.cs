using System.Windows.Threading;
using FloatFrameCam.App.Windows;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.App.Settings;

internal sealed class SettingsSession
{
    private readonly ISettingsStore _store;
    private readonly LocalLog _log;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(300) };
    private readonly SemaphoreSlim _save = new(1);
    private bool _dirty;
    private bool _canOverwrite;
    private string? _loadNotice;
    private string? _saveNotice;

    public SettingsSession(ISettingsStore store, SettingsLoadResult initial, LocalLog log)
    {
        _store = store;
        _log = log;
        _canOverwrite = initial.CanOverwrite;
        Value = initial.Settings;
        _loadNotice = initial.Status switch
        {
            SettingsLoadStatus.Adjusted => "Alguns ajustes inválidos foram restaurados.",
            SettingsLoadStatus.Corrupt when initial.CanOverwrite => "As configurações anteriores estavam corrompidas. A câmera inicia pausada.",
            SettingsLoadStatus.Corrupt => "O arquivo corrompido foi preservado. Restaure os padrões para voltar a salvar.",
            SettingsLoadStatus.FutureVersion => "O arquivo pertence a uma versão mais recente. Restaure os padrões para voltar a salvar.",
            SettingsLoadStatus.Unreadable => "Não foi possível ler as configurações. A câmera inicia pausada.",
            _ => null
        };
        _timer.Tick += async (_, _) =>
        {
            _timer.Stop();
            await FlushAsync(CancellationToken.None);
        };
    }

    public AppSettings Value { get; private set; }
    public string Notice => string.Join(" ", new[] { _loadNotice, _saveNotice }.OfType<string>());
    public bool HasSaveFailure => _saveNotice is not null;
    public event Action<AppSettings, bool>? Changed;
    public event Action? NoticeChanged;

    public Task ExportAsync(string path, CancellationToken cancellationToken)
    {
        var destination = new JsonSettingsStore(path);
        if (_store is JsonSettingsStore local && string.Equals(local.FilePath, destination.FilePath, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Choose a different path from the active settings file.");
        return destination.SaveAsync(Value, cancellationToken);
    }

    public async Task<bool> ImportAsync(AppSettings imported, CancellationToken cancellationToken)
    {
        await _save.WaitAsync(cancellationToken);
        try
        {
            if (!_canOverwrite)
                return false;

            var snapshot = imported with { Privacy = Value.Privacy };
            await _store.SaveAsync(snapshot, cancellationToken);

            var previous = Value;
            Value = snapshot with { Privacy = previous.Privacy };
            _dirty = Value != snapshot;
            _loadNotice = null;
            _saveNotice = null;
            _timer.Stop();
            if (_dirty)
                _timer.Start();
            Changed?.Invoke(previous, true);
            NoticeChanged?.Invoke();
            return true;
        }
        finally { _save.Release(); }
    }

    public void Update(Func<AppSettings, AppSettings> change, bool debounce = true, bool restorePlacement = false)
    {
        var updated = SettingsValidator.Validate(change(Value));
        if (updated == Value)
            return;

        var previous = Value;
        Value = updated;
        _dirty = true;
        Changed?.Invoke(previous, restorePlacement);
        if (debounce)
        {
            _timer.Stop();
            _timer.Start();
        }
    }

    public async Task ResetAsync()
    {
        _canOverwrite = true;
        _loadNotice = null;
        _dirty = true;
        Update(value => value.ResetAppearance(), debounce: false);
        NoticeChanged?.Invoke();
        await FlushAsync(CancellationToken.None);
    }

    public async Task FlushAsync(CancellationToken cancellationToken)
    {
        _timer.Stop();
        await _save.WaitAsync(cancellationToken);
        try
        {
            if (!_dirty)
                return;
            var snapshot = Value;
            if (!_canOverwrite)
            {
                _saveNotice = "O arquivo atual está protegido. A pausa pode não sobreviver ao reinício.";
                NoticeChanged?.Invoke();
                return;
            }

            await _store.SaveAsync(snapshot, cancellationToken);
            _dirty = snapshot != Value;
            if (_saveNotice is not null)
            {
                _saveNotice = null;
                NoticeChanged?.Invoke();
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Write("WARN", "SettingsSave", ex.HResult);
            _saveNotice = "Não foi possível salvar as configurações. A pausa pode não sobreviver ao reinício.";
            NoticeChanged?.Invoke();
        }
        finally { _save.Release(); }
    }
}
