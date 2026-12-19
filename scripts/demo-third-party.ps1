# Records a task in any installed app once, then replays it.
#   pwsh scripts/demo-third-party.ps1 -Exe "C:\Program Files\Notepad++\notepad++.exe" -Name "notepadpp note"
# While it records: do the task in that app, then press Ctrl+Alt+Q.

param(
    [Parameter(Mandatory = $true)][string]$Exe,
    [string]$Name = "third party task"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

if (-not (Test-Path $Exe)) { throw "no such executable: $Exe" }
$slug = ($Name.ToLowerInvariant() -replace '[^a-z0-9]+', '-').Trim('-')
$skill = "skills/$slug.json"

Write-Host "Starting $Exe. Do the task once, then press Ctrl+Alt+Q." -ForegroundColor Cyan
Start-Process $Exe
dotnet run --project src/Dastur.Cli -- record --name $Name --out $skill

Write-Host "`nWhat was compiled:" -ForegroundColor Cyan
dotnet run --project src/Dastur.Cli -- inspect $skill

Write-Host "`nReplaying it now." -ForegroundColor Cyan
Start-Sleep -Seconds 2
dotnet run --project src/Dastur.Cli -- run $skill
