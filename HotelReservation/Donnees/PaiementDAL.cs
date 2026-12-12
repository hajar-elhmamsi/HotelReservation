using System;
using System.Collections.Generic;
using System.Data;
using HotelReservation.Modeles;

namespace HotelReservation.Donnees
{
    public class PaiementDAL : BaseDAL, IGestion<Paiement>
    {
        public DataTable GetAll()
        {
            string query = "SELECT p.Id, p.IdReservation, r.Code AS Reservation, c.Nom + ' ' + c.Prenom AS Client, " +
                           "p.Montant, p.DatePaiement, p.Mode " +
                           "FROM Paiements p " +
                           "INNER JOIN Reservations r ON p.IdReservation = r.Id " +
                           "INNER JOIN Clients c ON r.IdClient = c.Id";
            return ExecuterSelect(query);
        }

        public int Ajouter(Paiement p)
        {
            string query = "INSERT INTO Paiements (IdReservation, Montant, DatePaiement, Mode) " +
                           "VALUES (@IdReservation, @Montant, @DatePaiement, @Mode); SELECT SCOPE_IDENTITY();";
            return Convert.ToInt32(ExecuterScalaire(query, Parametres(p)));
        }

        public void Modifier(Paiement p)
        {
            string query = "UPDATE Paiements SET IdReservation=@IdReservation, Montant=@Montant, " +
                           "DatePaiement=@DatePaiement, Mode=@Mode WHERE Id=@Id";
            ExecuterRequete(query, Parametres(p));
        }

        public void Supprimer(int id)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Id", id);
            ExecuterRequete("DELETE FROM Paiements WHERE Id=@Id", p);
        }

        // Reste à payer pour une réservation (sans compter le paiement idExclu en cours de modification)
        public decimal ResteAPayer(int idReservation, int idPaiementExclu)
        {
            string query = "SELECT r.Montant - ISNULL((SELECT SUM(Montant) FROM Paiements " +
                           "WHERE IdReservation = r.Id AND Id <> @IdExclu), 0) " +
                           "FROM Reservations r WHERE r.Id = @IdReservation";
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@IdReservation", idReservation);
            p.Add("@IdExclu", idPaiementExclu);
            object resultat = ExecuterScalaire(query, p);
            if (resultat == null || resultat == DBNull.Value) return 0;
            return Convert.ToDecimal(resultat);
        }

        private Dictionary<string, object> Parametres(Paiement pa)
        {
            Dictionary<string, object> p = new Dictionary<string, object>();
            p.Add("@Id", pa.Id);
            p.Add("@IdReservation", pa.IdReservation);
            p.Add("@Montant", pa.Montant);
            p.Add("@DatePaiement", pa.DatePaiement.Date);
            p.Add("@Mode", pa.Mode);
            return p;
        }
    }
}
