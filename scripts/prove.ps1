# Proves Dastur on this machine, in one command, and writes the evidence to proof/proof.txt.
#
#   pwsh scripts/prove.ps1
#
# It runs the same end-to-end tests CI runs: teach a task on a real window, replay it, verify it, and
# require a deliberately broken copy to fail. Nothing is simulated except the hand that does the teaching.

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$proofDir = Join-Path $root "proof"
New-Item -ItemType Directory -Force -Path $proofDir | Out-Null
$log = Join-Path $proofDir "proof.txt"

function Say($line) { Write-Host $line; Add-Content -Path $log -Value $line }

Set-Content -Path $log -Value "Dastur proof, $(Get-Date -Format o)"
Say "machine: $env:COMPUTERNAME, $([Environment]::OSVersion.VersionString), interactive: $([Environment]::UserInteractive)"

Say "`nbuilding"
dotnet build Dastur.sln -v minimal 2>&1 | Tee-Object -FilePath $log -Append | Out-Null
if ($LASTEXITCODE -ne 0) { Say "build failed"; exit 1 }

Say "`nengine tests (no Windows needed)"
dotnet test tests/Dastur.Core.Tests/Dastur.Core.Tests.csproj --no-build --logger "console;verbosity=normal" 2>&1 |
    Tee-Object -FilePath $log -Append | Out-Null
$logic = $LASTEXITCODE

Say "`nend-to-end on a real window"
$env:DASTUR_SKILL_PATH = ""
$e2e = Join-Path $proofDir "e2e-output.txt"
dotnet test tests/Dastur.Windows.Tests/Dastur.Windows.Tests.csproj --no-build `
    --filter "FullyQualifiedName~A_taught_task_replays_and_verifies_in_under_two_seconds|FullyQualifiedName~A_skill_that_cannot_find_its_control_fails_instead_of_pretending" `
    --logger "console;verbosity=detailed" 2>&1 | Tee-Object -FilePath $e2e -Append | Out-Null
$windows = $LASTEXITCODE

Get-Content $e2e | Where-Object { $_ -match "REPLAY TOTAL|step \d|assert |Failed|Passed" } | ForEach-Object { Say $_ }

Say "`nengine tests exit: $logic"
Say "end-to-end exit: $windows"
Say "the file to send back is $log (and $e2e next to it)"

if ($logic -ne 0 -or $windows -ne 0) { exit 1 }
Say "`nPROVEN on this machine."
