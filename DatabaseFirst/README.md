# Database-first example

The same Packages → Courses pages as the main example, but the database comes first:

```
db/schema.sql                  the existing database (SQL)
scaffold.ps1                   schema → entities + DbContext (dotnet ef dbcontext scaffold)
src/DbFirst.Domain/Entities    scaffolded entities (POCOs; Domain still references nothing)
src/DbFirst.Infrastructure     scaffolded CatalogDbContext + DI
src/DbFirst.Application        hand-written page models ([CrudPage]); never touched by re-scaffolding
src/DbFirst.Api                composition root (engine + demo sign-in)
```

## Regenerate after a schema change

```powershell
./scaffold.ps1
```
It builds a throwaway SQLite database from `db/schema.sql` with `db/create-db.cs` (a .NET 10 file-based
app: `dotnet run db/create-db.cs`), then scaffolds. `dotnet-ef` is a local tool (`../dotnet-tools.json`).
With a real database, point step 2 of the script at its connection string and provider.

Add behavior to entities in **partial classes** next to the generated files, never in them.

## Run

```powershell
dotnet run --project src/DbFirst.Api
```
On first run the demo creates `catalog.db` from the script. Sign in with the demo headers described in
the repo README (`X-Demo-User`, `X-Demo-Permissions: crud:*`).
