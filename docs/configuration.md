# Configuration du serveur (`appsettings.json`)

Copier `MboaTrip.Serveur/appsettings.Exemple.json` en `appsettings.json` et remplir. Ce fichier n'est **jamais** poussé sur GitHub.

| Réglage | Rôle |
|---|---|
| `BaseDeDonnees:ChaineDeConnexion` | Connexion à MySQL (voir [installation-mysql.md](installation-mysql.md)) |
| `Jeton:CleSecrete` | Clé qui signe les jetons de connexion, 64 caractères aléatoires |
| `Jeton:DureeDeValiditeEnHeures` | Durée d'une session avant de devoir se reconnecter |
| `Securite:NombreMaximumDEchecs` et `DureeDuBlocageEnMinutes` | Blocage d'un compte après trop d'erreurs de mot de passe |
| `Securite:DoubleAuthentificationObligatoirePour` | Rôles qui doivent activer le code à 6 chiffres |
| `Securite:CleDesDocuments` | Clé qui chiffre les photos de CNI et les sauvegardes |
| `PremierAdministrateur:Identifiant` | Identifiant du premier administrateur créé sur une base vide |
| `PremierAdministrateur:MotDePasseTemporaire` | 12 caractères minimum, à changer à la première connexion |
| `Gps` | Vitesse limite hors agglomération, tolérance, délai avant l'alerte « GPS silencieux » |
| `AssistantIA:CleApi` | Clé de l'API Claude pour l'assistant (facultatif) |
| `Sauvegardes` | Dossier, heure, durée de conservation et chemin de `mysqldump` |
| `Email` | Serveur SMTP pour envoyer les rapports (facultatif) |
| `Rapports` | Heure du rapport journalier, envoi automatique |
| `AgencyWatch` | Surveillance automatique et intervalle entre deux vérifications |
| `Kestrel` | Adresse et port du serveur (5080 par défaut) |
| `DonneesDeDemonstration:AjouterLaFlotteDExemple` | `false` pour ne pas remplir la base avec des exemples |

Générer une clé aléatoire dans PowerShell :
```powershell
$o=New-Object byte[] 48; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($o); [Convert]::ToBase64String($o)
```

Mot de passe administrateur oublié : créer `MboaTrip.Serveur/reinitialisation.json` :
```json
{ "Identifiant": "600000001", "NouveauMotDePasseTemporaire": "AU_MOINS_12_CARACTERES", "DesactiverLaDoubleAuthentification": true }
```
Au démarrage, le serveur applique la réinitialisation puis supprime le fichier.
