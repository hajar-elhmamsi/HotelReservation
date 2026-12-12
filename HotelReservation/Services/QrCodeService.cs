using System.IO;
using System.Windows.Media.Imaging;
using QRCoder;

namespace HotelReservation.Services
{
    // Génération du QR Code avec la bibliothèque QRCoder (paquet NuGet).
    // Hors cours : demandé par l'énoncé du mini projet.
    public static class QrCodeService
    {
        // Renvoie l'image PNG du QR Code sous forme d'octets
        public static byte[] GenererPng(string texte)
        {
            QRCodeGenerator generateur = new QRCodeGenerator();
            QRCodeData donnees = generateur.CreateQrCode(texte, QRCodeGenerator.ECCLevel.Q);
            PngByteQRCode qrCode = new PngByteQRCode(donnees);
            return qrCode.GetGraphic(10);
        }

        // Convertit les octets PNG en image affichable dans un contrôle <Image> WPF
        public static BitmapImage VersImage(byte[] png)
        {
            BitmapImage image = new BitmapImage();
            using (MemoryStream flux = new MemoryStream(png))
            {
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = flux;
                image.EndInit();
            }
            return image;
        }
    }
}
