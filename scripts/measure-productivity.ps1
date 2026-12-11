param(
    [Parameter(Mandatory)][ValidateSet('Manual','Assisted')][string]$Mode,
    [Parameter(Mandatory)][string]$TaskId,
    [Parameter(Mandatory)][string]$Participant
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Write-Host 'Use the same acceptance criteria and comparable tasks. Timer includes review and fixes.'
Read-Host 'Press Enter only when the participant is ready to start' | Out-Null
$started=[DateTimeOffset]::UtcNow
$watch=[Diagnostics.Stopwatch]::StartNew()
Read-Host 'Complete the task and its checks; press Enter when finished' | Out-Null
$watch.Stop()
$passed=(Read-Host 'Did all acceptance checks pass? Type YES') -ceq 'YES'
$directory=Join-Path $root 'artifacts/advanced'
New-Item -ItemType Directory -Path $directory -Force | Out-Null
$record=[ordered]@{mode=$Mode;task=$TaskId;participant=$Participant;startedAt=$started;seconds=$watch.Elapsed.TotalSeconds;accepted=$passed;source='human-timed observation'}
$record | ConvertTo-Json -Compress | Add-Content -LiteralPath (Join-Path $directory 'productivity-observations.jsonl') -Encoding utf8
Write-Output ($record | ConvertTo-Json -Compress)
