using app.Services;
using CommunityToolkit.Maui.Storage;

namespace app.Views;

/// <summary>
/// Generador de códigos QR estáticos: el usuario escribe un texto libre y,
/// al pulsar generar, se muestra la imagen del código QR. Esa imagen se puede
/// guardar como PNG eligiendo ubicación y nombre mediante el selector del sistema.
/// </summary>
public partial class QrCodePage : ContentPage
{
    private byte[]? _qrPng;
    private bool _saving;

    public QrCodePage()
    {
        InitializeComponent();
        BindingContext = AppServices.Loc;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        HideError();
    }

    // ---------------------------------------------------------------- entrada

    private void OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        // El QR visible debe corresponder siempre al texto actual.
        ClearQr();
        HideError();
    }

    private void OnGenerateClicked(object? sender, EventArgs e)
    {
        LocalizationService loc = AppServices.Loc;
        string text = TextEditor.Text ?? string.Empty;

        QrCodeGenerationStatus status =
            QrCodeGeneratorService.TryGeneratePng(text, out byte[] png);

        switch (status)
        {
            case QrCodeGenerationStatus.Success:
                break;

            case QrCodeGenerationStatus.Empty:
                ClearQr();
                ShowError(loc["QrCode_Empty"]);
                return;

            case QrCodeGenerationStatus.TooLong:
                ClearQr();
                ShowError(loc["QrCode_TooLong"]);
                return;

            default:
                ClearQr();
                ShowError(loc["QrCode_Error"]);
                return;
        }

        HideError();
        _qrPng = png;
        QrImage.Source = ImageSource.FromStream(() => new MemoryStream(png, writable: false));
        ResultCard.IsVisible = true;
        UpdateSaveEnabled();
        TextEditor.Unfocus();
    }

    // ------------------------------------------------------------------ guardar

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (_saving || _qrPng is null)
            return;

        LocalizationService loc = AppServices.Loc;
        _saving = true;
        UpdateSaveEnabled();

        try
        {
            await using var stream = new MemoryStream(_qrPng, writable: false);
            string fileName = $"tutils-qr-{DateTime.Now:yyyyMMdd-HHmmss}.png";

            FileSaverResult result = await FileSaver.Default.SaveAsync(
                fileName,
                stream,
                CancellationToken.None);

            if (!result.IsSuccessful)
            {
                if (result.Exception is not null and not OperationCanceledException)
                {
                    await DisplayAlertAsync(
                        loc["QrCode_SaveErrorTitle"],
                        loc["QrCode_SaveError"],
                        loc["Common_Accept"]);
                }

                return;
            }

            await DisplayAlertAsync(
                loc["QrCode_SaveSuccessTitle"],
                loc["QrCode_SaveSuccess"],
                loc["Common_Accept"]);
        }
        catch (Exception)
        {
            await DisplayAlertAsync(
                loc["QrCode_SaveErrorTitle"],
                loc["QrCode_SaveError"],
                loc["Common_Accept"]);
        }
        finally
        {
            _saving = false;
            UpdateSaveEnabled();
        }
    }

    // ------------------------------------------------------------------ estado

    private void ClearQr()
    {
        _qrPng = null;
        QrImage.Source = null;
        ResultCard.IsVisible = false;
        UpdateSaveEnabled();
    }

    private void UpdateSaveEnabled() =>
        SaveBtn.IsEnabled = !_saving && _qrPng is not null;

    private void HideError()
    {
        if (ErrorLbl is not null)
            ErrorLbl.IsVisible = false;
    }

    private void ShowError(string message)
    {
        ErrorLbl.Text = message;
        ErrorLbl.IsVisible = true;
    }

    private async void OnSettingsClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(SettingsPage));
}
