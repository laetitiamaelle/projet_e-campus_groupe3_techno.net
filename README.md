# e-Campus (Backend M0 + M5)

Backend .NET (API) du projet e-Campus (Clean Architecture).

Modules couverts :
- **M0 (Noyau & Sécurité)** : établissements, administrateurs, import/création de comptes, activation par email, rôles/permissions, années académiques, référentiels, inscriptions, délégués.
- **M5 (E-Babillard)** : publications avec documents + ciblage, consultation filtrée, téléchargement sécurisé.

> Principe métier : **pas d'auto-inscription publique**. Les comptes sont créés/importés par l'administration, puis activés via email (jeton d'activation, expiration 7 jours).

---

## 1) Prérequis

Installer avant de commencer :
- **.NET SDK 10** (compatible avec le projet)
- **Docker Desktop** (pour MySQL + Maildev)
- **Git**

Vérification rapide (PowerShell) :

```powershell
dotnet --version
docker --version
docker compose version
```

> Optionnel : `dotnet-ef` (utile seulement si vous voulez lancer les migrations manuellement)

```powershell
dotnet tool install --global dotnet-ef
```

---

## 2) Installation rapide (recommandée)

### Étape A — Ouvrir le bon dossier
Le backend se trouve dans :

```text
projet e-campus/backend
```

Dans PowerShell :

```powershell
cd "projet e-campus/backend"
```

### Étape B — Démarrer les services Docker (MySQL + Maildev)

```powershell
docker compose up -d
docker ps
```

Vous devez voir 2 conteneurs `healthy` :
- `ecampus_mysql` (port `3306`)
- `ecampus_maildev` (ports `1025`, `1080`)

### Étape C — Restaurer / compiler

```powershell
dotnet build eCampus.slnx
```

Résultat attendu : `0 Erreur(s)` (des warnings NuGet peuvent apparaître).

### Étape D — Lancer l'API

```powershell
$env:Database__Provider='MySql'
dotnet run --project src/eCampus.Api --no-launch-profile --urls http://127.0.0.1:5099
```

Au démarrage, l'application :
- applique les migrations EF Core,
- seed les rôles/permissions,
- crée les comptes de démo.

API disponible sur : `http://127.0.0.1:5099`

---

## 3) URLs utiles

- **API** : `http://127.0.0.1:5099`
- **Maildev (boîte mail de test)** : `http://localhost:1080`
- **SMTP Maildev** : `localhost:1025`

---

## 4) Comptes de test (seed)

- **Super-administrateur**
  - Email : `superadmin@ecampus.local`
  - Mot de passe : `SuperAdmin@2026!`

- **Administrateur (établissement démo)**
  - Email : `admin@ecampus.local`
  - Mot de passe : `Admin@2026!`

---

## 5) Test rapide (API)

### Connexion (PowerShell)

```powershell
$body = @{ email='admin@ecampus.local'; motDePasse='Admin@2026!' } | ConvertTo-Json
Invoke-RestMethod -Uri 'http://127.0.0.1:5099/api/auth/login' -Method Post -ContentType 'application/json' -Body $body
```

### Connexion (curl)

```bash
curl -X POST http://127.0.0.1:5099/api/auth/login \
  -H "Content-Type: application/json" \
  -d "{\"email\":\"admin@ecampus.local\",\"motDePasse\":\"Admin@2026!\"}"
```

---

## 6) Import CSV (comptes)

Endpoint : `POST /api/admin/comptes/import` (multipart/form-data, champ `fichier`)

### En-tête CSV attendu

```csv
nom,prenom,email,telephone,role,matricule,parentNom,parentEmail,parentTelephone,parentTypeLien
```

### Règles
- `role` autorisés à l'import : `Enseignant`, `ResponsablePedagogique`, `Etudiant`
- Si `role = Etudiant` : `parentNom`, `parentEmail`, `parentTelephone` sont obligatoires
- Les comptes importés sont créés en `EN_ATTENTE_ACTIVATION`
- Un email d'activation est envoyé (visible dans Maildev)

### Exemple CSV

```csv
nom,prenom,email,telephone,role,matricule,parentNom,parentEmail,parentTelephone,parentTypeLien
Ngono,Paul,paul.ngono@ecampus.test,690000001,Enseignant,,,,,
Mballa,Anne,anne.mballa@ecampus.test,690000002,Etudiant,MAT001,Mballa Jean,jean.mballa@parent.test,699000001,PERE
```

---

## 7) Endpoints principaux (résumé)

### Auth (M0)
- `POST /api/auth/login`
- `POST /api/auth/logout`
- `GET /api/auth/me`
- `POST /api/auth/activation`
- `POST /api/auth/renvoyer-invitation`
- `PUT /api/auth/profile`

### Super-admin (M0)
- `GET/POST /api/super-admin/etablissements`
- `POST /api/super-admin/etablissements/{etablissementId}/administrateurs`

### Admin (M0)
- `GET/PUT /api/admin/mon-etablissement`
- `GET/POST/PUT /api/admin/annees` (+ `/ouvrir`, `/cloturer`)
- `GET/POST /api/admin/referentiels/{filieres|niveaux|matieres|salles|classes}`
- `GET/POST /api/admin/inscriptions`
- `GET/POST /api/admin/delegues` (+ `POST /api/admin/delegues/{id}/retirer`)
- `GET/POST /api/admin/comptes`
- `POST /api/admin/comptes/import`
- `POST /api/admin/comptes/{userId}/desactiver|reactiver`

### Babillard (M5)
- `POST /api/babillard/publications`
- `GET /api/babillard/publications`
- `GET /api/babillard/publications/{id}`
- `GET /api/babillard/documents/{documentId}/telecharger`
- `PUT /api/babillard/publications/{id}`
- `DELETE /api/babillard/publications/{id}`

---

## 8) Structure du projet

```text
backend/
  docker-compose.yml
  eCampus.slnx
  src/
    eCampus.Core/           # Domaine (entités, enums, interfaces)
    eCampus.Application/    # Couche application (préparée)
    eCampus.Infrastructure/ # EF Core, Identity, migrations, SMTP
    eCampus.Api/            # API, contrôleurs, sécurité, services
  tests/
    eCampus.Tests/          # Tests xUnit
```

---

## 9) Dépannage (problèmes fréquents)

### Docker ne démarre pas / conteneurs absents
- Vérifier que Docker Desktop est lancé.
- Relancer :

```powershell
docker compose down
docker compose up -d
docker ps
```

### Erreur de connexion MySQL
- Vérifier que `ecampus_mysql` est `healthy` :
  ```powershell
  docker ps
  ```
- Vérifier la variable d'environnement avant `dotnet run` :
  ```powershell
  $env:Database__Provider='MySql'
  ```
- La connexion MySQL utilisée par défaut (docker compose) est dans `backend/src/eCampus.Api/appsettings.json`.

### Port déjà utilisé (3306 / 1080 / 1025 / 5099)
- Fermer le processus qui utilise le port, ou changer le port.
- Pour l'API, vous pouvez lancer sur un autre port :
  ```powershell
  dotnet run --project src/eCampus.Api --no-launch-profile --urls http://127.0.0.1:5100
  ```

### Réinitialiser la base de données (dev)
⚠️ Supprime les données locales de la base Docker.

```powershell
docker compose down -v
docker compose up -d
$env:Database__Provider='MySql'
dotnet run --project src/eCampus.Api --no-launch-profile --urls http://127.0.0.1:5099
```

### Les emails n'arrivent pas
- Ouvrir Maildev : `http://localhost:1080`
- Vérifier que le conteneur `ecampus_maildev` est en cours d'exécution.

---

## 10) Notes

- L'API applique les migrations et le seed automatiquement au démarrage (hors contexte EF design-time).
- Les tests automatisés actuels couvrent des règles de domaine/import (`xUnit`).
- Des warnings NuGet transitifs peuvent apparaître (sans bloquer le build).
