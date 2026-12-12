using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using HotelReservation.Donnees;
using HotelReservation.Modeles;
using HotelReservation.Services;

namespace HotelReservation.Vues
{
    public partial class PaiementsPage : UserControl
    {
        private PaiementDAL dal = new PaiementDAL();
        private ListePaginee liste = new ListePaginee(10);
        private int idSelectionne = 0;

        public PaiementsPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            dpDate.SelectedDate = DateTime.Today;
            ChargerReservations();
            Charger();
        }

        // Liste déroulante : réservations non annulées
        private void ChargerReservations()
        {
            try
            {
                DataTable reservations = new ReservationDAL().GetAll();
                DataView vue = new DataView(reservations);
                vue.RowFilter = "Statut <> 'Annulée'";
                vue.Sort = "DateArrivee DESC";
                DataTable table = vue.ToTable();
                table.Columns.Add("Affichage", typeof(string));
                foreach (DataRow row in table.Rows)
                    row["Affichage"] = row["Code"] + " - " + row["Client"] + " - " + Convert.ToDecimal(row["Montant"]).ToString("0.00") + " DH";
                Affichage.RemplirCombo(cbReservation, table, "Affichage", "Id", false);
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Chargement des réservations", ex);
            }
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
                Affichage.Erreur("Chargement des paiements", ex);
            }
        }

        private void Afficher()
        {
            dgListe.ItemsSource = liste.PageActuelle().DefaultView;
            txtPage.Text = liste.InfoPage();

            // total des paiements de la liste filtrée
            decimal total = 0;
            foreach (DataRow row in liste.LignesFiltrees().Rows)
                total += Convert.ToDecimal(row["Montant"]);
            txtTotal.Text = "Total : " + total.ToString("0.00") + " DH";
        }

        private void AppliquerFiltre()
        {
            string filtre = ListePaginee.ConstruireFiltre(txtRecherche.Text, "Reservation", "Client");
            ComboBoxItem mode = cbFiltreMode.SelectedItem as ComboBoxItem;
            if (mode != null && mode.Content.ToString() != "Tous")
                filtre = ListePaginee.Et(filtre, "Mode = '" + mode.Content + "'");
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
            Affichage.ExporterCsv(liste.LignesFiltrees(), "paiements");
        }

        private void dgListe_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            Affichage.ConfigurerColonne(e);
        }

        // ---------- Formulaire ----------

        private void cbReservation_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            int idReservation = Affichage.IdSelectionne(cbReservation);
            if (idReservation == 0)
            {
                txtReste.Text = "";
                return;
            }
            try
            {
                txtReste.Text = "Reste à payer : " + dal.ResteAPayer(idReservation, idSelectionne).ToString("0.00") + " DH";
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Reste à payer", ex);
            }
        }

        private void dgListe_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            DataRowView row = dgListe.SelectedItem as DataRowView;
            if (row == null) return;

            idSelectionne = Convert.ToInt32(row["Id"]);
            Affichage.SelectionnerId(cbReservation, Convert.ToInt32(row["IdReservation"]));
            txtMontant.Text = Convert.ToDecimal(row["Montant"]).ToString("0.00");
            dpDate.SelectedDate = Convert.ToDateTime(row["DatePaiement"]);
            cbMode.Text = row["Mode"].ToString();
            cbReservation_SelectionChanged(null, null);   // recalcule le reste à payer
        }

        private Paiement LireFormulaire()
        {
            decimal montant;
            if (cbReservation.SelectedItem == null || dpDate.SelectedDate == null || Saisie.EstVide(txtMontant.Text))
            {
                Affichage.Avertir("Tous les champs sont obligatoires.");
                return null;
            }
            if (!Saisie.EstNombre(txtMontant.Text, out montant) || montant <= 0)
            {
                Affichage.Avertir("Le montant doit être un nombre positif.");
                return null;
            }
            int idReservation = Affichage.IdSelectionne(cbReservation);
            decimal reste = dal.ResteAPayer(idReservation, idSelectionne);
            if (montant > reste)
            {
                Affichage.Avertir("Le montant dépasse le reste à payer (" + reste.ToString("0.00") + " DH).");
                return null;
            }

            Paiement p = new Paiement();
            p.Id = idSelectionne;
            p.IdReservation = idReservation;
            p.Montant = montant;
            p.DatePaiement = dpDate.SelectedDate.Value;
            p.Mode = cbMode.Text;
            return p;
        }

        private void btnAjouter_Click(object sender, RoutedEventArgs e)
        {
            idSelectionne = 0;
            try
            {
                Paiement p = LireFormulaire();
                if (p == null) return;
                dal.Ajouter(p);
                Logger.Info("Paiement ajouté : " + p.Montant + " DH pour la réservation " + p.IdReservation);
                Vider();
                Charger();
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
                Affichage.Avertir("Sélectionnez d'abord un paiement dans la liste.");
                return;
            }
            try
            {
                Paiement p = LireFormulaire();
                if (p == null) return;
                dal.Modifier(p);
                Logger.Info("Paiement modifié : Id " + p.Id);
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
                Affichage.Avertir("Sélectionnez d'abord un paiement dans la liste.");
                return;
            }
            if (!Affichage.Confirmer("Voulez-vous vraiment supprimer ce paiement de " + txtMontant.Text + " DH ?"))
                return;
            try
            {
                dal.Supprimer(idSelectionne);
                Logger.Info("Paiement supprimé : Id " + idSelectionne);
                Vider();
                Charger();
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Suppression", ex);
            }
        }

        private void btnVider_Click(object sender, RoutedEventArgs e)
        {
            Vider();
        }

        private void Vider()
        {
            idSelectionne = 0;
            txtMontant.Text = "";
            dpDate.SelectedDate = DateTime.Today;
            cbMode.SelectedIndex = 0;
            dgListe.SelectedItem = null;
            cbReservation_SelectionChanged(null, null);
        }
    }
}
