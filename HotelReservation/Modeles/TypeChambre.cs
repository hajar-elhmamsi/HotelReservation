namespace HotelReservation.Modeles
{
    public class TypeChambre
    {
        public int Id { get; set; }
        public string Libelle { get; set; }
        public string Description { get; set; }
        public int Capacite { get; set; }
        public decimal PrixNuit { get; set; }
        public string Image { get; set; }   // nom du fichier dans le dossier Images

        public override string ToString()
        {
            return Libelle + " - " + PrixNuit + " DH / nuit";
        }
    }
}
