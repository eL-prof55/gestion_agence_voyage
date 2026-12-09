# Base de données

MySQL, base créée automatiquement par le serveur au premier démarrage (Entity Framework Core + Pomelo).
Les tables ajoutées plus tard sont créées par `MiseAJourDesTables.cs` (`CREATE TABLE IF NOT EXISTS`), sans perdre les données.

## Personnel et sécurité
| Table | Contenu |
|---|---|
| Employes | Comptes du personnel : identifiant, rôle, mot de passe **haché**, statut |
| FichesDuPersonnel | Permis, contrat, contacts d'urgence |
| IncidentsDuPersonnel | Retards, absences, sanctions |
| TentativesDeConnexion | Chaque essai de connexion, réussi ou non |
| DoublesAuthentifications | Secret **chiffré** du code à 6 chiffres |
| OperationsTracees | Journal des actions (qui a fait quoi, quand, depuis quel poste) |
| SauvegardesEffectuees | Historique des sauvegardes chiffrées |

## Voyages
| Table | Contenu |
|---|---|
| Trajets | Ville de départ, d'arrivée, durée, tarifs |
| Missions | Un bus + un chauffeur (+ hôtesse) pour un horaire |
| Departs | Le départ vendu au guichet, lié à une mission |
| ChangementsDEtatDesDeparts | Historique : programmé, embarquement, parti, arrivé… |
| PositionsDesBus | Positions GPS reçues |
| ZonesDeVitesse | Radars et limitations sur la route |
| TracesDesTrajets | Tracé de la route gardé 90 jours (OSRM) |

## Billetterie et clients
| Table | Contenu |
|---|---|
| Clients | Identité, téléphone, CNI, statut VIP |
| Billets | Siège, classe, prix, paiement, statut |
| PaiementsDesBillets | Chaque encaissement et remboursement |
| EvenementsDesBillets | Historique de chaque billet |
| Bagages | Étiquettes et poids en soute |
| BlocagesDeSieges | Siège retenu quelques minutes pendant la vente |
| CartesDeFidelite | Cartes de fidélité délivrées |
| ReductionsDeFidelite | Réduction de 10 % appliquée à un billet |
| DemandesDeLaReception | Demandes et réclamations des clients |

## Caisses
| Table | Contenu |
|---|---|
| SessionsDeCaisse | Ouverture, fermeture, comptage, écart |
| DepensesDeCaisse | Sorties d'argent de la caisse |
| AlertesDeLAgence | Alertes (écarts, retards, bus en panne…) |

## Flotte et terrain
| Table | Contenu |
|---|---|
| Bus | Immatriculation, type, kilométrage, état |
| DocumentsDesBus | Assurance, visite technique… avec dates d'expiration |
| EntretiensPlanifies | Vidanges, pneus, freins prévus et faits |
| DepensesDesBus | Carburant et autres dépenses |
| SignalementsTerrain | Pannes et problèmes signalés |
| ControlesAvantDepart | Liste de contrôle avant chaque départ |
| InterventionsDeReparation | Réparations du réparateur |
| PiecesDesInterventions | Pièces utilisées et leur prix |

## Rapports
| Table | Contenu |
|---|---|
| RapportsGeneres | Rapports du jour et du mois déjà produits |
