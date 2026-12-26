# OJT Monitoring System

ASP.NET Core MVC (.NET 10), C#, EF Core, ASP.NET Core Identity. It runs locally with SQLite by default; SQL Server can be selected in settings.

## Run it
1. Install the .NET 10 SDK.
2. `dotnet dev-certs https --trust` (once)
3. `dotnet run` (or open `OjtMonitoringSystem.slnx` in Visual Studio and press F5)

The first run creates `ojt.db` (git-ignored), builds the tables from the entity classes and seeds the three roles and one Coordinator.
There are no migrations. **If an entity class changes, stop the app, delete `ojt.db` and run again.**

## Sample data
On in Development (`Seed:DemoData` is `true` in `appsettings.Development.json`). A fresh database gets 10 companies, 10 supervisors, 50 students and their placements, five students per supervisor. Set it to `false` for a database with only the Coordinator.

Sample data is added only to a database that has no companies yet. To reset, stop the app, delete `ojt.db` (and `ojt.db-shm`, `ojt.db-wal`) and run again.

## Dev logins (demo only, remove before any real deployment)
Every account starts with the password `Ojt@Demo123` and must change it on first login.

| Role | Name | Email |
|---|---|---|
| Coordinator | | coordinator@ojt.test |
| Supervisor | Ramon Villareal | ramon.villareal@brightpath.example.com |
| Supervisor | Cynthia Alcantara | cynthia.alcantara@novatech.example.com |
| Student | Fiona Dizon | fiona.dizon@example.com |
| Student | Orlan Aguilar | orlan.aguilar@example.com |
| Student | Oscar Ramos | oscar.ramos@example.com |
| Student | Joy Gonzales | joy.gonzales@example.com |
| Student | Oscar Mendoza | oscar.mendoza@example.com |
| Student | Rafael Gatdula | rafael.gatdula@example.com |

The full list of accounts is in `Data/DemoDataSeeder.cs`.

| Student above | Scenario |
|---|---|
| Fiona Dizon | Completed placement with weekly report and evaluation |
| Orlan Aguilar | Behind schedule, pending and rejected logs |
| Oscar Ramos | Long-shift flag |
| Joy Gonzales | Auto-closed log |
| Oscar Mendoza | Adjusted log |
| Rafael Gatdula | Two pending logs for "Approve week" |

Fiona, Orlan, Oscar Ramos, Joy and Oscar Mendoza are under Ramon; Rafael is under Cynthia Alcantara.

## Main rules
- Students clock in and out; times come from the server. Shifts over 12 hours are flagged, and logs open for 24 hours are closed automatically.
- Supervisors review by week. "Approve week" skips flagged logs.
- Each supervisor belongs to one company, and placements must match it.
- Students with a completed placement can view their logs but cannot clock in.

## Tests
```bash
dotnet test OjtMonitoringSystem.slnx
```
xUnit project in `OjtMonitoringSystem.Tests`, 23 tests: progress and behind-schedule rules (15), CSV export (5), time log rules (3).

## Database provider
`Database:Provider` in appsettings: `Sqlite` (default) or `SqlServer` (set `ConnectionStrings:DefaultConnection` too).

## Folder layout
Constants/ (roles, statuses, limits, error messages) · Models/ (entities) · Data/ (DbContext, seeders) ·
Services/Contracts/ (shared interfaces) · Services/ (implementations and calculators) · Extensions/ · Filters/ ·
Controllers/ · ViewModels/ · Views/<Feature>/ · OjtMonitoringSystem.Tests/

## Team rules
- Branches: feature/auth, feature/placements, feature/timelogs, feature/progress. Small PRs; pull main every 2 hours.
- Commit messages start with the requirement ID, e.g. `MS-005: add time log validation`.
- Register your services only on your own line in `Extensions/ServiceCollectionExtensions.cs`.
- Add only your own links to the nav partials.
- Entity changes go through Member A.
- Sums of decimal columns are done in memory (SQLite cannot sum decimals in a query). Use `ProgressCalculator.SumApprovedHours`.
- Use `PhilippineTime.Today` and `PhilippineTime.LocalDate(...)`, never `DateTime.Today`.
- Never commit real passwords.
