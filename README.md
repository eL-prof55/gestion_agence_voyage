# MboaTrip – Touristique Express

Application de gestion d'une agence de voyage interurbaine au Cameroun, réservée au personnel.
Chaque employé se connecte depuis un poste du réseau local et travaille dans l'espace de son rôle.

Projet de groupe – KEYCE Informatique & Intelligence Artificielle, Bachelor 2.

## Architecture

| Projet | Rôle | Technologies |
|---|---|---|
| `MboaTrip.Serveur` | API centrale : règles métier, sécurité, base de données | ASP.NET Core .NET 9, Entity Framework Core, Pomelo MySQL, QuestPDF |
| `MboaTrip.Postes` | Application des employés | WPF écrit entièrement en C# (sans XAML) |
| `MboaTrip.Commun` | Contrats partagés : données échangées, rôles, règles | Bibliothèque .NET |

Aucun poste ne se connecte directement à MySQL : tout passe par le serveur, avec un jeton de connexion.

## Fonctionnalités

- **Billetterie** : vente en 3 étapes (où aller → identification → billet), 3 types de bus, classe VIP seulement dans le Grand porteur, plan des sièges en 3D, aller-retour, bagages, billet imprimé avec photo pour les VIP.
- **Clients** : lecture de la CNI par webcam, scanner ou fichier ; carte de fidélité (-10 % à partir de 5 voyages).
- **Caisses** : 3 caisses, fond de caisse, comptage par coupures, écarts et alertes.
- **Voyages** : trajets créés par l'administrateur, départs programmés par la réceptionniste, contrôle des conflits de bus et de chauffeurs.
- **GPS** : « Ma route » pour le chauffeur (carte, durée, radars), simulateur de trajet, suivi des bus.
- **Terrain** : missions du jour, contrôle avant départ, signalements, bouton d'urgence, appel au réparateur.
- **Flotte** : dossier de chaque bus, Bus Health, interventions mécaniques, entretien, carburant et dépenses.
- **Rapports** : rapports du jour, du mois ou d'une période en PDF et par e-mail, rentabilité par bus, Agency Watch.
- **Assistant IA** : répond aux questions selon le rôle.
- **Sécurité** : mots de passe hachés, blocage après plusieurs échecs, code à 6 chiffres, sauvegardes chiffrées, journal des actions.
- **Confort de travail** : voyant de l'état du serveur, recherche dans le menu (Ctrl+F), page « Mon profil », export des ventes vers Excel.

## Documentation

Toute la documentation est dans le dossier [`docs/`](docs/README.md) : architecture, rôles et menus, base de données, configuration, sécurité, guide de chaque rôle et FAQ.

## Rôles

Administrateur, caissière, réceptionniste, comptable, chauffeur, hôtesse, réparateur.

## Installation

1. Installer **Visual Studio 2022 ou plus récent** avec .NET 9, et **MySQL 8**.
2. Cloner le dépôt :
   ```
   git clone https://github.com/VOTRE_COMPTE/MboaTrip.git
   ```
3. Dans `MboaTrip.Serveur`, copier `appsettings.Exemple.json` en `appsettings.json`, puis remplir :
   - la chaîne de connexion MySQL ;
   - `Jeton:CleSecrete` (64 caractères aléatoires) ;
   - `PremierAdministrateur` (mot de passe temporaire de 12 caractères minimum) ;
   - `Securite:CleDesDocuments`.

   Ce fichier ne doit **jamais** être poussé sur GitHub (il est dans le `.gitignore`).
4. Ouvrir `MboaTrip.slnx`, lancer **MboaTrip.Serveur**, puis **MboaTrip.Postes**.

Au premier démarrage, le serveur crée les tables, le premier administrateur et des données de démonstration
(bus, trajets, une semaine de départs, un employé par rôle avec le mot de passe `Mboa2026`, à changer à la première connexion).

Mot de passe oublié : créer `MboaTrip.Serveur/reinitialisation.json` (voir `ReinitialisationDUnMotDePasse.cs`), puis relancer le serveur.

## Organisation du groupe

| Membre | Module | Branche |
|---|---|---|
| Membre 1 – Fabila (chef de projet) | Base, sécurité, connexion, navigation | `main` |
| Membre 2 | Billetterie, clients, fidélité | `module-billetterie` |
| Membre 3 | Caisses, départs, planning, personnel | `module-caisses-planning` |
| Membre 4 | Flotte, réparations, terrain, GPS | `module-flotte-gps` |
| Membre 5 | Réception, rapports, alertes, assistant IA | `module-reception-rapports` |

Chaque module contient sa partie dans `MboaTrip.Commun`, `MboaTrip.Serveur/Fonctionnalites` et `MboaTrip.Postes/Ecrans`.

## Règles de travail

- Une branche par module ou par correction, jamais de push direct sur `main`.
- Une Pull Request relue par le chef de projet avant chaque fusion.
- Avant chaque commit, `git status` ne doit montrer ni `appsettings.json`, ni `bin/`, ni `obj/`, ni `DocumentsProteges/`.
