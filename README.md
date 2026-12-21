# OJT Monitoring System

ASP.NET Core MVC (.NET 10), C#, EF Core, ASP.NET Core Identity. The local demo uses SQLite; the FSD target is SQL Server.

## Run it
1. Install the .NET 10 SDK.
2. `dotnet dev-certs https --trust` (once)
3. `dotnet run`

The first run creates `ojt.db` (git-ignored), builds the tables from the entity classes and seeds the three roles and one Coordinator.
There are no migrations. **If an entity class changes, stop the app, delete `ojt.db` and run again.**

## Sample data
Off by default, so a fresh database is clean. To start with demo supervisors, students, companies, placements and logs:

```bash
Seed__DemoData=true dotnet run
```

## Dev logins (demo only, remove before any real deployment)
| Role | Email | Password |
|---|---|---|
| Coordinator | coordinator@ojt.test | Ojt@Demo123 |
| Supervisors (demo data) | supervisor1@ojt.test, supervisor2@ojt.test | Ojt@Demo123 |
| Students (demo data) | student1@ojt.test ... student6@ojt.test | Ojt@Demo123 |

Every account must change its password on first login.

## Tests
```bash
dotnet test
```
xUnit project in `OjtMonitoringSystem.Tests` (progress calculations, behind-schedule rule, CSV export).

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
