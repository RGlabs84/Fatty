# run-mp.ps1 [-Keep] [-Dry] : Fatty's TWO-PARTY test on WINDOWS (Fatty 1.4.1, 2026-12-13; Order of Ops v1 step 9).
# Copied from Njord's two-party runner (tools/njord-autotest/run-mp.ps1); the driver's half is src/Multiplayer.cs.
#
# A throwaway dedicated server (port 2640, not public, its own save folder) running the STAGED Fatty (HexiumDist\plugins\Fatty.dll)
# + the driver in its server role, and the real Valheim client (windowed 1920 x 1080) joining it once:
#   the ServerSync version handshake; the server's own settings (Food Slots 5, Max Food Stacks 2) are what the client runs on;
#   a live change on the server reaches the client; the stomach obeys the server's slot and stack limits; the feast export's
#   server pull writes the client's counts under the name and id the SERVER resolved; the export file has no BOM.
# Session 1 also checks: the client sends its feast snapshot only when asked; lowering Food Slots keeps eaten food; and
# Rebuild Food Data (the client's Fatty_FoodData.json from the previous run is seeded with one hand edit, and the setting on).
# Then the server is stopped WITH A SAVE (stop-request.txt; a hidden Windows server cannot be sent Ctrl+C) and started again:
#   session 2: the feast record survived the restart, and the character's counts survived the relog;
# then the server is started a third time with BepInEx OFF (no mods at all):
#   session 3: Fatty still works for this client on a vanilla server.
# The client's characters and worlds go to <run>\client-saves, the server's to <run>\saves; the registry (HKCU\Software\IronGate)
# is exported before and put back after, and the real game data (AppData\LocalLow\IronGate, Steam Cloud 892970) is hashed
# before and after. The client copy is shared with run-autotest.ps1 (autotest-fatty\client-game); both refuse while any Valheim runs.
#
# ALWAYS through the gate, from the mod folder (a server AND a client: one heavy job):
#     powershell -NoProfile -ExecutionPolicy Bypass -File $env:USERPROFILE\valheim-testbed\heavy.ps1 12G fatty-mp powershell -NoProfile -ExecutionPolicy Bypass -File tools\fatty-autotest\run-mp.ps1
# Needs: Steam running, both Valheim installs, the staged DLL and the driver (FattyAutoTest.csproj -> bin\FattyAutoTest.dll).
# It takes over the screen for ~10 minutes: run it only on the owner's go.
# Results: %USERPROFILE%\valheim-testbed\autotest-fatty-mp\runs\<stamp>\ . Exit 0 PASS, 1 FAIL, 2 setup error, 3 not safe to start, 4 NOT ASSESSED.
param([switch]$Keep, [switch]$Dry)
$ErrorActionPreference = "Stop"

$Here = $PSScriptRoot
$Mod = (Resolve-Path "$Here\..\..").Path
$LT = (Resolve-Path "$Mod\..\libs-Tools").Path
$BepZip = "$LT\denikson-BepInExPack_Valheim-5.4.2360.zip"
$SteamRoot = "C:\Program Files (x86)\Steam"
$SteamClient = "$SteamRoot\steamapps\common\Valheim"
$SteamServer = "$SteamRoot\steamapps\common\Valheim dedicated server"
$TB = "$env:USERPROFILE\valheim-testbed"
$Base = "$TB\autotest-fatty-mp"
$ClientGame = "$TB\autotest-fatty\client-game"
$ServerGame = "$Base\server-game"
# a rig never returns while a game it started is alive (stop-game.ps1, from PeonsPeasants, 2026-12-13)
. "$Here\stop-game.ps1"
$leftAlive = 0
$Pack = "$Base\pack"
$ModDll = "$Mod\HexiumDist\plugins\Fatty.dll"   # the staged DLL: the one that ships
$DriverDll = "$Here\bin\FattyAutoTest.dll"
$Port = 2640; $Password = "ftmp2640"   # throwaway local test server only, not public
$Version = ([xml](Get-Content "$Mod\Fatty.csproj" -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$Ts = Get-Date -Format yyyyMMdd-HHmmss
$W = "$Base\runs\$Ts"

function Log($text) { $line = "[mp $(Get-Date -Format HH:mm:ss)] $text"; Write-Output $line; Add-Content "$W\rig.log" $line -Encoding utf8 }

# ---- preflight (nothing changes before these pass) ------------------------------------------------------------------------------------------------
foreach ($f in @($ModDll, $DriverDll, $BepZip, "$SteamServer\valheim_server.exe", "$SteamClient\valheim.exe")) { if (-not (Test-Path $f)) { Write-Output "missing $f"; exit 2 } }
$newer = @(Get-ChildItem $Mod -Recurse -Include *.cs, *.json -File | Where-Object { $_.FullName -notmatch '\\(tools|bin|obj|HexiumDist|IconReview|screenshots|evidence)\\' -and $_.LastWriteTime -gt (Get-Item $ModDll).LastWriteTime })
if ($newer.Count -gt 0) { Write-Output "the mod source is newer than $ModDll ($($newer[0].Name)): rebuild first"; exit 2 }
$newerDrv = @(Get-ChildItem "$Here\src" -Filter *.cs -File | Where-Object { $_.LastWriteTime -gt (Get-Item $DriverDll).LastWriteTime })
if ($newerDrv.Count -gt 0) { Write-Output "the driver source is newer than $DriverDll ($($newerDrv[0].Name)): rebuild first"; exit 2 }
if (-not (Get-Process steam -ErrorAction SilentlyContinue)) { Write-Output "REFUSING: Steam is not running"; exit 3 }
$foreign = @(Get-Process valheim, valheim_server -ErrorAction SilentlyContinue)
if ($foreign.Count -gt 0) { Write-Output "REFUSING: a Valheim client or server is already running (pid $($foreign.Id -join ', ')): the owner may be playing, or another job is running"; exit 3 }
$used = @(Get-NetUDPEndpoint -ErrorAction SilentlyContinue | ForEach-Object LocalPort)
if ($used -contains $Port -or $used -contains ($Port + 1)) { Write-Output "REFUSING: UDP $Port or $($Port + 1) is in use"; exit 3 }
$freeMb = [int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory / 1024)
if ($freeMb -lt 9000) { Write-Output "REFUSING: only $freeMb MB of RAM free (a server and a client need about 6 GB, plus the desktop)"; exit 3 }
Write-Output "Fatty $Version (sha256 $((Get-FileHash $ModDll).Hash.Substring(0,12))), driver $((Get-FileHash $DriverDll).Hash.Substring(0,12)), port $Port, $freeMb MB free"
if ($Dry) { exit 0 }

New-Item -ItemType Directory -Force $W, "$W\saves", "$W\client-saves", "$W\server-out", "$W\client-1", "$W\client-2", "$W\client-3" | Out-Null
Log "run $Ts"

# ---- private game copies, BepInEx, the mod --------------------------------------------------------------------------------------------------------
if (-not (Test-Path "$Pack\BepInExPack_Valheim")) { Expand-Archive $BepZip $Pack -Force }
$bp = "$Pack\BepInExPack_Valheim"
function Install-Profile($game) {
    Copy-Item "$bp\winhttp.dll", "$bp\doorstop_config.ini" $game -Force
    if (Test-Path "$game\BepInEx") { Remove-Item "$game\BepInEx" -Recurse -Force }
    New-Item -ItemType Directory -Force "$game\BepInEx\config", "$game\BepInEx\plugins\Wubarrk-Fatty", "$game\BepInEx\plugins\FattyAutoTest", "$game\BepInEx\plugins\ValheimModding-JsonDotNET" | Out-Null
    Copy-Item "$bp\BepInEx\core" "$game\BepInEx\" -Recurse -Force
    Copy-Item "$bp\BepInEx\config\BepInEx.cfg" "$game\BepInEx\config\" -Force
    Copy-Item $ModDll "$game\BepInEx\plugins\Wubarrk-Fatty\" -Force
    Copy-Item "$LT\Newtonsoft.Json.dll" "$game\BepInEx\plugins\ValheimModding-JsonDotNET\" -Force   # the feast export writes JSON
    Copy-Item $DriverDll "$game\BepInEx\plugins\FattyAutoTest\" -Force
}
# D6.3: keep the food file the client's last run wrote, before the profile is wiped below.
$seedFrom = "$ClientGame\BepInEx\config\Fatty_FoodData.json"
if (Test-Path $seedFrom) { Copy-Item $seedFrom "$W\seed-FoodData.json" -Force }
foreach ($pair in @(@($SteamClient, $ClientGame), @($SteamServer, $ServerGame))) {
    Log "mirroring $($pair[0]) into $($pair[1]) (first time: a few GB; afterwards only what changed)"
    robocopy $pair[0] $pair[1] /MIR /XD BepInEx /XF winhttp.dll doorstop_config.ini /R:2 /W:5 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { Log "copying failed (robocopy $LASTEXITCODE)"; exit 2 }
    Install-Profile $pair[1]
}
# D6.3: one hand edit (Blueberries filed as Fish) and Rebuild Food Data on, for session 1's launch only (Fatty switches it off).
$script:rebuildExpect = ""
if (Test-Path "$W\seed-FoodData.json") {
    $food = Get-Content "$W\seed-FoodData.json" -Raw -Encoding utf8 | ConvertFrom-Json
    $row = @($food.Foods | Where-Object { $_.PrefabName -eq "Blueberries" }) | Select-Object -First 1
    if ($row) {
        $row.Category = "Fish"
        $utf8 = New-Object System.Text.UTF8Encoding($false)
        [IO.File]::WriteAllText("$ClientGame\BepInEx\config\Fatty_FoodData.json", ($food | ConvertTo-Json -Depth 6), $utf8)
        [IO.File]::WriteAllText("$ClientGame\BepInEx\config\wubarrk.fatty.cfg", "[2 - Core]`r`n`r`nRebuild Food Data = true`r`n", $utf8)
        $script:rebuildExpect = "Blueberries=Fish"
        Log "seeded the client's Fatty_FoodData.json (Blueberries as Fish) and Rebuild Food Data on"
    }
} else { Log "no earlier Fatty_FoodData.json to seed: D6.3 will be NOT ASSESSED" }
Get-ChildItem "$ClientGame\BepInEx\plugins", "$ServerGame\BepInEx\plugins" -Recurse -Filter *.dll | Get-FileHash | ForEach-Object { "$($_.Hash)  $($_.Path)" } | Set-Content "$W\dll.sha256"

# ---- safety baseline: the real game data and the registry -----------------------------------------------------------------------------------------
$RealData = @("$env:USERPROFILE\AppData\LocalLow\IronGate") + @(Get-ChildItem "$SteamRoot\userdata" -Directory -ErrorAction SilentlyContinue | ForEach-Object { "$($_.FullName)\892970" } | Where-Object { Test-Path $_ })
function Hash-Real { $rows = foreach ($d in $RealData) { if (Test-Path $d) { Get-ChildItem $d -Recurse -File -Force -ErrorAction SilentlyContinue | ForEach-Object { "$((Get-FileHash $_.FullName -ErrorAction SilentlyContinue).Hash)  $($_.FullName)" } } }; @($rows | Sort-Object) }
$realBefore = Hash-Real
$realBefore | Set-Content "$W\real-data-before.txt"
$RegKey = "HKCU\Software\IronGate"
$hadReg = $false
cmd /c "reg query `"$RegKey`" >nul 2>&1"
if ($LASTEXITCODE -eq 0) { cmd /c "reg export `"$RegKey`" `"$W\registry-before.reg`" /y >nul 2>&1"; $hadReg = $true }
Log "safety baseline: $($realBefore.Count) real game-data file(s) hashed; registry $RegKey $(if ($hadReg) { 'exported' } else { 'absent' })"

# ---- server and client ----------------------------------------------------------------------------------------------------------------------------
$Console = "$W\server-console.log"
$script:server = $null
$script:client = $null
$MpVars = "SteamAppId", "FT_AUTOTEST_OUT", "FT_AUTOTEST_TIMEOUT", "FT_AUTOTEST_SAVEDIR", "FT_MP_ROLE", "FT_MP_TARGET", "FT_MP_PASSWORD", "FT_MP_SESSION", "FT_MP_STATE", "FT_AUTOTEST_REBUILD_EXPECT"
function Clear-MpEnv { foreach ($v in $MpVars) { Remove-Item "Env:\$v" -ErrorAction SilentlyContinue } }

function Start-Server($label, [switch]$Vanilla) {
    Clear-MpEnv
    $env:SteamAppId = "892970"; $env:FT_AUTOTEST_OUT = "$W\server-out"; $env:FT_MP_ROLE = "server"; $env:FT_AUTOTEST_TIMEOUT = "3000"
    $script:vanilla = [bool]$Vanilla
    # -Vanilla: the same server with BepInEx switched off (doorstop disabled): no Fatty, no ServerSync, no driver.
    $door = if ($Vanilla) { @("--doorstop-enabled", "false") } else { @("--doorstop-enabled", "true", "--doorstop-target-assembly", "`"$ServerGame\BepInEx\core\BepInEx.Preloader.dll`"") }
    # Each start logs to its own file (Unity truncates -logFile); once it is up, it is appended to server-console.log.
    $logFile = "$W\server-console-$(Get-Date -Format HHmmss).log"
    $script:server = Start-Process "$ServerGame\valheim_server.exe" -WorkingDirectory $ServerGame -PassThru -WindowStyle Hidden -ArgumentList (@($door) + @(
        "-nographics", "-batchmode", "-name", "FattyMP", "-port", "$Port", "-world", "FattyMP", "-password", $Password,
        "-public", "0", "-savedir", "`"$W\saves`"", "-saveinterval", "1800", "-logFile", "`"$logFile`""))
    Clear-MpEnv
    $t0 = Get-Date
    while (-not $script:server.HasExited -and ((Get-Date) - $t0).TotalSeconds -lt 400) {
        Start-Sleep -Seconds 2
        if (Select-String -Path $logFile -Pattern "Opened Steam server" -Quiet -ErrorAction SilentlyContinue) {
            Get-Content $logFile | Add-Content $Console
            Start-Sleep -Seconds 5
            Log "server up ($label), pid $($script:server.Id), after $([int]((Get-Date) - $t0).TotalSeconds) s"
            return $true
        }
    }
    Log "server ($label) did not open for joins; see $logFile"
    return $false
}

function Stop-Server {
    if (-not $script:server -or $script:server.HasExited) { return }
    if ($script:vanilla) { Log "stopping the vanilla server (no driver to save it)"; [void](Stop-RigGame $script:server $ServerGame); return }
    Remove-Item "$W\server-out\stop-saved.txt" -ErrorAction SilentlyContinue
    Set-Content "$W\server-out\stop-request.txt" "stop" -Encoding ascii
    Log "asked the server to save and quit (stop-request.txt)"
    $t0 = Get-Date
    while (-not $script:server.HasExited -and ((Get-Date) - $t0).TotalSeconds -lt 90) { Start-Sleep -Seconds 1 }
    $saved = if (Test-Path "$W\server-out\stop-saved.txt") { (Get-Content "$W\server-out\stop-saved.txt" -Raw).Trim() } else { "no stop-saved.txt" }
    if (-not $script:server.HasExited) { Log "server did not quit in 90 s ($saved): killing it"; [void](Stop-RigGame $script:server $ServerGame) }
    else { Log "server quit: $saved" }
    Copy-Item "$ServerGame\BepInEx\LogOutput.log" "$W\server-out\LogOutput-$(Get-Date -Format HHmmss).log" -ErrorAction SilentlyContinue
}

function Run-Client($session) {
    $O = "$W\client-$session"
    Remove-Item "$O\done.txt" -ErrorAction SilentlyContinue
    Clear-MpEnv
    $env:SteamAppId = "892970"; $env:FT_AUTOTEST_OUT = $O; $env:FT_AUTOTEST_TIMEOUT = "900"; $env:FT_AUTOTEST_SAVEDIR = "$W\client-saves"
    $env:FT_MP_TARGET = "127.0.0.1:$Port"; $env:FT_MP_PASSWORD = $Password; $env:FT_MP_SESSION = "$session"; $env:FT_MP_STATE = $W
    if ($session -eq 1 -and $script:rebuildExpect) { $env:FT_AUTOTEST_REBUILD_EXPECT = $script:rebuildExpect }
    $script:client = Start-Process "$ClientGame\valheim.exe" -WorkingDirectory $ClientGame -PassThru -ArgumentList @(
        "--doorstop-enabled", "true", "--doorstop-target-assembly", "`"$ClientGame\BepInEx\core\BepInEx.Preloader.dll`"",
        "-screen-fullscreen", "0", "-screen-width", "1920", "-screen-height", "1080", "-logFile", "`"$O\Player.log`"")
    Clear-MpEnv
    Log "client session $session (pid $($script:client.Id); a Valheim window opens)"
    $t0 = Get-Date; $doneAt = $null
    while (-not $script:client.HasExited -and ((Get-Date) - $t0).TotalSeconds -lt 1100) {
        if (-not $doneAt -and (Test-Path "$O\done.txt")) { $doneAt = Get-Date }
        if ($doneAt -and ((Get-Date) - $doneAt).TotalSeconds -gt 120) { break }
        Start-Sleep -Seconds 2
    }
    if (-not $script:client.HasExited) {
        Log "client $session still up: stopping it"
        $script:client.CloseMainWindow() | Out-Null
        if (-not $script:client.WaitForExit(20000)) { [void](Stop-RigGame $script:client $ClientGame) }
    }
    $script:client = $null
    for ($i = 0; $i -lt 6 -and @(Get-Process valheim -ErrorAction SilentlyContinue).Count -gt 0; $i++) { Start-Sleep -Seconds 5 }
    Copy-Item "$ClientGame\BepInEx\LogOutput.log" "$O\" -ErrorAction SilentlyContinue
    $first = if (Test-Path "$O\results.txt") { (Get-Content "$O\results.txt" -TotalCount 1) } else { "no results" }
    Log "    $first"
}

$ranToEnd = $false
try {
    if (-not (Start-Server "first start")) { throw "server did not start" }
    Run-Client 1
    Stop-Server
    if (-not (Start-Server "after the restart")) { throw "server did not restart" }
    Run-Client 2
    Stop-Server
    if (-not (Start-Server "vanilla, BepInEx off" -Vanilla)) { throw "the vanilla server did not start" }
    Run-Client 3
    Stop-Server
    $ranToEnd = $true
}
catch { Log "stopped early: $($_.Exception.Message)" }
finally {
    $ErrorActionPreference = "Continue"
    # a rig never returns while a game it started is alive (stop-game.ps1): the client first, then the server (asked to save, killed if it will not go)
    $leftAlive = Stop-RigGame $script:client $ClientGame
    if ($script:server -and -not $script:server.HasExited) { Stop-Server }
    $leftAlive += Stop-RigGame $script:server $ServerGame
    Clear-MpEnv
    if ($hadReg) {
        cmd /c "reg export `"$RegKey`" `"$W\registry-after-run.reg`" /y >nul 2>&1"
        cmd /c "reg delete `"$RegKey`" /f >nul 2>&1"
        cmd /c "reg import `"$W\registry-before.reg`" >nul 2>&1"
        cmd /c "reg export `"$RegKey`" `"$W\registry-restored.reg`" /y >nul 2>&1"
        $regOk = -not (Compare-Object (Get-Content "$W\registry-before.reg") (Get-Content "$W\registry-restored.reg"))
    } else {
        cmd /c "reg query `"$RegKey`" >nul 2>&1"; if ($LASTEXITCODE -eq 0) { cmd /c "reg delete `"$RegKey`" /f >nul 2>&1" }
        $regOk = $true
    }
    $realAfter = Hash-Real
    $realAfter | Set-Content "$W\real-data-after.txt"
    $realDiff = @(Compare-Object $realBefore $realAfter | ForEach-Object { "$($_.SideIndicator) $($_.InputObject)" })
}

# ---- the verdict: FAIL > NOT ASSESSED > PASS, with the denominator ---------------------------------------------------------------------------------
$Res = "$W\results.txt"
$rows = foreach ($s in "server-out", "client-1", "client-2", "client-3") {
    if (Test-Path "$W\$s\results.txt") { Get-Content "$W\$s\results.txt" -Encoding utf8 | Where-Object { $_ -match '^(PASS|FAIL|INFO|WARN)' } | ForEach-Object { "[$s] $_" } }
}
# The phase check (phase-check.ps1): in the server and in each of the three client sessions, every phase the driver's own
# table planned for that run wrote a result line. A session that never started has no phases.txt and FAILs here by name.
. "$Here\phase-check.ps1"
$phaseSummary = @()
foreach ($s in "server-out", "client-1", "client-2", "client-3") {
    $ph = Test-Phases "$W\$s"
    $rows += @($ph.Lines | ForEach-Object { "[$s] $_" })
    $phaseSummary += "$s - $($ph.Summary)"
}
$rows += "[rig] $(if ($leftAlive -eq 0) { 'PASS' } else { 'FAIL' })  no Valheim process from this rig's own game folders is left running when the rig ends ($leftAlive left)"
$rows += "[rig] $(if ($regOk) { 'PASS' } else { 'FAIL' })  the game's registry settings ($RegKey) are exactly as before"
$rows += "[rig] $(if ($realDiff.Count -eq 0) { 'PASS' } else { 'FAIL' })  the real game data ($($realBefore.Count) file(s)) is byte-identical before and after$(if ($realDiff.Count) { ': SAFETY VIOLATION ' + (($realDiff | Select-Object -First 3) -join ' | ') })"
$rows | Set-Content $Res -Encoding utf8
$nPass = @($rows | Where-Object { $_ -match '\] PASS' }).Count
$nFail = @($rows | Where-Object { $_ -match '\] FAIL' }).Count
$why = ""
function Has($file, $text) { (Test-Path $file) -and (Select-String -Path $file -SimpleMatch $text -Quiet) }
if (-not $ranToEnd) { $why = "the run stopped early (see rig.log)" }
elseif (-not (Has "$W\client-1\results.txt" "export file has no byte-order mark")) { $why = "the client never reached its last check" }
elseif (-not (Has "$W\client-2\results.txt" "D7.6")) { $why = "session 2 never reached its last check" }
elseif (-not (Has "$W\client-3\results.txt" "D9.4")) { $why = "session 3 (vanilla server) never reached its check" }
elseif (-not (Has "$W\server-out\stop-saved.txt" "saved")) { $why = "the server did not save on stop" }
$nErr = 0
foreach ($f in @(Get-ChildItem "$W\client-*\LogOutput.log", "$W\server-out\LogOutput-*.log" -ErrorAction SilentlyContinue)) {
    $hits = @(Select-String -Path $f.FullName -Pattern '\[(Error|Fatal)|Exception' | Where-Object { $_.Line -notmatch 'RESULT' -and $_.Line -match '(?i)fatty' -and $_.Line -notmatch 'FattyAutoTest' })
    $nErr += $hits.Count
    $hits | Select-Object -First 5 | ForEach-Object { "    $($f.Directory.Name)\$($f.Name): $($_.Line)" }
}
Get-Content $Res -Encoding utf8
$phaseSummary | ForEach-Object { Write-Output "phases: $_" }
$v =if ($nFail -gt 0 -or $nErr -gt 0) { "FAIL" } elseif ($why) { "NOT ASSESSED" } else { "PASS" }
Write-Output ""
Write-Output "==== VERDICT: $v  ($nPass pass, $nFail fail of $($nPass + $nFail) checks; $nErr Fatty error lines across the client and server logs)"
if ($why) { Write-Output "     not assessed because: $why" }
Write-Output "all output: $W"
Add-Content $Res "VERDICT: $v" -Encoding utf8
if (-not $Keep) { Remove-Item "$W\client-saves" -Recurse -Force -ErrorAction SilentlyContinue }
exit $(switch ($v) { "PASS" { 0 } "FAIL" { 1 } default { 4 } })
