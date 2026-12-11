param(
    [Parameter(Mandatory)][ValidateSet('Apply','Rollback','Status')][string]$Action,
    [string]$PackageDirectory,
    [ValidatePattern('^[A-Za-z0-9][A-Za-z0-9._-]{0,70}$')][string]$ReleaseId,
    [string]$PlanPath=(Join-Path (Split-Path $PSScriptRoot -Parent) 'infrastructure/local-plan.json')
)
$ErrorActionPreference='Stop'
$workspace=[IO.Path]::GetFullPath((Split-Path $PSScriptRoot -Parent))
$plan=Get-Content -LiteralPath $PlanPath -Raw | ConvertFrom-Json
if ($plan.schemaVersion -ne 1 -or $plan.application -ne 'QLHocSinh.BTTH04') { throw 'Unsupported deployment plan.' }
$target=[IO.Path]::GetFullPath((Join-Path $workspace $plan.deploymentRoot))
if (-not $target.StartsWith(($workspace+[IO.Path]::DirectorySeparatorChar),[StringComparison]::OrdinalIgnoreCase)) {
    throw 'Deployment root must stay inside this workspace.'
}
$pointer=Join-Path $target 'current.json'
$state=if (Test-Path -LiteralPath $pointer) {Get-Content -LiteralPath $pointer -Raw | ConvertFrom-Json} else {$null}
function Check-ReleaseName([string]$name) {
    if ($name -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]{0,70}$') {throw 'Invalid release ID in deployment state.'}
}
function Check-Package([string]$folder) {
    $base=[IO.Path]::GetFullPath($folder)
    $manifest=Get-Content -LiteralPath (Join-Path $base 'manifest.json') -Raw | ConvertFrom-Json
    if ($manifest.application -ne 'QLHocSinh.BTTH04' -or @($manifest.files).Count -eq 0) {throw 'Invalid package manifest.'}
    $seen=[Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($file in $manifest.files) {
        $resolved=[IO.Path]::GetFullPath((Join-Path $base $file.path))
        if (-not $resolved.StartsWith(($base+[IO.Path]::DirectorySeparatorChar),[StringComparison]::OrdinalIgnoreCase)) {throw 'Unsafe manifest path.'}
        if (-not $seen.Add($resolved)) {throw 'Duplicate manifest path.'}
        if ((Get-FileHash -LiteralPath $resolved -Algorithm SHA256).Hash -cne $file.sha256) {throw "Package checksum mismatch: $($file.path)"}
    }
    if (-not (Test-Path -LiteralPath (Join-Path $base 'QLHocSinh.GUI.dll'))) {throw 'Application DLL missing.'}
    $actual=@(Get-ChildItem -LiteralPath $base -File -Recurse | Where-Object Name -ne 'manifest.json')
    if ($actual.Count -ne $seen.Count) {throw 'Package has untracked files.'}
    return $manifest
}
if ($Action -eq 'Status') {
    if ($state) {Check-ReleaseName $state.current}
    return $state
}
New-Item -ItemType Directory -Path $target -Force | Out-Null
if ($Action -eq 'Apply') {
    if (-not $PackageDirectory -or -not $ReleaseId) {throw 'Apply requires package directory and release ID.'}
    $source=[IO.Path]::GetFullPath($PackageDirectory)
    $manifest=Check-Package $source
    $release=Join-Path $target "releases/$ReleaseId"
    if (Test-Path -LiteralPath $release) {
        Check-Package $release | Out-Null
        $oldManifest=(Get-FileHash -LiteralPath (Join-Path $release 'manifest.json')).Hash
        $newManifest=(Get-FileHash -LiteralPath (Join-Path $source 'manifest.json')).Hash
        if ($oldManifest -cne $newManifest) {throw 'Immutable release cannot be overwritten with a different package.'}
    } else {
        New-Item -ItemType Directory -Path $release -Force | Out-Null
        foreach ($file in $manifest.files) {
            $destination=Join-Path $release $file.path
            New-Item -ItemType Directory -Path (Split-Path $destination -Parent) -Force | Out-Null
            Copy-Item -LiteralPath (Join-Path $source $file.path) -Destination $destination
        }
        Copy-Item -LiteralPath (Join-Path $source 'manifest.json') -Destination (Join-Path $release 'manifest.json')
        Check-Package $release | Out-Null
    }
    if ($state -and $state.current -ceq $ReleaseId) {return $state}
    if ($state) {Check-ReleaseName $state.current}
    $next=[ordered]@{current=$ReleaseId;previous=$(if($state){$state.current}else{$null});changedAt=[DateTimeOffset]::UtcNow;action='Apply'}
} else {
    if (-not $state -or -not $state.previous) {throw 'No previous release to roll back to.'}
    Check-ReleaseName $state.current
    Check-ReleaseName $state.previous
    Check-Package (Join-Path $target "releases/$($state.previous)") | Out-Null
    $next=[ordered]@{current=$state.previous;previous=$state.current;changedAt=[DateTimeOffset]::UtcNow;action='Rollback'}
}
$temporary=Join-Path $target ('pointer-'+[Guid]::NewGuid().ToString('N')+'.tmp')
$next | ConvertTo-Json | Set-Content -LiteralPath $temporary -Encoding utf8
[IO.File]::Move($temporary,$pointer,$true)
return [pscustomobject]$next
