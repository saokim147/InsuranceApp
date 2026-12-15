# AGENTS.md

## Project Overview

`InsuranceWebApp` is an ASP.NET Core 8.0 MVC application (`InsuranceWebApp.csproj`) for browsing and managing insurance-affiliated and blacklisted hospitals in Vietnam. It serves both a server-rendered web UI (Razor + HTMX + Tailwind CSS + Preline + MapLibre GL) and JSON endpoints consumed by a Zalo Mini App, with bilingual Vietnamese (`vi`, default) and English (`en`) support.

Startup wiring lives in `Extensions/` (`LocalizationExtensions`, `IdentityExtensions`, `ServiceCollectionExtensions`, `WebApplicationExtensions`) and is invoked from `Program.cs`. The default route is `{controller=Hospital}/{action=Index}/{id?}` (there is no `HomeController`, though the non-Development exception handler still points to `/Home/Error`).

## Build, Run & Local Prerequisites

- **Build**: `dotnet build` triggers the MSBuild `Tailwind` target (`BeforeTargets="Build"`), which runs `npm run css:build` (`wwwroot/css/site.css` -> `wwwroot/css/styles.css`). Run `npm install` before building if `node_modules/` is missing.
- **Dev watch**: Run `dotnet watch run` alongside `npm run tailwind` when editing styles or Razor/TagHelper classes.
- **Database migrations**: `dotnet ef migrations add <Name>` / `dotnet ef database update`.
- **Verification**: run `dotnet build` so both C# and Tailwind compilation succeed, then `dotnet test tests/InsuranceWebApp.IntegrationTests` for repository changes (see Integration Tests below).
- **Gitignored runtime config & git hygiene**:
  - `.gitignore` only excludes `appsettings.json` and `vietnam.mbtiles`—keep `bin/`, `obj/`, `node_modules/`, secrets, and `.mbtiles` files out of commits.
  - `appsettings.json` is absent on a fresh clone. Startup throws `InvalidOperationException` unless `ConnectionStrings:InsuranceConnection` (SQL Server) is configured.
  - Other runtime keys: `MBTilesPath` (path to a SQLite `.mbtiles` vector tile archive; an empty/invalid path fails when the `MBTileProvider` singleton queries `metadata`).

## Git Workflow (Pull Requests Only)

- **Never push directly to `main`.** Create a feature branch (`git switch -c <type>/<short-description>`), push that branch, and open a pull request targeting `main`.
- Open the PR yourself (e.g. `gh pr create --base main`) once the branch is pushed; the `Hospital repository integration tests` workflow must pass before merge.
- Commit only source files: `bin/`, `obj/`, `node_modules/`, `.vs/`, `*.user`, generated `wwwroot/css/styles.css`, secrets, and `.mbtiles` stay in `.gitignore`.

**Sensitive data**

- Before every commit, PR body, or comment, check the content for personal emails, credentials, connection strings, tokens, and API keys. Use placeholders (e.g. `Password=<password>`) and keep real values in the gitignored `appsettings.json`.
- Commit with the GitHub noreply address so no personal email lands in the history: `git config user.email <id>+<login>@users.noreply.github.com` (this repo sets it locally).

## Integration Tests

- `tests/InsuranceWebApp.IntegrationTests` (xUnit) exercises `HospitalRepository` CRUD against a real SQL Server (collation, `ExecuteDeleteAsync`, and `SqlBulkCopy` have no SQLite/in-memory equivalent). `SqlServerFixture` creates a throwaway database per run via `EnsureCreated` and drops it afterwards.
- Database: `SqlServerFixture` starts a SQL Server 2022 container via Testcontainers (`Testcontainers.MsSql`), so Docker must be running. Set `TEST_CONNECTION_STRING` (server-level; the fixture picks the database name) to reuse an existing server and skip the container.
- CI: `.github/workflows/integration-tests.yml` runs on pull requests to `main`; Testcontainers uses the runner's Docker. The main project's `Tailwind` build target needs Node, so the workflow runs `npm ci` first.
- The main `.csproj` removes `tests\**` from its globs; keep that when adding test files.

## Tri-Modal Controller Contract (HTML / HTMX / JSON)

MVC endpoints (`HospitalController.Index`, `HospitalController.Search`, `ListCities`, `ListDistricts`, `ListWards`, and `MapController.Index`) multiplex three response formats on the same route—preserve all branches when modifying actions:

1. **JSON for Zalo Mini App / fetch**: Matched via `Request.Headers.ContentType == "application/json"` (`HttpContentTypeFormat.JSON`, **not** the `Accept` header), returning DTOs (`ToInsuranceDTO()`, `toSearchDTO()`, `ToMapDTO()`).
2. **HTMX partials**: Matched via `Request.IsHtmx()`, setting `Vary: HX-Request` and returning partial views (`_HospitalList`, `_SearchList`, `_CityList`, `_DistrictList`, `_WardList`, `Edit`). Mutations emit `HX-Trigger` events defined in `Helper/EventMessage.cs` (`successCreateEvent`, `failedCreateEvent`, `successUpdateEvent`, `failedUpdateEvent`, `successDeleteEvent`), which `wwwroot/js/hospital.js` handles to close Preline `HSOverlay` modals and dispatch `notify` events to `ToastManager` (`wwwroot/js/toast.js`).
3. **Full Razor views**: Default fallback for direct browser navigation.

A separate `[ApiController]` (`InternalApiController` in `Controllers/ApiController.cs`) exposes `GET /api/export` for CSV/Excel downloads (mirroring `HospitalController.Export`).

## Data Model, SQL Server Coupling & Bilingual Content

- **Schema**: `HospitalDbContext` (`IdentityDbContext<ApplicationUser>`) maps `City` -> `District` -> `Ward` -> `Hospital` to `UPPER_SNAKE_CASE` SQL Server columns (`HOSPITAL_ID`, `CITY_ID`, `IS_BLACK_LIST`, etc.). `IsBlackList == false` represents direct-billing/covered facilities; `true` represents blacklisted/non-covered facilities.
- **SQL Server specifics**: `HospitalRepository` relies on SQL Server collation `EF.Functions.Collate(..., "SQL_LATIN1_GENERAL_CP1_CI_AI")` for accent-insensitive filtering and `SqlBulkCopy` (`Microsoft.Data.SqlClient`) targeting `"dbo.Hospitals"`. Name search filters against the Vietnamese columns (`HospitalName`, `CityName`, etc.) regardless of `lang`.
- **Null-object quirk**: `HospitalRepository.GetHospitalByIdAsync` returns `new Hospital()` (`HospitalId == 0`) instead of `null` when an ID is missing; check `HospitalId` rather than nullability unless refactoring callers.
- **Two localization layers**:
  1. *UI chrome*: `.resx` files in `Resources/SharedResource.*.resx` and `Resources/Views/<Controller>/<View>.*.resx`. `LocalizationExtensions` registers **only** `QueryStringRequestCultureProvider` (`?lang=vi` or `?lang=en`), ignoring cookies and `Accept-Language`; propagate `lang` explicitly in generated URLs and HTMX requests.
  2. *Entity data*: Parallel Vietnamese (`HospitalName`, `HospitalAddress`, `BillingTime`, `InsuranceAndDirectBilling`, `Note`, `CityName`, `DistrictName`, `WardName`) and English (`*En`) columns mapped in `Helper/HospitalModelExtension.cs`. Note that `ToHospitalViewModel` currently maps null `*En` fields to `string.Empty` (whereas `FindHospitalNameAsync` and `GetFileResponseDTOAsync` fall back to the Vietnamese value), and Create/Edit forms currently populate only the primary Vietnamese columns.

## Frontend, Styling & Map Subsystem

- **Tailwind content paths**: `tailwind.config.js` scans `./Views/**/*.cshtml`, `./Helper/Css.cs`, `./TagHelpers/*.cs`, `./wwwroot/**/*.js`, and `node_modules/preline/dist/*.js`. Place C#-side utility class strings in `Helper/Css.cs` or `TagHelpers/` so Tailwind includes them in `styles.css`.
- **Interactive components**: Custom TagHelpers in `TagHelpers/` (`<search-box>`, `<hx-button>`, `<paginate-*>`, etc.) pair with `AutoCompleteHandler` (`wwwroot/js/searchBox.js`) and Preline overlays re-initialized on `htmx.onLoad`. Bulk-delete checkboxes persist selected hospital IDs across HTMX page swaps via `sessionStorage` (`delete-checkbox-*` keys).
- **Linux filename casing**: `_Layout.cshtml` references `~/js/searchbox.js` while the file on disk is `wwwroot/js/searchBox.js`. Match exact case on Linux for all static assets under `wwwroot/`.
- **Map & vector tiles**:
  - `MapController` serves gzipped PBF tiles from `MBTileProvider` at `GET /tiles/{z}/{x}/{y}.pbf` and glyph PBFs from `wwwroot/static/map/font/` at `GET /Map/{fontstack}/{range}.pbf`.
  - `wwwroot/js/map.js` currently points MapLibre's style URL at an external UAT host (`https://api-uat-ibmi.baominh.vn:8500/insurance/static/map/style.json`) rather than the local `wwwroot/static/map/style.json`.
  - `GeoCodingExtension.FindNearByLocation(point, locations, range)` sorts by Haversine distance and takes the **top `range` items** (default `5` nearest records), not a kilometer radius.
  - `MapService.UpdateLocationAsync` queries a hardcoded local Nominatim endpoint (`http://localhost:8080/search.php`) on `HospitalDTO` instances without persisting to the database.

## Auth & Dormant / Legacy Code

- **Identity & roles**: Migrations seed `"Admin"` and `"SuperAdmin"` roles. `AccountController.Register` currently assigns `"Admin"` to every newly registered user, and `[Authorize]` attributes gate Create/Edit/Delete/UploadForm/Privacy without role restrictions.
- **Unwired or legacy artifacts** (verify before building on top of them):
  - `Data/AspNet*.cs` are unused database-first scaffold classes; Identity uses `ApplicationUser` and `IdentityRole`.
  - `Services/CsvFileProcessor.cs`, `Services/ExcelFileProcessor.cs`, and `Services/FileProcessorFactory.cs` are commented-out stubs (`HospitalController.UploadForm` has no POST upload handler).
  - `Services/IEmailSender.cs` (`MailData`, `MailSettings`) has no implementation; `Data/HospitalDocument.cs` (QuestPDF) and package references `Oracle.EntityFrameworkCore` / `EPPlus` are unused in active flows.
  - `ExportService` (`Services/ExportService.cs`) is declared in the global namespace (no `namespace` block).
