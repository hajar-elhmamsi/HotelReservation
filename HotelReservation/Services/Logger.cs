using System;
using System.IO;

namespace HotelReservation.Services
{
    // Fichiers logs : une ligne par événement dans Logs/journal_AAAAMMJJ.log
    // (dossier créé à côté du .exe : bin\Debug\net8.0-windows\Logs)
    public static class Logger
    {
        private static readonly object verrou = new object();

        public static void Info(string message)
        {
            Ecrire("INFO", message);
        }

        public static void Erreur(string message, Exception ex)
        {
            Ecrire("ERREUR", message + " : " + ex.Message);
        }

        private static void Ecrire(string niveau, string message)
        {
            try
            {
                string dossier = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
                Directory.CreateDirectory(dossier);
                string fichier = Path.Combine(dossier, "journal_" + DateTime.Now.ToString("yyyyMMdd") + ".log");
                string ligne = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + niveau + "] " + message + Environment.NewLine;
                // lock : l'envoi d'email asynchrone peut écrire en même temps que l'interface
                lock (verrou)
                {
                    File.AppendAllText(fichier, ligne);
                }
            }
            catch
            {
                // on ne bloque jamais l'application à cause du journal
            }
        }
    }
}
