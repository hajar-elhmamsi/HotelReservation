namespace HotelReservation.Modeles
{
    public class Chambre
    {
        public int Id { get; set; }
        public string Numero { get; set; }
        public int Etage { get; set; }
        public int IdType { get; set; }
        public string Statut { get; set; }   // "Disponible", "Maintenance", "Hors service"

        public override string ToString()
        {
            return "Chambre " + Numero;
        }
    }
}
