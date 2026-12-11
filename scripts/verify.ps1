param([switch]$Integration)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
    & (Join-Path $PSScriptRoot 'check-architecture.ps1')
    dotnet build QLHocSinh.BTTH04.sln --configuration Release
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    $checkArgs = @()
    if ($Integration) { $checkArgs += '--integration' }
    dotnet run --project src/QLHocSinh.Checks --configuration Release --no-build -- @checkArgs
    if ($LASTEXITCODE -ne 0) { throw 'Verification failed.' }
}
finally { Pop-Location }
