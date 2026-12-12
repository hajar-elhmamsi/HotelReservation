using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using HotelReservation.Donnees;
using HotelReservation.Modeles;
using HotelReservation.Services;

namespace HotelReservation.Vues
{
    public partial class ReservationsPage : UserControl
    {
        private ReservationDAL dal = new ReservationDAL();
        private ChambreDAL chambreDal = new ChambreDAL();
        private ListePaginee liste = new ListePaginee(10);
        private int idSelectionne = 0;
        private string codeSelectionne = "";
        private DataTable chambresLibres = new DataTable();   // résultat de la dernière recherche de chambres

        public ReservationsPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // liste déroulante des clients : on affiche "Nom Prénom (email)"
                DataTable clients = new ClientDAL().GetAll();
                clients.Columns.Add("Affichage", typeof(string));
                foreach (DataRow row in clients.Rows)
                    row["Affichage"] = row["Nom"] + " " + row["Prenom"] + " (" + row["Email"] + ")";
                Affichage.RemplirCombo(cbClient, clients, "Affichage", "Id", false);
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Chargement des clients", ex);
            }
            dpArrivee.SelectedDate = DateTime.Today;
            dpDepart.SelectedDate = DateTime.Today.AddDays(1);
            Charger();
        }

        // ---------- Liste ----------

        private void Charger()
        {
            try
            {
                liste.Charger(dal.GetAll());
                AppliquerFiltre();
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Chargement des réservations", ex);
            }
        }

        private void Afficher()
        {
            dgListe.ItemsSource = liste.PageActuelle().DefaultView;
            txtPage.Text = liste.InfoPage();
        }

        private void AppliquerFiltre()
        {
            string filtre = ListePaginee.ConstruireFiltre(txtRecherche.Text, "Code", "Client", "Chambre", "Type");
            ComboBoxItem statut = cbFiltreStatut.SelectedItem as ComboBoxItem;
            if (statut != null && statut.Content.ToString() != "Tous")
                filtre = ListePaginee.Et(filtre, "Statut = '" + statut.Content + "'");
            // dans RowFilter, une date s'écrit #MM/dd/yyyy#
            if (dpFiltreDu.SelectedDate != null)
                filtre = ListePaginee.Et(filtre, "DateArrivee >= #" + dpFiltreDu.SelectedDate.Value.ToString("MM/dd/yyyy", System.Globalization.CultureInfo.InvariantCulture) + "#");
            if (dpFiltreAu.SelectedDate != null)
                filtre = ListePaginee.Et(filtre, "DateArrivee <= #" + dpFiltreAu.SelectedDate.Value.ToString("MM/dd/yyyy", System.Globalization.CultureInfo.InvariantCulture) + "#");
            liste.Filtre = filtre;
            liste.PremierePage();
            Afficher();
        }

        private void Filtre_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;
            AppliquerFiltre();
        }

        private void btnTrier_Click(object sender, RoutedEventArgs e)
        {
            ComboBoxItem item = cbTri.SelectedItem as ComboBoxItem;
            if (item == null) return;
            liste.Tri = item.Tag + (rbDesc.IsChecked == true ? " DESC" : " ASC");
            Afficher();
        }

        private void btnPrecedent_Click(object sender, RoutedEventArgs e)
        {
            liste.PagePrecedente();
            Afficher();
        }

        private void btnSuivant_Click(object sender, RoutedEventArgs e)
        {
            liste.PageSuivante();
            Afficher();
        }

        private void btnExporter_Click(object sender, RoutedEventArgs e)
        {
            Affichage.ExporterCsv(liste.LignesFiltrees(), "reservations");
        }

        private void dgListe_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            Affichage.ConfigurerColonne(e);
        }

        // ---------- Recherche de chambres libres et calcul du montant ----------

        private bool LireDates(out DateTime arrivee, out DateTime depart, out int nbPersonnes)
        {
            arrivee = DateTime.Today;
            depart = DateTime.Today;
            nbPersonnes = 0;
            if (dpArrivee.SelectedDate == null || dpDepart.SelectedDate == null)
            {
                Affichage.Avertir("Choisissez les dates d'arrivée et de départ.");
                return false;
            }
            arrivee = dpArrivee.SelectedDate.Value;
            depart = dpDepart.SelectedDate.Value;
            if (depart <= arrivee)
            {
                Affichage.Avertir("La date de départ doit être après la date d'arrivée.");
                return false;
            }
            if (!Saisie.EstEntier(txtPersonnes.Text, out nbPersonnes) || nbPersonnes <= 0)
            {
                Affichage.Avertir("Le nombre de personnes doit être un entier positif.");
                return false;
            }
            return true;
        }

        private void ChercherChambres()
        {
            DateTime arrivee, depart;
            int nbPersonnes;
            if (!LireDates(out arrivee, out depart, out nbPersonnes)) return;

            // idSelectionne : en modification, la chambre déjà réservée reste proposée
            chambresLibres = chambreDal.GetDisponibles(arrivee, depart, nbPersonnes, idSelectionne);
            chambresLibres.Columns.Add("Affichage", typeof(string));
            foreach (DataRow row in chambresLibres.Rows)
                row["Affichage"] = row["Numero"] + " - " + row["Type"] + " (" + row["Capacite"] + " pers.) - " +
                                   Convert.ToDecimal(row["PrixNuit"]).ToString("0.00") + " DH/nuit";
            Affichage.RemplirCombo(cbChambre, chambresLibres, "Affichage", "Id", false);

            if (chambresLibres.Rows.Count == 0)
                Affichage.Avertir("Aucune chambre libre pour ces dates et ce nombre de personnes.");
        }

        private void btnChercherChambres_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ChercherChambres();
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Recherche de chambres", ex);
            }
        }

        // Prix d'une nuit de la chambre choisie dans la liste déroulante
        private decimal PrixChambreChoisie()
        {
            int idChambre = Affichage.IdSelectionne(cbChambre);
            foreach (DataRow row in chambresLibres.Rows)
            {
                if (Convert.ToInt32(row["Id"]) == idChambre)
                    return Convert.ToDecimal(row["PrixNuit"]);
            }
            return 0;
        }

        private void cbChambre_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cbChambre.SelectedItem == null || dpArrivee.SelectedDate == null || dpDepart.SelectedDate == null)
            {
                txtMontant.Text = "Montant : -";
                return;
            }
            Reservation r = new Reservation();
            r.DateArrivee = dpArrivee.SelectedDate.Value;
            r.DateDepart = dpDepart.SelectedDate.Value;
            r.CalculerMontant(PrixChambreChoisie());
            txtMontant.Text = "Montant : " + r.NbNuits + " nuit(s) = " + r.Montant.ToString("0.00") + " DH";
        }

        // ---------- Formulaire ----------

        private void dgListe_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            DataRowView row = dgListe.SelectedItem as DataRowView;
            if (row == null) return;

            idSelectionne = Convert.ToInt32(row["Id"]);
            codeSelectionne = row["Code"].ToString();
            Affichage.SelectionnerId(cbClient, Convert.ToInt32(row["IdClient"]));
            dpArrivee.SelectedDate = Convert.ToDateTime(row["DateArrivee"]);
            dpDepart.SelectedDate = Convert.ToDateTime(row["DateDepart"]);
            txtPersonnes.Text = row["NbPersonnes"].ToString();
            cbStatut.Text = row["Statut"].ToString();
            try
            {
                ChercherChambres();
                Affichage.SelectionnerId(cbChambre, Convert.ToInt32(row["IdChambre"]));
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Recherche de chambres", ex);
            }
        }

        private Reservation LireFormulaire()
        {
            DateTime arrivee, depart;
            int nbPersonnes;
            if (cbClient.SelectedItem == null)
            {
                Affichage.Avertir("Choisissez un client.");
                return null;
            }
            if (!LireDates(out arrivee, out depart, out nbPersonnes)) return null;
            if (cbChambre.SelectedItem == null)
            {
                Affichage.Avertir("Cliquez sur 'Chercher les chambres libres' puis choisissez une chambre.");
                return null;
            }

            Reservation r = new Reservation();
            r.Id = idSelectionne;
            r.IdClient = Affichage.IdSelectionne(cbClient);
            r.IdChambre = Affichage.IdSelectionne(cbChambre);
            r.DateArrivee = arrivee;
            r.DateDepart = depart;
            r.NbPersonnes = nbPersonnes;
            r.Statut = cbStatut.Text;
            r.CalculerMontant(PrixChambreChoisie());

            // les dates ont pu changer depuis la recherche : on revérifie la disponibilité
            if (r.Statut != "Annulée" && !dal.ChambreLibre(r.IdChambre, arrivee, depart, idSelectionne))
            {
                Affichage.Avertir("Cette chambre n'est plus libre pour ces dates. Relancez la recherche.");
                return null;
            }
            return r;
        }

        private async void btnAjouter_Click(object sender, RoutedEventArgs e)
        {
            idSelectionne = 0;
            try
            {
                Reservation r = LireFormulaire();
                if (r == null) return;
                r.Code = Reservation.GenererCode();
                int id = dal.Ajouter(r);
                Logger.Info("Réservation ajoutée : " + r.Code);
                Vider();
                Charger();

                // email de confirmation envoyé en arrière-plan (asynchrone)
                if (Affichage.Confirmer("Réservation " + r.Code + " enregistrée.\nEnvoyer l'email de confirmation au client ?"))
                {
                    bool envoye = await Notifications.EnvoyerConfirmationAsync(id);
                    MessageBox.Show(envoye ? "Email envoyé." : "Email non envoyé (voir le fichier log / configuration SMTP).");
                }
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Ajout", ex);
            }
        }

        private void btnModifier_Click(object sender, RoutedEventArgs e)
        {
            if (idSelectionne == 0)
            {
                Affichage.Avertir("Sélectionnez d'abord une réservation dans la liste.");
                return;
            }
            try
            {
                Reservation r = LireFormulaire();
                if (r == null) return;
                dal.Modifier(r);
                Logger.Info("Réservation modifiée : " + codeSelectionne + " (statut " + r.Statut + ")");
                Vider();
                Charger();
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Modification", ex);
            }
        }

        private void btnSupprimer_Click(object sender, RoutedEventArgs e)
        {
            if (idSelectionne == 0)
            {
                Affichage.Avertir("Sélectionnez d'abord une réservation dans la liste.");
                return;
            }
            if (!Affichage.Confirmer("Supprimer la réservation " + codeSelectionne + " et ses paiements ?\n(Pour garder l'historique, mettez plutôt le statut 'Annulée'.)"))
                return;
            try
            {
                dal.Supprimer(idSelectionne);
                Logger.Info("Réservation supprimée : " + codeSelectionne);
                Vider();
                Charger();
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Suppression", ex);
            }
        }

        private void btnBon_Click(object sender, RoutedEventArgs e)
        {
            if (idSelectionne == 0)
            {
                Affichage.Avertir("Sélectionnez d'abord une réservation dans la liste.");
                return;
            }
            BonReservationWindow bon = new BonReservationWindow(idSelectionne);
            bon.Owner = Window.GetWindow(this);
            bon.ShowDialog();
        }

        private async void btnEmail_Click(object sender, RoutedEventArgs e)
        {
            if (idSelectionne == 0)
            {
                Affichage.Avertir("Sélectionnez d'abord une réservation dans la liste.");
                return;
            }
            Button bouton = (Button)sender;
            bouton.IsEnabled = false;   // évite un double clic pendant l'envoi
            bool envoye = await Notifications.EnvoyerConfirmationAsync(idSelectionne);
            bouton.IsEnabled = true;
            MessageBox.Show(envoye ? "Email envoyé." : "Email non envoyé (voir le fichier log / configuration SMTP).");
        }

        private void btnVider_Click(object sender, RoutedEventArgs e)
        {
            Vider();
        }

        private void Vider()
        {
            idSelectionne = 0;
            codeSelectionne = "";
            dpArrivee.SelectedDate = DateTime.Today;
            dpDepart.SelectedDate = DateTime.Today.AddDays(1);
            txtPersonnes.Text = "1";
            cbChambre.Items.Clear();
            chambresLibres = new DataTable();
            cbStatut.SelectedIndex = 0;
            txtMontant.Text = "Montant : -";
            dgListe.SelectedItem = null;
        }
    }
}
