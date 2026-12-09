# Architecture de MboaTrip

MboaTrip est découpé en **3 projets** dans la solution `MboaTrip.slnx`.

| Projet | Type | Rôle |
|---|---|---|
| `MboaTrip.Serveur` | API ASP.NET Core (.NET 9) | Toutes les règles métier, la sécurité et l'accès à MySQL |
| `MboaTrip.Postes` | Application WPF (C# sans XAML) | L'écran de chaque employé, sur les PC du réseau local |
| `MboaTrip.Commun` | Bibliothèque .NET | Les données échangées (records), les rôles et les règles partagées |

## Schéma

```mermaid
flowchart LR
    subgraph Agence["Réseau local de l'agence"]
        P1["Poste caissière"]
        P2["Poste réceptionniste"]
        P3["Poste administrateur"]
        P4["Poste chauffeur"]
    end
    P1 -- "HTTP + jeton" --> S["MboaTrip.Serveur<br/>API ASP.NET Core"]
    P2 -- "HTTP + jeton" --> S
    P3 -- "HTTP + jeton" --> S
    P4 -- "HTTP + jeton" --> S
    S -- "Entity Framework Core" --> DB[("MySQL<br/>35 tables")]
    S -- "HTTPS" --> OSRM["OSRM<br/>calcul des routes"]
    S -- "HTTPS" --> IA["API Claude<br/>assistant IA"]
    S -- "SMTP" --> MAIL["E-mails des rapports"]
```

## Pourquoi un serveur au milieu ?

- **Aucun poste ne se connecte directement à MySQL** : le mot de passe de la base reste sur le serveur.
- Les règles (prix, places libres, droits de chaque rôle) sont vérifiées **une seule fois**, sur le serveur.
- Chaque requête porte un **jeton** obtenu à la connexion : le serveur sait qui fait quoi.

## Organisation du code

Chaque fonctionnalité a le même nom dans les 3 projets :

| Fonctionnalité | Commun | Serveur | Postes |
|---|---|---|---|
| Billets | `MboaTrip.Commun/Billets` | `Fonctionnalites/Billets` | `Ecrans/Billets` |
| Caisses | `MboaTrip.Commun/Caisses` | `Fonctionnalites/Caisses` | `Ecrans/Caisses` |
| Flotte | `MboaTrip.Commun/Flotte` | `Fonctionnalites/Flotte` | `Ecrans/Flotte` |

Côté serveur, chaque dossier contient en général :
- une **entité** (table de la base), par exemple `Billet.cs` ;
- un **service** avec les règles, par exemple `ServiceDesBillets.cs` ;
- un **contrôleur** qui expose les routes `api/...`, par exemple `ControleurDesBillets.cs`.

Côté poste, chaque dossier `Serveur/ClientDe...cs` appelle les routes, et chaque dossier `Ecrans/...` contient les pages.
