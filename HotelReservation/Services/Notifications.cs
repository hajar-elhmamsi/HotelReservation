using System;
using System.Data;
using System.Threading.Tasks;
using HotelReservation.Donnees;

namespace HotelReservation.Services
{
    // Prépare et envoie l'email de confirmation d'une réservation (avec le QR Code en pièce jointe)
    public static class Notifications
    {
        public static async Task<bool> EnvoyerConfirmationAsync(int idReservation)
        {
            DataRow r = new ReservationDAL().GetDetails(idReservation);
            if (r == null) return false;

            string corps =
                "<h2>Hôtel EMSI - Confirmation de réservation</h2>" +
                "<p>Bonjour " + r["Client"] + ",</p>" +
                "<p>Votre réservation <b>" + r["Code"] + "</b> est enregistrée (statut : " + r["Statut"] + ").</p>" +
                "<ul>" +
                "<li>Chambre : " + r["Chambre"] + " (" + r["Type"] + ")</li>" +
                "<li>Arrivée : " + Convert.ToDateTime(r["DateArrivee"]).ToString("dd/MM/yyyy") + "</li>" +
                "<li>Départ : " + Convert.ToDateTime(r["DateDepart"]).ToString("dd/MM/yyyy") + "</li>" +
                "<li>Personnes : " + r["NbPersonnes"] + "</li>" +
                "<li>Montant : " + Convert.ToDecimal(r["Montant"]).ToString("0.00") + " DH</li>" +
                "</ul>" +
                "<p>Présentez le QR Code joint à la réception.</p>";

            byte[] qr = QrCodeService.GenererPng(r["Code"].ToString());
            return await EmailService.EnvoyerAsync(r["Email"].ToString(),
                                                   "Confirmation de votre réservation " + r["Code"], corps, qr);
        }
    }
}
