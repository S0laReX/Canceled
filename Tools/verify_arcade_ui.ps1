param([string]$RunName = 'Verified')
$ErrorActionPreference = 'Stop'
$workspace = Split-Path $PSScriptRoot -Parent
$executable = Join-Path $workspace 'Builds\Funados\Arcade-2026-12-01\Windows\FUNADOS.exe'
$evidence = Join-Path $workspace "Evidence\Arcade-2026-12-01\$RunName"
if (-not (Test-Path -LiteralPath $executable)) { throw 'Primero genera la vista previa Arcade desde Unity.' }
$rows = @()
foreach ($suite in @(@{ Name = 'Hud'; Flag = '-hud-smoke' }, @{ Name = 'Controls'; Flag = '-side-controls-smoke' })) {
    $folder = Join-Path $evidence $suite.Name
    New-Item -ItemType Directory -Force $folder | Out-Null
    $arguments = @($suite.Flag, '-isolate-physical-pads', '-evidence-path', $folder,
        '-force-d3d11', '-screen-width', '1280', '-screen-height', '720', '-screen-fullscreen', '0', '-logFile', (Join-Path $folder 'player.log'))
    # Unity suppresses IMGUI repaint on a hidden player window. These interactive render checks need a visible game.
    $process = Start-Process -FilePath $executable -WorkingDirectory $workspace -ArgumentList $arguments -WindowStyle Normal -PassThru
    if (-not $process.WaitForExit(480000)) {
        Stop-Process -Id $process.Id
        throw "Tiempo agotado en $($suite.Name)."
    }
    $report = Get-Content -Raw -LiteralPath (Join-Path $folder 'side-report.json') | ConvertFrom-Json
    $row = [pscustomobject]@{ suite = $suite.Name; exitCode = $process.ExitCode; passed = $report.passed; checks = $report.checks.Count; failures = $report.failures }
    $rows += $row
    $rows | ConvertTo-Json -Depth 6 | Set-Content -Encoding utf8 (Join-Path $evidence 'verification.json')
    Write-Output "$($suite.Name): passed=$($row.passed) checks=$($row.checks) failures=$($row.failures.Count)"
}
if ($rows.Where({ -not $_.passed -or $_.exitCode -ne 0 }).Count -gt 0) { exit 1 }
