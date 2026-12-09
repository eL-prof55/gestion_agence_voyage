# Installer MySQL pour MboaTrip

1. Télécharger **MySQL Installer** (MySQL Community 8) et choisir « Server only ».
2. Choisir un mot de passe pour `root` et le garder **pour vous** (jamais sur GitHub).
3. Ouvrir **MySQL Command Line Client** et créer un utilisateur réservé à MboaTrip :
   ```sql
   CREATE DATABASE MboaTrip CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
   CREATE USER 'mboatrip_serveur'@'localhost' IDENTIFIED BY 'UN_MOT_DE_PASSE_LONG';
   GRANT ALL PRIVILEGES ON MboaTrip.* TO 'mboatrip_serveur'@'localhost';
   FLUSH PRIVILEGES;
   ```
4. Dans `MboaTrip.Serveur/appsettings.json`, mettre cet utilisateur dans la chaîne de connexion :
   ```
   Server=localhost;Port=3306;Database=MboaTrip;User=mboatrip_serveur;Password=UN_MOT_DE_PASSE_LONG;
   ```
5. Lancer `MboaTrip.Serveur` : les tables se créent toutes seules.

Pourquoi pas `root` ? Si quelqu'un vole ce mot de passe, il n'a accès qu'à la base MboaTrip, pas à tout MySQL.
