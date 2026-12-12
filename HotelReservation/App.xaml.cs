using System.Windows;
using System.Windows.Threading;
using HotelReservation.Services;

namespace HotelReservation
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            Logger.Info("Démarrage de l'application");
            // Toute erreur non prévue est écrite dans le fichier log au lieu de fermer l'application
            DispatcherUnhandledException += App_DispatcherUnhandledException;
        }

        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            Logger.Erreur("Erreur non gérée", e.Exception);
            MessageBox.Show("Erreur : " + e.Exception.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        }

        protected override void OnExit(ExitEventArgs e)
        {
            Logger.Info("Fermeture de l'application");
            base.OnExit(e);
        }
    }
}
