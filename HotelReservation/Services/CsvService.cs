using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text;

namespace HotelReservation.Services
{
    // Exportation / importation CSV (séparateur ';' pour qu'Excel en français l'ouvre directement)
    public static class CsvService
    {
        public static void Exporter(DataTable table, string chemin)
        {
            // UTF-8 avec BOM : Excel affiche correctement les accents
            using (StreamWriter writer = new StreamWriter(chemin, false, new UTF8Encoding(true)))
            {
                // ligne d'en-tête : noms des colonnes
                List<string> entetes = new List<string>();
                foreach (DataColumn col in table.Columns)
                    entetes.Add(col.ColumnName);
                writer.WriteLine(string.Join(";", entetes));

                // une ligne par enregistrement
                foreach (DataRow row in table.Rows)
                {
                    List<string> valeurs = new List<string>();
                    foreach (DataColumn col in table.Columns)
                        valeurs.Add(Nettoyer(row[col]));
                    writer.WriteLine(string.Join(";", valeurs));
                }
            }
        }

        private static string Nettoyer(object valeur)
        {
            string texte;
            if (valeur is System.DateTime)
                texte = ((System.DateTime)valeur).ToString("dd/MM/yyyy");
            else
                texte = valeur.ToString();
            // on retire les caractères qui casseraient le format
            return texte.Replace(";", ",").Replace("\r", " ").Replace("\n", " ");
        }

        // Renvoie les noms de colonnes de la première ligne du fichier (ligne d'en-tête)
        public static string[] LireEntete(string chemin)
        {
            using (StreamReader reader = new StreamReader(chemin, Encoding.UTF8))
            {
                string entete = reader.ReadLine();
                if (entete == null) return new string[0];
                return entete.Split(';');
            }
        }

        // Lit un fichier CSV et renvoie les lignes (sans la ligne d'en-tête)
        public static List<string[]> Lire(string chemin)
        {
            List<string[]> lignes = new List<string[]>();
            using (StreamReader reader = new StreamReader(chemin, Encoding.UTF8))
            {
                reader.ReadLine();   // on saute l'en-tête
                string ligne;
                while ((ligne = reader.ReadLine()) != null)
                {
                    if (ligne.Trim() == "") continue;
                    lignes.Add(ligne.Split(';'));
                }
            }
            return lignes;
        }
    }
}
