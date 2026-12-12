using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using HotelReservation.Donnees;
using HotelReservation.Modeles;
using HotelReservation.Services;

namespace HotelReservation.Vues
{
    public partial class ClientsPage : UserControl
    {
        private ClientDAL dal = new ClientDAL();
        private ListePaginee liste = new ListePaginee(10);
        private int idSelectionne = 0;

        public ClientsPage()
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
                Affichage.Erreur("Chargement des clients", ex);
            }
        }

        private void Afficher()
        {
            dgListe.ItemsSource = liste.PageActuelle().DefaultView;
            txtPage.Text = liste.InfoPage();
        }

        private void AppliquerFiltre()
        {
            string filtre = ListePaginee.ConstruireFiltre(txtRecherche.Text, "Nom", "Prenom", "Email", "Telephone", "CIN");
            ComboBoxItem compte = cbFiltreCompte.SelectedItem as ComboBoxItem;
            if (compte != null && compte.Content.ToString() != "Tous")
                filtre = ListePaginee.Et(filtre, "CompteEnLigne = '" + compte.Content + "'");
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
            Affichage.ExporterCsv(liste.LignesFiltrees(), "clients");
        }

        // Importation de clients depuis un fichier CSV
        private void btnImporter_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialogue = new OpenFileDialog();
            dialogue.Filter = "Fichier CSV (*.csv)|*.csv";
            if (dialogue.ShowDialog() != true) return;

            int ajoutes = 0, ignores = 0;
            try
            {
                // On repère les colonnes grâce à la ligne d'en-tête : un fichier exporté depuis l'application
                // (Id;Nom;Prenom;Email;Telephone;CIN;CompteEnLigne) peut donc être réimporté directement.
                // Sans en-tête reconnu, l'ordre attendu est : Nom;Prenom;Email;Telephone;CIN
                string[] entete = CsvService.LireEntete(dialogue.FileName);
                int iNom = Colonne(entete, "Nom", 0);
                int iPrenom = Colonne(entete, "Prenom", 1);
                int iEmail = Colonne(entete, "Email", 2);
                int iTelephone = Colonne(entete, "Telephone", 3);
                int iCin = Colonne(entete, "CIN", 4);

                List<string[]> lignes = CsvService.Lire(dialogue.FileName);
                foreach (string[] l in lignes)
                {
                    string nom = Valeur(l, iNom);
                    string prenom = Valeur(l, iPrenom);
                    string email = Valeur(l, iEmail);
                    // il faut au moins Nom, Prénom et un Email valide qui n'existe pas encore
                    if (Saisie.EstVide(nom, prenom, email) || !Saisie.EmailValide(email) || dal.EmailExiste(email, 0))
                    {
                        ignores++;
                        continue;
                    }
                    dal.Ajouter(new Client(nom, prenom, email, Valeur(l, iTelephone), Valeur(l, iCin)));
                    ajoutes++;
                }
                Logger.Info("Import CSV clients : " + ajoutes + " ajoutés, " + ignores + " ignorés");
                MessageBox.Show(ajoutes + " client(s) importé(s), " + ignores + " ligne(s) ignorée(s).", "Import",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                Charger();
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Import CSV", ex);
            }
        }

        // Position d'une colonne dans l'en-tête du CSV (ou position par défaut si elle n'y est pas)
        private static int Colonne(string[] entete, string nom, int parDefaut)
        {
            int index = -1;
            bool enteteReconnu = false;
            for (int i = 0; i < entete.Length; i++)
            {
                string colonne = entete[i].Trim();
                if (colonne == "Email") enteteReconnu = true;
                if (colonne == nom) index = i;
            }
            if (!enteteReconnu) return parDefaut;   // pas d'en-tête reconnu : ordre par défaut
            return index;
        }

        // Valeur d'une case de la ligne ("" si la colonne n'existe pas)
        private static string Valeur(string[] ligne, int index)
        {
            if (index < 0 || index >= ligne.Length) return "";
            return ligne[index].Trim();
        }

        private void dgListe_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            Affichage.ConfigurerColonne(e);
        }

        // ---------- Formulaire ----------

        private void dgListe_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            DataRowView row = dgListe.SelectedItem as DataRowView;
            if (row == null) return;

            idSelectionne = Convert.ToInt32(row["Id"]);
            txtNom.Text = row["Nom"].ToString();
            txtPrenom.Text = row["Prenom"].ToString();
            txtEmail.Text = row["Email"].ToString();
            txtTelephone.Text = row["Telephone"].ToString();
            txtCin.Text = row["CIN"].ToString();
        }

        private Client LireFormulaire()
        {
            if (Saisie.EstVide(txtNom.Text, txtPrenom.Text, txtEmail.Text))
            {
                Affichage.Avertir("Les champs marqués * sont obligatoires.");
                return null;
            }
            if (!Saisie.EmailValide(txtEmail.Text.Trim()))
            {
                Affichage.Avertir("L'email n'est pas valide.");
                return null;
            }
            if (dal.EmailExiste(txtEmail.Text.Trim(), idSelectionne))
            {
                Affichage.Avertir("Un client avec cet email existe déjà.");
                return null;
            }
            Client c = new Client(txtNom.Text.Trim(), txtPrenom.Text.Trim(), txtEmail.Text.Trim(),
                                  txtTelephone.Text.Trim(), txtCin.Text.Trim());
            c.Id = idSelectionne;
            return c;
        }

        private void btnAjouter_Click(object sender, RoutedEventArgs e)
        {
            idSelectionne = 0;
            try
            {
                Client c = LireFormulaire();
                if (c == null) return;
                dal.Ajouter(c);
                Logger.Info("Client ajouté : " + c.Email);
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
                Affichage.Avertir("Sélectionnez d'abord un client dans la liste.");
                return;
            }
            try
            {
                Client c = LireFormulaire();
                if (c == null) return;
                dal.Modifier(c);
                Logger.Info("Client modifié : " + c.Email);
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
                Affichage.Avertir("Sélectionnez d'abord un client dans la liste.");
                return;
            }
            try
            {
                if (dal.AReservations(idSelectionne))
                {
                    Affichage.Avertir("Ce client a des réservations : supprimez-les d'abord.");
                    return;
                }
                if (!Affichage.Confirmer("Voulez-vous vraiment supprimer le client " + txtPrenom.Text + " " + txtNom.Text + " ?"))
                    return;
                dal.Supprimer(idSelectionne);
                Logger.Info("Client supprimé : Id " + idSelectionne);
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
            txtNom.Text = "";
            txtPrenom.Text = "";
            txtEmail.Text = "";
            txtTelephone.Text = "";
            txtCin.Text = "";
            dgListe.SelectedItem = null;
        }
    }
}
