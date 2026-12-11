param([ValidateRange(1,30)][int]$WaitMinutes=10)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
Push-Location $root
try {
    $changes=git status --porcelain --untracked-files=no
    if ($LASTEXITCODE -ne 0) {throw 'This folder is not a Git checkout.'}
    if ($changes) {throw 'Commit reviewed source changes before pushing.'}
    $remote=git remote get-url origin
    if ($remote -ne 'https://github.com/BaoThien1805/BTTH04.git') {throw 'Unexpected origin; review the target repository.'}
    git push -u origin main
    if ($LASTEXITCODE -ne 0) {throw 'Push failed. Sign in to GitHub through Git Credential Manager, then rerun this script.'}
    $sha=git rev-parse HEAD
    $until=[DateTimeOffset]::UtcNow.AddMinutes($WaitMinutes)
    $lastStatus=''
    do {
        $response=Invoke-RestMethod -Uri "https://api.github.com/repos/BaoThien1805/BTTH04/actions/runs?head_sha=$sha&per_page=10" -Headers @{'User-Agent'='BTTH04-verification';'Accept'='application/vnd.github+json'}
        $run=$response.workflow_runs | Where-Object {$_.head_sha -eq $sha -and $_.event -eq 'push'} | Sort-Object created_at -Descending | Select-Object -First 1
        if ($run) {
            if ($run.status -ne $lastStatus) {
                Write-Output (@{level='INFO';status=$run.status;url=$run.html_url} | ConvertTo-Json -Compress)
                $lastStatus=$run.status
            }
            if ($run.status -eq 'completed') {
                $evidence=[ordered]@{headSha=$sha;runId=$run.id;url=$run.html_url;status=$run.status;conclusion=$run.conclusion;createdAt=$run.created_at;completedAt=$run.updated_at;source='GitHub REST API, matching pushed commit'}
                $evidence | ConvertTo-Json | Set-Content -LiteralPath 'docs/evidence/github-run.json' -Encoding utf8
                if ($run.conclusion -ne 'success') {throw "GitHub workflow completed with $($run.conclusion). See $($run.html_url)"}
                return [pscustomobject]$evidence
            }
        }
        Start-Sleep -Seconds 15
    } while ([DateTimeOffset]::UtcNow -lt $until)
    throw 'Timed out waiting for the matching GitHub workflow run.'
} finally {Pop-Location}
