# run-install.ps1 -Mode clean|seed|old -Zip PATH [-Timeout SEC] [-Keep] [-Dry]
#
# SSRG v1.3 steps 9 and 10 for Fatty, on a PACKED zip, in a private client copy of its own (never the autotest's seeded one).
# Written 2026-12-13 for 1.4.1 from run-autotest.ps1 (same safety: private saves, the registry exported and put back, the real
# game data hashed before and after). The driver's phases are I, S and O (src/PhasesInstall.cs).
#   clean  step 9: a fresh BepInEx and ONLY what the zip unpacks to, placed as a mod manager places it
#          (BepInEx\plugins\Wubarrk-Fatty\ holds the package's files and its plugins\*), plus its one dependency JsonDotNET, plus
#          the test driver. Fresh saves, no config. Phase I: the loaded DLL is the zip's, the config is written fresh with every
#          default, the pill and F8 with the real mouse and key.
#   seed   step 10, first launch: the same, with the PUBLISHED 1.4.0 zip, and saves kept in autotest-fatty-install\oldsave.
#          Phase S eats, stacks, drinks Barley Wine, moves the pill, writes what it did, and logs out (the game saves).
#   old    step 10, second launch: the 1.4.1 zip replaces the plugin, as a mod manager's update does; the config folder and
#          the saves from "seed" are kept. Phase O: stomach, timers, lifetime log, Getting Fat, the moved pill, Barley Wine.
# ALWAYS through the gate (it takes the screen and the mouse: on the owner's go):
#   powershell -NoProfile -ExecutionPolicy Bypass -File $env:USERPROFILE\valheim-testbed\heavy.ps1 6G fatty-install powershell -NoProfile -ExecutionPolicy Bypass -File tools\fatty-autotest\run-install.ps1 -Mode clean -Zip HexiumDist\Fatty-v1.4.1.zip
# Exit: 0 PASS, 1 FAIL, 2 setup error (nothing run), 3 not safe to start, 4 NOT ASSESSED.
param([ValidateSet("clean", "seed", "old")][string]$Mode, [string]$Zip, [int]$Timeout = 1500, [switch]$Keep, [switch]$Dry, [switch]$ExpectStaleMetadata)
$ErrorActionPreference = "Stop"

$Here = $PSScriptRoot
$Mod = (Resolve-Path "$Here\..\..").Path
$LT = (Resolve-Path "$Mod\..\libs-Tools").Path
$BepZip = "$LT\denikson-BepInExPack_Valheim-5.4.2360.zip"
$SteamClient = "C:\Program Files (x86)\Steam\steamapps\common\Valheim"
$Base = "$env:USERPROFILE\valheim-testbed\autotest-fatty-install"
$ClientGame = "$Base\client-game"
$Pack = "$Base\pack"
$Old = "$Base\oldsave"
$Json = "$LT\Newtonsoft.Json.dll"
$DriverDll = "$Here\bin\FattyAutoTest.dll"
$Ts = Get-Date -Format yyyyMMdd-HHmmss
$Run = "$Base\runs\$Mode-$Ts"
$Results = "$Run\results-rig.txt"
# a rig never returns while a game it started is alive (stop-game.ps1, from PeonsPeasants, 2026-12-13)
. "$Here\stop-game.ps1"
$leftAlive = 0
$Only = @{ clean = "I"; seed = "S"; old = "O" }[$Mode]

function Log($text) { $line = "[rig $(Get-Date -Format HH:mm:ss)] $text"; Write-Output $line; Add-Content "$Run\rig.log" $line -Encoding utf8 }
function Check($id, $what, [bool]$ok, $why = "") {
    $line = if ($ok) { "PASS`trig`t$id $what`t" } else { "FAIL`trig`t$id $what`t$why" }
    Write-Output ($line -replace "`t", "  "); Add-Content $Results $line -Encoding utf8
}

# ---- preflight (nothing changes before these pass) ------------------------------------------------------------------------------------------------
if (-not $Mode -or -not $Zip) { Write-Output "usage: run-install.ps1 -Mode clean|seed|old -Zip PATH"; exit 2 }
foreach ($f in @($BepZip, "$SteamClient\valheim.exe", $DriverDll, $Json, $Zip)) { if (-not (Test-Path $f)) { Write-Output "missing $f"; exit 2 } }
$Zip = (Resolve-Path $Zip).Path
Add-Type -AssemblyName System.IO.Compression.FileSystem
$z = [IO.Compression.ZipFile]::OpenRead($Zip)
try {
    $ms = New-Object IO.MemoryStream; $s = $z.GetEntry("plugins/Fatty.dll").Open(); $s.CopyTo($ms); $s.Dispose()
    $ZipDllSha = [BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($ms.ToArray())).Replace("-", "").ToLower()
    $r = New-Object IO.StreamReader($z.GetEntry("manifest.json").Open()); $Version = ($r.ReadToEnd() | ConvertFrom-Json).version_number; $r.Dispose()
} finally { $z.Dispose() }
if ($Mode -eq "seed" -and $Version -ne "1.4.0") { Write-Output "seed needs the published 1.4.0 zip; this zip is $Version"; exit 2 }
if ($Mode -eq "old" -and -not (Test-Path "$Old\state.txt")) { Write-Output "old needs the saves of a seed run first ($Old\state.txt)"; exit 2 }
$newerDrv = @(Get-ChildItem "$Here\src" -Filter *.cs -File | Where-Object { $_.LastWriteTime -gt (Get-Item $DriverDll).LastWriteTime })
if ($newerDrv.Count -gt 0) { Write-Output "the driver source is newer than $DriverDll ($($newerDrv[0].Name)): rebuild first"; exit 2 }
if (-not (Get-Process steam -ErrorAction SilentlyContinue)) { Write-Output "REFUSING: Steam is not running (the game cannot start SteamAPI without it)"; exit 3 }
$foreign = @(Get-Process valheim, valheim_server -ErrorAction SilentlyContinue)
if ($foreign.Count -gt 0) { Write-Output "REFUSING: a Valheim client or server is already running (pid $($foreign.Id -join ', ')): the owner may be playing, or another job is running"; exit 3 }
$freeMb = [int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory / 1024)
if ($freeMb -lt 6000) { Write-Output "REFUSING: only $freeMb MB of RAM free (the client needs about 3 GB, plus room for the desktop)"; exit 3 }
Write-Output "mode ${Mode}: Fatty $Version (package $Zip, sha256 $((Get-FileHash $Zip).Hash.Substring(0,12)), its DLL $($ZipDllSha.Substring(0,12))), driver $((Get-FileHash $DriverDll).Hash.Substring(0,12)), phases A W $Only, $freeMb MB free"
if ($Dry) { exit 0 }

New-Item -ItemType Directory -Force $Run | Out-Null
New-Item -ItemType File -Force $Results | Out-Null
Log "run $Mode $Ts"

# ---- a private client copy, BepInEx, and the package as a mod manager places it ---------------------------------------------------------------
Log "mirroring the client into $ClientGame (first time: a few GB; afterwards only what changed)"
robocopy $SteamClient $ClientGame /MIR /XD BepInEx /XF winhttp.dll doorstop_config.ini /R:2 /W:5 /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { Log "copying the client failed (robocopy $LASTEXITCODE)"; exit 2 }
if (-not (Test-Path "$Pack\BepInExPack_Valheim")) { Expand-Archive $BepZip $Pack -Force }
$bp = "$Pack\BepInExPack_Valheim"
Copy-Item "$bp\winhttp.dll", "$bp\doorstop_config.ini" $ClientGame -Force
if ($Mode -eq "old") {
    # an update: the plugins are replaced, BepInEx\config (the 1.4.0 cfg, Fatty_FoodData.json, translations) is kept
    if (Test-Path "$ClientGame\BepInEx\plugins") { Remove-Item "$ClientGame\BepInEx\plugins" -Recurse -Force }
    if (-not (Test-Path "$ClientGame\BepInEx\config\wubarrk.fatty.cfg")) { Log "no 1.4.0 config to upgrade from"; exit 2 }
} else {
    if (Test-Path "$ClientGame\BepInEx") { Remove-Item "$ClientGame\BepInEx" -Recurse -Force }
    New-Item -ItemType Directory -Force "$ClientGame\BepInEx\config" | Out-Null
    Copy-Item "$bp\BepInEx\core" "$ClientGame\BepInEx\" -Recurse -Force
    Copy-Item "$bp\BepInEx\config\BepInEx.cfg" "$ClientGame\BepInEx\config\" -Force
}
$CfgExisted = Test-Path "$ClientGame\BepInEx\config\wubarrk.fatty.cfg"
$Pkg = "$ClientGame\BepInEx\plugins\Wubarrk-Fatty"
New-Item -ItemType Directory -Force $Pkg, "$ClientGame\BepInEx\plugins\ValheimModding-JsonDotNET", "$ClientGame\BepInEx\plugins\FattyAutoTest" | Out-Null
Expand-Archive $Zip "$Run\pkg" -Force
Get-ChildItem "$Run\pkg" -File | Copy-Item -Destination $Pkg -Force
Copy-Item "$Run\pkg\plugins\*" $Pkg -Force
Copy-Item $Json "$ClientGame\BepInEx\plugins\ValheimModding-JsonDotNET\" -Force
Copy-Item $DriverDll "$ClientGame\BepInEx\plugins\FattyAutoTest\" -Force
Get-ChildItem "$ClientGame\BepInEx\plugins" -Recurse -Filter *.dll | Get-FileHash | ForEach-Object { "$($_.Hash)  $($_.Path)" } | Set-Content "$Run\dll.sha256"
$Saves = if ($Mode -eq "clean") { "$Run\saves" } else { "$Old\saves" }
if ($Mode -eq "seed" -and (Test-Path $Old)) { Remove-Item $Old -Recurse -Force }
New-Item -ItemType Directory -Force $Saves | Out-Null
Log "installed: $((Get-ChildItem $Pkg -File | ForEach-Object Name) -join ', ') in BepInEx\plugins\Wubarrk-Fatty; config existed before the launch: $CfgExisted; saves $Saves"

# ---- safety baseline: the real game data and the registry -----------------------------------------------------------------------------------------
$RealData = @("$env:USERPROFILE\AppData\LocalLow\IronGate") + @(Get-ChildItem "C:\Program Files (x86)\Steam\userdata" -Directory -ErrorAction SilentlyContinue | ForEach-Object { "$($_.FullName)\892970" } | Where-Object { Test-Path $_ })
function Hash-Real { $rows = foreach ($d in $RealData) { if (Test-Path $d) { Get-ChildItem $d -Recurse -File -Force -ErrorAction SilentlyContinue | ForEach-Object { "$((Get-FileHash $_.FullName -ErrorAction SilentlyContinue).Hash)  $($_.FullName)" } } }; @($rows | Sort-Object) }
$realBefore = Hash-Real
$realBefore | Set-Content "$Run\real-data-before.txt"
$RegKey = "HKCU\Software\IronGate"
$hadReg = $false
cmd /c "reg query `"$RegKey`" >nul 2>&1"
if ($LASTEXITCODE -eq 0) { cmd /c "reg export `"$RegKey`" `"$Run\registry-before.reg`" /y >nul 2>&1"; $hadReg = $true }
Log "safety baseline: $($realBefore.Count) real game-data file(s) hashed in $($RealData.Count) folder(s); registry $RegKey $(if ($hadReg) { 'exported' } else { 'absent' })"

# ---- the run --------------------------------------------------------------------------------------------------------------------------------------
$client = $null; $finished = $false
try {
    $env:SteamAppId = "892970"
    $env:FT_AUTOTEST_OUT = $Run
    $env:FT_AUTOTEST_TIMEOUT = "$Timeout"
    $env:FT_AUTOTEST_ONLY = $Only
    $env:FT_AUTOTEST_SAVEDIR = $Saves
    $env:FT_EXPECT_DLL_SHA = $ZipDllSha
    $env:FT_INSTALL_STATE = "$Old\state.txt"
    $env:FT_INSTALL_CFG_EXISTED = $(if ($CfgExisted) { "1" } else { "0" })
    $env:FT_AUTOTEST_TRANSLATIONS = "$Mod\Translations"
    $env:FT_AUTOTEST_VERSION = "$Version"
    # -ExpectStaleMetadata (mode old on the retired 1980-stamped zip): phase O records that BepInEx still names 1.4.0
    if ($ExpectStaleMetadata) { $env:FT_EXPECT_STALE_META = "1" }
    $cliArgs = @("--doorstop-enabled", "true", "--doorstop-target-assembly", "`"$ClientGame\BepInEx\core\BepInEx.Preloader.dll`"",
        "-screen-fullscreen", "0", "-screen-width", "1920", "-screen-height", "1080", "-logFile", "`"$Run\Player.log`"")
    $client = Start-Process "$ClientGame\valheim.exe" -ArgumentList $cliArgs -WorkingDirectory $ClientGame -PassThru
    Log "started the client (pid $($client.Id)); waiting for $Run\done.txt (up to $($Timeout + 180) s)"
    $t0 = Get-Date
    $doneAt = $null
    while (-not $client.HasExited -and ((Get-Date) - $t0).TotalSeconds -lt ($Timeout + 180)) {
        if (-not $doneAt -and (Test-Path "$Run\done.txt")) { $doneAt = Get-Date; $finished = $true; Log "results written after $([int]((Get-Date) - $t0).TotalSeconds) s; letting the game log out and quit" }
        if ($doneAt -and ((Get-Date) - $doneAt).TotalSeconds -gt 120) { Log "the game did not quit 120 s after its results: stopping it"; break }
        Start-Sleep -Seconds 2
    }
    if (-not $finished -and (Test-Path "$Run\done.txt")) { $finished = $true }
    if (-not $client.HasExited) {
        if (-not $doneAt) { Log "no results after $($Timeout + 180) s: stopping the game" }
        $client.CloseMainWindow() | Out-Null
        if (-not $client.WaitForExit(20000)) { $client.Kill(); $client.WaitForExit(10000) | Out-Null }
    }
    Log "the client exited"
}
finally {
    $ErrorActionPreference = "Continue"
    # kill, wait for the exit, then kill and wait out any Valheim left from this rig's own client folder (never one outside it)
    $leftAlive = Stop-RigGame $client $ClientGame
    foreach ($v in "SteamAppId", "FT_AUTOTEST_OUT", "FT_AUTOTEST_TIMEOUT", "FT_AUTOTEST_ONLY", "FT_AUTOTEST_SAVEDIR", "FT_AUTOTEST_TRANSLATIONS", "FT_AUTOTEST_VERSION", "FT_AUTOTEST_SEEDED_EDIT", "FT_EXPECT_DLL_SHA", "FT_INSTALL_STATE", "FT_INSTALL_CFG_EXISTED", "FT_EXPECT_STALE_META") { Remove-Item "Env:\$v" -ErrorAction SilentlyContinue }
    Copy-Item "$ClientGame\BepInEx\LogOutput.log" "$Run\LogOutput.log" -ErrorAction SilentlyContinue
    if ($hadReg) {
        cmd /c "reg export `"$RegKey`" `"$Run\registry-after-run.reg`" /y >nul 2>&1"
        $changed = [bool](Compare-Object (Get-Content "$Run\registry-before.reg") (Get-Content "$Run\registry-after-run.reg" -ErrorAction SilentlyContinue))
        cmd /c "reg delete `"$RegKey`" /f >nul 2>&1"
        cmd /c "reg import `"$Run\registry-before.reg`" >nul 2>&1"
        cmd /c "reg export `"$RegKey`" `"$Run\registry-restored.reg`" /y >nul 2>&1"
        $same = -not (Compare-Object (Get-Content "$Run\registry-before.reg") (Get-Content "$Run\registry-restored.reg"))
        Check "R92-registry" "the game's registry settings ($RegKey) are exactly as before ($(if ($changed) { 'the run wrote to them; put back from the export' } else { 'untouched' }))" $same "the restored export differs; see $Run\registry-*.reg"
    } else {
        $exists = $false; cmd /c "reg query `"$RegKey`" >nul 2>&1"; if ($LASTEXITCODE -eq 0) { $exists = $true; cmd /c "reg export `"$RegKey`" `"$Run\registry-created.reg`" /y >nul 2>&1"; cmd /c "reg delete `"$RegKey`" /f >nul 2>&1" }
        Check "R92-registry" "the game's registry settings ($RegKey) did not exist before and do not now$(if ($exists) { ' (the run created them; removed)' })" $true
    }
    $realAfter = Hash-Real
    $realAfter | Set-Content "$Run\real-data-after.txt"
    $diff = @(Compare-Object $realBefore $realAfter | ForEach-Object { "$($_.SideIndicator) $($_.InputObject)" })
    Check "R90-real-data" "the real game data ($($realBefore.Count) file(s) under AppData\LocalLow\IronGate and Steam Cloud's 892970) is byte-identical before and after" ($diff.Count -eq 0) ("SAFETY VIOLATION: " + (($diff | Select-Object -First 5) -join " | "))
}

# ---- the phase check: every phase the driver's own table planned for this run wrote a result line (phase-check.ps1) ----
Check "R96-no-game-left" "no Valheim process from this rig's own game folder is left running when the run ends ($leftAlive left)" ($leftAlive -eq 0) "a game this rig started was still alive after the kill and the wait; the gate lets nothing start while it lives"
. "$Here\phase-check.ps1"
$ph = Test-Phases $Run
foreach ($l in $ph.Lines) { Check "R95-phases" ($l -replace '^(PASS|FAIL)  ', '') ($l -like 'PASS*') }
Log $ph.Summary

# ---- report ---------------------------------------------------------------------------------------------------------------------------------------
$errs = @(Select-String -Path "$Run\LogOutput.log" -Pattern "\[(Error|Fatal)|Exception|Feature Lost" -ErrorAction SilentlyContinue | Where-Object { $_.Line -notmatch "RESULT" } | ForEach-Object { $_.Line })
if (-not $Keep -and $Mode -eq "clean") { Remove-Item "$Run\saves" -Recurse -Force -ErrorAction SilentlyContinue }
$rows = @()
if (Test-Path "$Run\results.tsv") { $rows += @(Get-Content "$Run\results.tsv" -Encoding utf8 | Select-Object -Skip 1) }
$rows += @(Get-Content $Results -Encoding utf8)
$p = @($rows | Where-Object { $_ -match "^PASS`t" }).Count
$f = @($rows | Where-Object { $_ -match "^FAIL`t" }).Count
$s = @($rows | Where-Object { $_ -match "^SKIP`t" -and $_ -notmatch "not selected" }).Count
$why = ""
if (-not $finished) { $why = "no done.txt: the run never finished" }
elseif ((Get-Content "$Run\done.txt" -Raw) -match "overall timeout|safety refusal") { $why = (Get-Content "$Run\done.txt" -Raw).Trim() }
elseif ($p + $f -eq 0) { $why = "0 checks reported a result" }
elseif ($s -gt 0) { $why = "$s check(s) were skipped" }
Write-Output ""
Write-Output "==== results ($Run\results.txt)"
if (Test-Path "$Run\results.txt") { Get-Content "$Run\results.txt" -Encoding utf8 }
Get-Content $Results -Encoding utf8 | ForEach-Object { $_ -replace "`t", "  " }
Write-Output ""
Write-Output "==== $($errs.Count) error line(s) in LogOutput.log"
$errs | Select-Object -First 30
$verdict = if ($f -gt 0) { "FAIL" } elseif ($why) { "NOT ASSESSED" } else { "PASS" }
Write-Output ""
Write-Output "==== VERDICT: $verdict  ($p pass, $f fail, $s skipped of $($p + $f + $s) checks; $($errs.Count) error lines)"
if ($why) { Write-Output "     not assessed because: $why" }
Write-Output "screenshots: $Run\img"
Write-Output "phases: $($ph.Summary)"
Write-Output "all output: $Run"
Add-Content "$Run\results.txt" "VERDICT: $verdict" -Encoding utf8
exit $(if ($f -gt 0) { 1 } elseif ($why) { 4 } else { 0 })
