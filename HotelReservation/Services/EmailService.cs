using System;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

namespace HotelReservation.Services
{
    // Envoi d'email ASYNCHRONE (async / await) : l'interface ne se bloque pas pendant l'envoi.
    // Hors cours : demandé par l'énoncé. Classes intégrées à .NET (System.Net.Mail), aucun paquet.
    public static class EmailService
    {
        // ====== A CONFIGURER ======
        // Exemple Gmail : activer la validation en 2 étapes puis créer un "mot de passe d'application".
        public static string ServeurSmtp = "smtp.gmail.com";
        public static int Port = 587;
        public static string Expediteur = "";        // ex : "monhotel@gmail.com"
        public static string MotDePasse = "";        // mot de passe d'application
        // ==========================

        public static bool EstConfigure
        {
            get { return Expediteur != "" && MotDePasse != ""; }
        }

        public static async Task<bool> EnvoyerAsync(string destinataire, string sujet, string corpsHtml,
                                                    byte[] qrCodePng = null)
        {
            if (!EstConfigure)
            {
                Logger.Info("Email NON envoyé à " + destinataire + " (SMTP non configuré dans EmailService.cs)");
                return false;
            }

            try
            {
                using (MailMessage message = new MailMessage(Expediteur, destinataire, sujet, corpsHtml))
                using (SmtpClient smtp = new SmtpClient(ServeurSmtp, Port))
                {
                    message.IsBodyHtml = true;
                    if (qrCodePng != null)
                    {
                        message.Attachments.Add(new Attachment(new MemoryStream(qrCodePng), "qrcode.png", "image/png"));
                    }
                    smtp.EnableSsl = true;
                    smtp.Credentials = new NetworkCredential(Expediteur, MotDePasse);

                    await smtp.SendMailAsync(message);
                }
                Logger.Info("Email envoyé à " + destinataire + " : " + sujet);
                return true;
            }
            catch (Exception ex)
            {
                Logger.Erreur("Echec de l'envoi d'email à " + destinataire, ex);
                return false;
            }
        }
    }
}
