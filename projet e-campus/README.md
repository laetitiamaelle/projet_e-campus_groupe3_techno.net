# e-Campus

Projet e-Campus (Groupe 3 - Techno.net).

## Stack
- **ASP.NET Core MVC full stack** (frontend + backend)
- Razor Views (`Views/`) + `wwwroot/`
- EF Core + Identity + **SQLite**

## Structure

```text
projet e-campus/
  backend/
    eCampus.slnx
    src/
      eCampus.Web/                 # ASP.NET Core MVC (frontend + backend)
        Controllers/
        Models/
        Views/
          Shared/_Layout.cshtml    # topbar + sidebar + menu selon rôle
          Account/Login.cshtml
          SuperAdminUi/
        wwwroot/css/site.css
      eCampus.Application/
      eCampus.Core/
      eCampus.Infrastructure/
  docs/
  README.md
```

## Démarrage (SQLite)

```powershell
cd backend
dotnet restore
dotnet build eCampus.slnx
dotnet run --project src/eCampus.Web/eCampus.Web.csproj --urls http://localhost:5099
```

Ouvrir : `http://localhost:5099/Account/Login`

## Identifiants Superadmin
- **Email** : `superadmin@ecampus.local`
- **Mot de passe** : `SuperAdmin@2026!`

## Notes
- Ne pas utiliser `eCampus.Api` (ancien projet supprimé) : utiliser `eCampus.Web`.
- Si `ERR_CONNECTION_REFUSED` : l'app n'est pas lancée ou le port est différent. Vérifier la ligne `Now listening on: ...` dans le terminal.
- Doc détaillée : `backend/README.md`
