using System;

namespace HotelReservation.Modeles
{
    public class Paiement
    {
        public int Id { get; set; }
        public int IdReservation { get; set; }
        public decimal Montant { get; set; }
        public DateTime DatePaiement { get; set; }
        public string Mode { get; set; }   // "Espèces", "Carte", "Virement", "Chèque"
    }
}
