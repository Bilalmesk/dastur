# Records an Explorer task once, then replays it.
# While it records: make a new folder, rename it to "dastur-demo", open it, then press Ctrl+Alt+Q.

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$skill = "skills/explorer-folder.json"

Write-Host "Opening Explorer. Make a folder, rename it, open it, then press Ctrl+Alt+Q." -ForegroundColor Cyan
Start-Process explorer.exe
Start-Sleep -Seconds 1
dotnet run --project src/Dastur.Cli -- record --name "explorer folder" --out $skill

Write-Host "`nWhat was compiled:" -ForegroundColor Cyan
dotnet run --project src/Dastur.Cli -- inspect $skill

Write-Host "`nReplaying it now." -ForegroundColor Cyan
Start-Sleep -Seconds 2
dotnet run --project src/Dastur.Cli -- run $skill
