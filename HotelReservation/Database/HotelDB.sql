-- =============================================================
--  Mini Projet DotNet : Application de réservation d'hôtel
--  Script de création de la base de données SQL Server
--  A exécuter dans SQL Server Management Studio (SSMS)
-- =============================================================

IF DB_ID('HotelDB') IS NULL
    CREATE DATABASE HotelDB;
GO

USE HotelDB;
GO

-- Suppression des tables (dans l'ordre inverse des clés étrangères)
IF OBJECT_ID('Paiements') IS NOT NULL DROP TABLE Paiements;
IF OBJECT_ID('Reservations') IS NOT NULL DROP TABLE Reservations;
IF OBJECT_ID('Chambres') IS NOT NULL DROP TABLE Chambres;
IF OBJECT_ID('TypesChambre') IS NOT NULL DROP TABLE TypesChambre;
IF OBJECT_ID('Clients') IS NOT NULL DROP TABLE Clients;
IF OBJECT_ID('Utilisateurs') IS NOT NULL DROP TABLE Utilisateurs;
GO

-- -------------------------------------------------------------
-- 1) Employés / utilisateurs du back-office
-- -------------------------------------------------------------
CREATE TABLE Utilisateurs (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    Nom         NVARCHAR(50)  NOT NULL,
    Prenom      NVARCHAR(50)  NOT NULL,
    Email       NVARCHAR(100) NOT NULL,
    Telephone   NVARCHAR(20)  NULL,
    Login       NVARCHAR(50)  NOT NULL UNIQUE,
    MotDePasse  NVARCHAR(64)  NOT NULL,          -- hash SHA-256 (hexadécimal)
    Role        NVARCHAR(20)  NOT NULL DEFAULT 'Employe'   -- 'Admin' ou 'Employe'
);

-- -------------------------------------------------------------
-- 2) Clients (ils ont aussi un compte pour le front-office)
-- -------------------------------------------------------------
CREATE TABLE Clients (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    Nom         NVARCHAR(50)  NOT NULL,
    Prenom      NVARCHAR(50)  NOT NULL,
    Email       NVARCHAR(100) NOT NULL UNIQUE,   -- sert de login pour le client
    Telephone   NVARCHAR(20)  NULL,
    CIN         NVARCHAR(20)  NULL,
    MotDePasse  NVARCHAR(64)  NULL               -- NULL si le client a été créé par la réception
);

-- -------------------------------------------------------------
-- 3) Types de chambres (image, tarif, capacité...)
-- -------------------------------------------------------------
CREATE TABLE TypesChambre (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    Libelle     NVARCHAR(50)  NOT NULL UNIQUE,
    Description NVARCHAR(255) NULL,
    Capacite    INT           NOT NULL,
    PrixNuit    DECIMAL(10,2) NOT NULL,
    Image       NVARCHAR(255) NULL                -- nom du fichier image (dossier Images)
);

-- -------------------------------------------------------------
-- 4) Chambres
-- -------------------------------------------------------------
CREATE TABLE Chambres (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    Numero      NVARCHAR(10)  NOT NULL UNIQUE,
    Etage       INT           NOT NULL,
    IdType      INT           NOT NULL REFERENCES TypesChambre(Id),
    Statut      NVARCHAR(20)  NOT NULL DEFAULT 'Disponible'  -- 'Disponible', 'Maintenance', 'Hors service'
);

-- -------------------------------------------------------------
-- 5) Réservations
-- -------------------------------------------------------------
CREATE TABLE Reservations (
    Id            INT IDENTITY(1,1) PRIMARY KEY,
    Code          NVARCHAR(20)  NOT NULL UNIQUE,  -- code imprimé dans le QR Code
    IdClient      INT           NOT NULL REFERENCES Clients(Id),
    IdChambre     INT           NOT NULL REFERENCES Chambres(Id),
    DateArrivee   DATE          NOT NULL,
    DateDepart    DATE          NOT NULL,
    NbPersonnes   INT           NOT NULL,
    Montant       DECIMAL(10,2) NOT NULL,
    Statut        NVARCHAR(20)  NOT NULL DEFAULT 'En attente', -- 'En attente', 'Confirmée', 'Annulée', 'Terminée'
    DateCreation  DATETIME      NOT NULL DEFAULT GETDATE(),
    CONSTRAINT CK_Dates CHECK (DateDepart > DateArrivee)
);

-- -------------------------------------------------------------
-- 6) Paiements
-- -------------------------------------------------------------
CREATE TABLE Paiements (
    Id             INT IDENTITY(1,1) PRIMARY KEY,
    IdReservation  INT           NOT NULL REFERENCES Reservations(Id) ON DELETE CASCADE,
    Montant        DECIMAL(10,2) NOT NULL,
    DatePaiement   DATE          NOT NULL DEFAULT GETDATE(),
    Mode           NVARCHAR(20)  NOT NULL      -- 'Espèces', 'Carte', 'Virement', 'Chèque'
);
GO

-- =============================================================
--  Données de test
--  Les mots de passe sont stockés en SHA-256 (même calcul que la classe Securite en C#)
-- =============================================================
INSERT INTO Utilisateurs (Nom, Prenom, Email, Telephone, Login, MotDePasse, Role) VALUES
('Admin',   'Hotel',  'admin@hotel.ma',   '0600000000', 'admin',   CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', 'admin123'), 2), 'Admin'),
('Alaoui',  'Sara',   'sara@hotel.ma',    '0611111111', 'sara',    CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', 'sara123'), 2),  'Employe');

INSERT INTO Clients (Nom, Prenom, Email, Telephone, CIN, MotDePasse) VALUES
('Bennani', 'Youssef', 'youssef@mail.com', '0622222222', 'AB123456', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', 'client123'), 2)),
('Idrissi', 'Salma',   'salma@mail.com',   '0633333333', 'CD789012', NULL),
('Tazi',    'Omar',    'omar@mail.com',    '0644444444', 'EF345678', NULL);

INSERT INTO TypesChambre (Libelle, Description, Capacite, PrixNuit, Image) VALUES
('Simple',  'Chambre avec un lit simple',            1, 400.00,  NULL),
('Double',  'Chambre avec un grand lit double',      2, 650.00,  NULL),
('Familiale',N'Deux lits doubles, idéale en famille',  4, 950.00,  NULL),
('Suite',   'Suite avec salon et vue sur la mer',     2, 1500.00, NULL);

INSERT INTO Chambres (Numero, Etage, IdType, Statut) VALUES
('101', 1, 1, 'Disponible'),
('102', 1, 1, 'Disponible'),
('103', 1, 2, 'Disponible'),
('201', 2, 2, 'Disponible'),
('202', 2, 3, 'Disponible'),
('203', 2, 3, 'Maintenance'),
('301', 3, 4, 'Disponible');

INSERT INTO Reservations (Code, IdClient, IdChambre, DateArrivee, DateDepart, NbPersonnes, Montant, Statut) VALUES
('RES-0001', 1, 3, CAST(GETDATE() AS DATE),               DATEADD(DAY, 3, CAST(GETDATE() AS DATE)), 2, 1950.00, N'Confirmée'),
('RES-0002', 2, 5, DATEADD(DAY, 5, CAST(GETDATE() AS DATE)), DATEADD(DAY, 7, CAST(GETDATE() AS DATE)), 3, 1900.00, 'En attente'),
('RES-0003', 3, 7, DATEADD(DAY, -4, CAST(GETDATE() AS DATE)), CAST(GETDATE() AS DATE),             2, 6000.00, N'Confirmée');

INSERT INTO Paiements (IdReservation, Montant, DatePaiement, Mode) VALUES
(1, 1000.00, CAST(GETDATE() AS DATE), 'Carte'),
(3, 6000.00, DATEADD(DAY, -4, CAST(GETDATE() AS DATE)), N'Espèces');
GO

SELECT N'Base HotelDB créée avec succès' AS Resultat;
