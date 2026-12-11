param(
    [string]$PythonExe='python',
    [switch]$Integration
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$output=Join-Path $root 'artifacts/advanced'
New-Item -ItemType Directory -Path $output -Force | Out-Null
$stages=[Collections.Generic.List[object]]::new()
$runId=[DateTimeOffset]::UtcNow.ToString('yyyyMMddHHmmss')+'-'+[Guid]::NewGuid().ToString('N').Substring(0,6)
function Native([string]$program,[string[]]$arguments) {
    & $program @arguments
    if ($LASTEXITCODE -ne 0) {throw "Command failed with exit code ${LASTEXITCODE}: $program"}
}
function Stage([string]$name,[scriptblock]$body) {
    $watch=[Diagnostics.Stopwatch]::StartNew()
    $logPath=Join-Path $output ($name+'.log')
    try {
        & $body *> $logPath
        $stages.Add([ordered]@{name=$name;passed=$true;seconds=$watch.Elapsed.TotalSeconds;log=[IO.Path]::GetFileName($logPath)})
        Write-Output (@{level='INFO';stage=$name;passed=$true;seconds=$watch.Elapsed.TotalSeconds} | ConvertTo-Json -Compress)
    } catch {
        $stages.Add([ordered]@{name=$name;passed=$false;seconds=$watch.Elapsed.TotalSeconds;error=$_.Exception.Message})
        Write-Error $_ -ErrorAction Continue
        throw
    } finally {$watch.Stop()}
}
$success=$false
$previousConnection=$env:QLHOCSINH_CONNECTION_STRING
if ($Integration -and [string]::IsNullOrWhiteSpace($env:QLHOCSINH_CONNECTION_STRING)) {
    $configuration=Get-Content -LiteralPath (Join-Path $root 'src/QLHocSinh.GUI/appsettings.json') -Raw | ConvertFrom-Json
    $env:QLHOCSINH_CONNECTION_STRING=$configuration.ConnectionString
}
Push-Location $root
try {
    Stage '01-architecture' { & (Join-Path $PSScriptRoot 'check-architecture.ps1') }
    Stage '02-build' { Native 'dotnet' @('build','QLHocSinh.BTTH04.sln','-c','Release') }
    Stage '03-business-sql' {
        $arguments=@('run','--project','src/QLHocSinh.Checks','-c','Release','--no-build')
        if ($Integration) {$arguments+=@('--','--integration')}
        Native 'dotnet' $arguments
    }
    Stage '04-self-healing' {Native 'dotnet' @('run','--project','src/QLHocSinh.UiChecks','-c','Release','--no-build')}
    Stage '05-ai-quality' {Native $PythonExe @('tools/ai_quality.py','all')}
    $payload=Join-Path $root "artifacts/packages/$runId"
    Stage '06-publish' {
        Native 'dotnet' @('publish','src/QLHocSinh.GUI','-c','Release','--no-build','-o',$payload)
        $files=@(Get-ChildItem -LiteralPath $payload -File -Recurse | Sort-Object FullName | ForEach-Object {
            [ordered]@{path=[IO.Path]::GetRelativePath($payload,$_.FullName);sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash}
        })
        [ordered]@{application='QLHocSinh.BTTH04';release=$runId;files=$files} | ConvertTo-Json -Depth 5 |
            Set-Content -LiteralPath (Join-Path $payload 'manifest.json') -Encoding utf8
        if ($env:GITHUB_ENV) {"BTTH04_PACKAGE=$payload" | Add-Content -LiteralPath $env:GITHUB_ENV -Encoding utf8}
    }
    Stage '07-deploy-rollback' {
        $deploy=Join-Path $PSScriptRoot 'deploy-local.ps1'
        $release1=$runId+'-a';$release2=$runId+'-b'
        $a=& $deploy -Action Apply -PackageDirectory $payload -ReleaseId $release1
        $b=& $deploy -Action Apply -PackageDirectory $payload -ReleaseId $release2
        $plan=Get-Content -LiteralPath (Join-Path $root 'infrastructure/local-plan.json') -Raw | ConvertFrom-Json
        $pointer=Join-Path $root "$($plan.deploymentRoot)/current.json"
        $beforeHash=(Get-FileHash -LiteralPath $pointer -Algorithm SHA256).Hash
        $bAgain=& $deploy -Action Apply -PackageDirectory $payload -ReleaseId $release2
        if ((Get-FileHash -LiteralPath $pointer -Algorithm SHA256).Hash -cne $beforeHash) {throw 'Apply is not idempotent.'}
        $back=& $deploy -Action Rollback
        if ($back.current -ne $release1) {throw 'Rollback did not restore the previous release.'}
        $active=Join-Path $root "$($plan.deploymentRoot)/releases/$($back.current)/QLHocSinh.GUI.dll"
        $healthFlag=if($Integration){'--self-check'}else{'--check-config'}
        Native 'dotnet' @($active,$healthFlag)
        $back | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $output 'deployment-state.json') -Encoding utf8
        [ordered]@{applyRelease=$release1;upgradeRelease=$release2;idempotent=$true;rollbackTo=$back.current;healthMode=$healthFlag;passed=$true} |
            ConvertTo-Json | Set-Content -LiteralPath (Join-Path $output 'deployment-checks.json') -Encoding utf8
    }
    Stage '08-package-safety' {
        $bad=Join-Path $root "artifacts/packages/$runId-invalid"
        New-Item -ItemType Directory -Path $bad -Force | Out-Null
        [ordered]@{application='QLHocSinh.BTTH04';files=@(@{path='../outside.dll';sha256='not-a-hash'})} | ConvertTo-Json -Depth 4 |
            Set-Content -LiteralPath (Join-Path $bad 'manifest.json') -Encoding utf8
        $rejected=$false
        try {& (Join-Path $PSScriptRoot 'deploy-local.ps1') -Action Apply -PackageDirectory $bad -ReleaseId ($runId+'-invalid') | Out-Null}
        catch {if($_.Exception.Message -like '*Unsafe manifest path*') {$rejected=$true}else{throw}}
        if (-not $rejected) {throw 'Unsafe deployment path was not rejected.'}
        'fixture, not an application' | Set-Content -LiteralPath (Join-Path $bad 'tampered.dll')
        [ordered]@{application='QLHocSinh.BTTH04';files=@(@{path='tampered.dll';sha256='INVALID'})} | ConvertTo-Json -Depth 4 |
            Set-Content -LiteralPath (Join-Path $bad 'manifest.json') -Encoding utf8
        $checksumRejected=$false
        try {& (Join-Path $PSScriptRoot 'deploy-local.ps1') -Action Apply -PackageDirectory $bad -ReleaseId ($runId+'-invalid') | Out-Null}
        catch {if($_.Exception.Message -like '*checksum mismatch*') {$checksumRejected=$true}else{throw}}
        if (-not $checksumRejected) {throw 'Tampered package was not rejected.'}
        $badPlan=Join-Path $bad 'bad-plan.json'
        @{schemaVersion=1;application='QLHocSinh.BTTH04';deploymentRoot='..'} | ConvertTo-Json | Set-Content -LiteralPath $badPlan
        $rootRejected=$false
        try {& (Join-Path $PSScriptRoot 'deploy-local.ps1') -Action Status -PlanPath $badPlan | Out-Null}
        catch {if($_.Exception.Message -like '*must stay inside*') {$rootRejected=$true}else{throw}}
        if (-not $rootRejected) {throw 'Escaping deployment root was not rejected.'}
        @{unsafeManifestRejected=$true;checksumMismatchRejected=$true;outsideWorkspaceRejected=$true} |
            ConvertTo-Json | Set-Content -LiteralPath (Join-Path $output 'package-safety.json') -Encoding utf8
    }
    $success=$true
} finally {
    [ordered]@{runId=$runId;executedAt=[DateTimeOffset]::UtcNow;executor='local PowerShell pipeline';integration=[bool]$Integration;passed=$success;stages=$stages} |
        ConvertTo-Json -Depth 7 | Set-Content -LiteralPath (Join-Path $output 'pipeline-results.json') -Encoding utf8
    Pop-Location
    $env:QLHOCSINH_CONNECTION_STRING=$previousConnection
}
