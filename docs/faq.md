# Questions fréquentes

**Le poste affiche « Serveur injoignable » (voyant rouge).**
Lancer `MboaTrip.Serveur` en premier. Vérifier que le poste et le serveur sont sur le même réseau et que l'adresse du serveur est juste dans la configuration du poste.

**Le voyant dit « Base de données injoignable ».**
Le serveur tourne mais MySQL est arrêté : démarrer le service MySQL80 (Services Windows), puis attendre 15 secondes.

**J'ai oublié le mot de passe administrateur.**
Voir la fin de [configuration.md](configuration.md) : fichier `reinitialisation.json`.

**Aucun siège ne s'affiche au guichet.**
Il faut d'abord choisir une destination puis un bus à l'étape 1. S'il n'y a aucun départ à venir, la réceptionniste doit en programmer (Smart Planning).

**La webcam donne une image grise.**
C'est la caméra infrarouge de Windows Hello : choisir l'autre caméra dans la liste.

**La lecture de la CNI ne remplit pas les champs.**
Rapprocher la carte, éviter les reflets, bien éclairer. Le texte lu s'affiche : on peut aussi remplir à la main.

**« Votre rôle ne permet pas cette action ».**
La page ou l'action est réservée à un autre rôle : voir [roles-et-menus.md](roles-et-menus.md).

**Le fichier exporté ne s'ouvre pas dans Excel.**
Il est peut-être déjà ouvert : fermer Excel puis exporter à nouveau.
