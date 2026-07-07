# Copilot instructions for Organize repository

## Build, run, test, and lint

- Build: `dotnet build`
- Run (development): `dotnet run` from repository root (runs Program.cs)
- Run project explicitly: `dotnet run --project Organize.csproj`
- Run the API locally (uses appsettings.json connection string): ensure MySQL is running and connection string is set in `appsettings.Development.json`.
- Tests: no test projects in this repo. If tests are added, run a single test with:
  - `dotnet test <test-project.csproj> --filter "FullyQualifiedName=Namespace.ClassName.TestName"`
- EF Core migrations:
  - Add migration: `dotnet ef migrations add <Name> --project Organize.csproj --startup-project Organize.csproj`
  - Apply: `dotnet ef database update --project Organize.csproj --startup-project Organize.csproj`
- Lint/format: no linter configured. Common option: `dotnet tool restore && dotnet format` (install `dotnet-format` if needed).

> Security note: the repository contains a local example connection string. Never commit real DB credentials or secrets—use user secrets, environment variables, or CI secrets.

## High-level architecture

- ASP.NET Core Web API targeting .NET 8 (Program.cs).
- Entity Framework Core with Pomelo MySQL provider (Organize.csproj references Pomelo.EntityFrameworkCore.MySql).
- AppDbContext (Data/AppDbContext.cs) centralizes entity DbSets: Users, Projects, ProjectMembers, BudgetItems, Transactions, Documents, Roles, UserRoles, RefreshTokens.
- Controllers (Controllers/*) are thin CRUD Web API controllers using `[ApiController]` and `[Route("[controller]")]`. Each controller uses AppDbContext for DB operations.
- Program.cs configures services: Controllers, CORS policy named `Frontend` (allows origin http://localhost:5173), Swagger in development, and applies pending EF Core migrations at startup (`db.Database.Migrate()`).
- Database type details: decimal properties are mapped to `decimal(18,2)`; BudgetItem.ItemType is mapped to a MySQL enum `('custeio','capital')` with default `custeio`.
- Project contains an empty `sql/` folder (see .csproj) for raw SQL or migration scripts.

## Key conventions and patterns

- Routing: controllers use `[Route("[controller]")]` so endpoint paths are `/Users`, `/Transactions`, `/Projects`, `/BudgetItems`, etc.
- POST endpoints return `CreatedAtAction(nameof(Get), new { id = entity.Id }, entity)` to include Location header.
- Concurrency: update endpoints catch `DbUpdateConcurrencyException` and return `NotFound()` if the entity no longer exists.
- Delete behaviors are explicit in OnModelCreating (e.g., `OnDelete(DeleteBehavior.Restrict)` for owners, `SetNull` for optional FK relations). Keep these behaviors in mind when changing relationships.
- Migrations are auto-applied at startup; for CI/CD prefer applying migrations in pipeline or using explicit `dotnet ef database update` to control timing.
- CORS: named policy `Frontend` is configured for localhost:5173; update when frontend origin differs.

## Other assistant configs checked

- No README.md/CONTRIBUTING.md/CLAUDE.md/AGENTS.md/.cursorrules/.windsurfrules/CONVENTIONS.md/AIDER_CONVENTIONS.md/.clinerules found to incorporate.

---

If anything is missing or you want coverage for other areas (e.g., tests, CI, or DB seed scripts), say which and the file will be added.
