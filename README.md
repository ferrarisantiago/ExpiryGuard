# ExpiryGuard

ExpiryGuard is a role-aware inventory workspace for product setup, batch traceability, alerts, reporting, and stock workflows.

## Stack

- Frontend: React + TypeScript + Vite
- Backend: ASP.NET Core Web API (.NET 9)
- Data: SQL Server with Entity Framework Core
- Auth: JWT bearer authentication

## Demo users

- `admin@local` / `Password123!`
- `manager@local` / `Password123!`
- `viewer@local` / `Password123!`

## Roles

- `Admin`
- `InventoryManager`
- `Viewer`

## Frontend pages

- Login
- Dashboard
- Products
- Suppliers
- Batches
- Alerts
- Reports

## Run locally

Backend:

```powershell
dotnet run --project backEnd\ExpiryGuard.Api\ExpiryGuard.Api.csproj
```

Frontend:

```powershell
cd frontEnd\expiryguard-ui
npm install
npm run dev
```

## Run with Docker

Build and start the full stack:

```powershell
docker compose up --build
```

Services started by Compose:

- `sqlserver` on `localhost:1433`
- `api` on `http://localhost:5019`
- `frontend` on `http://localhost:5173`

Notes:

- The frontend image is built with `VITE_API_BASE_URL=http://localhost:5019`.
- The API container connects to the SQL Server container with the Compose service name `sqlserver`.
- The first startup can take a little longer while SQL Server finishes initialization.

## Default URLs

- API: `http://localhost:5019`
- Frontend: `http://localhost:5173`

## Notes

- The frontend proxies `/api` requests to the backend during local development.
- The backend seeds the three demo users on startup.
- If the configured SQL Server instance is unavailable during startup, the API falls back to an in-memory demo user store so Phase 1 can still run locally.
