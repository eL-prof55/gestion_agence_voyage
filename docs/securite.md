# Sécurité

| Protection | Comment | Où dans le code |
|---|---|---|
| Mots de passe | Jamais stockés en clair, seulement une empreinte (hachage) | `Fonctionnalites/Securite` |
| Blocage | Compte bloqué après plusieurs échecs, 10 essais par minute maximum par poste | `ServiceDeConnexion`, `Program.cs` |
| Code à 6 chiffres | Double authentification TOTP (Google Authenticator) | `AlgorithmeTotp`, `ServiceDeLaDoubleAuthentification` |
| Jeton | Chaque requête porte un jeton signé ; il expire | `GenerateurDeJeton` |
| Rôles | Chaque route vérifie le rôle (`[Authorize(Roles = ...)]`) | `MboaTrip.Commun/Roles` |
| Base de données | Aucun poste ne se connecte à MySQL, seulement le serveur | Architecture |
| Documents | Photos de CNI chiffrées (AES), supprimées après un délai | `ServiceDesDocumentsProteges` |
| Sauvegardes | Sauvegarde MySQL chiffrée chaque soir | `ServiceDesSauvegardes` |
| Journal | Chaque action importante est tracée avec l'employé et le poste | `OperationsTracees` |
| Secrets | `appsettings.json` exclu de GitHub par le `.gitignore` | `.gitignore` |
| En-têtes | En-têtes de sécurité HTTP ajoutés à chaque réponse | `Program.cs` |

## Ce que l'application ne fait jamais
- Demander ou garder le code PIN Mobile Money ou un numéro de carte bancaire.
- Afficher un mot de passe en clair.
- Laisser un poste écrire directement dans la base.
