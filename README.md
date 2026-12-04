# Polaris CAR

Phase 2 implements core CAR functionality with .NET 10, Angular 22, and SQL Server. Start with the development setup guide to apply the schema and provision synthetic users.

## Quick start

Prerequisites are the .NET 10 SDK, Node.js 26.x with npm, and SQL Server for persistence and the optional demo bootstrap. The UI demo runs independently of SQL Server and the API. See [development setup](docs/DEVELOPMENT-SETUP.md) for connections, database setup, and seeding.

Start the UI from the repository root.

```powershell
cd frontend/polaris-car-ui
npm ci
npm start
```

Open http://localhost:4200 and sign in with a seeded synthetic user. The default start command uses the local API proxy. Use `npm start -- --configuration development` to preview the mock dataset.

Start the API from the repository root in a separate terminal.

```powershell
dotnet dev-certs https --trust
dotnet run --project backend/src/Polaris.CAR.API --launch-profile https
```

Swagger UI is at https://localhost:7074/swagger and liveness is at https://localhost:7074/health.

```powershell
dotnet build backend/Polaris.CAR.sln
dotnet test backend/Polaris.CAR.sln
cd frontend/polaris-car-ui
npm run build
npm test -- --watch=false
```

See [architecture](docs/ARCHITECTURE.md), [API contracts](docs/API-CONTRACTS.md), [database design](docs/DATABASE-DESIGN.md), [implementation status](docs/IMPLEMENTATION-STATUS.md), [team allocation](docs/TEAM-ALLOCATION.md), and [Phase 2 tasks](docs/PHASE-2-TASKS.md).
