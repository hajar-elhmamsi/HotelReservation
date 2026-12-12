using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HotelReservation.Donnees;
using HotelReservation.Modeles;
using HotelReservation.Services;
using HotelReservation.Vues;

namespace HotelReservation
{
    // Fenêtre principale du back-office : menu à gauche, page choisie à droite (tableau de bord par défaut)
    public partial class MainWindow : Window
    {
        private Button boutonActif;   // bouton du menu de la page affichée

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            Utilisateur u = Session.UtilisateurConnecte;
            txtUtilisateur.Text = "Connecté : " + u.NomComplet + "\nRôle : " + u.Role;
            // Seul l'administrateur gère les employés
            btnEmployes.IsEnabled = u.EstAdmin;
            MarquerMenuActif(btnTableauBord);
            ChargerTableauBord();
        }

        private void ChargerTableauBord()
        {
            try
            {
                TableauBordDAL dal = new TableauBordDAL();
                int nbChambres = dal.NbChambres();
                int nbOccupees = dal.NbChambresOccupees();

                txtNbClients.Text = dal.NbClients().ToString();
                txtOccupation.Text = nbOccupees + " / " + nbChambres;
                txtTaux.Text = (nbChambres == 0 ? 0 : nbOccupees * 100 / nbChambres) + " %";
                txtReservations.Text = dal.NbReservationsActives().ToString();
                txtRevenu.Text = dal.RevenuDuMois().ToString("0.00");

                lstAlertes.ItemsSource = dal.Alertes();
                dgMouvements.ItemsSource = dal.MouvementsDuJour().DefaultView;
                dgStatistiques.ItemsSource = dal.StatistiquesParType().DefaultView;
            }
            catch (Exception ex)
            {
                Logger.Erreur("Tableau de bord", ex);
                MessageBox.Show("Erreur : " + ex.Message);
            }
        }

        // Affiche une page de gestion (UserControl) dans la zone de droite, à la place du tableau de bord.
        // Tout reste dans la même fenêtre : on remplace seulement le contenu du ContentControl.
        private void Afficher(UserControl page, object boutonClique)
        {
            pageTableauBord.Visibility = Visibility.Collapsed;
            zonePage.Content = page;
            zonePage.Visibility = Visibility.Visible;
            MarquerMenuActif(boutonClique as Button);
        }

        // Le bouton du menu de la page affichée reste en surbrillance
        private void MarquerMenuActif(Button bouton)
        {
            if (boutonActif != null)
                boutonActif.ClearValue(Button.BackgroundProperty);
            boutonActif = bouton;
            if (boutonActif != null)
                boutonActif.Background = (Brush)FindResource("BleuNuitClair");
        }

        private void btnTableauBord_Click(object sender, RoutedEventArgs e)
        {
            zonePage.Content = null;
            zonePage.Visibility = Visibility.Collapsed;
            pageTableauBord.Visibility = Visibility.Visible;
            MarquerMenuActif(btnTableauBord);
            ChargerTableauBord();   // les chiffres sont recalculés à chaque retour sur le tableau de bord
        }

        private void btnEmployes_Click(object sender, RoutedEventArgs e) { Afficher(new EmployesPage(), sender); }
        private void btnClients_Click(object sender, RoutedEventArgs e) { Afficher(new ClientsPage(), sender); }
        private void btnTypes_Click(object sender, RoutedEventArgs e) { Afficher(new TypesChambrePage(), sender); }
        private void btnChambres_Click(object sender, RoutedEventArgs e) { Afficher(new ChambresPage(), sender); }
        private void btnReservations_Click(object sender, RoutedEventArgs e) { Afficher(new ReservationsPage(), sender); }
        private void btnPaiements_Click(object sender, RoutedEventArgs e) { Afficher(new PaiementsPage(), sender); }

        private void btnLogs_Click(object sender, RoutedEventArgs e)
        {
            string dossier = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            Directory.CreateDirectory(dossier);
            Process.Start("explorer.exe", dossier);
        }

        private void btnDeconnexion_Click(object sender, RoutedEventArgs e)
        {
            Logger.Info("Déconnexion de " + Session.UtilisateurConnecte);
            Session.Deconnecter();
            new LoginWindow().Show();
            Close();
        }
    }
}
