using System;
using System.Collections.Generic;
using System.Data;
using HotelReservation.Modeles;

namespace HotelReservation.Donnees
{
    public class ReservationDAL : BaseDAL, IGestion<Reservation>
    {
        // Requête commune : réservation + client + chambre + type + total payé
        private const string SelectBase =
            "SELECT r.Id, r.Code, r.IdClient, c.Nom + ' ' + c.Prenom AS Client, c.Email, " +
            "r.IdChambre, ch.Numero AS Chambre, t.Libelle AS Type, t.PrixNuit, " +
            "r.DateArrivee, r.DateDepart, DATEDIFF(DAY, r.DateArrivee, r.DateDepart) AS NbNuits, " +
            "r.NbPersonnes, r.Montant, " +
            "ISNULL((SELECT SUM(p.Montant) FROM Paiements p WHERE p.IdReservation = r.Id), 0) AS Paye, " +
            "r.Montant - ISNULL((SELECT SUM(p.Montant) FROM Paiements p WHERE p.IdReservation = r.Id), 0) AS Reste, " +
            "r.Statut, r.DateCreation " +
            "FROM Reservations r " +
            "INNER JOIN Clients c ON r.IdClient = c.Id " +
            "INNER JOIN Chambres ch ON r.IdChambre = ch.Id " +
            "INNER JOIN TypesChambre t ON ch.IdType = t.Id ";

        public DataTable GetAll()
        {
            return ExecuterSelect(SelectBase);
        }

        public DataTable GetByClient(int idClient)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@IdClient", idClient);
            return ExecuterSelect(SelectBase + "WHERE r.IdClient = @IdClient ORDER BY r.DateArrivee DESC", p);
        }

        // Une seule ligne avec toutes les infos (utilisée pour le bon de réservation)
        public DataRow GetDetails(int id)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Id", id);
            DataTable dt = ExecuterSelect(SelectBase + "WHERE r.Id = @Id", p);
            if (dt.Rows.Count == 0) return null;
            return dt.Rows[0];
        }

        public int Ajouter(Reservation r)
        {
            string query = "INSERT INTO Reservations (Code, IdClient, IdChambre, DateArrivee, DateDepart, NbPersonnes, Montant, Statut) " +
                           "VALUES (@Code, @IdClient, @IdChambre, @DateArrivee, @DateDepart, @NbPersonnes, @Montant, @Statut); " +
                           "SELECT SCOPE_IDENTITY();";
            return Convert.ToInt32(ExecuterScalaire(query, Parametres(r)));
        }

        public void Modifier(Reservation r)
        {
            string query = "UPDATE Reservations SET IdClient=@IdClient, IdChambre=@IdChambre, DateArrivee=@DateArrivee, " +
                           "DateDepart=@DateDepart, NbPersonnes=@NbPersonnes, Montant=@Montant, Statut=@Statut WHERE Id=@Id";
            ExecuterRequete(query, Parametres(r));
        }

        public void Supprimer(int id)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Id", id);
            // les paiements liés sont supprimés automatiquement (ON DELETE CASCADE)
            ExecuterRequete("DELETE FROM Reservations WHERE Id=@Id", p);
        }

        public void ChangerStatut(int id, string statut)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Id", id);
            p.Add("@Statut", statut);
            ExecuterRequete("UPDATE Reservations SET Statut=@Statut WHERE Id=@Id", p);
        }

        // Vérifie qu'aucune autre réservation n'occupe la chambre pendant ces dates
        public bool ChambreLibre(int idChambre, DateTime arrivee, DateTime depart, int idExclu)
        {
            string query = "SELECT COUNT(*) FROM Reservations WHERE IdChambre=@IdChambre AND Statut <> N'Annulée' " +
                           "AND Id <> @Id AND DateArrivee < @Depart AND DateDepart > @Arrivee";
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@IdChambre", idChambre);
            p.Add("@Id", idExclu);
            p.Add("@Arrivee", arrivee.Date);
            p.Add("@Depart", depart.Date);
            return Convert.ToInt32(ExecuterScalaire(query, p)) == 0;
        }

        private Dictionary<string, object> Parametres(Reservation r)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Id", r.Id);
            p.Add("@Code", r.Code);
            p.Add("@IdClient", r.IdClient);
            p.Add("@IdChambre", r.IdChambre);
            p.Add("@DateArrivee", r.DateArrivee.Date);
            p.Add("@DateDepart", r.DateDepart.Date);
            p.Add("@NbPersonnes", r.NbPersonnes);
            p.Add("@Montant", r.Montant);
            p.Add("@Statut", r.Statut);
            return p;
        }
    }
}
