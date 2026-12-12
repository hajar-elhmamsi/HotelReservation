using System;
using System.Collections.Generic;
using System.Data;
using HotelReservation.Modeles;

namespace HotelReservation.Donnees
{
    public class ChambreDAL : BaseDAL, IGestion<Chambre>
    {
        // Liste des chambres + leur type + leur occupation aujourd'hui
        public DataTable GetAll()
        {
            string query =
                "SELECT c.Id, c.Numero, c.Etage, c.IdType, t.Libelle AS Type, t.Capacite, t.PrixNuit, c.Statut, " +
                "CASE WHEN EXISTS (SELECT 1 FROM Reservations r WHERE r.IdChambre = c.Id " +
                "      AND r.Statut IN ('En attente', N'Confirmée') " +
                "      AND r.DateArrivee <= CAST(GETDATE() AS DATE) AND r.DateDepart > CAST(GETDATE() AS DATE)) " +
                "     THEN N'Occupée' ELSE 'Libre' END AS Occupation " +
                "FROM Chambres c INNER JOIN TypesChambre t ON c.IdType = t.Id";
            return ExecuterSelect(query);
        }

        public int Ajouter(Chambre c)
        {
            string query = "INSERT INTO Chambres (Numero, Etage, IdType, Statut) VALUES (@Numero, @Etage, @IdType, @Statut); " +
                           "SELECT SCOPE_IDENTITY();";
            return Convert.ToInt32(ExecuterScalaire(query, Parametres(c)));
        }

        public void Modifier(Chambre c)
        {
            string query = "UPDATE Chambres SET Numero=@Numero, Etage=@Etage, IdType=@IdType, Statut=@Statut WHERE Id=@Id";
            ExecuterRequete(query, Parametres(c));
        }

        public void Supprimer(int id)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Id", id);
            ExecuterRequete("DELETE FROM Chambres WHERE Id=@Id", p);
        }

        public bool NumeroExiste(string numero, int idExclu)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Numero", numero);
            p.Add("@Id", idExclu);
            return Convert.ToInt32(ExecuterScalaire("SELECT COUNT(*) FROM Chambres WHERE Numero=@Numero AND Id<>@Id", p)) > 0;
        }

        public bool AReservations(int idChambre)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Id", idChambre);
            return Convert.ToInt32(ExecuterScalaire("SELECT COUNT(*) FROM Reservations WHERE IdChambre=@Id", p)) > 0;
        }

        // Chambres libres entre deux dates (gestion de la disponibilité).
        // Deux séjours se chevauchent si : arrivée existante < départ demandé ET départ existant > arrivée demandée.
        // idReservationExclue : pour ne pas compter la réservation qu'on est en train de modifier.
        public DataTable GetDisponibles(DateTime arrivee, DateTime depart, int nbPersonnes, int idReservationExclue)
        {
            string query =
                "SELECT c.Id, c.Numero, c.Etage, c.IdType, t.Libelle AS Type, t.Description, t.Capacite, t.PrixNuit, c.Statut, t.Image " +
                "FROM Chambres c INNER JOIN TypesChambre t ON c.IdType = t.Id " +
                "WHERE c.Statut = 'Disponible' AND t.Capacite >= @NbPersonnes " +
                "AND NOT EXISTS (SELECT 1 FROM Reservations r WHERE r.IdChambre = c.Id " +
                "                AND r.Statut <> N'Annulée' AND r.Id <> @IdExclu " +
                "                AND r.DateArrivee < @Depart AND r.DateDepart > @Arrivee) " +
                "ORDER BY t.PrixNuit, c.Numero";
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Arrivee", arrivee.Date);
            p.Add("@Depart", depart.Date);
            p.Add("@NbPersonnes", nbPersonnes);
            p.Add("@IdExclu", idReservationExclue);
            return ExecuterSelect(query, p);
        }

        private Dictionary<string, object> Parametres(Chambre c)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Id", c.Id);
            p.Add("@Numero", c.Numero);
            p.Add("@Etage", c.Etage);
            p.Add("@IdType", c.IdType);
            p.Add("@Statut", c.Statut);
            return p;
        }
    }
}
