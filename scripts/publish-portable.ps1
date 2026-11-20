param(
    [switch]$FrameworkDependent
)

$ErrorActionPreference = 'Stop'

$RepoRoot = Split-Path -Parent $PSScriptRoot
$AppProj = Join-Path $RepoRoot 'src\GameChecklist.App\GameChecklist.App.csproj'
$OutputDir = Join-Path $RepoRoot 'publish\portable'

if (Test-Path $OutputDir) {
    Get-ChildItem -Path $OutputDir -Force | Where-Object { $_.Name -ne 'data' } | Remove-Item -Recurse -Force
}

$selfContained = if ($FrameworkDependent) { 'false' } else { 'true' }

Write-Host "Publishing GameChecklist.exe (win-x64, self-contained=$selfContained, single-file)..."

$publishArgs = @(
    'publish', $AppProj,
    '-c', 'Release',
    '-r', 'win-x64',
    '--self-contained', $selfContained,
    '-p:PublishSingleFile=true',
    '-p:EnableCompressionInSingleFile=true',
    '-p:DebugType=none',
    '-p:DebugSymbols=false',
    '-o', $OutputDir
)

if (-not $FrameworkDependent) {
    $publishArgs += '-p:IncludeNativeLibrariesForSelfExtract=true'
}

& dotnet @publishArgs
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

$exePath = Join-Path $OutputDir 'GameChecklist.exe'
if (-not (Test-Path $exePath)) {
    throw "Expected portable executable not found at $exePath"
}

$sizeMb = [Math]::Round((Get-Item $exePath).Length / 1MB, 2)
Write-Host "Done! Portable executable: $exePath ($sizeMb MB)"
