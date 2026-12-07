using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using FloatFrameCam.Core.Settings;
using Microsoft.Win32;

namespace FloatFrameCam.App.Settings;

public partial class SettingsWindow
{
    private const string JsonFilter = "Arquivo JSON (*.json)|*.json";
    internal event Func<AppSettings, Task<bool>>? ImportSettingsRequested;

    private async void ExportSettings(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Exportar configurações",
            Filter = JsonFilter,
            DefaultExt = ".json",
            FileName = "FloatFrameCam-configuracoes.json"
        };
        if (dialog.ShowDialog(this) != true)
            return;

        await TransferAsync(async () =>
        {
            await _model.ExportAsync(dialog.FileName);
            ShowTransferStatus("Configurações exportadas.");
        }, "Não foi possível salvar o JSON nesse local. Escolha outro destino.");
    }

    private async void ImportSettings(object sender, RoutedEventArgs e)
    {
        if (ImportSettingsRequested is not { } import)
            return;
        var dialog = new OpenFileDialog { Title = "Importar configurações", Filter = JsonFilter };
        if (dialog.ShowDialog(this) != true)
            return;

        await TransferAsync(async () =>
        {
            var settings = await JsonSettingsStore.ReadImportAsync(dialog.FileName, CancellationToken.None);
            if (!IsLoaded || !Confirm("Substituir os ajustes, cenas e atalhos atuais pelos deste arquivo?"))
                return;

            if (await import(settings))
                ShowTransferStatus("Configurações importadas e aplicadas.");
            else
                ShowTransferStatus("O arquivo de configurações local está protegido.", error: true);
        }, "Não foi possível ler o JSON ou salvar as configurações importadas.");
    }

    private async Task TransferAsync(Func<Task> action, string fileError)
    {
        TransferActions.IsEnabled = false;
        ShowTransferStatus("");
        try { await action(); }
        catch (JsonException)
        {
            ShowTransferStatus("O arquivo contém configurações inválidas do Float Frame Cam.", error: true);
        }
        catch (NotSupportedException)
        {
            ShowTransferStatus("O arquivo foi criado por uma versão mais recente do Float Frame Cam.", error: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowTransferStatus(fileError, error: true);
        }
        finally { TransferActions.IsEnabled = true; }
    }

    private void ShowTransferStatus(string text, bool error = false)
    {
        TransferStatus.Foreground = (Brush)FindResource(error ? "ErrorText" : "SettingsBlue");
        TransferStatus.Text = text;
    }
}
