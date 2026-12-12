# Mini Projet DotNet : Application de réservation d'hôtel

Application **WPF + ADO.NET + SQL Server** (C#, .NET 8), écrite avec ce qui est vu dans les cours de M. IDMANSOUR
(POO, héritage, classes abstraites, interfaces, ADO.NET, WPF) et dans le style du **TP10**.

---

## 1. Ce que demande l'énoncé et les choix faits

| Demande de l'énoncé | Choix |
|---|---|
| Base de données (choix libre) | **SQL Server** (celle du cours ADO.NET et du TP10) |
| ADO.NET ou Entity Framework | **ADO.NET** : `SqlConnection`, `SqlCommand`, `SqlDataReader`, `DataTable` (cours 8) |
| Back-office en WPF ou WinUI | **WPF** : XAML, Grid, StackPanel, DataGrid, ComboBox, RadioButton, événements (cours 9) |
| Front-office Desktop **ou** Web | **Desktop WPF** (dans la même application) : ASP.NET Core MVC n'est pas dans les cours |
| Authentification | Fenêtre de connexion : personnel (login) ou client (email) + mot de passe |
| Recherche, filtrage, tri, pagination | Dans chaque liste (zone de recherche, listes déroulantes, tri asc/desc, pages de 10) |
| Envoi d'email asynchrone | `async` / `await` avec `SmtpClient.SendMailAsync` |
| Fichiers logs | Un fichier par jour dans le dossier `Logs` |
| Export / import Excel, CSV | Export CSV de chaque liste (s'ouvre dans Excel), import CSV des clients |
| QR Code + bon PDF | Bon de réservation avec QR Code, imprimé en PDF |
| Alertes + tableaux de bord | Fenêtre principale du back-office |

### Ce qui vient des cours et ce qui est en plus

Tout le cœur du projet utilise **uniquement les notions des cours**. Quatre fonctions demandées par
l'énoncé ne sont **pas** dans les cours ; elles sont isolées dans le dossier `Services` et faites le plus simplement possible :

| Fonction | Comment | Pourquoi |
|---|---|---|
| QR Code | paquet NuGet **QRCoder** (`QrCodeService.cs`) | .NET ne sait pas dessiner un QR Code tout seul |
| PDF | fenêtre d'impression WPF (`PrintDialog`) → imprimante **« Microsoft Print to PDF »** | intégré à Windows, aucune bibliothèque à apprendre |
| Email | `System.Net.Mail` (intégré à .NET) + `async/await` | l'énoncé exige l'envoi asynchrone |
| Excel | fichiers **CSV** séparés par `;` (Excel les ouvre directement) | un vrai `.xlsx` demanderait une bibliothèque externe |

Il n'y a **pas** d'Entity Framework, pas de MVVM, pas de LINQ.

---

## 2. Étape 1 : la base de données (`Database/HotelDB.sql`)

J'ai commencé par les tables, parce que tout le reste en dépend. Six tables :

```
Utilisateurs (employés)    Clients
                              │ 1
TypesChambre ──1───n── Chambres ──1───n── Reservations ──1───n── Paiements
                                               n │
                                                 └── Clients
```

- **Utilisateurs** : employés du back-office, avec un `Role` = `Admin` ou `Employe`. Seul l'admin gère les employés.
- **Clients** : un client a un `Email` unique qui lui sert de login dans le front-office. `MotDePasse` vaut `NULL`
  si c'est la réception qui l'a créé (il n'a alors pas de compte en ligne).
- **TypesChambre** : libellé, description, capacité, **prix par nuit**, **image**.
- **Chambres** : numéro, étage, type, `Statut` (`Disponible`, `Maintenance`, `Hors service`).
- **Reservations** : client, chambre, dates, nombre de personnes, montant, `Statut`
  (`En attente`, `Confirmée`, `Annulée`, `Terminée`) et un `Code` unique (c'est lui qui est dans le QR Code).
  Une contrainte `CHECK` empêche une date de départ avant l'arrivée.
- **Paiements** : plusieurs paiements possibles par réservation (acompte, puis solde).
  `ON DELETE CASCADE` : supprimer une réservation supprime ses paiements.

**Mots de passe** : ils ne sont jamais stockés en clair. On stocke leur empreinte **SHA-256**.
Dans le script SQL, `HASHBYTES('SHA2_256', 'admin123')` calcule exactement la même valeur que la classe C# `Securite.Hacher("admin123")`.

**Disponibilité** : on ne stocke pas « libre / occupée » dans une colonne. On la **calcule** : une chambre est libre entre
deux dates si elle est en statut `Disponible` et si aucune réservation non annulée ne chevauche ces dates.
Deux séjours se chevauchent quand : `arrivée existante < départ demandé` **et** `départ existant > arrivée demandée`.

Le script ajoute des données de test (2 employés, 3 clients, 4 types, 7 chambres, 3 réservations, 2 paiements).

---

## 3. Étape 2 : les classes métier (`Modeles/`) : POO, héritage, classe abstraite

```
           Personne (abstract)            ← cours 5 : classe abstraite
           Id, Nom, Prenom, Email, Telephone, MotDePasse
           NomComplet (propriété en lecture seule)
           abstract GetRole()
           override ToString()            ← cours 4 : redéfinition de Object.ToString()
              ▲                 ▲
   Utilisateur : Personne     Client : Personne     ← cours 4 : héritage, constructeur avec base(...)
   Login, Role, EstAdmin      CIN
   GetRole() → Role           GetRole() → "Client"
```

- `TypeChambre`, `Chambre`, `Reservation`, `Paiement` : classes simples avec propriétés (chapitre 2).
- `Reservation` a une propriété calculée `NbNuits`, une méthode `CalculerMontant(prixNuit)` et une méthode **statique**
  `GenererCode()` qui fabrique un code du type `RES-261211143005`.
- `Session` est une **classe statique** qui garde la personne connectée pendant que l'application tourne.

---

## 4. Étape 3 : la couche d'accès aux données (`Donnees/`) : interface + ADO.NET

### L'interface `IGestion<T>` (cours 6)
Chaque classe d'accès aux données **s'engage** à fournir les 4 opérations CRUD :
```csharp
public interface IGestion<T>
{
    DataTable GetAll();
    int Ajouter(T objet);
    void Modifier(T objet);
    void Supprimer(int id);
}
```

### La classe abstraite `BaseDAL` (cours 5 + cours 8)
Le code ADO.NET est **exactement celui du cours**, écrit une seule fois au lieu d'être répété dans chaque classe :
```csharp
using (SqlConnection connection = new SqlConnection(ConnectionString))
{
    SqlCommand command = new SqlCommand(query, connection);
    command.Parameters.AddWithValue("@Nom", ...);     // paramètres : pas d'injection SQL
    connection.Open();
    using (SqlDataReader reader = command.ExecuteReader())
    {
        dataTable.Load(reader);                         // exemple 6 du cours
    }
}
```
Trois méthodes protégées : `ExecuterSelect` (→ `ExecuteReader` + `DataTable.Load`), `ExecuterRequete` (→ `ExecuteNonQuery`)
et `ExecuterScalaire` (→ `ExecuteScalar`, pour `COUNT`, `SUM` et `SCOPE_IDENTITY()` qui renvoie l'Id créé).
La **chaîne de connexion** est à un seul endroit : `BaseDAL.ConnectionString`.

### Les classes DAL
Chacune **hérite** de `BaseDAL` et **implémente** `IGestion<T>` :

| Classe | Rôle en plus du CRUD |
|---|---|
| `UtilisateurDAL` | `Authentifier(login, mdp)`, `LoginExiste` (login unique) |
| `ClientDAL` | `Authentifier(email, mdp)`, `EmailExiste`, `AReservations` (interdit de supprimer un client qui a des réservations) |
| `TypeChambreDAL` | `LibelleExiste`, `AChambres` |
| `ChambreDAL` | colonne calculée `Occupation` (aujourd'hui), **`GetDisponibles(arrivée, départ, personnes)`** |
| `ReservationDAL` | jointures client/chambre/type + `Paye` et `Reste` calculés, `ChambreLibre`, `ChangerStatut`, `GetByClient` |
| `PaiementDAL` | `ResteAPayer` (on ne peut pas payer plus que le reste) |
| `TableauBordDAL` | statistiques (`COUNT`, `SUM`), mouvements du jour, alertes |

---

## 5. Étape 4 : les services (`Services/`)

| Fichier | Rôle |
|---|---|
| `ListePaginee.cs` | **Recherche, filtre, tri et pagination** de n'importe quelle liste. On charge le `DataTable` une fois, puis on utilise un `DataView` : `RowFilter` pour filtrer, `Sort` pour trier (le cours dit : « utiliser les fonctionnalités de DataTable pour filtrer, trier »). La pagination copie seulement les lignes de la page courante (10 par page). |
| `Logger.cs` | Écrit une ligne datée dans `Logs/journal_AAAAMMJJ.log` pour chaque connexion, ajout, modification, suppression, email, erreur. |
| `Securite.cs` | Calcule le SHA-256 d'un mot de passe. |
| `Saisie.cs` | Contrôles de saisie : champ vide, email valide, entier, nombre (comme le TP10). |
| `Affichage.cs` | Fonctions communes aux fenêtres : cacher les colonnes `IdXxx` dans les DataGrid, formater dates et montants, remplir une ComboBox depuis un DataTable, confirmation avant suppression, export CSV, images. |
| `CsvService.cs` | Écrire / lire un CSV avec `StreamWriter` / `StreamReader`. |
| `QrCodeService.cs` | Générer l'image du QR Code (QRCoder). |
| `EmailService.cs` | Envoi **asynchrone** de l'email. Paramètres SMTP à remplir en haut du fichier. |
| `Notifications.cs` | Construit l'email de confirmation d'une réservation (avec le QR Code en pièce jointe). |

---

## 6. Étape 5 : les fenêtres WPF (`Vues/`)

### Connexion (`LoginWindow`) et inscription (`InscriptionWindow`)
- Deux `RadioButton` : **Personnel** (login) ou **Client** (email).
- Au chargement, on teste la connexion à SQL Server et on affiche un message clair si elle échoue.
- Un employé ouvre le **back-office** (`MainWindow`), un client ouvre l'**espace client** (`EspaceClientWindow`).
- « Créer un compte client » : formulaire avec contrôles (champs obligatoires, email valide et unique, mot de passe de 6 caractères minimum, confirmation).

### Back-office : `MainWindow` (tableau de bord)
- Menu à gauche (`StackPanel`) : le bouton **Employés** n'est actif que pour un **Admin**.
- **Tout s'affiche dans la même fenêtre** : la partie droite contient un `ContentControl` (`zonePage`).
  Un clic dans le menu crée la page voulue (ex. `new ClientsPage()`) et la met dans `zonePage.Content` ;
  « Tableau de bord » vide la zone, réaffiche les indicateurs et les recalcule. Le bouton de la page affichée reste en surbrillance.
- Indicateurs : nombre de clients, chambres occupées, taux d'occupation, réservations actives, montant encaissé ce mois.
- **Alertes** : réservations encore « En attente » qui arrivent dans 2 jours, réservations avec un reste à payer,
  séjours terminés à clôturer, chambres en maintenance.
- Arrivées / départs du jour et chiffre d'affaires par type de chambre (DataGrid).

### Les pages de gestion : même modèle que le TP10
`EmployesPage`, `ClientsPage`, `TypesChambrePage`, `ChambresPage`, `ReservationsPage`, `PaiementsPage` sont des
**`UserControl`** (et non des `Window`) pour pouvoir s'afficher à l'intérieur de `MainWindow`. Elles sont construites pareil :

```
┌──────────────────────────────────────────────┬──────────────────┐
│ Rechercher [____]  Filtre [▼]  Trier par [▼]  │  Formulaire      │
│ ( ) Ascendant ( ) Descendant  [Trier]         │  Label + TextBox │
├──────────────────────────────────────────────┤  ComboBox ...    │
│ DataGrid (clic sur une ligne → formulaire)   │                  │
├──────────────────────────────────────────────┤ [Ajouter]        │
│ [◀ Précédent] Page 1/3 [Suivant ▶] [Exporter]│ [Modifier]       │
└──────────────────────────────────────────────┴ [Supprimer][Vider]┘
```
- Clic sur une ligne du DataGrid → `SelectionChanged` → le formulaire se remplit (`DataRowView`).
- **Ajouter / Modifier** : contrôle de saisie, puis création de l'objet (`Client`, `Chambre`…), puis appel du DAL.
- **Supprimer** : message de **confirmation** (comme demandé dans le TP10), et blocage si des données dépendent de l'élément.
- Spécificités :
  - **Types de chambres** : bouton « Choisir… » pour l'**image** (copiée dans le dossier `Images` de l'application), aperçu.
  - **Chambres** : vérification de la **disponibilité** entre deux dates.
  - **Clients** : **import CSV** (`Nom;Prenom;Email;Telephone;CIN`).
  - **Réservations** : on choisit le client et les dates, « Chercher les chambres libres » remplit la liste des chambres
    possibles, le **montant** se calcule tout seul (nuits × prix). Boutons **Bon PDF + QR Code** et **Envoyer email**.
    Filtre par statut et par période d'arrivée.
  - **Paiements** : affiche le **reste à payer** et refuse un montant trop grand ; total des paiements affichés.

### Bon de réservation (`BonReservationWindow`)
Affiche toutes les informations + le **QR Code**. « Imprimer / Enregistrer en PDF » ouvre la fenêtre d'impression :
choisir **Microsoft Print to PDF** pour obtenir le fichier PDF. On peut aussi enregistrer le QR Code en PNG.

### Front-office : `EspaceClientWindow`
1. Le client choisit ses dates et le nombre de personnes → **chambres disponibles** (tri par prix croissant/décroissant).
2. Clic sur une chambre → image, description et prix total du séjour.
3. **Réserver** → la réservation est créée en statut « En attente » (la réception la confirme dans le back-office),
   l'**email de confirmation part en arrière-plan** et le **bon PDF** s'ouvre.
4. « Mes réservations » : revoir le bon, renvoyer l'email, **annuler** (seulement avant la date d'arrivée).

### Présentation : la charte graphique (`App.xaml`)
Toute l'apparence est définie **une seule fois** dans `App.xaml` (`Application.Resources`), comme vu en cours :
- **Couleurs** (`SolidColorBrush` avec une clé) : bleu nuit `#0F1B33` et or `#C9A24D`, fond crème, gris pour les aides.
- **Styles implicites** (sans `x:Key`) : appliqués automatiquement à tous les `Button`, `TextBox`, `Label`, `DataGrid`...
- **Styles nommés** (avec `x:Key`, utilisés par `Style="{StaticResource ...}"`) :
  `BoutonPrincipal` (doré : Ajouter, Se connecter, Réserver), `BoutonSecondaire` (blanc : Vider, pagination, export),
  `BoutonDanger` (rouge : Supprimer, Annuler), `BoutonMenu` (menu de gauche), `Bandeau` (en-tête bleu nuit de chaque fenêtre),
  `Carte` (panneau blanc arrondi), `BarreOutils` (zone de recherche), `CarteIndicateur` (tableau de bord).
- Les boutons ont un `ControlTemplate` simple (un `Border` avec `CornerRadius`) et des `Trigger` pour le survol.
- Les `DataGrid` : en-têtes bleu nuit, lignes alternées, ligne sélectionnée en doré clair.
- Les contrôles de saisie ont aussi leur `ControlTemplate` : `TextBox`, `PasswordBox`, `ComboBox` et `DatePicker` ont des coins arrondis
  et une bordure dorée au survol ou quand on les utilise ; les `RadioButton` sont des pastilles (la pastille choisie devient bleu nuit) ;
  le style `ChampRecherche` dessine une loupe et affiche un texte d'aide (pris dans `Tag`) tant que le champ est vide.
- Changer une couleur dans `App.xaml` la change dans toute l'application.

---

## 7. Comment lancer le projet (pas à pas)

1. **Installer** (si ce n'est pas déjà fait) : Visual Studio 2022 avec la charge de travail « Développement .NET Desktop »,
   SQL Server (Express suffit) et SQL Server Management Studio (SSMS).
2. **Créer la base** : ouvrir SSMS → se connecter → *Fichier > Ouvrir* `HotelReservation/Database/HotelDB.sql` → **Exécuter (F5)**.
   Le message « Base HotelDB créée avec succès » doit apparaître.
3. **Ouvrir** `HotelReservation.sln` dans Visual Studio. Les paquets NuGet (`System.Data.SqlClient`, `QRCoder`) se
   téléchargent automatiquement (sinon : clic droit sur la solution > *Restaurer les packages NuGet*).
4. **Vérifier la chaîne de connexion** dans `Donnees/BaseDAL.cs` :
   - SQL Server Express : `Server=.\SQLEXPRESS;` (valeur par défaut du projet)
   - SQL Server complet : `Server=.;`
   - LocalDB : `Server=(localdb)\MSSQLLocalDB;`

   Le nom exact est celui affiché dans SSMS dans « Nom du serveur ».
5. **Lancer** avec **F5**.
6. **Comptes de test** :

   | Type | Login | Mot de passe |
   |---|---|---|
   | Admin (back-office) | `admin` | `admin123` |
   | Employé (back-office) | `sara` | `sara123` |
   | Client (front-office) | `youssef@mail.com` | `client123` |

7. **Email (facultatif)** : dans `Services/EmailService.cs`, remplir `Expediteur` et `MotDePasse`.
   Avec Gmail : activer la validation en deux étapes puis créer un « mot de passe d'application ».
   Tant que ce n'est pas rempli, l'application fonctionne mais écrit « Email NON envoyé » dans le fichier log.
8. **Logs** : bouton « Ouvrir le dossier des logs » dans le back-office (dossier `bin\Debug\net8.0-windows\Logs`).

### Scénario de démonstration conseillé
1. Connexion `admin` → regarder le tableau de bord et les alertes.
2. Types de chambres → ajouter une image à « Suite ».
3. Déconnexion → Client → « Créer un compte client » → se connecter.
4. Rechercher une chambre → Réserver → le bon PDF avec QR Code s'affiche.
5. Déconnexion → `admin` → Réservations → passer la réservation en « Confirmée ».
6. Paiements → ajouter un acompte → le reste à payer diminue, l'alerte change.
7. Exporter une liste en CSV et l'ouvrir dans Excel ; importer des clients depuis un CSV.

---

## 8. Arborescence

```
HotelReservation.sln
EXPLICATION.md
HotelReservation/
├── HotelReservation.csproj
├── App.xaml(.cs)              styles communs + journalisation des erreurs non prévues
├── MainWindow.xaml(.cs)       back-office : menu + zone où s'affichent le tableau de bord et les pages
├── Database/HotelDB.sql       script SQL Server
├── Modeles/                   Personne (abstraite), Utilisateur, Client, TypeChambre, Chambre, Reservation, Paiement, Session
├── Donnees/                   IGestion<T>, BaseDAL (abstraite), 6 DAL + TableauBordDAL
├── Services/                  ListePaginee, Logger, Securite, Saisie, Affichage, CsvService, QrCodeService, EmailService, Notifications
└── Vues/                      fenêtres : LoginWindow, InscriptionWindow, EspaceClientWindow, BonReservationWindow
                               pages (UserControl) : EmployesPage, ClientsPage, TypesChambrePage, ChambresPage,
                               ReservationsPage, PaiementsPage
```

---

## 9. Ce qui a été vérifié et ce qui reste à faire

**Vérifié** : le projet compile sans erreur ni avertissement ; le script SQL a été exécuté sur un vrai SQL Server 2022 ;
toutes les requêtes ADO.NET (connexion, CRUD, disponibilité, paiements, tableau de bord, filtres et pagination)
ont été testées sur cette base.

**Pas pu être vérifié ici** : l'affichage des fenêtres WPF, l'impression PDF et l'envoi réel d'email
(il faut Windows) : à tester sur votre PC avec le scénario ci-dessus.

**Hypothèses** (à adapter si votre professeur attend autre chose) :
- Front-office en **WPF** (l'énoncé autorise « Desktop ou Web »).
- « Excel » = fichiers **CSV** ouverts par Excel.
- Une réservation faite en ligne est « En attente » jusqu'à confirmation par la réception.
- Instance SQL Server nommée `SQLEXPRESS`.

**Livrables encore à préparer par le groupe** : le rapport (cahier des charges, conception, mise en œuvre),
la présentation PowerPoint et le dépôt **GitHub** (le fichier `.gitignore` est déjà prêt).
