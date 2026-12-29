[CmdletBinding()]
param(
    [string]$Configuration = "Release",
    [string]$RimWorldDir = $env:ABYSMALORDEREDWORK_RIMWORLD_DIR,
    [string]$HarmonyDir = $env:ABYSMALORDEREDWORK_HARMONY_DIR
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$props = @()
if (-not [string]::IsNullOrWhiteSpace($RimWorldDir)) {
    $props += "-p:RimWorldDir=$RimWorldDir"
}
if (-not [string]::IsNullOrWhiteSpace($HarmonyDir)) {
    $props += "-p:HarmonyDir=$HarmonyDir"
}

$repoParent = Split-Path -Parent $root
$frameworkProject = Join-Path $repoParent "AbysmalFramework\Source\Abysmal.Framework.csproj"
$frameworkAssembly = Join-Path $repoParent "AbysmalFramework\Assemblies\Abysmal.Framework.dll"

if (-not (Test-Path -LiteralPath $frameworkProject)) {
    Write-Host "ERROR: Abysmal Framework project not found: $frameworkProject" -ForegroundColor Red
    exit 1
}

$frameworkProps = @()
if (-not [string]::IsNullOrWhiteSpace($RimWorldDir)) {
    $frameworkProps += "-p:RimWorldDir=$RimWorldDir"
}

Write-Host "Building Abysmal Framework ($Configuration)..."
dotnet build $frameworkProject -c $Configuration @frameworkProps
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

if (-not (Test-Path -LiteralPath $frameworkAssembly)) {
    Write-Host "ERROR: Abysmal Framework output DLL not found after build: $frameworkAssembly" -ForegroundColor Red
    exit 1
}

Write-Host "Building AbysmalOrderedWork ($Configuration)..."
dotnet build "Source\AbysmalOrderedWork.csproj" -c $Configuration @props
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Running tests..."
dotnet run --project "Tests\AbysmalOrderedWork.Tests\AbysmalOrderedWork.Tests.csproj" -c $Configuration
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Verifying localization..."
& (Join-Path $PSScriptRoot "verify-localization.ps1") -Root $root
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Verification passed."