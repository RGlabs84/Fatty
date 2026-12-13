# gate-run.ps1 [-WithScreen] [-Fold] [-ForceFold] [-Dry] : Fatty's test chain, in the order of Order of Ops v1
# (libs-Tools\ORDER-OF-OPS-v1.md). Rewritten 2026-12-13 for 1.4.1 after StackIT's tools\gate-run.ps1; until then this file
# ran the whole chain as ONE gate job and folded straight after the build (the old, unsplit order the standard replaced).
#
# ONE GATE JOB PER STEP (the rule; section 3 of the standard): the chain is started plainly, each step is its own heavy.ps1 call
# with its own cap, the chain stops at the first step that does not pass, and the verdict is the worst step: FAIL over NOT
# ASSESSED over PASS. A step the chain did not run is NOT ASSESSED, by name, never a pass.
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools\fatty-autotest\gate-run.ps1               steps 1 to 7: nobody needed
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools\fatty-autotest\gate-run.ps1 -WithScreen   adds steps 8 and 9 (the client
#                                                                     autotest, the two-player test): they TAKE THE SCREEN and the mouse, only on the owner's go
#   ... -Fold          adds step 12 (fold the zip, then the zip's DLL must be the staged one); -ForceFold rebuilds an existing zip
#                      (only for a version that was NEVER uploaded)
#   -Dry               prints the plan and runs nothing
#
# Steps (Order of Ops v1, section 2):
#   1 build, Release, warnings as errors (4G)   2 reference check, client then server (4G)   3 offline: the translation checker (4G)
#   4 stage the DLL and PDB (a copy)            5 build the driver (4G)                      6 server smoke (6G)
#   7 joint test: not applicable (Fatty is built to work with no second mod; BarrkBOT reads a file, it is not a mod)
#   8 client autotest (6G, screen, the STAGED DLL)
#   9 two-player test (12G, screen, the STAGED DLL): run-mp.ps1, server-owned settings and the feast export's server pull
#   10 pictures on a review page: a person (not run here)
#   11 design check (4G): DESIGN-CHECK.tsv against the newest client and two-player results, the offline checker, the smoke
#   12 fold (README, CHANGELOG, zip) + the DLL hash check (4G)
# After step 4 any rebuild starts the chain again from step 1.
param([switch]$WithScreen, [switch]$Fold, [switch]$ForceFold, [switch]$Dry)
$ErrorActionPreference = "Stop"
$Mod = (Resolve-Path "$PSScriptRoot\..\..").Path
$LT = (Resolve-Path "$Mod\..\libs-Tools").Path
$Gate = "$env:USERPROFILE\valheim-testbed\heavy.ps1"
$Dll = "$Mod\bin\Release\net48\Fatty.dll"
$Pdb = "$Mod\bin\Release\net48\Fatty.pdb"
$Staged = "$Mod\HexiumDist\plugins\Fatty.dll"
$Version = (Select-String "$Mod\Plugin.cs" -Pattern 'PluginVersion = "([^"]+)"').Matches[0].Groups[1].Value
$Ev = "$env:USERPROFILE\valheim-testbed\autotest-fatty\chains\chain-" + (Get-Date -Format yyyyMMdd-HHmmss)
$SteamCl = "C:\Program Files (x86)\Steam\steamapps\common\Valheim\valheim_Data\Managed"
$SteamSv = "C:\Program Files (x86)\Steam\steamapps\common\Valheim dedicated server\valheim_server_Data\Managed"
$PS = "powershell"; $PSArgs = @("-NoProfile", "-ExecutionPolicy", "Bypass", "-File")

$script:ran = @(); $script:worst = "PASS"; $script:notRun = @(); $script:seen = @{}
# Every step of Order of Ops v1, so a chain that stops early can name each one it never reached (section 4, rule 4).
# String keys on purpose: an [ordered] dictionary indexed with an INT reads by position, not by key (the first run of this
# line, 2026-12-13, named step 9 "pictures approved" and step 12 "").
$script:stepNames = [ordered]@{ "1" = "build"; "2" = "reference check"; "3" = "offline checks"; "4" = "stage the DLL"; "5" = "build the driver";
    "6" = "server smoke"; "7" = "joint test"; "8" = "client autotest"; "9" = "two-player test"; "10" = "pictures approved on a review page";
    "11" = "design check"; "12" = "fold and the DLL hash check" }
function Rank($v) { switch ($v) { "FAIL" { 3 } "NOT ASSESSED" { 2 } default { 1 } } }
function Note($n, $what, $verdict, $detail) {
    $script:ran += "step $n $what : $verdict $detail"
    $script:seen["$n"] = $true
    Write-Output ("[chain] step {0,-2} {1,-46} {2}  {3}" -f $n, $what, $verdict, $detail)
    if ((Rank $verdict) -gt (Rank $script:worst)) { $script:worst = $verdict }
}
function Finish($why) {
    # a step the chain never reached is NOT ASSESSED, so a clean run of fewer steps is not a PASS (Order of Ops v1, section 4, rule 4)
    foreach ($k in $script:stepNames.Keys) {
        if ($script:seen.ContainsKey($k)) { continue }
        if (@($script:notRun | Where-Object { $_ -like "step $k *" }).Count -gt 0) { continue }
        $script:notRun += "step $k $($script:stepNames[$k]) (not reached)"
    }
    if ($script:worst -eq "PASS" -and $script:notRun.Count -gt 0) { $script:worst = "NOT ASSESSED" }
    $total = 12
    $sha = if (Test-Path $Staged) { (Get-FileHash $Staged).Hash.ToLower() } else { "none staged" }
    $line = "==== CHAIN: $($script:worst) at $why ($($script:ran.Count) of $total steps reported; $($script:notRun.Count) NOT ASSESSED: $($script:notRun -join '; ')); staged DLL sha256 $sha"
    Write-Output $line
    New-Item -ItemType Directory -Force $Ev | Out-Null
    [IO.File]::WriteAllText("$Ev\chain.txt", (($script:ran + $line) -join "`n") + "`n", (New-Object System.Text.UTF8Encoding($false)))
    Write-Output "evidence: $Ev\chain.txt"
    exit $(switch ($script:worst) { "PASS" { 0 } "FAIL" { 1 } default { 4 } })
}
# Run one step through the memory gate. $ok = the exit codes that are a PASS; 4 (the rigs' NOT ASSESSED) stops the chain too.
function Step($n, $what, $cap, $label, [string[]]$cmd, [int[]]$ok = @(0)) {
    if ($Dry) { Write-Output "[plan] step $n $what : heavy.ps1 $cap $label $($cmd -join ' ')"; return }
    # Windows PowerShell 5.1: with "Stop" in force, ANY stderr line from a native program becomes a terminating error at the
    # 2>&1 redirect, which kills the chain and leaves the gate's job without an END line (ALICE's fold, 2026-12-13 10:45, on
    # a forge NOTE). So the native call runs under "Continue", and pass or fail comes from $LASTEXITCODE only.
    $eap = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try { $out = & $PS @PSArgs $Gate $cap $label @cmd 2>&1 | ForEach-Object { "$_" } | Where-Object { $_ -notmatch 'heavy\.ps1: waiting' } }
    finally { $ErrorActionPreference = $eap }
    $code = $LASTEXITCODE
    New-Item -ItemType Directory -Force $Ev | Out-Null
    $out | ForEach-Object { "$_" } | Add-Content "$Ev\step-$n-$label.log" -Encoding utf8
    $tail = ($out | Select-Object -Last 3 | ForEach-Object { "$_".Trim() }) -join " | "
    $verdict = if ($ok -contains $code) { "PASS" } elseif ($code -eq 4) { "NOT ASSESSED" } else { "FAIL" }
    Note $n $what $verdict "(exit $code) $tail"
    if ($verdict -ne "PASS") { Finish "step $n $what" }
}

Set-Location $Mod
Write-Output "[chain] Fatty $($Version): screen steps $(if ($WithScreen) { 'ON' } else { 'off' }), fold $(if ($Fold) { 'ON' } else { 'off' }); evidence $Ev"

Step 1 "build, Release" "4G" "fatty-build" @("dotnet", "build", "Fatty.csproj", "-c", "Release", "-nologo", "-v", "q", "-warnaserror")
Step 2 "reference check, client" "4G" "fatty-refcheck" @("dotnet", "run", "--project", "$LT\refcheck", "-c", "Release", "--", $Dll, "--refs", $SteamCl, "--refs", $LT)
Step 2 "reference check, dedicated server" "4G" "fatty-refcheck" @("dotnet", "run", "--project", "$LT\refcheck", "-c", "Release", "--", $Dll, "--refs", $SteamSv, "--refs", $LT)
Step 3 "offline: the translation checker" "4G" "fatty-translations" @("python", "-I", "tools\check_translations.py")

# 4. stage: a copy, then the copy's hash must be the build's
if ($Dry) { Write-Output "[plan] step 4 stage the DLL and PDB into HexiumDist\plugins and compare hashes (no gate job: a copy)" }
else {
    New-Item -ItemType Directory -Force "$Mod\HexiumDist\plugins" | Out-Null
    Copy-Item $Dll, $Pdb "$Mod\HexiumDist\plugins\" -Force
    $a = (Get-FileHash $Dll).Hash; $b = (Get-FileHash $Staged).Hash
    Note 4 "stage the DLL and PDB" $(if ($a -eq $b) { "PASS" } else { "FAIL" }) "DLL sha256 $($a.ToLower()) (staged $($b.Substring(0,12).ToLower()))"
    if ($a -ne $b) { Finish "step 4 stage" }
}

Step 5 "build the driver" "4G" "fatty-driver-build" @("dotnet", "build", "tools\fatty-autotest\FattyAutoTest.csproj", "-c", "Release", "-nologo", "-v", "q")
Step 6 "server smoke (the staged DLL)" "6G" "fatty-server" (@($PS) + $PSArgs + @("tools\server-smoke.ps1", "-Dll", $Staged))
if ($Dry) { Write-Output "[plan] step 7 joint test: not applicable" } else { Note 7 "joint test" "PASS" "not applicable: Fatty is built to work with no second mod (BarrkBOT reads a file Fatty writes; it is not a mod)" }

if ($WithScreen) {
    Step 8 "client autotest (takes the screen)" "6G" "fatty-client" (@($PS) + $PSArgs + @("tools\fatty-autotest\run-autotest.ps1", "-Staged"))
    Step 9 "two-player test (takes the screen)" "12G" "fatty-mp" (@($PS) + $PSArgs + @("tools\fatty-autotest\run-mp.ps1"))
} else {
    $script:notRun += "step 8 client autotest (needs -WithScreen and the owner's go)"
    $script:notRun += "step 9 two-player test (needs -WithScreen and the owner's go)"
}
$script:notRun += "step 10 pictures approved on a review page (a person)"

# 11. the design check on the newest evidence: this chain's translation output, its smoke, and the newest client and two-player
# results (they count only if they ran on the staged DLL: the design check's note says so, and the report quotes the hash)
$dc = @("python", "-I", "$env:USERPROFILE\.claude\skills\design-check\scripts\design_check.py", "--project", ".",
        "--results", "$Ev\step-3-fatty-translations.log", "--smoke", "$Ev\step-6-fatty-server.log")
# A run counts only for the DLL it tested (design-check skill, SSRG v1.2): each rig writes dll.sha256 (every plugin DLL it
# installed) beside its results. Only the newest run whose list holds the STAGED DLL's hash is cited; any other is refused
# by name, so a row can never pass on another build's evidence.
$stagedHash = (Get-FileHash $Staged).Hash
foreach ($glob in "$env:USERPROFILE\valheim-testbed\autotest-fatty\runs\*\results.txt", "$env:USERPROFILE\valheim-testbed\autotest-fatty-mp\runs\*\results.txt") {
    $f = Get-ChildItem $glob -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending |
        Where-Object { $h = Join-Path $_.DirectoryName "dll.sha256"; (Test-Path $h) -and (Select-String -Path $h -SimpleMatch $stagedHash -Quiet) } | Select-Object -First 1
    if ($f) {
        # The two-player run's combined results.txt prefixes each line with its session ("[client-1] PASS ..."), which the design
        # check cannot read as a PASS line: cite each session's own results.txt instead.
        $files = @(Get-ChildItem "$($f.DirectoryName)\*\results.txt" -ErrorAction SilentlyContinue | ForEach-Object FullName)
        if ($files.Count -eq 0) { $files = @($f.FullName) }
        foreach ($x in $files) { $dc += @("--results", $x) }
        Write-Output "[chain] step 11 cites $($files -join ', ') (ran on the staged DLL $($stagedHash.Substring(0,12).ToLower()))"
    }
    else { Write-Output "[chain] step 11: no run under $(Split-Path (Split-Path (Split-Path $glob))) tested the staged DLL $($stagedHash.Substring(0,12).ToLower()): none cited" }
}
# The owner's verdicts on the README shots page, as read back from its db (evidence\<date>\readme-shots-verdicts.jsonl, newest).
$vf = Get-ChildItem "$Mod\evidence\*\readme-shots-verdicts.jsonl" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime | Select-Object -Last 1
if ($vf) { $dc += @("--verdicts", $vf.FullName) }
Step 11 "design check" "4G" "fatty-design-check" $dc @(0, 4)

if ($Fold) {
    $foldArgs = @("python", "-X", "utf8", "fold-package.py"); if ($ForceFold) { $foldArgs += "--force" }
    Step 12 "fold: README, CHANGELOG, zip" "4G" "fatty-fold" $foldArgs
    if (-not $Dry) {
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zip = "$Mod\HexiumDist\Fatty-v$Version.zip"
        $z = [IO.Compression.ZipFile]::OpenRead($zip); $s = $z.GetEntry("plugins/Fatty.dll").Open(); $ms = New-Object IO.MemoryStream; $s.CopyTo($ms); $s.Dispose(); $z.Dispose()
        $zh = [BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($ms.ToArray())).Replace("-", "")
        $same = $zh -eq (Get-FileHash $Staged).Hash
        Note 12 "the zip's DLL is the staged and tested DLL" $(if ($same) { "PASS" } else { "FAIL" }) "zip's DLL $($zh.Substring(0,12).ToLower()), staged $((Get-FileHash $Staged).Hash.Substring(0,12).ToLower()); the zip itself sha256 $((Get-FileHash $zip).Hash.ToLower()) (its entries carry the fold's time since 2026-12-13, so this hash changes on every fold: the zip tested is the zip that ships, never a refold)"
        if (-not $same) { Finish "step 12 hash check" }
    }
} else { $script:notRun += "step 12 fold and the hash check (needs -Fold)" }

if ($Dry) { exit 0 }
Finish "the end"
