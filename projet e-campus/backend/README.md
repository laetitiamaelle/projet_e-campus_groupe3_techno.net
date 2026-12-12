# e-Campus (ASP.NET Core MVC Full Stack - M0 + M5)

Application web e-Campus développée avec **ASP.NET Core MVC** (frontend + backend dans le même projet).

- **Frontend** : Razor Views (`Views/`) + fichiers statiques (`wwwroot/`)
- **Backend** : Controllers / Services / EF Core / Identity
- **Base de données** : **SQLite** (fichier local, simple pour le travail en groupe)

## Modules couverts
- **M0 (Noyau & Sécurité)** : établissements, administrateurs, import/création de comptes, activation par email, rôles/permissions, années académiques, référentiels, inscriptions, délégués.
- **M5 (E-Babillard)** : publications avec documents + ciblage, consultation filtrée, téléchargement sécurisé.

> Principe métier : **pas d'auto-inscription publique**. Les comptes sont créés/importés par l'administration.

---

## 1) Prérequis

- **.NET SDK 10** (compatible avec le projet)
- **Git**

Vérification (PowerShell) :

```powershell
dotnet --version
```

---

## 2) Lancer le projet (SQLite, sans Docker)

### Étape A - Ouvrir le dossier backend

```powershell
cd "projet e-campus/backend"
```

### Étape B - Restaurer / compiler

```powershell
dotnet restore
dotnet build eCampus.slnx
```

### Étape C - Lancer l'application web

```powershell
dotnet run --project src/eCampus.Web/eCampus.Web.csproj --urls http://localhost:5099
```

Puis ouvrir dans le navigateur :
- `http://localhost:5099/Account/Login`

Au démarrage, l'application :
- applique les migrations EF Core,
- crée la base SQLite (`ecampus.db`) si nécessaire,
- seed les rôles/permissions,
- crée les comptes de test.

---

## 3) Identifiants de connexion (Superadmin)

- **Email** : `superadmin@ecampus.local`
- **Mot de passe** : `SuperAdmin@2026!`

Autre compte de test (admin établissement démo) :
- **Email** : `admin@ecampus.local`
- **Mot de passe** : `Admin@2026!`

---

## 4) Si le navigateur affiche `ERR_CONNECTION_REFUSED`

Cela signifie généralement que l'application n'est pas lancée (ou pas sur le bon port).

Vérifier :
1. La commande `dotnet run ...` est toujours en cours dans le terminal.
2. Le terminal affiche une ligne du type `Now listening on: http://localhost:5099`.
3. L'URL correspond au port affiché par l'application.
4. Lancer avec un port fixe :

```powershell
dotnet run --project src/eCampus.Web/eCampus.Web.csproj --urls http://localhost:5099
```

Puis ouvrir : `http://localhost:5099/Account/Login`

Si le port `5099` est déjà utilisé :

```powershell
dotnet run --project src/eCampus.Web/eCampus.Web.csproj --urls http://localhost:5100
```

Puis ouvrir : `http://localhost:5100/Account/Login`

---

## 5) Structure du projet web (MVC)

```text
backend/src/eCampus.Web/
  Controllers/      # Contrôleurs MVC + endpoints API M0/M5
  Models/           # ViewModels MVC
  Views/            # Pages Razor (frontend)
    Shared/_Layout.cshtml   # Layout commun (topbar + sidebar + menu selon rôle)
    Account/
    SuperAdminUi/
  wwwroot/          # CSS / JS / images
  Program.cs
  appsettings.json  # Provider SQLite
```

## 6) Notes

- La base SQLite est un fichier local créé par EF Core (selon la config de connexion).
- Les emails d'activation utilisent la config SMTP de `appsettings.json`. Sans serveur SMTP local, l'envoi peut échouer, mais le projet fonctionne quand même en local (les comptes seed sont déjà actifs).
- Utiliser le projet **`src/eCampus.Web`** (et non `eCampus.Api`, ancien nom supprimé).
