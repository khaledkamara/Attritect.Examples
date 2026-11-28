<#
.SYNOPSIS
    Build and test every example solution against the engine packages in the local feed.

.DESCRIPTION
    Engine packages are restored from ../Attritect/artifacts/packages (see nuget.config).
    Pro packages are restored from ../Attritect.Pro/artifacts/packages.
    Use -WithEngine to rebuild and repack the engine first (requires the sibling engine repo),
    and -WithPro to rebuild and repack the pro packages (requires the sibling pro repo).

.EXAMPLE
    ./build.ps1
.EXAMPLE
    ./build.ps1 -WithEngine -WithPro
#>
[CmdletBinding()]
param(
    [string] $Configuration = 'Release',
    [switch] $WithEngine,
    [switch] $WithPro
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = $PSScriptRoot

function Invoke-Step([string] $Title, [scriptblock] $Action) {
    Write-Host "==> $Title" -ForegroundColor Cyan
    & $Action
    if ($LASTEXITCODE -ne 0) { throw "$Title failed (exit code $LASTEXITCODE)." }
}

if ($WithEngine) {
    $engineBuild = Join-Path $root '../Attritect/build.ps1'
    if (-not (Test-Path $engineBuild)) { throw "Engine repo not found next to this repo: $engineBuild" }
    Write-Host "==> Engine: build + pack" -ForegroundColor Cyan
    & $engineBuild -Configuration $Configuration
}

if ($WithPro) {
    $proBuild = Join-Path $root '../Attritect.Pro/build.ps1'
    if (-not (Test-Path $proBuild)) { throw "Pro repo not found next to this repo: $proBuild" }
    Write-Host "==> Pro: build + pack" -ForegroundColor Cyan
    & $proBuild -Configuration $Configuration
}

# Without the Pro packages (not public yet), the examples that use them are skipped.
$proFeed = Join-Path $root '../Attritect.Pro/artifacts/packages'
$hasPro = Test-Path $proFeed
if (-not $hasPro) {
    Write-Warning "No Pro packages at ${proFeed}, so examples that use Attritect Pro are skipped."
}

$feed = Join-Path $root '../Attritect/artifacts/packages'
if (-not (Test-Path $feed)) {
    throw "Local engine feed not found at $feed. Run ../Attritect/build.ps1 first, or use -WithEngine."
}

$solutions = Get-ChildItem $root -Recurse -Filter *.slnx |
    Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' }

foreach ($sln in $solutions) {
    $name = $sln.BaseName
    $usesPro = Get-ChildItem $sln.DirectoryName -Recurse -Filter *.csproj |
        Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' } |
        Where-Object { (Get-Content $_.FullName -Raw) -match 'Attritect\.Pro\.' }
    if ($usesPro -and -not $hasPro) {
        Write-Host "==> $name : skipped (needs Attritect Pro)" -ForegroundColor Yellow
        continue
    }
    # --force-evaluate: always re-resolve, so a freshly packed engine build is picked up.
    Invoke-Step "$name : restore" { dotnet restore $sln.FullName --force-evaluate }
    Invoke-Step "$name : build"   { dotnet build $sln.FullName -c $Configuration --no-restore }
    Invoke-Step "$name : test"    { dotnet test --solution $sln.FullName -c $Configuration --no-build }
}

Write-Host "==> Examples built and tested." -ForegroundColor Green
