using System;
using System.Data;
using System.IO;
using System.Windows.Media.Imaging;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Microsoft.Win32;

namespace HotelReservation.Services
{
    // Fonctions d'affichage communes à toutes les fenêtres
    public static class Affichage
    {
        // Appelée par l'événement AutoGeneratingColumn des DataGrid :
        // cache les colonnes techniques (IdClient, IdType...) et formate dates et montants.
        public static void ConfigurerColonne(DataGridAutoGeneratingColumnEventArgs e)
        {
            string nom = e.PropertyName;
            if (nom.StartsWith("Id") && nom.Length > 2)
            {
                e.Cancel = true;
                return;
            }

            DataGridTextColumn colonne = e.Column as DataGridTextColumn;
            if (colonne == null) return;
            Binding binding = colonne.Binding as Binding;
            if (binding == null) return;

            if (e.PropertyType == typeof(DateTime))
                binding.StringFormat = nom == "DateCreation" ? "dd/MM/yyyy HH:mm" : "dd/MM/yyyy";
            else if (e.PropertyType == typeof(decimal))
                binding.StringFormat = "0.00";
        }

        // Exporte un DataTable en CSV après avoir demandé l'emplacement du fichier
        public static void ExporterCsv(DataTable table, string nomFichier)
        {
            SaveFileDialog dialogue = new SaveFileDialog();
            dialogue.Filter = "Fichier CSV (Excel) (*.csv)|*.csv";
            dialogue.FileName = nomFichier + "_" + DateTime.Now.ToString("yyyyMMdd") + ".csv";
            if (dialogue.ShowDialog() != true) return;

            try
            {
                CsvService.Exporter(table, dialogue.FileName);
                Logger.Info("Export CSV : " + dialogue.FileName + " (" + table.Rows.Count + " lignes)");
                MessageBox.Show(table.Rows.Count + " ligne(s) exportée(s).\nLe fichier s'ouvre directement avec Excel.",
                                "Export", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                Logger.Erreur("Export CSV", ex);
                MessageBox.Show("Erreur : " + ex.Message, "Export", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Dossier où sont copiées les images des types de chambres (à côté du .exe)
        public static string DossierImages
        {
            get
            {
                string dossier = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
                Directory.CreateDirectory(dossier);
                return dossier;
            }
        }

        // Charge une image du dossier Images (renvoie null si pas d'image)
        public static BitmapImage ChargerImage(string nomFichier)
        {
            if (string.IsNullOrEmpty(nomFichier)) return null;
            string chemin = Path.Combine(DossierImages, nomFichier);
            if (!File.Exists(chemin)) return null;

            BitmapImage image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;   // le fichier n'est pas verrouillé
            image.UriSource = new Uri(chemin);
            image.EndInit();
            return image;
        }

        // Remplit une liste déroulante : le texte affiché vient de colTexte, l'Id est rangé dans Tag
        public static void RemplirCombo(ComboBox combo, DataTable table, string colTexte, string colId, bool avecTous)
        {
            combo.Items.Clear();
            if (avecTous)
            {
                ComboBoxItem tous = new ComboBoxItem();
                tous.Content = "Tous";
                tous.Tag = 0;
                combo.Items.Add(tous);
            }
            foreach (DataRow row in table.Rows)
            {
                ComboBoxItem item = new ComboBoxItem();
                item.Content = row[colTexte].ToString();
                item.Tag = Convert.ToInt32(row[colId]);
                combo.Items.Add(item);
            }
            if (combo.Items.Count > 0) combo.SelectedIndex = 0;
        }

        // Id de l'élément choisi (0 si rien ou "Tous")
        public static int IdSelectionne(ComboBox combo)
        {
            ComboBoxItem item = combo.SelectedItem as ComboBoxItem;
            if (item == null || item.Tag == null) return 0;
            return Convert.ToInt32(item.Tag);
        }

        // Sélectionne l'élément dont le Tag vaut id
        public static void SelectionnerId(ComboBox combo, int id)
        {
            foreach (object o in combo.Items)
            {
                ComboBoxItem item = o as ComboBoxItem;
                if (item != null && item.Tag != null && Convert.ToInt32(item.Tag) == id)
                {
                    combo.SelectedItem = item;
                    return;
                }
            }
            combo.SelectedIndex = -1;
        }

        // Demande une confirmation avant une suppression
        public static bool Confirmer(string message)
        {
            return MessageBox.Show(message, "Confirmation", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
        }

        public static void Avertir(string message)
        {
            MessageBox.Show(message, "Contrôle de saisie", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        public static void Erreur(string operation, Exception ex)
        {
            Logger.Erreur(operation, ex);
            MessageBox.Show("Erreur : " + ex.Message, operation, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
