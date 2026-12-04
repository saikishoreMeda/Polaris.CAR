# Development setup

Use the .NET 10 SDK, Node.js 26.x, npm, and a reachable SQL Server instance. The local API profile defaults to Windows integrated authentication on `.\SQLEXPRESS` and database `PolarisCARDB`. Override `ConnectionStrings:Polaris` using .NET user secrets. Keep credentials outside Git.

## Option A · EF Core migrations

From the repository root in PowerShell:

```powershell
$api = 'backend/src/Polaris.CAR.API'
$infra = 'backend/src/Polaris.CAR.Infrastructure'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet tool restore
dotnet ef database update --project $infra --startup-project $api
```

## Option B · SQL scripts

Use an account permitted to create the local database. Execute the numbered scripts in order from `database/scripts`:

```powershell
Get-ChildItem -Filter '*.sql' | Sort-Object Name | ForEach-Object {
    sqlcmd -S '.\SQLEXPRESS' -E -C -b -i $_.FullName
    if ($LASTEXITCODE -ne 0) { throw "SQL script failed: $($_.Name)" }
}
```

The schema script is the idempotent EF migration output and includes the indexes and migration history. The separate index script verifies expected indexes. Run either database setup option.

## Development seed

Use a unique local demo password that meets Identity's default policy. Instead of typing it inline, set it via an approved local secret store or the `Demo__Password` environment variable for the process. With the schema installed, run:

```powershell
dotnet run --project backend/src/Polaris.CAR.API --launch-profile https -- --seed-demo
```

The bootstrap creates Identity roles and the synthetic CSV accounts, inserts missing CARs by number, and adds an import history entry. Rerun serially when needed. The optional `Demo:CsvPath` setting overrides the bundled CSV. The browser's mock demo requires no bootstrap.

## Serving the UI

Use `npm ci` followed by `npm start` from the Angular directory. The production configuration and `api-local` configuration disable mock mode. For the local proxy on Windows, run `dotnet dev-certs https --trust`, then set `$env:NODE_USE_SYSTEM_CA = '1'` in the Angular terminal before starting npm. You can also set `NODE_EXTRA_CA_CERTS` to the exported public certificate in PEM format.

## Phase 2 setup

Apply the Phase 1 database schema before starting the API. For a fresh local database, choose EF migrations or the full SQL script sequence. Repeat the seed command from the repository root after setting a local demo password. The import is transactional and reserves CAR numbers below 1001 for the synthetic fixture. It leaves existing passwords and CARs intact.

Use a synthetic username from the CSV, such as `initiator-a@acme.test`, with the password chosen when seeding. The CSV also lists accounts for the owner and approver roles. There is no default password.

Run `npm start` for the real backend through the development proxy on port 7074. Use `npm start -- --configuration development` for the read-only mock data preview. For a production build, serve the SPA and API under the same HTTPS origin.

Attachment storage defaults to `.private-attachments` under the API content root and outside the web root. Set `Attachments:Root` (environment variable `Attachments__Root`) to a private directory on an encrypted disk for local use. Restrict its directory permissions to the API account. Soft deletion retains the stored bytes. If a database connection fails during attachment upload and the commit outcome cannot be confirmed, a private orphan file may remain for later reconciliation.

For live SQL integration testing, set `POLARIS_TEST_SQL_CONNECTION` in the test process to a dedicated test instance. The fixture creates its own database with a unique name beginning with `PolarisCAR_Test_` and removes it when the test completes. Leaving the variable unset skips that test.
