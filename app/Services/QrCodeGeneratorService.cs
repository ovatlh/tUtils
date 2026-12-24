using QRCoder;
using QRCoder.Exceptions;

namespace app.Services;

/// <summary>Resultado al intentar generar la imagen de un código QR.</summary>
public enum QrCodeGenerationStatus
{
    Success,
    Empty,
    TooLong,
    Failed
}

/// <summary>
/// Genera códigos QR estáticos (sin caducidad ni enlaces externos) a partir de
/// texto libre y los devuelve como una imagen PNG en blanco y negro.
/// </summary>
public static class QrCodeGeneratorService
{
    public const int PixelsPerModule = 12;

    /// <summary>
    /// Codifica el texto tal cual en un código QR y devuelve los bytes de la
    /// imagen PNG. Primero usa corrección de errores M y, si el texto no cabe,
    /// reintenta con L para aprovechar la capacidad máxima del código QR.
    /// </summary>
    public static QrCodeGenerationStatus TryGeneratePng(string? text, out byte[] png)
    {
        png = Array.Empty<byte>();

        if (string.IsNullOrWhiteSpace(text))
            return QrCodeGenerationStatus.Empty;

        QRCodeData data;
        try
        {
            data = CreateData(text, QRCodeGenerator.ECCLevel.M);
        }
        catch (DataTooLongException)
        {
            try
            {
                data = CreateData(text, QRCodeGenerator.ECCLevel.L);
            }
            catch (DataTooLongException)
            {
                return QrCodeGenerationStatus.TooLong;
            }
            catch (Exception)
            {
                return QrCodeGenerationStatus.Failed;
            }
        }
        catch (Exception)
        {
            return QrCodeGenerationStatus.Failed;
        }

        try
        {
            using var generator = new PngByteQRCode(data);
            png = generator.GetGraphic(PixelsPerModule, drawQuietZones: true);
            return png.Length > 0
                ? QrCodeGenerationStatus.Success
                : QrCodeGenerationStatus.Failed;
        }
        catch (Exception)
        {
            png = Array.Empty<byte>();
            return QrCodeGenerationStatus.Failed;
        }
        finally
        {
            data.Dispose();
        }
    }

    private static QRCodeData CreateData(string text, QRCodeGenerator.ECCLevel level) =>
        QRCodeGenerator.GenerateQrCode(
            text,
            level,
            forceUtf8: true,
            utf8BOM: false,
            eciMode: QRCodeGenerator.EciMode.Utf8);
}
