using QRCoder;

namespace Billetterie.Web.Services;

public interface IQrCodeService
{
    /// <summary>Image PNG du QR code contenant le texte donné.</summary>
    byte[] GenererPng(string contenu, int pixelsParModule = 10);
}

public class QrCodeService : IQrCodeService
{
    public byte[] GenererPng(string contenu, int pixelsParModule = 10)
    {
        using var generateur = new QRCodeGenerator();
        using var donnees = generateur.CreateQrCode(contenu, QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(donnees);
        return png.GetGraphic(pixelsParModule);
    }
}
