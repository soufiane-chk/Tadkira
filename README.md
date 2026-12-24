# Tadkira V3 — Billetterie d'événements avec QR code

Projet du module .NET · **ASP.NET Core MVC (.NET 8)** · **MySQL (XAMPP)** · **Entity Framework Core**

Tadkira (« billet » en arabe) est une plateforme de billetterie. Des organisateurs y créent leurs événements et mettent des billets en vente. Les participants achètent leurs places et reçoivent leurs billets en PDF, chacun avec un QR code. À l'entrée, l'organisateur scanne ce QR code avec la caméra de son ordinateur ou de son téléphone.

## Nouveautés V3

- Huit illustrations originales générées pour les catégories et les événements de démonstration, disponibles hors ligne. Les affiches téléversées restent prioritaires, et aucune donnée de démonstration existante n'est modifiée.
- Contrôle des billets : de 30 minutes avant à 6 heures après l'heure de début de l'événement (heure locale du serveur). Ce délai est une règle de projet, modifiable dans `Services/FenetreScan.cs`. Le serveur refuse un nouveau scan hors de ce créneau.
- Lecture d'un QR code à partir d'un fichier image et téléchargement individuel du QR en PNG. La lecture du fichier se fait dans le navigateur, sans upload de l'image au serveur.
- Contrôle de la taille, de l'extension et de la structure des affiches JPG, PNG et WEBP fixes. Il ne s'agit pas d'un décodeur complet ni d'une certification de sécurité.
- Nouveaux cas de tests xUnit pour les bornes du contrôle et les fichiers invalides ; les anciens tests de scan utilisent désormais un événement proche de son début.
- Paiements, remboursements et emails toujours simulés. Aucune nouvelle dépendance NuGet, aucune nouvelle migration.

**Vérification V3 :** le SDK .NET n'était pas disponible dans l'environnement de modification. Exécuter `Verifier.ps1` sur Windows avec XAMPP avant la soutenance. Le rapport dans `Validation/V2/` est celui de l'ancienne version et ne constitue pas un résultat V3. Voir `Validation/V3.md`.


---

## Lancement Docker (sans installer .NET ni XAMPP)

Voir [DOCKER.md](DOCKER.md) pour compiler, démarrer et partager cette version sur Docker Hub. Le mode Docker utilise une base MariaDB autonome et des données de démonstration distinctes du PC.

---

## 1. Lancer le projet (5 minutes)

### Prérequis
- **Visual Studio 2022** avec la charge de travail « Développement web et ASP.NET » (inclut .NET 8)
- **XAMPP** (MySQL/MariaDB)

### Étapes
1. Ouvrir le **XAMPP Control Panel** et cliquer sur **Start** à côté de **MySQL**.
2. Ouvrir `Billetterie.sln` dans Visual Studio.
   Au premier chargement, Visual Studio télécharge les paquets NuGet (connexion Internet nécessaire).
3. Appuyer sur **F5** (profil `https`). Si Visual Studio propose de faire confiance au certificat de développement, accepter.

C'est tout ! Au premier lancement en mode Development, l'application **crée automatiquement la base `billetterie_db`**, applique les migrations EF Core et insère les données de démonstration (8 événements et des ventes simulées). Vous pouvez voir la base dans phpMyAdmin (http://localhost/phpmyadmin), en démarrant également Apache dans XAMPP.

> **Mot de passe MySQL** : la chaîne de connexion se trouve dans `Billetterie.Web/appsettings.json`.
> Par défaut, XAMPP utilise `root` sans mot de passe. Si vous en avez défini un, modifiez `Password=`.

> **Base issue de l'ancienne version :** si la base avait été créée par `EnsureCreated`, elle ne possède pas d'historique de migrations. Cette version refuse de l'écraser. Sauvegardez-la (export SQL phpMyAdmin) puis utilisez un nouveau nom de base dans la chaîne de connexion, par exemple `billetterie_v2_db`. Ne supprimez jamais une base contenant des données à conserver. Si vous voulez reprendre ces données, une migration de reprise spécifique doit être préparée.
> Les migrations futures s'appliquent sans recréer la base. La version MariaDB cible est configurée dans `Database:ServerVersion` (par défaut 10.4 pour XAMPP). Pour un serveur MySQL, indiquez une version compatible au format `8.0.36-mysql`.

### Comptes de démonstration (mot de passe local)

Créés et affichés uniquement en mode Development si `DemoData:Enabled` vaut `true`. Utiliser une base vide séparée pour toute autre utilisation.

| Rôle         | Email                     | Ce qu'il peut faire |
|--------------|---------------------------|---------------------|
| Admin        | `admin@tadkira.ma`        | Tout + gestion des utilisateurs et des rôles |
| Organisateur | `organisateur@tadkira.ma` | Créer des événements, voir les stats, scanner |
| Organisateur | `bde@tadkira.ma`          | (2e organisateur, pour montrer le cloisonnement) |
| Participant  | `participant@tadkira.ma`  | Acheter des billets, PDF, annuler |

Dans Docker, renseignez les deux mots de passe dans votre fichier local `.env` (voir DOCKER.md). Hors Docker, définissez une valeur locale pour `DemoData:Password` avant le démarrage en mode Development, par exemple via les secrets utilisateur .NET ou la variable d’environnement `DemoData__Password`. Choisissez au moins 8 caractères, dont un chiffre et une lettre minuscule. Sur la page de connexion, cliquer sur un email le renseigne automatiquement ; saisir ensuite le mot de passe local.

---

## 2. Fonctionnalités

**Participant**
- Mon profil : modification du nom et du téléphone, changement du mot de passe authentifié
- Catalogue avec recherche et filtres (ville, catégorie, événements passés)
- Page de l'événement : types de billets (Standard, VIP, Étudiant…), places restantes en temps réel, alerte « dernières places »
- Achat avec un **paiement simulé** (carte de test), limite par commande, contrôle du quota
- **Billets PDF** avec QR code (un billet par page)
- **Email de confirmation simulé** avec les billets en pièces jointes (menu « Ma boîte mail »)
- « Mes billets » : affichage du QR code en grand, téléchargement, **annulation** gratuite jusqu'à 48 h avant l'événement (les places sont libérées)

**Organisateur**
- Création et modification d'événements (avec affiche facultative), publication ou brouillon
- Gestion des types de billets : prix, quota, maximum par commande. On ne peut pas supprimer un type déjà vendu ni descendre sous le nombre de billets vendus.
- **Scanner** : lecture du QR code par la caméra, un fichier image ou une saisie manuelle, écran vert ou rouge avec un bip, compteur des entrées. Un billet ne passe qu'**une seule fois**.
- **Tableau de bord** : recettes, billets vendus, taux de remplissage, taux de présence, graphiques (ventes sur 30 jours, répartition par type, recettes par événement), dernières commandes
- Liste des participants et **export CSV** (ouvrable dans Excel)

**Admin**
- Voit et gère tous les événements
- Gestion des utilisateurs et changement de rôle
- Accès à tous les emails envoyés

---

## 3. Architecture

```
Billetterie.Web/
├── Controllers/          → logique des pages (un contrôleur par espace)
│   ├── HomeController        accueil
│   ├── AccountController     inscription, connexion, déconnexion
│   ├── EvenementsController  catalogue public + détail
│   ├── AchatController       panier → paiement → confirmation
│   ├── MesBilletsController  billets, QR, PDF, annulation
│   ├── EmailsController      boîte mail simulée
│   ├── GestionController     CRUD événements + types de billets + participants (organisateur)
│   ├── ScanController        contrôle d'entrée (API JSON appelée en AJAX)
│   ├── TableauDeBordController statistiques
│   └── AdminController       utilisateurs et rôles
├── Models/               → entités (tables de la base)
│   └── ViewModels/       → objets échangés entre contrôleurs et vues
├── Services/             → logique métier réutilisable
│   ├── CommandeService       achat (transaction + contrôle des quotas) et annulation
│   ├── QrCodeService         génération des QR codes (QRCoder)
│   ├── BilletPdfService      génération des PDF (QuestPDF)
│   ├── EmailService          envoi d'emails simulé
│   └── GenerateurCodes       codes de billets aléatoires sécurisés
├── Data/
│   ├── ApplicationDbContext  configuration Entity Framework (relations, index)
│   ├── DbSeeder              migrations et données de démo
│   └── ApplicationDbContextFactory  création du contexte pour les outils EF Core
├── Migrations/           → schéma versionné EF Core
├── Views/                → pages Razor (.cshtml)
└── wwwroot/              → CSS, JS, bibliothèques (Bootstrap, Chart.js, html5-qrcode)
```

### Modèle de données

```
Utilisateur (Identity) 1 ──── * Evenement        (organisateur)
Evenement              1 ──── * TypeBillet       (Standard, VIP…)
Utilisateur            1 ──── * Commande         (acheteur)
Commande               1 ──── * Billet
TypeBillet             1 ──── * Billet
Commande               1 ──── * EmailSimule
```

### Points techniques à présenter
- **Pas de survente** : l'achat se fait dans une **transaction SERIALIZABLE**, et les places restantes sont recalculées à l'intérieur de la transaction (`CommandeService`).
- **Pas de double entrée** : le scan utilise un `UPDATE … WHERE Statut = Valide` atomique (`ExecuteUpdateAsync`). Si deux agents scannent le même billet en même temps, un seul réussit.
- **Codes impossibles à deviner** : `RandomNumberGenerator` (cryptographique), au format `TK-XXXX-XXXX-XXXX`, sans les caractères ambigus 0/O et 1/I.
- **Sécurité** : ASP.NET Core Identity (mots de passe hachés), rôles avec `[Authorize(Roles=…)]`, jetons anti-CSRF sur tous les formulaires. Un organisateur ne voit que **ses** événements, et chaque billet n'est visible que par son propriétaire, l'organisateur concerné ou l'admin.
- **Historique conservé** : un événement qui a déjà des ventes n'est pas supprimé mais dépublié, et le prix payé est enregistré sur chaque billet.

### Bibliothèques utilisées
| Paquet NuGet | Rôle |
|---|---|
| Pomelo.EntityFrameworkCore.MySql | Accès à MySQL/MariaDB avec EF Core |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | Comptes, mots de passe, rôles |
| QRCoder | Génération des QR codes |
| QuestPDF | Génération des billets PDF (licence Community, gratuite pour un usage étudiant) |

Le projet de tests `Billetterie.Tests` (dans la solution) contient les tests unitaires xUnit et les tests d'intégration HTTP sur une véritable base MariaDB/MySQL.

Côté navigateur, les bibliothèques sont incluses dans `wwwroot/lib`, donc aucune connexion Internet n'est nécessaire pendant la démo : Bootstrap 5, Bootstrap Icons, Chart.js et html5-qrcode.

---

## 4. Scénario de démo conseillé (≈ 7 min)

1. Se connecter en **organisateur** et créer un événement « Démo soutenance Tadkira » dont l'heure de début est dans **15 à 25 minutes**. Ajouter un type Standard avec 30 places et un prix de 50 MAD, puis publier l'événement. Utiliser l'heure locale du PC.
2. Se connecter en **participant**, retrouver cet événement dans le catalogue, choisir 2 billets et payer avec la carte de démonstration `4242 4242 4242 4242`, expiration future (ex. `12/29`), CVC `123`.
3. Page de confirmation : télécharger le PDF, ouvrir la boîte mail simulée puis « Mes billets ». Ouvrir un billet et télécharger son QR en PNG.
4. Se reconnecter en **organisateur** : ouvrir le tableau de bord puis le scanner pour l'événement de démo.
5. Lire le QR en utilisant la webcam, ou l'image PNG téléchargée, ou la saisie manuelle. Premier scan : « Entrée autorisée ». Répéter après 3 secondes en mode caméra (ou directement en mode fichier/saisie) : « Déjà scanné ».
6. Sélectionner un événement futur hors créneau pour montrer le contrôle horaire. Pour vérifier concrètement le refus, il faut disposer d'un billet valide de cet événement.
7. *(Bonus)* Se connecter en **admin** et montrer la gestion des rôles.

> Préparer l'événement de démonstration le jour de la soutenance : les anciens événements à plusieurs jours ne sont plus scannables avant leur ouverture. Le participant doit acheter son billet avant le début de l'événement.


---

## 5. Répartition du travail (binôme)

| Membre A — Côté participant | Membre B — Côté organisateur |
|---|---|
| Catalogue et page de l'événement | Création et modification d'événements, types de billets |
| Tunnel d'achat + `CommandeService` (transaction, quotas) | Scanner (caméra + `ExecuteUpdate` atomique) |
| Génération des QR codes et des PDF | Tableau de bord (statistiques + Chart.js) |
| Emails simulés, annulation | Admin, rôles et sécurité (Identity) |

---

## 6. Vérifier le projet AVANT de le lancer

Démarrez MySQL dans XAMPP, puis ouvrez PowerShell dans le dossier contenant `Billetterie.sln`. Avec .NET SDK 8 :

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Verifier.ps1
```

Ce script restaure NuGet, compile en Release, exécute les tests unitaires et les tests d'intégration, et écrit le résultat TRX dans `RapportsTests`. En cas d'échec, il s'arrête. Les tests n'utilisent jamais la base `billetterie_db` : ils créent une base `tadkira_test_<GUID>` puis la suppriment. Le compte de test doit avoir les droits CREATE/DROP sur cette base temporaire. Si XAMPP utilise un mot de passe ou un autre port, passez votre chaîne au script ou configurez `TADKIRA_TEST_CONNECTION` dans PowerShell.

Commandes manuelles :

```powershell
dotnet restore
dotnet build -c Release
$env:TADKIRA_TEST_CONNECTION = "Server=127.0.0.1;Port=3306;User=root;Password=;"
dotnet test -c Release
Remove-Item Env:TADKIRA_TEST_CONNECTION
```

Sans la variable, seuls les tests unitaires sont exécutés ; les tests MariaDB sont explicitement marqués ignorés. Le script Verifier configure la variable et n'ignore donc pas ces tests. Évitez de lancer ces tests sur un serveur de production.

## 7. Faire évoluer la base

Le dossier Migrations contient une migration initiale générée par EF Core. Au démarrage, la migration est automatiquement appliquée.

Pour créer une nouvelle migration après modification des modèles :

```powershell
dotnet tool restore
dotnet ef migrations add NomDeLaModification --project Billetterie.Web
```

Attention : les migrations doivent être relues et testées sur une base de test avant application à des données réelles. La fabrique de conception utilise MariaDB 10.4 (cible XAMPP), sans nécessiter une connexion pour générer la migration.

## 8. Limites et utilisation

- Paiement, remboursement et email restent **simulés** ; ne pas saisir de vraies coordonnées bancaires.
- L'interface et les bibliothèques Bootstrap, Chart.js et html5-qrcode ont été conservées. La V2 avait des tests HTTP du scan ; la V3 doit être revalidée sur le PC, y compris la lecture de QR depuis un fichier et la caméra via HTTPS.
- Les comptes de démonstration, `root` sans mot de passe et l'initialisation automatique sont destinés à la démonstration locale, pas à un déploiement public. En production, il faudrait notamment un utilisateur DB dédié, des secrets hors du dépôt, un compte administrateur provisionné de façon sûre et une politique de gestion des organisateurs.
- Le profil permet de changer son mot de passe lorsqu'on est connecté ; une récupération par email exige un vrai service de messagerie.
- Les tests d'intégration vérifient le comportement serveur, pas tous les navigateurs, la webcam ou le rendu visuel.
