using System;
using System.Windows;
using System.Windows.Input;
using HotelReservation.Donnees;
using HotelReservation.Modeles;
using HotelReservation.Services;

namespace HotelReservation.Vues
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            string message;
            if (BaseDAL.TesterConnexion(out message))
            {
                txtEtat.Text = "Base de données : connectée";
            }
            else
            {
                txtEtat.Foreground = System.Windows.Media.Brushes.Red;
                txtEtat.Text = "Impossible de se connecter à SQL Server. Vérifiez la chaîne de connexion dans Donnees/BaseDAL.cs.\n" + message;
                Logger.Info("Connexion à la base impossible : " + message);
            }
        }

        private void TypeCompte_Checked(object sender, RoutedEventArgs e)
        {
            // la fenêtre n'est pas encore construite au premier appel
            if (lblLogin == null || btnInscription == null) return;

            if (rbClient.IsChecked == true)
            {
                lblLogin.Content = "Email :";
                btnInscription.Visibility = Visibility.Visible;
            }
            else
            {
                lblLogin.Content = "Login :";
                btnInscription.Visibility = Visibility.Collapsed;
            }
        }

        private void txtMotDePasse_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) Connecter();
        }

        private void btnConnexion_Click(object sender, RoutedEventArgs e)
        {
            Connecter();
        }

        private void Connecter()
        {
            string login = txtLogin.Text.Trim();
            string mdp = txtMotDePasse.Password;
            if (login == "" || mdp == "")
            {
                MessageBox.Show("Veuillez saisir le login et le mot de passe.", "Connexion", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (rbPersonnel.IsChecked == true)
                {
                    Utilisateur u = new UtilisateurDAL().Authentifier(login, mdp);
                    if (u == null)
                    {
                        Logger.Info("Echec de connexion (personnel) : " + login);
                        MessageBox.Show("Login ou mot de passe incorrect.", "Connexion", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                    Session.UtilisateurConnecte = u;
                    Logger.Info("Connexion de " + u);
                    new MainWindow().Show();
                }
                else
                {
                    Client c = new ClientDAL().Authentifier(login, mdp);
                    if (c == null)
                    {
                        Logger.Info("Echec de connexion (client) : " + login);
                        MessageBox.Show("Email ou mot de passe incorrect.", "Connexion", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                    Session.ClientConnecte = c;
                    Logger.Info("Connexion de " + c);
                    new EspaceClientWindow().Show();
                }
                Close();
            }
            catch (Exception ex)
            {
                Logger.Erreur("Connexion", ex);
                MessageBox.Show("Erreur : " + ex.Message, "Connexion", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnInscription_Click(object sender, RoutedEventArgs e)
        {
            InscriptionWindow fenetre = new InscriptionWindow();
            fenetre.Owner = this;
            if (fenetre.ShowDialog() == true)
            {
                txtLogin.Text = fenetre.EmailCree;
                txtMotDePasse.Focus();
            }
        }
    }
}
