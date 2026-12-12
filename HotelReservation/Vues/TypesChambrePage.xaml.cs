using System;
using System.Data;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using HotelReservation.Donnees;
using HotelReservation.Modeles;
using HotelReservation.Services;

namespace HotelReservation.Vues
{
    public partial class TypesChambrePage : UserControl
    {
        private TypeChambreDAL dal = new TypeChambreDAL();
        private ListePaginee liste = new ListePaginee(10);
        private int idSelectionne = 0;
        private string imageSelectionnee = "";   // nom du fichier dans le dossier Images

        public TypesChambrePage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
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
                Affichage.Erreur("Chargement des types", ex);
            }
        }

        private void Afficher()
        {
            dgListe.ItemsSource = liste.PageActuelle().DefaultView;
            txtPage.Text = liste.InfoPage();
        }

        private void AppliquerFiltre()
        {
            liste.Filtre = ListePaginee.ConstruireFiltre(txtRecherche.Text, "Libelle", "Description");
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
            Affichage.ExporterCsv(liste.LignesFiltrees(), "types_chambres");
        }

        private void dgListe_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            Affichage.ConfigurerColonne(e);
        }

        // ---------- Image ----------

        private void btnImage_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialogue = new OpenFileDialog();
            dialogue.Filter = "Images (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png";
            if (dialogue.ShowDialog() != true) return;

            try
            {
                // on copie l'image dans le dossier Images de l'application avec un nom unique
                string nom = DateTime.Now.ToString("yyyyMMddHHmmss") + Path.GetExtension(dialogue.FileName);
                File.Copy(dialogue.FileName, Path.Combine(Affichage.DossierImages, nom), true);
                imageSelectionnee = nom;
                imgApercu.Source = Affichage.ChargerImage(nom);
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Image", ex);
            }
        }

        private void btnRetirerImage_Click(object sender, RoutedEventArgs e)
        {
            imageSelectionnee = "";
            imgApercu.Source = null;
        }

        // ---------- Formulaire ----------

        private void dgListe_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            DataRowView row = dgListe.SelectedItem as DataRowView;
            if (row == null) return;

            idSelectionne = Convert.ToInt32(row["Id"]);
            txtLibelle.Text = row["Libelle"].ToString();
            txtDescription.Text = row["Description"].ToString();
            txtCapacite.Text = row["Capacite"].ToString();
            txtPrix.Text = Convert.ToDecimal(row["PrixNuit"]).ToString("0.00");
            imageSelectionnee = row["Image"].ToString();
            imgApercu.Source = Affichage.ChargerImage(imageSelectionnee);
        }

        private TypeChambre LireFormulaire()
        {
            int capacite;
            decimal prix;
            if (Saisie.EstVide(txtLibelle.Text, txtCapacite.Text, txtPrix.Text))
            {
                Affichage.Avertir("Les champs marqués * sont obligatoires.");
                return null;
            }
            if (!Saisie.EstEntier(txtCapacite.Text, out capacite) || capacite <= 0)
            {
                Affichage.Avertir("La capacité doit être un nombre entier positif.");
                return null;
            }
            if (!Saisie.EstNombre(txtPrix.Text, out prix) || prix <= 0)
            {
                Affichage.Avertir("Le prix doit être un nombre positif.");
                return null;
            }
            if (dal.LibelleExiste(txtLibelle.Text.Trim(), idSelectionne))
            {
                Affichage.Avertir("Ce libellé existe déjà.");
                return null;
            }

            TypeChambre t = new TypeChambre();
            t.Id = idSelectionne;
            t.Libelle = txtLibelle.Text.Trim();
            t.Description = txtDescription.Text.Trim();
            t.Capacite = capacite;
            t.PrixNuit = prix;
            t.Image = imageSelectionnee == "" ? null : imageSelectionnee;
            return t;
        }

        private void btnAjouter_Click(object sender, RoutedEventArgs e)
        {
            idSelectionne = 0;
            try
            {
                TypeChambre t = LireFormulaire();
                if (t == null) return;
                dal.Ajouter(t);
                Logger.Info("Type de chambre ajouté : " + t.Libelle);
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
                Affichage.Avertir("Sélectionnez d'abord un type dans la liste.");
                return;
            }
            try
            {
                TypeChambre t = LireFormulaire();
                if (t == null) return;
                dal.Modifier(t);
                Logger.Info("Type de chambre modifié : " + t.Libelle);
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
                Affichage.Avertir("Sélectionnez d'abord un type dans la liste.");
                return;
            }
            try
            {
                if (dal.AChambres(idSelectionne))
                {
                    Affichage.Avertir("Des chambres utilisent ce type : modifiez-les ou supprimez-les d'abord.");
                    return;
                }
                if (!Affichage.Confirmer("Voulez-vous vraiment supprimer le type " + txtLibelle.Text + " ?"))
                    return;
                dal.Supprimer(idSelectionne);
                Logger.Info("Type de chambre supprimé : Id " + idSelectionne);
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
            imageSelectionnee = "";
            txtLibelle.Text = "";
            txtDescription.Text = "";
            txtCapacite.Text = "";
            txtPrix.Text = "";
            imgApercu.Source = null;
            dgListe.SelectedItem = null;
        }
    }
}
