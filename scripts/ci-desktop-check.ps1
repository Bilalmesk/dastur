# Answers one question before the end-to-end suite runs: can a window exist on this machine at all?
# Prints the window title the target app reports, or says plainly that no window appeared. Exits non-zero
# when no window appears, so the job fails at the diagnostic instead of inside a UI test that cannot work.

$ErrorActionPreference = "Stop"
$exe = Join-Path $PSScriptRoot "..\tests\Dastur.TestTarget\bin\Debug\net9.0-windows\Dastur.TestTarget.exe"
$exe = [System.IO.Path]::GetFullPath($exe)

if (-not (Test-Path $exe)) { throw "test target not built: $exe" }

Write-Host "launching $exe"
$proc = Start-Process -FilePath $exe -PassThru

try
{
    $deadline = (Get-Date).AddSeconds(30)
    while ((Get-Date) -lt $deadline)
    {
        Start-Sleep -Milliseconds 500
        $proc.Refresh()
        if ($proc.HasExited) { throw "the target app exited with code $($proc.ExitCode) before showing a window" }
        if (-not [string]::IsNullOrEmpty($proc.MainWindowTitle))
        {
            Write-Host "WINDOW TITLE: $($proc.MainWindowTitle)"
            Write-Host "session id: $($proc.SessionId), interactive desktop: $([Environment]::UserInteractive)"
            exit 0
        }
    }

    Write-Host "no window appeared within 30 s. Process alive: $(-not $proc.HasExited)"
    Write-Host "interactive desktop: $([Environment]::UserInteractive), session id: $($proc.SessionId)"
    Write-Host "windows with a title on this machine:"
    Get-Process | Where-Object { $_.MainWindowTitle } | Select-Object -First 10 Id, ProcessName, MainWindowTitle | Format-Table | Out-String | Write-Host
    exit 1
}
finally
{
    if (-not $proc.HasExited) { $proc.Kill() }
}
