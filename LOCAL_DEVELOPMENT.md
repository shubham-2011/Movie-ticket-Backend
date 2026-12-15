# Local backend setup

## Prerequisites

- MySQL with an empty or existing `movie_ticket` database.
- Matching .NET 8 ASP.NET Core and .NET runtimes. Check with `dotnet --list-runtimes`.
- Windows Smart App Control must allow locally built unsigned binaries. If it blocks the Debug executable, open **Windows Security > App & browser control > Smart App Control settings** and choose an approved development policy, or use code-signed binaries.

## Configure secrets

This project reads configuration from user secrets in Development. From the backend directory, set the required values:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=movie_ticket;User Id=movie_ticket;Password=replace-me"
dotnet user-secrets set "Jwt:Key" "replace-with-a-random-secret-of-at-least-32-utf8-bytes"
dotnet user-secrets set "Jwt:Issuer" "yourapp"
dotnet user-secrets set "Jwt:Audience" "yourapp"
```

`appsettings.Development.example.json` shows the full development configuration shape. Do not place credentials or real JWT keys in tracked configuration files.

## Start and verify

```powershell
dotnet ef database update
dotnet run --launch-profile http
```

The API runs on `http://localhost:5002`. Verify it with:

```powershell
Invoke-WebRequest http://localhost:5002/health
```

Swagger is available at `http://localhost:5002/swagger` in Development. The Angular frontend runs at `http://localhost:4200` and is already configured to use port 5002.
