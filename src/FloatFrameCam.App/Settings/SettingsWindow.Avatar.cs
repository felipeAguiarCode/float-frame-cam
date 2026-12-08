using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using FloatFrameCam.App.Avatar;
using FloatFrameCam.Core.Settings;
using Microsoft.Win32;

namespace FloatFrameCam.App.Settings;

public partial class SettingsWindow
{
    private CancellationTokenSource? _avatarImport;
    internal AvatarFileStore? AvatarFiles { get; set; }

    private async void ImportAvatarFiles(object sender, RoutedEventArgs e)
    {
        if (AvatarFiles is not { } files || _avatarImport is not null)
            return;
        var dialog = new OpenFileDialog
        {
            Title = "Adicionar imagens ao avatar",
            Filter = "Imagens PNG, JPEG e GIF|*.png;*.jpeg;*.jpg;*.gif",
            Multiselect = true
        };
        if (dialog.ShowDialog(this) != true)
            return;
        await ImportAvatarAsync(dialog.FileNames, files.ImportFileAsync, fromUrl: false);
    }

    private async void ImportAvatarUrl(object sender, RoutedEventArgs e)
    {
        if (AvatarFiles is not { } files)
            return;
        if (string.IsNullOrWhiteSpace(AvatarUrl.Text))
        {
            ShowAvatarStatus("Cole o endereço da imagem.", error: true);
            AvatarUrl.Focus();
            return;
        }
        await ImportAvatarAsync([AvatarUrl.Text], files.ImportUrlAsync, fromUrl: true);
    }

    private async Task ImportAvatarAsync(string[] sources, Func<string, CancellationToken, Task<AvatarImage>> import,
        bool fromUrl)
    {
        if (_avatarImport is not null)
            return;
        var freeSlots = _model.AvatarFreeSlots;
        if (freeSlots == 0)
        {
            ShowAvatarStatus("A coleção está cheia. Remova uma imagem antes de adicionar outra.", error: true);
            return;
        }

        using var request = new CancellationTokenSource();
        _avatarImport = request;
        AvatarImportActions.IsEnabled = false;
        ShowAvatarStatus(fromUrl ? "Baixando imagem…" : "Adicionando imagens…");
        var imported = new List<AvatarImage>();
        var failures = sources.Length - Math.Min(sources.Length, freeSlots);
        try
        {
            foreach (var source in sources.Take(freeSlots))
            {
                try { imported.Add(await import(source, request.Token)); }
                catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or
                    HttpRequestException or FormatException || ex is OperationCanceledException && !request.IsCancellationRequested)
                {
                    failures++;
                }
            }
            request.Token.ThrowIfCancellationRequested();
            if (!IsLoaded)
                return;
            _model.AddAvatarPhotos(imported);
            if (imported.Count > 0 && fromUrl)
                AvatarUrl.Clear();

            var status = (imported.Count, failures) switch
            {
                (0, _) => "Não foi possível adicionar a imagem. Use PNG, JPEG ou GIF de até 32 MiB. Para baixar, informe uma URL direta.",
                (1, 0) => "Imagem disponível na coleção.",
                (_, 0) => $"{imported.Count} imagens disponíveis na coleção.",
                _ => $"{imported.Count} imagens processadas. {failures} ficaram de fora por formato, tamanho ou limite da coleção."
            };
            if (failures == 0 && _model.SelectedAvatarMode.Value == AvatarMode.Camera)
                status += " Escolha Foto fixa ou Coleção aleatória em Fonte do player.";
            ShowAvatarStatus(status, error: failures > 0);
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        finally
        {
            _avatarImport = null;
            AvatarImportActions.IsEnabled = true;
        }
    }

    private void RemoveAvatarImage(object sender, RoutedEventArgs e)
    {
        _model.RemoveSelectedAvatarPhoto();
        ShowAvatarStatus("Imagem removida desta coleção.");
    }

    private void CommitAvatarInterval(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || sender is not TextBox input)
            return;
        SaveAvatarInterval(input);
        e.Handled = true;
    }

    private void CommitAvatarIntervalOnBlur(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is TextBox input)
            SaveAvatarInterval(input);
    }

    private static void SaveAvatarInterval(TextBox input)
    {
        var binding = input.GetBindingExpression(TextBox.TextProperty);
        binding?.UpdateSource();
        binding?.UpdateTarget();
    }

    private void ShowAvatarStatus(string text, bool error = false)
    {
        AvatarStatus.Text = text;
        AvatarStatus.Foreground = (Brush)FindResource(error ? "ErrorText" : "SettingsBlue");
    }
}
