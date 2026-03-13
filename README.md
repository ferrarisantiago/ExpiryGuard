# ExpiryGuard Phase 1

Phase 1 sets up the authentication-first foundation for ExpiryGuard.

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

## Default URLs

- API: `http://localhost:5019`
- Frontend: `http://localhost:5173`

## Notes

- The frontend proxies `/api` requests to the backend during local development.
- The backend seeds the three demo users on startup.
- If the configured SQL Server instance is unavailable during startup, the API falls back to an in-memory demo user store so Phase 1 can still run locally.
