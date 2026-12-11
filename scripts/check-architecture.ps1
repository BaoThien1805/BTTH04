$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
foreach ($name in @('DTO', 'BLL')) {
    [xml]$project = Get-Content (Join-Path $root "src/QLHocSinh.$name/QLHocSinh.$name.csproj")
    foreach ($ref in $project.Project.ItemGroup.ProjectReference) {
        if ($ref -and "$($ref.Include)" -match 'DAL|GUI') {
            throw "$name must not reference DAL or GUI."
        }
    }
}
$violations = Get-ChildItem (Join-Path $root 'src/QLHocSinh.BLL') -Filter '*.cs' |
    Select-String -Pattern 'using\s+(Microsoft.Data.SqlClient|System.Windows.Forms)'
if ($violations) { throw 'BLL contains UI/SQL imports.' }
$formFiles = Get-ChildItem (Join-Path $root 'src/QLHocSinh.GUI') -Filter '*.cs' |
    Where-Object Name -ne 'Program.cs'
$violations = $formFiles | Select-String -Pattern 'using\s+QLHocSinh.DAL|SqlConnection|SqlCommand'
if ($violations) { throw 'A GUI form directly accesses DAL/SQL.' }
Write-Output 'PASS architecture boundaries.'
