namespace HotelReservation.Modeles
{
    // Héritage (cours 4) : un Client EST une Personne
    public class Client : Personne
    {
        public string CIN { get; set; }

        public Client()
        {
        }

        public Client(string nom, string prenom, string email, string telephone, string cin)
            : base(nom, prenom, email, telephone)
        {
            CIN = cin;
        }

        public override string GetRole()
        {
            return "Client";
        }
    }
}
