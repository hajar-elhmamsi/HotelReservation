using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using HotelReservation.Donnees;
using HotelReservation.Modeles;
using HotelReservation.Services;

namespace HotelReservation.Vues
{
    public partial class EmployesPage : UserControl
    {
        private UtilisateurDAL dal = new UtilisateurDAL();
        private ListePaginee liste = new ListePaginee(10);
        private int idSelectionne = 0;   // 0 = aucun employé sélectionné

        public EmployesPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            Charger();
        }

        // ---------- Liste : chargement, recherche, filtre, tri, pagination ----------

        private void Charger()
        {
            try
            {
                liste.Charger(dal.GetAll());
                AppliquerFiltre();
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Chargement des employés", ex);
            }
        }

        private void Afficher()
        {
            dgListe.ItemsSource = liste.PageActuelle().DefaultView;
            txtPage.Text = liste.InfoPage();
        }

        private void AppliquerFiltre()
        {
            string filtre = ListePaginee.ConstruireFiltre(txtRecherche.Text, "Nom", "Prenom", "Login", "Email");
            ComboBoxItem role = cbFiltreRole.SelectedItem as ComboBoxItem;
            if (role != null && role.Content.ToString() != "Tous")
                filtre = ListePaginee.Et(filtre, "Role = '" + role.Content + "'");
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
            Affichage.ExporterCsv(liste.LignesFiltrees(), "employes");
        }

        private void dgListe_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            Affichage.ConfigurerColonne(e);
        }

        // ---------- Formulaire ----------

        // Affiche dans le formulaire l'employé choisi dans la liste
        private void dgListe_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            DataRowView row = dgListe.SelectedItem as DataRowView;
            if (row == null) return;

            idSelectionne = Convert.ToInt32(row["Id"]);
            txtNom.Text = row["Nom"].ToString();
            txtPrenom.Text = row["Prenom"].ToString();
            txtEmail.Text = row["Email"].ToString();
            txtTelephone.Text = row["Telephone"].ToString();
            txtLogin.Text = row["Login"].ToString();
            txtMotDePasse.Password = "";
            cbRole.Text = row["Role"].ToString();
        }

        // Contrôle de saisie puis création de l'objet Utilisateur
        private Utilisateur LireFormulaire(bool motDePasseObligatoire)
        {
            if (Saisie.EstVide(txtNom.Text, txtPrenom.Text, txtEmail.Text, txtLogin.Text))
            {
                Affichage.Avertir("Les champs marqués * sont obligatoires.");
                return null;
            }
            if (!Saisie.EmailValide(txtEmail.Text.Trim()))
            {
                Affichage.Avertir("L'email n'est pas valide.");
                return null;
            }
            if (motDePasseObligatoire && txtMotDePasse.Password.Length < 6)
            {
                Affichage.Avertir("Le mot de passe doit contenir au moins 6 caractères.");
                return null;
            }
            if (dal.LoginExiste(txtLogin.Text.Trim(), idSelectionne))
            {
                Affichage.Avertir("Ce login est déjà utilisé.");
                return null;
            }

            Utilisateur u = new Utilisateur(txtNom.Text.Trim(), txtPrenom.Text.Trim(), txtEmail.Text.Trim(),
                                            txtTelephone.Text.Trim(), txtLogin.Text.Trim(), cbRole.Text);
            u.Id = idSelectionne;
            u.MotDePasse = txtMotDePasse.Password;
            return u;
        }

        private void btnAjouter_Click(object sender, RoutedEventArgs e)
        {
            idSelectionne = 0;   // ajout : ce n'est pas une modification
            try
            {
                Utilisateur u = LireFormulaire(true);
                if (u == null) return;
                dal.Ajouter(u);
                Logger.Info("Employé ajouté : " + u.Login);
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
                Affichage.Avertir("Sélectionnez d'abord un employé dans la liste.");
                return;
            }
            try
            {
                Utilisateur u = LireFormulaire(false);
                if (u == null) return;
                dal.Modifier(u);
                Logger.Info("Employé modifié : " + u.Login);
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
                Affichage.Avertir("Sélectionnez d'abord un employé dans la liste.");
                return;
            }
            if (idSelectionne == Session.UtilisateurConnecte.Id)
            {
                Affichage.Avertir("Vous ne pouvez pas supprimer votre propre compte.");
                return;
            }
            if (!Affichage.Confirmer("Voulez-vous vraiment supprimer l'employé " + txtPrenom.Text + " " + txtNom.Text + " ?"))
                return;
            try
            {
                dal.Supprimer(idSelectionne);
                Logger.Info("Employé supprimé : Id " + idSelectionne);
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
            txtLogin.Text = "";
            txtMotDePasse.Password = "";
            cbRole.SelectedIndex = 0;
            dgListe.SelectedItem = null;
        }
    }
}
