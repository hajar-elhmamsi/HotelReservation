using System;
using System.Windows;
using HotelReservation.Donnees;
using HotelReservation.Modeles;
using HotelReservation.Services;

namespace HotelReservation.Vues
{
    public partial class InscriptionWindow : Window
    {
        // Email du compte créé : récupéré par la fenêtre de connexion
        public string EmailCree { get; private set; }

        public InscriptionWindow()
        {
            InitializeComponent();
        }

        private void btnCreer_Click(object sender, RoutedEventArgs e)
        {
            // Contrôle de saisie
            if (txtNom.Text.Trim() == "" || txtPrenom.Text.Trim() == "" || txtEmail.Text.Trim() == "" || txtMotDePasse.Password == "")
            {
                MessageBox.Show("Les champs marqués * sont obligatoires.", "Inscription", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!Saisie.EmailValide(txtEmail.Text.Trim()))
            {
                MessageBox.Show("L'adresse email n'est pas valide.", "Inscription", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (txtMotDePasse.Password.Length < 6)
            {
                MessageBox.Show("Le mot de passe doit contenir au moins 6 caractères.", "Inscription", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (txtMotDePasse.Password != txtConfirmation.Password)
            {
                MessageBox.Show("Les deux mots de passe ne sont pas identiques.", "Inscription", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                ClientDAL dal = new ClientDAL();
                if (dal.EmailExiste(txtEmail.Text.Trim(), 0))
                {
                    MessageBox.Show("Un compte existe déjà avec cet email.", "Inscription", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                Client c = new Client(txtNom.Text.Trim(), txtPrenom.Text.Trim(), txtEmail.Text.Trim(),
                                      txtTelephone.Text.Trim(), txtCin.Text.Trim());
                c.MotDePasse = txtMotDePasse.Password;
                dal.Ajouter(c);
                Logger.Info("Nouveau compte client : " + c.Email);

                MessageBox.Show("Compte créé ! Vous pouvez maintenant vous connecter.", "Inscription", MessageBoxButton.OK, MessageBoxImage.Information);
                EmailCree = c.Email;
                DialogResult = true;
            }
            catch (Exception ex)
            {
                Logger.Erreur("Inscription", ex);
                MessageBox.Show("Erreur : " + ex.Message, "Inscription", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
