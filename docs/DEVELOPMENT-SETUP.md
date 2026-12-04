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

Use `npm ci` followed by `npm start` from the Angular directory. The production configuration and `api-local` configuration disable mock mode. For the local proxy, ensure Node trusts the HTTPS certificate (for example, export the public certificate and set `NODE_EXTRA_CA_CERTS` to its PEM path before starting npm).

