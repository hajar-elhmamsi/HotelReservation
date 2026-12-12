using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace HotelReservation.Donnees
{
    // Classe abstraite (cours 5) qui regroupe le code ADO.NET commun (cours 8).
    // Chaque classe DAL hérite de BaseDAL pour ne pas répéter ce code.
    public abstract class BaseDAL
    {
        // Chaîne de connexion : à adapter selon votre installation de SQL Server.
        //   - SQL Server "complet"         : Server=.;
        //   - SQL Server Express            : Server=.\SQLEXPRESS;
        //   - LocalDB (installé avec VS)    : Server=(localdb)\MSSQLLocalDB;
        public static string ConnectionString =
            @"Server=(localdb)\MSSQLLocalDB;Database=HotelDB;Trusted_Connection=True;";

        // Ajoute les paramètres (@Nom, @Prix...) à la commande avec AddWithValue
        private void AjouterParametres(SqlCommand command, Dictionary<string, object> parametres)
        {
            if (parametres == null) return;
            foreach (KeyValuePair<string, object> p in parametres)
            {
                // une valeur C# null doit devenir DBNull.Value pour SQL Server
                command.Parameters.AddWithValue(p.Key, p.Value ?? DBNull.Value);
            }
        }

        // SELECT -> SqlDataReader -> DataTable.Load() (exemple 6 du cours ADO.NET)
        protected DataTable ExecuterSelect(string query, Dictionary<string, object> parametres = null)
        {
            DataTable dataTable = new DataTable();
            using (SqlConnection connection = new SqlConnection(ConnectionString))
            {
                SqlCommand command = new SqlCommand(query, connection);
                AjouterParametres(command, parametres);
                connection.Open();
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    dataTable.Load(reader);
                }
            }
            return dataTable;
        }

        // INSERT / UPDATE / DELETE -> ExecuteNonQuery
        protected int ExecuterRequete(string query, Dictionary<string, object> parametres = null)
        {
            using (SqlConnection connection = new SqlConnection(ConnectionString))
            {
                SqlCommand command = new SqlCommand(query, connection);
                AjouterParametres(command, parametres);
                connection.Open();
                return command.ExecuteNonQuery();
            }
        }

        // COUNT / SUM / SCOPE_IDENTITY ... -> ExecuteScalar
        protected object ExecuterScalaire(string query, Dictionary<string, object> parametres = null)
        {
            using (SqlConnection connection = new SqlConnection(ConnectionString))
            {
                SqlCommand command = new SqlCommand(query, connection);
                AjouterParametres(command, parametres);
                connection.Open();
                return command.ExecuteScalar();
            }
        }

        // Permet de tester la connexion au démarrage
        public static bool TesterConnexion(out string message)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(ConnectionString))
                {
                    connection.Open();
                    message = "Connexion réussie !";
                    return true;
                }
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return false;
            }
        }
    }
}
