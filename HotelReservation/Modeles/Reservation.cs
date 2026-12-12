using System;

namespace HotelReservation.Modeles
{
    public class Reservation
    {
        public int Id { get; set; }
        public string Code { get; set; }
        public int IdClient { get; set; }
        public int IdChambre { get; set; }
        public DateTime DateArrivee { get; set; }
        public DateTime DateDepart { get; set; }
        public int NbPersonnes { get; set; }
        public decimal Montant { get; set; }
        public string Statut { get; set; }   // "En attente", "Confirmée", "Annulée", "Terminée"

        // Nombre de nuits entre l'arrivée et le départ
        public int NbNuits
        {
            get { return (DateDepart.Date - DateArrivee.Date).Days; }
        }

        // Montant = nombre de nuits x prix d'une nuit
        public void CalculerMontant(decimal prixNuit)
        {
            Montant = NbNuits * prixNuit;
        }

        // Méthode statique (chapitre 2) : génère un code unique pour le QR Code
        public static string GenererCode()
        {
            return "RES-" + DateTime.Now.ToString("yyMMddHHmmss");
        }
    }
}
