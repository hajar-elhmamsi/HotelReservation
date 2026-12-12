namespace HotelReservation.Modeles
{
    // Héritage (cours 4) : un Utilisateur (employé du back-office) EST une Personne
    public class Utilisateur : Personne
    {
        public string Login { get; set; }
        public string Role { get; set; }   // "Admin" ou "Employe"

        public Utilisateur()
        {
        }

        public Utilisateur(string nom, string prenom, string email, string telephone, string login, string role)
            : base(nom, prenom, email, telephone)
        {
            Login = login;
            Role = role;
        }

        public bool EstAdmin
        {
            get { return Role == "Admin"; }
        }

        public override string GetRole()
        {
            return Role;
        }
    }
}
