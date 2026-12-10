# Rôles et menus

Chaque employé ne voit que les pages de son rôle. Le serveur vérifie aussi le rôle à chaque requête : cacher un bouton ne suffit pas.

| Page | Admin | Caissière | Réceptionniste | Comptable | Chauffeur | Hôtesse | Réparateur |
|---|:-:|:-:|:-:|:-:|:-:|:-:|:-:|
| Accueil | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| Personnel | ✓ |  |  |  |  |  |  |
| Smart Planning | ✓ |  | ✓ |  |  |  |  |
| Itinéraires des voyages | ✓ |  | ✓ |  |  |  |  |
| Ma route |  |  |  |  | ✓ | ✓ |  |
| Suivi GPS des bus | ✓ | ✓ | ✓ |  |  |  |  |
| Radars et zones de vitesse | ✓ |  |  |  |  |  |  |
| Rapports | ✓ |  |  | ✓ |  |  |  |
| Agency Watch | ✓ |  |  |  |  |  |  |
| Alertes | ✓ |  |  |  |  |  |  |
| Ma mission du jour |  |  |  |  | ✓ | ✓ |  |
| Appeler le réparateur |  |  |  |  | ✓ | ✓ |  |
| Signaler un problème |  |  | ✓ |  | ✓ | ✓ |  |
| Pannes et signalements | ✓ |  | ✓ |  |  |  | ✓ |
| Interventions mécaniques | ✓ |  |  |  |  |  | ✓ |
| Tableau des départs | ✓ | ✓ | ✓ |  |  |  |  |
| Ma caisse |  | ✓ |  |  |  |  |  |
| Caisses et écarts | ✓ | ✓ |  |  |  |  |  |
| Vendre un billet | ✓ | ✓ |  |  |  |  |  |
| Pré-réserver |  |  | ✓ |  |  |  |  |
| Billets | ✓ | ✓ | ✓ |  |  | ✓ |  |
| Vérifier un billet | ✓ | ✓ | ✓ |  |  | ✓ |  |
| Bagages | ✓ | ✓ | ✓ |  |  |  |  |
| Clients | ✓ | ✓ | ✓ |  |  |  |  |
| Demandes et réclamations | ✓ | ✓ | ✓ |  |  |  |  |
| Départs | ✓ | ✓ | ✓ |  |  | ✓ |  |
| Trajets et tarifs | ✓ |  |  |  |  |  |  |
| Mon planning |  |  |  |  | ✓ | ✓ |  |
| Flotte des bus | ✓ |  | ✓ |  |  |  | ✓ |
| Entretien des bus | ✓ |  |  |  |  |  | ✓ |
| Carburant et dépenses | ✓ |  |  | ✓ |  |  |  |
| Bus Health | ✓ |  | ✓ |  |  |  |  |
| Sécurité de l'agence | ✓ |  |  |  |  |  |  |
| Export des ventes (Excel) | ✓ | ✓ |  | ✓ |  |  |  |
| Assistant IA, Mon profil, Ma sécurité | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |

Les listes de rôles sont dans `MboaTrip.Commun/Roles/Autorisations*.cs` et le menu dans `MboaTrip.Postes/Navigation/MenuDeLEspace.cs`.

## Qui fait quoi

- **Administrateur** : supervise tout, crée les trajets et les tarifs, gère le personnel et la sécurité.
- **Réceptionniste** : programme les voyages (quel bus, quel chauffeur), accueille les clients, pré-réserve.
- **Caissière** : vend les billets et tient sa caisse.
- **Comptable** : suit seulement les comptes (carburant, dépenses, rapports, export des ventes).
- **Chauffeur** : voit sa route, sa mission, signale les problèmes, appelle le réparateur.
- **Hôtesse** : contrôle les billets à l'embarquement et accompagne le voyage.
- **Réparateur** : répare les bus et fait l'entretien.
