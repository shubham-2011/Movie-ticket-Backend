# Docker local development

This runs the API and MySQL in Linux containers, avoiding Windows Smart App Control blocking the local unsigned Debug executable.

## Start

1. Install and start Docker Desktop with Linux containers enabled.
2. Copy `.env.example` to `.env`, then replace the passwords and JWT key with real local values.
3. From this directory, run:

   ```powershell
   docker compose up --build
   ```

Compose waits for MySQL to become healthy, applies Entity Framework migrations, and starts the API at `http://localhost:5002`.

## Verify

```powershell
Invoke-WebRequest http://localhost:5002/health
```

Swagger is available at `http://localhost:5002/swagger`. The Angular application at `http://localhost:4200` already calls this API address.

## Stop or reset

Stop containers while retaining database data:

```powershell
docker compose down
```

Remove the local MySQL volume and all its data when a clean database is wanted:

```powershell
docker compose down --volumes
```
