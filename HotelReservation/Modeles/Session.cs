namespace HotelReservation.Modeles
{
    // Classe statique (chapitre 2) : garde en mémoire la personne connectée
    public static class Session
    {
        public static Utilisateur UtilisateurConnecte { get; set; }
        public static Client ClientConnecte { get; set; }

        public static void Deconnecter()
        {
            UtilisateurConnecte = null;
            ClientConnecte = null;
        }
    }
}
