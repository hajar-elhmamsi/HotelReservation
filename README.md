# Mini projet .NET : gestion des réservations d'hôtel

Application de bureau **WPF (C#)** avec **ADO.NET** et **SQL Server**, réalisée par Hajar Elhmamsi dans le cadre du module .NET.

## Fonctionnalités

- Connexion du personnel (administrateur, réceptionniste) et espace client
- Gestion des chambres, types de chambre, clients, employés, réservations et paiements
- Tableau de bord, export CSV, bon de réservation avec QR code, envoi d'email asynchrone

## Lancer le projet

1. Exécuter `HotelReservation/Database/HotelDB.sql` dans SQL Server (ou LocalDB) pour créer la base `HotelDB`.
2. Adapter si besoin la chaîne de connexion dans `HotelReservation/Donnees/BaseDAL.cs`.
3. Ouvrir `HotelReservation.sln` dans Visual Studio et lancer le projet.

Les comptes de démonstration et les explications détaillées sont dans [EXPLICATION.md](EXPLICATION.md).

## Structure

| Dossier | Contenu |
|---|---|
| `Modeles/` | Classes métier (Personne, Client, Chambre, Réservation...) |
| `Donnees/` | Accès aux données ADO.NET (BaseDAL et une classe DAL par table) |
| `Services/` | Outils : sécurité, email, CSV, QR code, journalisation |
| `Vues/` | Fenêtres et pages WPF |
| `Database/` | Script SQL de création et de remplissage de la base |
| `Rapport/` | Rapport du mini projet et captures d'écran |
