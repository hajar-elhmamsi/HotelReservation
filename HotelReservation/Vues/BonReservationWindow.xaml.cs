using System;
using System.Data;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using HotelReservation.Donnees;
using HotelReservation.Services;

namespace HotelReservation.Vues
{
    // Bon de réservation avec QR Code.
    // Le PDF est produit par l'impression Windows : dans la fenêtre d'impression,
    // choisir l'imprimante "Microsoft Print to PDF" puis donner un nom de fichier.
    public partial class BonReservationWindow : Window
    {
        private byte[] qrPng;
        private string code = "";

        public BonReservationWindow(int idReservation)
        {
            InitializeComponent();
            try
            {
                Remplir(new ReservationDAL().GetDetails(idReservation));
            }
            catch (Exception ex)
            {
                Affichage.Erreur("Bon de réservation", ex);
            }
        }

        private void Remplir(DataRow r)
        {
            if (r == null) return;
            code = r["Code"].ToString();
            txtCode.Text = code;
            txtClient.Text = r["Client"].ToString();
            txtEmail.Text = r["Email"].ToString();
            txtChambre.Text = r["Chambre"] + " (" + r["Type"] + ", " + Convert.ToDecimal(r["PrixNuit"]).ToString("0.00") + " DH / nuit)";
            txtArrivee.Text = Convert.ToDateTime(r["DateArrivee"]).ToString("dddd dd/MM/yyyy");
            txtDepart.Text = Convert.ToDateTime(r["DateDepart"]).ToString("dddd dd/MM/yyyy");
            txtNuits.Text = r["NbNuits"] + " nuit(s) / " + r["NbPersonnes"] + " personne(s)";
            txtMontant.Text = Convert.ToDecimal(r["Montant"]).ToString("0.00") + " DH";
            txtPaye.Text = Convert.ToDecimal(r["Paye"]).ToString("0.00") + " DH";
            txtReste.Text = Convert.ToDecimal(r["Reste"]).ToString("0.00") + " DH";
            txtStatut.Text = r["Statut"].ToString();
            txtDateEdition.Text = "Édité le " + DateTime.Now.ToString("dd/MM/yyyy HH:mm");

            // Le QR Code contient le code de la réservation et ses informations principales
            string contenu = "Hotel EMSI | Reservation " + code + " | Client : " + r["Client"] +
                             " | Chambre " + r["Chambre"] + " | " +
                             Convert.ToDateTime(r["DateArrivee"]).ToString("dd/MM/yyyy") + " - " +
                             Convert.ToDateTime(r["DateDepart"]).ToString("dd/MM/yyyy");
            qrPng = QrCodeService.GenererPng(contenu);
            imgQr.Source = QrCodeService.VersImage(qrPng);
        }

        private void btnImprimer_Click(object sender, RoutedEventArgs e)
        {
            PrintDialog dialogue = new PrintDialog();
            if (dialogue.ShowDialog() == true)
            {
                dialogue.PrintVisual(zoneBon, "Bon de réservation " + code);
                Logger.Info("Bon de réservation imprimé / PDF : " + code);
            }
        }

        private void btnQr_Click(object sender, RoutedEventArgs e)
        {
            if (qrPng == null) return;
            SaveFileDialog dialogue = new SaveFileDialog();
            dialogue.Filter = "Image PNG (*.png)|*.png";
            dialogue.FileName = "QR_" + code + ".png";
            if (dialogue.ShowDialog() == true)
            {
                File.WriteAllBytes(dialogue.FileName, qrPng);
                MessageBox.Show("QR Code enregistré.");
            }
        }
    }
}
