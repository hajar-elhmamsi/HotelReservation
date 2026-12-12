using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using HotelReservation.Donnees;
using HotelReservation.Modeles;
using HotelReservation.Services;

namespace HotelReservation.Vues
{
    public partial class ChambresPage : UserControl
    {
        private ChambreDAL dal = new ChambreDAL();
        private ListePaginee liste = new ListePaginee(10);
        private int idSelectionne = 0;

        public ChambresPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                DataTable types = new TypeChambreDAL().GetAll();
                Affichage.RemplirCombo(cbFiltreType, types, "Libelle", "Id", true);
                Affichage.RemplirCombo(cbType, types, "Libelle", "Id", false);
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Chargement des types", ex);
            }
            dpDu.SelectedDate = DateTime.Today;
            dpAu.SelectedDate = DateTime.Today.AddDays(1);
            Charger();
        }

        // ---------- Liste ----------

        private void Charger()
        {
            try
            {
                txtTitre.Text = "Chambres (occupation aujourd'hui)";
                liste.Charger(dal.GetAll());
                AppliquerFiltre();
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Chargement des chambres", ex);
            }
        }

        private void Afficher()
        {
            dgListe.ItemsSource = liste.PageActuelle().DefaultView;
            txtPage.Text = liste.InfoPage();
        }

        private void AppliquerFiltre()
        {
            string filtre = ListePaginee.ConstruireFiltre(txtRecherche.Text, "Numero", "Type");
            int idType = Affichage.IdSelectionne(cbFiltreType);
            if (idType != 0)
                filtre = ListePaginee.Et(filtre, "IdType = " + idType);
            ComboBoxItem statut = cbFiltreStatut.SelectedItem as ComboBoxItem;
            if (statut != null && statut.Content.ToString() != "Tous")
                filtre = ListePaginee.Et(filtre, "Statut = '" + statut.Content + "'");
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
            Affichage.ExporterCsv(liste.LignesFiltrees(), "chambres");
        }

        private void dgListe_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            Affichage.ConfigurerColonne(e);
        }

        // ---------- Disponibilité ----------

        private void btnDisponibles_Click(object sender, RoutedEventArgs e)
        {
            int nbPersonnes;
            if (dpDu.SelectedDate == null || dpAu.SelectedDate == null)
            {
                Affichage.Avertir("Choisissez les deux dates.");
                return;
            }
            if (dpAu.SelectedDate.Value <= dpDu.SelectedDate.Value)
            {
                Affichage.Avertir("La date de fin doit être après la date de début.");
                return;
            }
            if (!Saisie.EstEntier(txtPersonnes.Text, out nbPersonnes) || nbPersonnes <= 0)
            {
                Affichage.Avertir("Le nombre de personnes doit être un entier positif.");
                return;
            }
            try
            {
                liste.Charger(dal.GetDisponibles(dpDu.SelectedDate.Value, dpAu.SelectedDate.Value, nbPersonnes, 0));
                txtTitre.Text = "Chambres libres du " + dpDu.SelectedDate.Value.ToString("dd/MM/yyyy") +
                                " au " + dpAu.SelectedDate.Value.ToString("dd/MM/yyyy");
                AppliquerFiltre();
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Disponibilité", ex);
            }
        }

        private void btnToutes_Click(object sender, RoutedEventArgs e)
        {
            Charger();
        }

        // ---------- Formulaire ----------

        private void dgListe_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            DataRowView row = dgListe.SelectedItem as DataRowView;
            if (row == null) return;

            idSelectionne = Convert.ToInt32(row["Id"]);
            txtNumero.Text = row["Numero"].ToString();
            txtEtage.Text = row["Etage"].ToString();
            Affichage.SelectionnerId(cbType, Convert.ToInt32(row["IdType"]));
            cbStatut.Text = row["Statut"].ToString();
        }

        private Chambre LireFormulaire()
        {
            int etage;
            if (Saisie.EstVide(txtNumero.Text, txtEtage.Text) || cbType.SelectedItem == null || cbStatut.SelectedItem == null)
            {
                Affichage.Avertir("Tous les champs sont obligatoires.");
                return null;
            }
            if (!Saisie.EstEntier(txtEtage.Text, out etage) || etage < 0)
            {
                Affichage.Avertir("L'étage doit être un nombre entier.");
                return null;
            }
            if (dal.NumeroExiste(txtNumero.Text.Trim(), idSelectionne))
            {
                Affichage.Avertir("Ce numéro de chambre existe déjà.");
                return null;
            }
            Chambre c = new Chambre();
            c.Id = idSelectionne;
            c.Numero = txtNumero.Text.Trim();
            c.Etage = etage;
            c.IdType = Affichage.IdSelectionne(cbType);
            c.Statut = cbStatut.Text;
            return c;
        }

        private void btnAjouter_Click(object sender, RoutedEventArgs e)
        {
            idSelectionne = 0;
            try
            {
                Chambre c = LireFormulaire();
                if (c == null) return;
                dal.Ajouter(c);
                Logger.Info("Chambre ajoutée : " + c.Numero);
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
                Affichage.Avertir("Sélectionnez d'abord une chambre dans la liste.");
                return;
            }
            try
            {
                Chambre c = LireFormulaire();
                if (c == null) return;
                dal.Modifier(c);
                Logger.Info("Chambre modifiée : " + c.Numero);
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
                Affichage.Avertir("Sélectionnez d'abord une chambre dans la liste.");
                return;
            }
            try
            {
                if (dal.AReservations(idSelectionne))
                {
                    Affichage.Avertir("Cette chambre a des réservations : mettez-la plutôt 'Hors service'.");
                    return;
                }
                if (!Affichage.Confirmer("Voulez-vous vraiment supprimer la chambre " + txtNumero.Text + " ?"))
                    return;
                dal.Supprimer(idSelectionne);
                Logger.Info("Chambre supprimée : Id " + idSelectionne);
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
            txtNumero.Text = "";
            txtEtage.Text = "";
            if (cbType.Items.Count > 0) cbType.SelectedIndex = 0;
            cbStatut.SelectedIndex = 0;
            dgListe.SelectedItem = null;
        }
    }
}
