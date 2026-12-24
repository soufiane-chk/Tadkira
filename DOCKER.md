# Tadkira V3 — Docker

Cette configuration sert à une **démonstration locale**, pas à publier un service sur Internet. Le paiement et le mail restent simulés. Elle est compatible avec le lancement habituel hors Docker.

## 1. Lancer chez Soufiane (Windows)

Installer ou démarrer Docker Desktop en mode conteneurs Linux. Décompresser le ZIP et ouvrir PowerShell dans le dossier contenant `Dockerfile`, `compose.yaml` et `Billetterie.sln`.

```powershell
docker version
docker compose version
Copy-Item .env.example .env
notepad .env
```

Renseigner `TADKIRA_DB_PASSWORD` (mot de passe alphanumérique de la base) et `TADKIRA_DEMO_PASSWORD` (mot de passe local des comptes de démonstration, au moins 8 caractères, dont un chiffre et une lettre minuscule). Choisir deux valeurs différentes avant le premier lancement. Ne pas partager `.env`.

```powershell
docker build -t tadkira:3.0 .
docker compose config --quiet
docker compose up -d
docker compose ps
docker compose logs -f web
```

Attendre le message indiquant que l'application écoute sur le port 8080 ; Ctrl+C quitte seulement le suivi des logs. Ouvrir http://localhost:8080.

Le premier démarrage crée automatiquement une base vide, applique les migrations EF Core, génère les comptes et les événements fictifs. Les anciens enregistrements de XAMPP ne sont pas importés.

| Rôle | Adresse |
|---|---|
| Administrateur | admin@tadkira.ma |
| Organisateur | organisateur@tadkira.ma |
| Participant | participant@tadkira.ma |

Utiliser pour chacun le mot de passe `TADKIRA_DEMO_PASSWORD` choisi dans son fichier local `.env`.

## 2. Publier l'image sur Docker Hub

Créer un compte Docker Hub et un dépôt public nommé `tadkira` (ou privé, avec les droits de lecture pour votre ami). Un dépôt public rend l'image accessible à tous : vérifiez qu'elle ne contient pas de données personnelles ni de secrets. Le dépôt GitHub du code reste facultatif.

Dans PowerShell, remplacer `VOTRE_PSEUDO` par le nom de votre compte Docker Hub :

```powershell
docker login
docker tag tadkira:3.0 VOTRE_PSEUDO/tadkira:3.0
docker push VOTRE_PSEUDO/tadkira:3.0
```

La commande publie l'image de l'application uniquement. MariaDB sera téléchargée séparément depuis le registre officiel. Votre base locale et les volumes ne sont pas publiés.

## 3. Lancer chez votre ami

Envoyer seulement `compose.yaml` et `.env.example`, ou ce dossier complet. Votre ami doit avoir Docker Desktop (conteneurs Linux), mais pas .NET ni XAMPP. Les commandes sont prévues pour Windows PowerShell.

```powershell
Copy-Item .env.example .env
notepad .env
```

Modifier `TADKIRA_IMAGE` pour qu'elle indique `VOTRE_PSEUDO/tadkira:3.0` (avec votre vrai pseudo). Choisir ses propres mots de passe de base et de démonstration avant le premier lancement. Si le dépôt est privé, il doit se connecter à Docker Hub avec un compte autorisé.

```powershell
docker compose pull
docker compose up -d
docker compose ps
docker compose logs -f web
```

Puis ouvrir http://localhost:8080. Il aura la même version du site, mais ses propres données de démonstration. L'image construite normalement cible l'architecture de votre machine (généralement amd64 sur PC Windows) ; si son appareil utilise ARM, il faudra une image compatible.

## 4. Arrêter, redémarrer et dépanner

```powershell
docker compose stop
docker compose start
docker compose logs --tail 100 web
docker compose logs --tail 100 db
docker compose down
```

`down` arrête et retire les conteneurs, sans effacer les volumes. **Ne pas lancer `docker compose down -v`** si vous voulez conserver les données, les affiches ajoutées et les clés de session. Le mot de passe de base et celui des comptes doivent rester cohérents avec ceux choisis lors de la création du volume. En cas de port 8080 déjà occupé, modifier `TADKIRA_PORT=8081` dans le fichier .env puis relancer `docker compose up -d`.

Pour mettre à jour après une modification du code, reprendre les étapes de construction et publication avec un nouveau tag (ex. 3.1), puis changer `TADKIRA_IMAGE` chez votre ami et relancer `pull` et `up -d`.

## 5. Vérifications avant la soutenance

- Catalogue et illustrations, connexion avec les trois rôles.
- Création d'un événement, achat simulé, PDF avec QR, boîte mail simulée.
- Création d'un événement commençant dans 15 à 25 minutes, achat et scan du QR ; refus au second scan.
- Webcam sur localhost dans un navigateur compatible ou lecture d'une image PNG.
- Arrêt/redémarrage : vérifier que les événements et affiches ajoutés sont toujours présents.

Le port Web est limité à localhost ; l'accès à distance et le déploiement HTTPS nécessitent une autre configuration. La V3 Docker n'a pas été exécutée dans l'environnement de préparation (Docker et .NET non disponibles) : réaliser les vérifications ci-dessus sur le PC avant publication. Le rapport de tests V2 n'est pas un rapport Docker/V3.
