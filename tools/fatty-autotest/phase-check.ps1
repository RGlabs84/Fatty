# phase-check.ps1: dot-sourced by run-autotest.ps1, run-install.ps1 and run-mp.ps1 (2026-12-13).
#
# Why: a count of checks knows only the checks that ran. ALICE's runner took "all phases" from a default list written before
# newer phases existed, so five phases never ran and the totals still looked nearly clean (lead, 2026-12-13). Fatty's driver
# keeps ONE phase table (AutoTest.PhaseTable) and writes it, with this run's plan, to phases.txt before its first phase:
#   <phase> TAB run|not selected (...)|other run kind (...) TAB <title>
# Test-Phases reads that file and FAILs, by name, every phase planned for this run that wrote no result line of its own.
# The phase-end "log during phase X" line does not count: RunPhase writes it even when the phase's body did nothing.

function Test-Phases([string]$Dir) {
    $r = [pscustomobject]@{ Ok = $true; Lines = @(); Summary = "" }
    $table = Join-Path $Dir "phases.txt"
    if (-not (Test-Path $table)) {
        $r.Ok = $false
        $r.Lines += "FAIL  the driver wrote no phase table (phases.txt): nothing shows which phases it has"
        $r.Summary = "no phase table"
        return $r
    }
    $tsv = Join-Path $Dir "results.tsv"
    # Assigned inside the if, never "$rows = if (...) { @(...) }": an if statement's output goes through the pipeline again, so a
    # file with ONE result row was unrolled into that row's fields and its phase counted 0 (the dedicated server, which writes
    # one line: two-player run 20261213-160137).
    $rows = @()
    if (Test-Path $tsv) { $rows = @(Get-Content $tsv -Encoding utf8 | Select-Object -Skip 1 | ForEach-Object { , ($_ -split "`t") }) }
    $ran = @(); $other = @(); $all = @()
    foreach ($l in @(Get-Content $table -Encoding utf8)) {
        if (-not $l.Trim() -or $l.StartsWith("#")) { continue }
        $c = $l -split "`t"
        $all += $c[0]
        if ($c[1] -ne "run") { $other += "$($c[0]) ($($c[1]))"; continue }
        $n = @($rows | Where-Object { $_.Count -ge 3 -and $_[1] -eq $c[0] -and $_[2] -notlike "log during phase*" }).Count
        $ran += "$($c[0]) $n"
        if ($n -eq 0) { $r.Ok = $false; $r.Lines += "FAIL  phase $($c[0]) ($($c[2])) is in this run's plan and wrote no result line" }
    }
    if ($ran.Count -eq 0) { $r.Ok = $false; $r.Lines += "FAIL  the phase table plans no phase for this run" }
    if ($r.Ok) { $r.Lines += "PASS  every phase this run planned wrote a result line ($($ran.Count) of $($ran.Count): $($ran -join ', '))" }
    $r.Summary = "driver table $($all.Count) phases ($($all -join ' ')); ran with result lines: $($ran -join ', '); not in this run: $(if ($other.Count) { $other -join '; ' } else { 'none' })"
    return $r
}
