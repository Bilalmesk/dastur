# Records a Notepad task once, then replays it.
# While it records: type a line in Notepad, press Ctrl+S, type a file name, press Enter.
# Then press Ctrl+Alt+Q to stop.

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$skill = "skills/notepad-note.json"

Write-Host "Starting Notepad. Do the task once, then press Ctrl+Alt+Q." -ForegroundColor Cyan
Start-Process notepad
dotnet run --project src/Dastur.Cli -- record --name "notepad note" --out $skill

Write-Host "`nWhat was compiled:" -ForegroundColor Cyan
dotnet run --project src/Dastur.Cli -- inspect $skill

Write-Host "`nReplaying it now. Notepad must be closed or a fresh one will be typed into." -ForegroundColor Cyan
Start-Sleep -Seconds 2
dotnet run --project src/Dastur.Cli -- run $skill
