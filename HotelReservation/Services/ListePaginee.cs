using System;
using System.Data;

namespace HotelReservation.Services
{
    // Recherche + filtrage + tri + pagination d'une liste chargée depuis la base.
    // Utilise DataView (RowFilter et Sort) sur le DataTable rempli par ADO.NET,
    // comme indiqué dans le cours : "utiliser les fonctionnalités de DataTable pour filtrer, trier".
    public class ListePaginee
    {
        private DataTable source = new DataTable();

        public int TaillePage { get; set; }
        public int PageCourante { get; private set; }
        public string Filtre { get; set; }   // ex : "Nom LIKE '%ali%'"
        public string Tri { get; set; }      // ex : "PrixNuit DESC"

        public ListePaginee(int taillePage)
        {
            TaillePage = taillePage;
            PageCourante = 1;
            Filtre = "";
            Tri = "";
        }

        public void Charger(DataTable table)
        {
            source = table;
            PageCourante = 1;
        }

        // Toutes les lignes après filtre et tri (utilisé pour l'export CSV)
        public DataTable LignesFiltrees()
        {
            DataView vue = new DataView(source);
            vue.RowFilter = Filtre;
            vue.Sort = Tri;
            return vue.ToTable();
        }

        public int NbLignes
        {
            get { return LignesFiltrees().Rows.Count; }
        }

        public int NbPages
        {
            get
            {
                int nb = (int)Math.Ceiling((double)NbLignes / TaillePage);
                if (nb == 0) nb = 1;
                return nb;
            }
        }

        // Renvoie uniquement les lignes de la page courante
        public DataTable PageActuelle()
        {
            DataTable toutes = LignesFiltrees();
            if (PageCourante > NbPages) PageCourante = NbPages;

            DataTable page = toutes.Clone();   // même colonnes, sans les lignes
            int debut = (PageCourante - 1) * TaillePage;
            int fin = Math.Min(debut + TaillePage, toutes.Rows.Count);
            for (int i = debut; i < fin; i++)
            {
                page.ImportRow(toutes.Rows[i]);
            }
            return page;
        }

        public void PageSuivante()
        {
            if (PageCourante < NbPages) PageCourante++;
        }

        public void PagePrecedente()
        {
            if (PageCourante > 1) PageCourante--;
        }

        public void PremierePage()
        {
            PageCourante = 1;
        }

        public string InfoPage()
        {
            return "Page " + PageCourante + " / " + NbPages + "   (" + NbLignes + " élément(s))";
        }

        // Construit un filtre "texte recherché dans plusieurs colonnes"
        // ex : ConstruireFiltre("ali", "Nom", "Prenom") -> "Nom LIKE '%ali%' OR Prenom LIKE '%ali%'"
        public static string ConstruireFiltre(string texte, params string[] colonnes)
        {
            if (string.IsNullOrWhiteSpace(texte)) return "";
            // on échappe les caractères spéciaux de RowFilter
            string t = texte.Trim().Replace("[", "").Replace("]", "").Replace("'", "''").Replace("%", "[%]").Replace("*", "[*]");
            string filtre = "";
            foreach (string colonne in colonnes)
            {
                if (filtre != "") filtre += " OR ";
                filtre += "Convert([" + colonne + "], 'System.String') LIKE '%" + t + "%'";
            }
            return "(" + filtre + ")";
        }

        // Combine deux filtres avec AND
        public static string Et(string filtre1, string filtre2)
        {
            if (filtre1 == "") return filtre2;
            if (filtre2 == "") return filtre1;
            return filtre1 + " AND " + filtre2;
        }
    }
}
