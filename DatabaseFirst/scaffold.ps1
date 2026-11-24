<#
.SYNOPSIS
    Regenerates the entities and DbContext from db/schema.sql (database-first).

.DESCRIPTION
    1. Builds a throwaway SQLite database from db/schema.sql (db/create-db.cs, a .NET 10 file-based app).
    2. Scaffolds entity classes into the Domain project and the DbContext into Infrastructure.
    Run it whenever the schema changes. Generated files are overwritten; page models in Application,
    and partial classes you add next to the entities, are never touched.

    With a real database, replace the connection string and provider in step 2.
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Set-Location $PSScriptRoot

New-Item -ItemType Directory -Force artifacts | Out-Null
$database = Join-Path $PSScriptRoot 'artifacts/catalog.db'   # absolute: ef resolves paths from the project folder
dotnet run db/create-db.cs -- db/schema.sql $database
if ($LASTEXITCODE -ne 0) { throw 'Creating the database failed.' }

dotnet tool restore | Out-Null
dotnet restore src/DbFirst.Infrastructure | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Restore failed (is the engine packed? run ../../ArchitectureEngine/build.ps1).' }
dotnet ef dbcontext scaffold "Data Source=$database" Microsoft.EntityFrameworkCore.Sqlite `
    --project src/DbFirst.Infrastructure `
    --startup-project src/DbFirst.Infrastructure `
    --output-dir ../DbFirst.Domain/Entities `
    --namespace DbFirst.Domain.Entities `
    --context-dir Persistence `
    --context CatalogDbContext `
    --context-namespace DbFirst.Infrastructure.Persistence `
    --no-onconfiguring `
    --force
if ($LASTEXITCODE -ne 0) { throw 'Scaffolding failed.' }

Write-Host 'Scaffolded entities into src/DbFirst.Domain/Entities and the context into src/DbFirst.Infrastructure/Persistence.' -ForegroundColor Green
