using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using HotelReservation.Donnees;
using HotelReservation.Modeles;
using HotelReservation.Services;

namespace HotelReservation.Vues
{
    // Front-office : le client cherche une chambre libre, réserve, reçoit l'email et édite son bon
    public partial class EspaceClientWindow : Window
    {
        private Client client;
        private ReservationDAL reservationDal = new ReservationDAL();
        private DataTable chambresLibres = new DataTable();
        private DateTime arriveeRecherche;
        private DateTime departRecherche;
        private int personnesRecherche;

        public EspaceClientWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            client = Session.ClientConnecte;
            txtBienvenue.Text = "Bienvenue " + client.NomComplet;
            dpArrivee.SelectedDate = DateTime.Today;
            dpDepart.SelectedDate = DateTime.Today.AddDays(1);
            ChargerMesReservations();
        }

        private void ChargerMesReservations()
        {
            try
            {
                dgMesReservations.ItemsSource = reservationDal.GetByClient(client.Id).DefaultView;
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Mes réservations", ex);
            }
        }

        private void dg_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            // colonnes inutiles pour le client
            if (e.PropertyName == "Image" || e.PropertyName == "Client" || e.PropertyName == "Email"
                || e.PropertyName == "Statut" && sender == dgChambres || e.PropertyName == "DateCreation")
            {
                e.Cancel = true;
                return;
            }
            Affichage.ConfigurerColonne(e);
        }

        // ---------- Recherche ----------

        private void btnRechercher_Click(object sender, RoutedEventArgs e)
        {
            int nb;
            if (dpArrivee.SelectedDate == null || dpDepart.SelectedDate == null)
            {
                Affichage.Avertir("Choisissez vos dates d'arrivée et de départ.");
                return;
            }
            if (dpArrivee.SelectedDate.Value < DateTime.Today)
            {
                Affichage.Avertir("La date d'arrivée ne peut pas être dans le passé.");
                return;
            }
            if (dpDepart.SelectedDate.Value <= dpArrivee.SelectedDate.Value)
            {
                Affichage.Avertir("La date de départ doit être après la date d'arrivée.");
                return;
            }
            if (!Saisie.EstEntier(txtPersonnes.Text, out nb) || nb <= 0)
            {
                Affichage.Avertir("Le nombre de personnes doit être un entier positif.");
                return;
            }

            try
            {
                arriveeRecherche = dpArrivee.SelectedDate.Value;
                departRecherche = dpDepart.SelectedDate.Value;
                personnesRecherche = nb;
                chambresLibres = new ChambreDAL().GetDisponibles(arriveeRecherche, departRecherche, nb, 0);
                AfficherChambres();
                if (chambresLibres.Rows.Count == 0)
                    MessageBox.Show("Désolé, aucune chambre n'est disponible pour ces dates.");
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Recherche", ex);
            }
        }

        private void AfficherChambres()
        {
            DataView vue = new DataView(chambresLibres);
            vue.Sort = rbPrixDesc.IsChecked == true ? "PrixNuit DESC" : "PrixNuit ASC";
            dgChambres.ItemsSource = vue;
            imgChambre.Source = null;
            txtDetail.Text = "";
            txtPrix.Text = "";
        }

        private void TriPrix_Checked(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;
            AfficherChambres();
        }

        private void dgChambres_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            DataRowView row = dgChambres.SelectedItem as DataRowView;
            if (row == null) return;

            Reservation r = new Reservation();
            r.DateArrivee = arriveeRecherche;
            r.DateDepart = departRecherche;
            r.CalculerMontant(Convert.ToDecimal(row["PrixNuit"]));

            imgChambre.Source = Affichage.ChargerImage(row["Image"].ToString());
            txtDetail.Text = "Chambre " + row["Numero"] + " - " + row["Type"] + "\n" + row["Description"] +
                             "\nCapacité : " + row["Capacite"] + " personne(s)";
            txtPrix.Text = r.NbNuits + " nuit(s) : " + r.Montant.ToString("0.00") + " DH";
        }

        // ---------- Réservation ----------

        private async void btnReserver_Click(object sender, RoutedEventArgs e)
        {
            DataRowView row = dgChambres.SelectedItem as DataRowView;
            if (row == null)
            {
                Affichage.Avertir("Recherchez puis sélectionnez une chambre dans la liste.");
                return;
            }

            Reservation r = new Reservation();
            r.Code = Reservation.GenererCode();
            r.IdClient = client.Id;
            r.IdChambre = Convert.ToInt32(row["Id"]);
            r.DateArrivee = arriveeRecherche;
            r.DateDepart = departRecherche;
            r.NbPersonnes = personnesRecherche;
            r.Statut = "En attente";   // la réception confirme ensuite dans le back-office
            r.CalculerMontant(Convert.ToDecimal(row["PrixNuit"]));

            if (!Affichage.Confirmer("Réserver la chambre " + row["Numero"] + " du " + r.DateArrivee.ToString("dd/MM/yyyy") +
                                     " au " + r.DateDepart.ToString("dd/MM/yyyy") + " pour " + r.Montant.ToString("0.00") + " DH ?"))
                return;

            try
            {
                // quelqu'un a pu réserver la chambre entre-temps : on vérifie encore
                if (!reservationDal.ChambreLibre(r.IdChambre, r.DateArrivee, r.DateDepart, 0))
                {
                    Affichage.Avertir("Cette chambre vient d'être réservée. Relancez la recherche.");
                    return;
                }
                int id = reservationDal.Ajouter(r);
                Logger.Info("Réservation en ligne " + r.Code + " par " + client.Email);
                ChargerMesReservations();
                chambresLibres = new DataTable();
                dgChambres.ItemsSource = null;

                // ouverture du bon, pendant que l'email part en arrière-plan
                System.Threading.Tasks.Task<bool> envoi = Notifications.EnvoyerConfirmationAsync(id);
                MessageBox.Show("Réservation " + r.Code + " enregistrée !\nUn email de confirmation vous est envoyé.",
                                "Réservation", MessageBoxButton.OK, MessageBoxImage.Information);
                OuvrirBon(id);
                await envoi;
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Réservation", ex);
            }
        }

        private int ReservationChoisie()
        {
            DataRowView row = dgMesReservations.SelectedItem as DataRowView;
            if (row == null)
            {
                Affichage.Avertir("Sélectionnez une de vos réservations.");
                return 0;
            }
            return Convert.ToInt32(row["Id"]);
        }

        private void OuvrirBon(int id)
        {
            BonReservationWindow bon = new BonReservationWindow(id);
            bon.Owner = this;
            bon.ShowDialog();
        }

        private void btnBon_Click(object sender, RoutedEventArgs e)
        {
            int id = ReservationChoisie();
            if (id != 0) OuvrirBon(id);
        }

        private async void btnEmail_Click(object sender, RoutedEventArgs e)
        {
            int id = ReservationChoisie();
            if (id == 0) return;
            Button bouton = (Button)sender;
            bouton.IsEnabled = false;
            bool envoye = await Notifications.EnvoyerConfirmationAsync(id);
            bouton.IsEnabled = true;
            MessageBox.Show(envoye ? "Email envoyé à " + client.Email : "L'email n'a pas pu être envoyé.");
        }

        private void btnAnnuler_Click(object sender, RoutedEventArgs e)
        {
            DataRowView row = dgMesReservations.SelectedItem as DataRowView;
            if (row == null)
            {
                Affichage.Avertir("Sélectionnez une de vos réservations.");
                return;
            }
            string statut = row["Statut"].ToString();
            if (statut == "Annulée" || statut == "Terminée" || Convert.ToDateTime(row["DateArrivee"]) <= DateTime.Today)
            {
                Affichage.Avertir("Cette réservation ne peut plus être annulée.");
                return;
            }
            if (!Affichage.Confirmer("Annuler la réservation " + row["Code"] + " ?")) return;
            try
            {
                reservationDal.ChangerStatut(Convert.ToInt32(row["Id"]), "Annulée");
                Logger.Info("Réservation annulée par le client : " + row["Code"]);
                ChargerMesReservations();
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Annulation", ex);
            }
        }

        private void btnDeconnexion_Click(object sender, RoutedEventArgs e)
        {
            Logger.Info("Déconnexion du client " + client.Email);
            Session.Deconnecter();
            new LoginWindow().Show();
            Close();
        }
    }
}
