# InsuranceWebApp

ASP.NET Core 8 MVC app for browsing and managing insurance-affiliated and blacklisted
hospitals in Vietnam. Serves a server-rendered web UI (Razor + HTMX + Tailwind CSS +
Preline + MapLibre GL) and JSON endpoints consumed by a Zalo Mini App. Bilingual:
Vietnamese (default) and English via `?lang=vi|en`.

## Prerequisites

- .NET SDK 8.0
- Node.js 20+ (Tailwind build)
- SQL Server (local instance or Docker container)
- Optional: a `vietnam.mbtiles` vector tile archive for the map page

## Setup

1. `npm install` (only needed once; `dotnet build` runs `npm run css:build` via MSBuild).
2. Create `appsettings.json` (gitignored) at the repo root:

   ```json
   {
     "ConnectionStrings": {
       "InsuranceConnection": "Server=localhost,1433;Database=InsuranceWebApp;User Id=sa;Password=<password>;TrustServerCertificate=True"
     },
     "MBTilesPath": "<path to vietnam.mbtiles, or empty>",
     "Logging": { "LogLevel": { "Default": "Information", "Microsoft.AspNetCore": "Warning" } },
     "AllowedHosts": "*"
   }
   ```

   Startup throws if `ConnectionStrings:InsuranceConnection` is missing. The map page
   needs `MBTilesPath` pointing at a SQLite `.mbtiles` archive (served locally at
   `/tiles/{z}/{x}/{y}.pbf`).

3. Apply migrations: `dotnet ef database update`.

## Run

```
dotnet run
```

Watch styles/Razor changes: `dotnet watch run` plus `npm run tailwind`.

## Tests

`tests/InsuranceWebApp.IntegrationTests` exercises `HospitalRepository` CRUD against a
real SQL Server (collation, `ExecuteDeleteAsync`, `SqlBulkCopy` have no in-memory
equivalent). Docker must be running; the fixture starts a throwaway SQL Server 2022
container via Testcontainers. Set `TEST_CONNECTION_STRING` (server-level) to reuse an
existing server instead.

```
dotnet test tests/InsuranceWebApp.IntegrationTests
```

CI runs the same tests on pull requests to `main`.

## Importing hospitals

The upload button imports CSV/Excel files with a header row. Required columns:
`HospitalName`, `HospitalAddress`. Optional: `PhoneNumber`, `BillingTime`,
`InsuranceAndDirectBilling`, `Note`, `IsPublicHospital`, `InPatient`, `OutPatient`,
`Dental`, and the English columns (`HospitalNameEn`, `HospitalAddressEn`,
`BillingTimeEn`, `InsuranceAndDirectBillingEn`, `NoteEn`). Flag columns accept
`x`, `true`, `yes`, or `1`. Column names match the CSV/Excel export, so exported
files can be edited and re-imported.
