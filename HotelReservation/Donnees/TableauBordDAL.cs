using System;
using System.Collections.Generic;
using System.Data;

namespace HotelReservation.Donnees
{
    // Statistiques et alertes du tableau de bord (ExecuteScalar + SqlDataReader)
    public class TableauBordDAL : BaseDAL
    {
        private const string Aujourdhui = "CAST(GETDATE() AS DATE)";

        private int Compter(string query)
        {
            return Convert.ToInt32(ExecuterScalaire(query));
        }

        public int NbClients()
        {
            return Compter("SELECT COUNT(*) FROM Clients");
        }

        public int NbChambres()
        {
            return Compter("SELECT COUNT(*) FROM Chambres");
        }

        public int NbChambresOccupees()
        {
            return Compter("SELECT COUNT(DISTINCT IdChambre) FROM Reservations WHERE Statut IN ('En attente', N'Confirmée') " +
                           "AND DateArrivee <= " + Aujourdhui + " AND DateDepart > " + Aujourdhui);
        }

        public int NbReservationsActives()
        {
            return Compter("SELECT COUNT(*) FROM Reservations WHERE Statut IN ('En attente', N'Confirmée') AND DateDepart >= " + Aujourdhui);
        }

        public decimal RevenuDuMois()
        {
            object r = ExecuterScalaire("SELECT ISNULL(SUM(Montant), 0) FROM Paiements " +
                                        "WHERE MONTH(DatePaiement) = MONTH(GETDATE()) AND YEAR(DatePaiement) = YEAR(GETDATE())");
            return Convert.ToDecimal(r);
        }

        // Réservations qui arrivent ou partent aujourd'hui
        public DataTable MouvementsDuJour()
        {
            string query =
                "SELECT CASE WHEN r.DateArrivee = " + Aujourdhui + " THEN N'Arrivée' ELSE N'Départ' END AS Mouvement, " +
                "r.Code, c.Nom + ' ' + c.Prenom AS Client, ch.Numero AS Chambre, r.Statut " +
                "FROM Reservations r INNER JOIN Clients c ON r.IdClient = c.Id INNER JOIN Chambres ch ON r.IdChambre = ch.Id " +
                "WHERE r.Statut <> N'Annulée' AND (r.DateArrivee = " + Aujourdhui + " OR r.DateDepart = " + Aujourdhui + ")";
            return ExecuterSelect(query);
        }

        // Nombre de réservations et chiffre d'affaires par type de chambre
        public DataTable StatistiquesParType()
        {
            string query =
                "SELECT t.Libelle AS Type, COUNT(r.Id) AS NbReservations, ISNULL(SUM(r.Montant), 0) AS ChiffreAffaires " +
                "FROM TypesChambre t " +
                "LEFT JOIN Chambres ch ON ch.IdType = t.Id " +
                "LEFT JOIN Reservations r ON r.IdChambre = ch.Id AND r.Statut <> N'Annulée' " +
                "GROUP BY t.Libelle";
            return ExecuterSelect(query);
        }

        // Alertes : messages construits à partir de plusieurs requêtes
        public List<string> Alertes()
        {
            List<string> alertes = new List<string>();

            DataTable attente = ExecuterSelect(
                "SELECT Code, DateArrivee FROM Reservations WHERE Statut = 'En attente' " +
                "AND DateArrivee <= DATEADD(DAY, 2, " + Aujourdhui + ") AND DateArrivee >= " + Aujourdhui);
            foreach (DataRow row in attente.Rows)
                alertes.Add("⚠ Réservation " + row["Code"] + " encore 'En attente' (arrivée le " +
                            Convert.ToDateTime(row["DateArrivee"]).ToString("dd/MM/yyyy") + ")");

            DataTable impayees = ExecuterSelect(
                "SELECT r.Code, r.Montant - ISNULL((SELECT SUM(p.Montant) FROM Paiements p WHERE p.IdReservation = r.Id), 0) AS Reste " +
                "FROM Reservations r WHERE r.Statut IN (N'Confirmée', N'Terminée') AND r.DateArrivee <= " + Aujourdhui);
            foreach (DataRow row in impayees.Rows)
            {
                decimal reste = Convert.ToDecimal(row["Reste"]);
                if (reste > 0)
                    alertes.Add("💰 Réservation " + row["Code"] + " : reste à payer " + reste.ToString("0.00") + " DH");
            }

            DataTable departs = ExecuterSelect(
                "SELECT Code FROM Reservations WHERE Statut = N'Confirmée' AND DateDepart < " + Aujourdhui);
            foreach (DataRow row in departs.Rows)
                alertes.Add("📅 Réservation " + row["Code"] + " : date de départ passée, à marquer 'Terminée'");

            DataTable maintenance = ExecuterSelect("SELECT Numero, Statut FROM Chambres WHERE Statut <> 'Disponible'");
            foreach (DataRow row in maintenance.Rows)
                alertes.Add("🔧 Chambre " + row["Numero"] + " : " + row["Statut"]);

            if (alertes.Count == 0)
                alertes.Add("✔ Aucune alerte");
            return alertes;
        }
    }
}
