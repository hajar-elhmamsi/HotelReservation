namespace HotelReservation.Services
{
    // Petites fonctions de contrôle de saisie réutilisées par toutes les fenêtres
    public static class Saisie
    {
        public static bool EstVide(params string[] valeurs)
        {
            foreach (string v in valeurs)
            {
                if (v == null || v.Trim() == "") return true;
            }
            return false;
        }

        public static bool EmailValide(string email)
        {
            int arobase = email.IndexOf('@');
            return arobase > 0 && email.LastIndexOf('.') > arobase + 1 && !email.EndsWith(".");
        }

        public static bool EstEntier(string texte, out int valeur)
        {
            return int.TryParse(texte.Trim(), out valeur);
        }

        // accepte la virgule ou le point comme séparateur décimal
        public static bool EstNombre(string texte, out decimal valeur)
        {
            return decimal.TryParse(texte.Trim().Replace('.', ','), System.Globalization.NumberStyles.Number,
                                    new System.Globalization.CultureInfo("fr-FR"), out valeur);
        }
    }
}
