# OJT Monitoring System

ASP.NET Core MVC (.NET 10), C#, EF Core, ASP.NET Core Identity. Local demo uses SQLite; the FSD target is SQL Server.

## Run it
1. Install the .NET 10 SDK.
2. `dotnet dev-certs https --trust` (once)
3. `dotnet run`

The first run creates `ojt.db` (git-ignored), builds the tables from the entity classes, and seeds the roles and one Coordinator.
No migrations. **If an entity class changes, delete `ojt.db` and run again.**

## Dev login (demo only, remove before any real deployment)
| Role | Email | Password |
|---|---|---|
| Coordinator | coordinator@ojt.test | Ojt@Demo123 |

The account must change its password on first login (MustChangePassword).

## Database provider
`Database:Provider` in appsettings: `Sqlite` (default) or `SqlServer` (set `ConnectionStrings:DefaultConnection` too).

## Folder layout
Constants/ (roles, statuses, limits, error messages) · Models/ (entities) · Data/ (DbContext, seeder) ·
Services/Contracts/ (shared interfaces) · Services/ (implementations) · Extensions/ · Controllers/ · ViewModels/ · Views/<Feature>/

## Team rules
- Branches: feature/auth, feature/placements, feature/timelogs, feature/progress. Small PRs; pull main every 2 hours.
- Commit messages start with the requirement ID, e.g. `MS-005: add time log validation`.
- Register your services only on your own line in `Extensions/ServiceCollectionExtensions.cs`.
- Add only your own links to the nav partials.
- Entity changes go through Member A.
- Sums of decimal columns are done in memory (SQLite cannot sum decimals in a query).
- Never commit real passwords.
