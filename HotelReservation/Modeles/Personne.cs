namespace HotelReservation.Modeles
{
    // Classe abstraite (cours 5) : on ne crée jamais une "Personne" directement,
    // seulement un Utilisateur (employé) ou un Client.
    public abstract class Personne
    {
        public int Id { get; set; }
        public string Nom { get; set; }
        public string Prenom { get; set; }
        public string Email { get; set; }
        public string Telephone { get; set; }
        public string MotDePasse { get; set; }

        public Personne()
        {
        }

        public Personne(string nom, string prenom, string email, string telephone)
        {
            Nom = nom;
            Prenom = prenom;
            Email = email;
            Telephone = telephone;
        }

        public string NomComplet
        {
            get { return Prenom + " " + Nom; }
        }

        // Méthode abstraite : chaque classe fille doit dire quel est son rôle
        public abstract string GetRole();

        // Redéfinition de la méthode ToString() de la classe Object (cours 4)
        public override string ToString()
        {
            return NomComplet + " (" + GetRole() + ")";
        }
    }
}
