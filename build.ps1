<#
.SYNOPSIS
    Build and test every example solution.

.DESCRIPTION
    The free Attritect packages come from nuget.org (version in Directory.Packages.props); nothing else is needed.
    Pro packages (not published yet) come from ../Attritect.Pro/artifacts/packages; without them the examples that
    use Pro are skipped.
    -WithEngine builds the sibling engine repo and uses that local build (0.1.0-dev) instead of nuget.org, to try
    unreleased engine changes. -WithPro rebuilds and repacks the Pro packages (needs the sibling Pro repo).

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

# Default: the published engine from nuget.org. -WithEngine: the local engine build, through its own config file.
$restoreArgs = @()
$buildArgs = @()
if ($WithEngine) {
    $restoreArgs = @('--configfile', (Join-Path $root 'nuget.local-engine.config'), '-p:AttritectVersion=0.1.0-dev')
    $buildArgs = @('-p:AttritectVersion=0.1.0-dev')
    Write-Host "==> Using the local engine build (0.1.0-dev) instead of nuget.org" -ForegroundColor Cyan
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
    # --force-evaluate: always re-resolve, so a freshly packed local build is picked up.
    Invoke-Step "$name : restore" { dotnet restore $sln.FullName --force-evaluate @restoreArgs }
    Invoke-Step "$name : build"   { dotnet build $sln.FullName -c $Configuration --no-restore @buildArgs }
    Invoke-Step "$name : test"    { dotnet test --solution $sln.FullName -c $Configuration --no-build @buildArgs }
}

Write-Host "==> Examples built and tested." -ForegroundColor Green
