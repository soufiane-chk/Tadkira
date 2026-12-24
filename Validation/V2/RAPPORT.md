# Rapport de validation — Tadkira v2
**Date : 18 décembre 2026**

## Environnement et résultats observés

- SDK .NET 8.0.408, runtime ASP.NET Core 8.0.15, Linux Debian 13
- MariaDB 11.8.9, base de test isolée et créée automatiquement par les migrations
- Cible du fournisseur : MariaDB 10.4 (compatibilité XAMPP)
- Configuration Release
- Restauration des packages NuGet : réussie
- Compilation : **0 erreur, 0 avertissement**
- xUnit : **25 tests réussis sur 25 (13 unitaires, 12 intégration), 0 échec, 0 ignoré**
- Durée du passage final xUnit : 8,32 secondes (hors compilation et préparation du serveur)

Le fichier Validation.trx contient le rapport original de l'exécution. L'exception MariaDB de type deadlock parfois présente dans les journaux est attendue dans le test de concurrence : elle a été gérée par l'application, sans survente ni échec du test.

## Couverture

| Domaine | Vérifications | Résultat |
|---|---|---|
| Modèles | Quotas, prix, nom du profil | OK |
| Services | Codes uniques formatés, PNG QR, PDF, formatage MAD | OK |
| Statistiques | Taux d'occupation et présence, y compris capacité nulle | OK |
| Schéma | Migrations réellement appliquées, rôles présents, aucun compte de démo dans Testing | OK |
| Achat | Prix, quotas, email, quantités invalides, événement passé ou brouillon, achats simultanés | OK |
| Annulation | Propriété, 48 h, libération des places, billet déjà scanné | OK |
| HTTP | Catalogue, connexion, redirections par rôle, contrôle de propriété | OK |
| Billets | Téléchargement PDF, PNG, email de confirmation | OK |
| Scan | Inconnu, autorisé, déjà utilisé, autre organisateur, double scan concurrent | OK |
| Gestion | Création, modification, catégorie de billet, dépublication, export CSV, suppression | OK |
| Comptes | Inscription, profil, mot de passe, protection anti-CSRF, changements de rôle administrateur | OK |

## Vérification supplémentaire (application réellement démarrée)

Sur une autre base de démonstration temporaire :
- Accueil : HTTP 200 ; catalogue : HTTP 200.
- 7 utilisateurs, 8 événements, 16 types de billets, 508 commandes, 1 250 billets, 1 migration.
- Deuxième démarrage : HTTP 200 ; tous les nombres ci-dessus sont restés identiques.
- Base héritée sans historique EF : démarrage refusé avec un message explicite ; table témoin et ligne existante conservées.

## Correction détectée par la validation

Le premier passage a réussi 22 tests sur 23. Deux achats simultanés déclenchaient parfois un deadlock encapsulé par Pomelo dans plusieurs exceptions. Le traitement du conflit a été corrigé : une seule commande est enregistrée pour une dernière place ; l'autre reçoit un message d'échec propre. Les tests finaux, enrichis de deux scénarios de comptes, ont tous réussi.

## Limites

Le serveur MySQL/MariaDB de la machine Windows cible n'a pas été testé. Relancer Verifier.ps1 avec XAMPP actif. Les tests HTTP vérifient le comportement serveur et les fichiers générés, non le rendu graphique sur un navigateur réel ni l'accès physique à la webcam. Les paiements, remboursements et emails sont des simulations. Il ne s'agit pas d'une certification de sécurité ou de production.
