# MboaTrip — version finalisée hors développement IA

## Périmètre
Cette version conserve les trois projets (`MboaTrip.Commun`, `MboaTrip.Postes`, `MboaTrip.Serveur`) et les fonctionnalités métier déjà présentes. Les fichiers et comportements du module IA ne sont pas modifiés : le professeur a demandé que l’intégration IA soit réalisée avec Claude séparément.

## Modifications incluses

### Interface
- Palette harmonisée vert forêt, émeraude, champagne et ivoire (`ThemeDeLApplication`).
- Plan des sièges en 3D (`PlanDesSiegesInteractif`) : rotation à la souris, zoom à la molette, choix d'un siège libre par clic.
- Menu de chaque espace : bouton « Changer d'espace » en haut, menu qui défile, caissière qui arrive directement sur « Vendre un billet ».

### Finances et rapports
- Ajout d’une ventilation de la rentabilité par bus dans l’aperçu des rapports et dans le PDF.
- Calcul fondé sur les paiements réellement enregistrés pendant la période ; les remboursements diminuent les recettes.
- Déduction des dépenses directement associées à chaque bus sur la période.
- Présentation explicite du résultat par véhicule pour faciliter la comparaison.
- Note de méthode : les charges communes de l’agence ne sont pas réparties entre les bus ; le résultat par bus est donc une contribution calculée à partir des seules dépenses qui lui sont affectées, pas un bénéfice comptable complet.

### Configuration et sécurité
- Retrait des secrets précédemment présents en clair dans les fichiers de configuration versionnés.
- Vérification au démarrage de la chaîne MySQL et de la clé JWT (minimum 64 caractères).
- Mot de passe temporaire du premier administrateur à configurer en dehors du code (12 caractères minimum, sinon le serveur refuse de créer le compte sur une base vide).
- Récupération d'un mot de passe oublié : fichier `MboaTrip.Serveur/reinitialisation.json`, appliqué une seule fois puis supprimé automatiquement au démarrage du serveur.
- Prise en charge des variables d’environnement ASP.NET Core.

## Configuration obligatoire
Sur le PC serveur, définir les variables d’environnement Windows suivantes avec vos propres valeurs :

```powershell
[Environment]::SetEnvironmentVariable('BaseDeDonnees__ChaineDeConnexion', 'Server=localhost;Port=3306;Database=mboatrip;User=mboatrip_serveur;Password=VOTRE_NOUVEAU_MOT_DE_PASSE;', 'User')
[Environment]::SetEnvironmentVariable('Jeton__CleSecrete', 'UNE_CLE_ALEATOIRE_D_AU_MOINS_64_CARACTERES', 'User')
[Environment]::SetEnvironmentVariable('PremierAdministrateur__MotDePasseTemporaire', 'UN_MOT_DE_PASSE_TEMPORAIRE_LONG', 'User')
```

Fermer puis rouvrir la session ou le terminal. Si le serveur fonctionne comme service Windows, configurer les variables dans l’environnement du compte de service. Changer impérativement l’ancien mot de passe MySQL présent dans l’archive d’origine : il doit être considéré comme compromis. Ne pas exposer le serveur à Internet. Configurer HTTPS et limiter l’accès au réseau local avant un déploiement réel.

## Modules conservés
Billetterie, vérification des billets, clients, départs, trajets, planning, caisses, personnel, flotte, GPS, réparations, alertes, terrain, rapports, sauvegardes, sécurité, double authentification et assistant IA existant sont conservés. Le code IA existant n’a pas été réécrit ni remplacé par une intégration Claude.

## Vérifications et limites
- L’archive ZIP a été vérifiée après génération.
- La compilation .NET/WPF n’a pas pu être exécutée dans l’environnement de préparation (SDK `dotnet` indisponible). Il faut restaurer les packages et compiler sous Visual Studio 2022 avec le SDK .NET 9 avant présentation ou déploiement.
- Tester la nouvelle ventilation avec des paiements, remboursements et dépenses de démonstration ; vérifier que les bus sans recette mais avec dépenses apparaissent bien.
- La base utilise toujours `EnsureCreated()` ; aucune migration destructive n’a été ajoutée. Faire une sauvegarde avant toute évolution du schéma.
- Le mode hors ligne avec synchronisation transactionnelle n’est pas inclus.
- Cette livraison est une version de code à compiler et tester, pas une certification de mise en production.
