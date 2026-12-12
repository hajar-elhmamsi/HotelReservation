using System;
using System.Collections.Generic;
using System.Data;
using HotelReservation.Modeles;
using HotelReservation.Services;

namespace HotelReservation.Donnees
{
    public class ClientDAL : BaseDAL, IGestion<Client>
    {
        public DataTable GetAll()
        {
            string query = "SELECT Id, Nom, Prenom, Email, Telephone, CIN, " +
                           "CASE WHEN MotDePasse IS NULL THEN 'Non' ELSE 'Oui' END AS CompteEnLigne " +
                           "FROM Clients";
            return ExecuterSelect(query);
        }

        public int Ajouter(Client c)
        {
            string query = "INSERT INTO Clients (Nom, Prenom, Email, Telephone, CIN, MotDePasse) " +
                           "VALUES (@Nom, @Prenom, @Email, @Telephone, @CIN, @MotDePasse); " +
                           "SELECT SCOPE_IDENTITY();";
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Nom", c.Nom);
            p.Add("@Prenom", c.Prenom);
            p.Add("@Email", c.Email);
            p.Add("@Telephone", c.Telephone);
            p.Add("@CIN", c.CIN);
            // client créé par la réception : pas de mot de passe (pas de compte en ligne)
            if (string.IsNullOrEmpty(c.MotDePasse))
                p.Add("@MotDePasse", null);
            else
                p.Add("@MotDePasse", Securite.Hacher(c.MotDePasse));
            return Convert.ToInt32(ExecuterScalaire(query, p));
        }

        public void Modifier(Client c)
        {
            string query = "UPDATE Clients SET Nom=@Nom, Prenom=@Prenom, Email=@Email, " +
                           "Telephone=@Telephone, CIN=@CIN WHERE Id=@Id";
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Id", c.Id);
            p.Add("@Nom", c.Nom);
            p.Add("@Prenom", c.Prenom);
            p.Add("@Email", c.Email);
            p.Add("@Telephone", c.Telephone);
            p.Add("@CIN", c.CIN);
            ExecuterRequete(query, p);
        }

        public void Supprimer(int id)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Id", id);
            ExecuterRequete("DELETE FROM Clients WHERE Id=@Id", p);
        }

        public bool EmailExiste(string email, int idExclu)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Email", email);
            p.Add("@Id", idExclu);
            int nb = Convert.ToInt32(ExecuterScalaire("SELECT COUNT(*) FROM Clients WHERE Email=@Email AND Id<>@Id", p));
            return nb > 0;
        }

        public bool AReservations(int idClient)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Id", idClient);
            int nb = Convert.ToInt32(ExecuterScalaire("SELECT COUNT(*) FROM Reservations WHERE IdClient=@Id", p));
            return nb > 0;
        }

        public Client GetById(int id)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Id", id);
            DataTable dt = ExecuterSelect("SELECT * FROM Clients WHERE Id=@Id", p);
            if (dt.Rows.Count == 0) return null;
            return CreerClient(dt.Rows[0]);
        }

        // Connexion d'un client au front-office (login = email)
        public Client Authentifier(string email, string motDePasse)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Email", email);
            p.Add("@MotDePasse", Securite.Hacher(motDePasse));
            DataTable dt = ExecuterSelect("SELECT * FROM Clients WHERE Email=@Email AND MotDePasse=@MotDePasse", p);
            if (dt.Rows.Count == 0) return null;
            return CreerClient(dt.Rows[0]);
        }

        private Client CreerClient(DataRow row)
        {
            Client c = new Client(row["Nom"].ToString(), row["Prenom"].ToString(), row["Email"].ToString(),
                                  row["Telephone"].ToString(), row["CIN"].ToString());
            c.Id = Convert.ToInt32(row["Id"]);
            return c;
        }
    }
}
