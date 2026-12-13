# recompute-mp-verdict.ps1 <run folder>: a two-player run's verdict recomputed OFFLINE from its own result files, with the
# current phase-check.ps1, the way run-mp.ps1 computes it. Starts no game and repeats nothing. Writes results-recomputed.txt
# beside the run's results.txt, which is kept as it was. (Lead's ruling 2026-12-13: a run whose only failing line was the phase
# check misreading a one-row file is recomputed, not repeated.)
param([Parameter(Mandatory)][string]$W)
$ErrorActionPreference = "Stop"
. "$PSScriptRoot\phase-check.ps1"
$rows = @()
foreach ($s in "server-out", "client-1", "client-2", "client-3") {
    if (Test-Path "$W\$s\results.txt") { $rows += @(Get-Content "$W\$s\results.txt" -Encoding utf8 | Where-Object { $_ -match '^(PASS|FAIL|INFO|WARN)' } | ForEach-Object { "[$s] $_" }) }
}
$summary = @()
foreach ($s in "server-out", "client-1", "client-2", "client-3") { $ph = Test-Phases "$W\$s"; $rows += @($ph.Lines | ForEach-Object { "[$s] $_" }); $summary += "$s - $($ph.Summary)" }
# the rig's own lines (no game left, registry, real game data) are facts of the run itself: taken from its results.txt as written
$rows += @(Get-Content "$W\results.txt" -Encoding utf8 | Where-Object { $_ -match '^\[rig\] ' })
$nPass = @($rows | Where-Object { $_ -match '\] PASS' }).Count
$nFail = @($rows | Where-Object { $_ -match '\] FAIL' }).Count
$v = if ($nFail -gt 0) { "FAIL" } else { "PASS" }
$out = @("# verdict recomputed offline by the corrected phase check from the run's own result files; the run was not repeated",
         "# run $(Split-Path $W -Leaf); $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss'); the original is results.txt beside this file") + $rows + @("VERDICT: $v  ($nPass pass, $nFail fail of $($nPass + $nFail) checks)")
[IO.File]::WriteAllText("$W\results-recomputed.txt", ($out -join "`n") + "`n", (New-Object System.Text.UTF8Encoding($false)))
$rows | Where-Object { $_ -match '\] FAIL|phase' }
$summary | ForEach-Object { "phases: $_" }
"==== VERDICT (recomputed offline, run not repeated): $v  ($nPass pass, $nFail fail of $($nPass + $nFail) checks)"
exit $(if ($v -eq "PASS") { 0 } else { 1 })
