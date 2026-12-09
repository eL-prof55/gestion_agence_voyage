# Configuration du serveur (`appsettings.json`)

Copier `MboaTrip.Serveur/appsettings.Exemple.json` en `appsettings.json` et remplir. Ce fichier n'est **jamais** poussé sur GitHub.

| Réglage | Rôle |
|---|---|
| `ConnectionStrings` | Connexion à MySQL (voir [installation-mysql.md](installation-mysql.md)) |
| `Jeton:CleSecrete` | Clé qui signe les jetons de connexion, 64 caractères aléatoires |
| `PremierAdministrateur:Identifiant` | Identifiant du premier administrateur créé sur une base vide |
| `PremierAdministrateur:MotDePasseTemporaire` | 12 caractères minimum, à changer à la première connexion |
| `Securite:CleDesDocuments` | Clé qui chiffre les photos de CNI et les sauvegardes |
| `Securite:DoubleAuthentificationObligatoirePour` | Rôles qui doivent activer le code à 6 chiffres |
| `AssistantIA:CleApi` | Clé de l'API Claude pour l'assistant (facultatif) |
| `Sauvegardes:Dossier` et `Heure` | Où et quand faire la sauvegarde chiffrée |
| `Emails` | Serveur SMTP pour envoyer les rapports (facultatif) |
| `DonneesDeDemonstration:Activer` | Remplir la base avec des exemples |

Générer une clé aléatoire dans PowerShell :
```powershell
$o=New-Object byte[] 48; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($o); [Convert]::ToBase64String($o)
```

Mot de passe administrateur oublié : créer `MboaTrip.Serveur/reinitialisation.json` :
```json
{ "Identifiant": "600000001", "NouveauMotDePasseTemporaire": "AU_MOINS_12_CARACTERES", "DesactiverLaDoubleAuthentification": true }
```
Au démarrage, le serveur applique la réinitialisation puis supprime le fichier.
