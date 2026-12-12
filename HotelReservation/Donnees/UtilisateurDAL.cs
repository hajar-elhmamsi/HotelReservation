using System;
using System.Collections.Generic;
using System.Data;
using HotelReservation.Modeles;
using HotelReservation.Services;

namespace HotelReservation.Donnees
{
    public class UtilisateurDAL : BaseDAL, IGestion<Utilisateur>
    {
        public DataTable GetAll()
        {
            return ExecuterSelect("SELECT Id, Nom, Prenom, Email, Telephone, Login, Role FROM Utilisateurs");
        }

        public int Ajouter(Utilisateur u)
        {
            string query = "INSERT INTO Utilisateurs (Nom, Prenom, Email, Telephone, Login, MotDePasse, Role) " +
                           "VALUES (@Nom, @Prenom, @Email, @Telephone, @Login, @MotDePasse, @Role); " +
                           "SELECT SCOPE_IDENTITY();";
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Nom", u.Nom);
            p.Add("@Prenom", u.Prenom);
            p.Add("@Email", u.Email);
            p.Add("@Telephone", u.Telephone);
            p.Add("@Login", u.Login);
            p.Add("@MotDePasse", Securite.Hacher(u.MotDePasse));
            p.Add("@Role", u.Role);
            return Convert.ToInt32(ExecuterScalaire(query, p));
        }

        public void Modifier(Utilisateur u)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Id", u.Id);
            p.Add("@Nom", u.Nom);
            p.Add("@Prenom", u.Prenom);
            p.Add("@Email", u.Email);
            p.Add("@Telephone", u.Telephone);
            p.Add("@Login", u.Login);
            p.Add("@Role", u.Role);

            string query = "UPDATE Utilisateurs SET Nom=@Nom, Prenom=@Prenom, Email=@Email, " +
                           "Telephone=@Telephone, Login=@Login, Role=@Role";
            // On ne change le mot de passe que si un nouveau a été saisi
            if (!string.IsNullOrEmpty(u.MotDePasse))
            {
                query += ", MotDePasse=@MotDePasse";
                p.Add("@MotDePasse", Securite.Hacher(u.MotDePasse));
            }
            query += " WHERE Id=@Id";
            ExecuterRequete(query, p);
        }

        public void Supprimer(int id)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Id", id);
            ExecuterRequete("DELETE FROM Utilisateurs WHERE Id=@Id", p);
        }

        // Le login doit être unique (idExclu = l'utilisateur en cours de modification)
        public bool LoginExiste(string login, int idExclu)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Login", login);
            p.Add("@Id", idExclu);
            int nb = Convert.ToInt32(ExecuterScalaire("SELECT COUNT(*) FROM Utilisateurs WHERE Login=@Login AND Id<>@Id", p));
            return nb > 0;
        }

        // Authentification : renvoie l'utilisateur si login + mot de passe sont corrects, sinon null
        public Utilisateur Authentifier(string login, string motDePasse)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Login", login);
            p.Add("@MotDePasse", Securite.Hacher(motDePasse));
            DataTable dt = ExecuterSelect("SELECT * FROM Utilisateurs WHERE Login=@Login AND MotDePasse=@MotDePasse", p);
            if (dt.Rows.Count == 0) return null;

            DataRow row = dt.Rows[0];
            Utilisateur u = new Utilisateur(row["Nom"].ToString(), row["Prenom"].ToString(), row["Email"].ToString(),
                                            row["Telephone"].ToString(), row["Login"].ToString(), row["Role"].ToString());
            u.Id = Convert.ToInt32(row["Id"]);
            return u;
        }
    }
}
