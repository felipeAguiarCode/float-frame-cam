using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FloatFrameCam.Core.Camera;
using Microsoft.Win32;

namespace FloatFrameCam.App.Settings;

public partial class SettingsWindow
{
    private bool _importingLut;

    private async void ImportLut(object sender, RoutedEventArgs e)
    {
        if (_importingLut || !_model.CanImportLut || sender is not Button button)
            return;
        var dialog = new OpenFileDialog
        {
            Title = "Importar LUT 3D",
            Filter = "LUT 3D (.cube)|*.cube",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != true)
            return;

        _importingLut = true;
        button.SetCurrentValue(IsEnabledProperty, false);
        ShowLutStatus("");
        try
        {
            var lut = await Task.Run(() =>
            {
                using var file = File.OpenRead(dialog.FileName);
                if (file.Length > CubeLut.MaximumFileBytes)
                    throw new FormatException("The .cube file exceeds the size limit.");
                using var reader = new StreamReader(file);
                return CubeLut.Read(reader, Path.GetFileNameWithoutExtension(dialog.FileName));
            });
            if (IsLoaded)
            {
                if (_model.AddLut(lut))
                    ShowLutStatus($"“{lut.Name}” importado.");
                else
                    ShowLutStatus("A biblioteca está cheia. Remova um LUT importado para liberar espaço.", error: true);
            }
        }
        catch (NotSupportedException)
        {
            ShowLutStatus("Selecione um arquivo .cube com uma tabela 3D.", error: true);
        }
        catch (FormatException)
        {
            ShowLutStatus("Arquivo .cube inválido. O app aceita LUTs 3D de 2 a 65 pontos por eixo e arquivos de até 24 MB.", error: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowLutStatus("Não foi possível abrir o arquivo .cube.", error: true);
        }
        finally
        {
            _importingLut = false;
            button.SetCurrentValue(IsEnabledProperty, _model.CanImportLut);
        }
    }

    private void RemoveLut(object sender, RoutedEventArgs e)
    {
        if (!Confirm("Remover este LUT da biblioteca e das cenas que o usam?"))
            return;
        _model.RemoveLut();
        ShowLutStatus("LUT removido.");
    }

    private void ShowLutStatus(string text, bool error = false)
    {
        LutStatus.Foreground = (Brush)FindResource(error ? "ErrorText" : "SettingsBlue");
        LutStatus.Text = text;
    }
}
