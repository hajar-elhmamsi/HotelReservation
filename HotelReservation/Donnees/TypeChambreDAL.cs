using System;
using System.Collections.Generic;
using System.Data;
using HotelReservation.Modeles;

namespace HotelReservation.Donnees
{
    public class TypeChambreDAL : BaseDAL, IGestion<TypeChambre>
    {
        public DataTable GetAll()
        {
            string query = "SELECT t.Id, t.Libelle, t.Description, t.Capacite, t.PrixNuit, t.Image, " +
                           "(SELECT COUNT(*) FROM Chambres c WHERE c.IdType = t.Id) AS NbChambres " +
                           "FROM TypesChambre t";
            return ExecuterSelect(query);
        }

        public int Ajouter(TypeChambre t)
        {
            string query = "INSERT INTO TypesChambre (Libelle, Description, Capacite, PrixNuit, Image) " +
                           "VALUES (@Libelle, @Description, @Capacite, @PrixNuit, @Image); SELECT SCOPE_IDENTITY();";
            return Convert.ToInt32(ExecuterScalaire(query, Parametres(t)));
        }

        public void Modifier(TypeChambre t)
        {
            string query = "UPDATE TypesChambre SET Libelle=@Libelle, Description=@Description, " +
                           "Capacite=@Capacite, PrixNuit=@PrixNuit, Image=@Image WHERE Id=@Id";
            ExecuterRequete(query, Parametres(t));
        }

        public void Supprimer(int id)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Id", id);
            ExecuterRequete("DELETE FROM TypesChambre WHERE Id=@Id", p);
        }

        public bool LibelleExiste(string libelle, int idExclu)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Libelle", libelle);
            p.Add("@Id", idExclu);
            return Convert.ToInt32(ExecuterScalaire("SELECT COUNT(*) FROM TypesChambre WHERE Libelle=@Libelle AND Id<>@Id", p)) > 0;
        }

        public bool AChambres(int idType)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Id", idType);
            return Convert.ToInt32(ExecuterScalaire("SELECT COUNT(*) FROM Chambres WHERE IdType=@Id", p)) > 0;
        }

        private Dictionary<string, object> Parametres(TypeChambre t)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Id", t.Id);
            p.Add("@Libelle", t.Libelle);
            p.Add("@Description", t.Description);
            p.Add("@Capacite", t.Capacite);
            p.Add("@PrixNuit", t.PrixNuit);
            p.Add("@Image", t.Image);
            return p;
        }
    }
}
