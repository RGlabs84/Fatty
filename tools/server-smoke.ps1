# server-smoke.ps1 [-Wait SEC] [-Dll PATH] : headless dedicated-server smoke for Fatty on WINDOWS (9L checks included).
# Written 2026-12-13 for Fatty 1.4.1 (Order of Ops v1 step 6; Fatty had no server smoke before). Copied from Njord's
# tools/server-smoke.ps1 (itself AwayFromHome's, DvergrAllies', BlightedHeart's); Fatty's log lines swapped in.
#
# ALWAYS through the machine's gate:
#   powershell -NoProfile -ExecutionPolicy Bypass -File $env:USERPROFILE\valheim-testbed\heavy.ps1 6G fatty-server powershell -NoProfile -ExecutionPolicy Bypass -File tools\server-smoke.ps1
#
# Boots a private copy of the dedicated server (%USERPROFILE%\valheim-testbed\autotest-fatty-smoke\server-game) with BepInEx
# 5.4.2360 + Fatty (the STAGED HexiumDist\plugins\Fatty.dll by default: the DLL that ships), a fresh world, waits for it,
# lets zones settle 30 s, and stops it (a hidden Windows server cannot be sent Ctrl+C: it is killed; no shutdown save check).
# What it shows: Fatty loads headless with its version, Harmony patches all apply (no "Feature Lost", no error naming Fatty,
# which includes the feast-export RPC registration's own Feature Lost line), and 9L on a server: 10 built-in languages + a
# Swedish override (one real key, one unknown) = 11, a broken French file skipped with a warning, the English template written.
# What it does NOT show: a client joining, the ServerSync handshake with a client, the feast-export pull (needs a player).
# The registry (HKCU\Software\IronGate) is exported before and put back after.
# Exit 0 PASS, 1 FAIL, 4 NOT ASSESSED, 2/3 could not run.
param([int]$Wait = 300, [string]$Dll = "")
$ErrorActionPreference = 'Stop'
$Mod = (Resolve-Path "$PSScriptRoot\..").Path
$LT = (Resolve-Path "$Mod\..\libs-Tools").Path
$Steam = 'C:\Program Files (x86)\Steam\steamapps\common\Valheim dedicated server'
$Base = "$env:USERPROFILE\valheim-testbed\autotest-fatty-smoke"
$Game = "$Base\server-game"
$Pack = "$Base\pack\BepInExPack_Valheim"
if (-not $Dll) { $Dll = "$Mod\HexiumDist\plugins\Fatty.dll" }
$Pdb = [IO.Path]::ChangeExtension($Dll, '.pdb')
$Out = "$Base\server-" + (Get-Date -Format 'yyyyMMdd-HHmmss')
$Version = (Select-String "$Mod\Plugin.cs" -Pattern 'PluginVersion = "([^"]+)"').Matches[0].Groups[1].Value
# the English source's keys (Translations/English/fatty.json, one "fatty_..." key per line)
$Tokens = ([regex]::Matches((Get-Content "$Mod\Translations\English\fatty.json" -Raw -Encoding utf8), '(?m)^\s*"fatty_\w+"\s*:')).Count

foreach ($f in @($Dll, "$LT\denikson-BepInExPack_Valheim-5.4.2360.zip", "$Steam\valheim_server.exe")) { if (-not (Test-Path $f)) { Write-Output "smoke: missing $f"; exit 2 } }
$newer = @(Get-ChildItem $Mod -Include *.cs, *.json -Recurse -File | Where-Object { $_.FullName -notmatch '\\(bin|obj|tools|IconReview|HexiumDist|screenshots|evidence)\\' -and $_.LastWriteTime -gt (Get-Item $Dll).LastWriteTime })
if ($newer.Count) { Write-Output "smoke: $($newer[0].Name) is newer than the DLL - rebuild and stage first"; exit 2 }
if (@(Get-Process valheim_server -ErrorAction SilentlyContinue).Count -gt 0) { Write-Output 'smoke: a valheim_server is already running: not starting'; exit 3 }

New-Item -ItemType Directory -Force $Out, "$Out\saves" | Out-Null
robocopy $Steam $Game /MIR /XD BepInEx /XF winhttp.dll doorstop_config.ini /R:2 /W:5 /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { Write-Output "smoke: copying the server failed (robocopy $LASTEXITCODE)"; exit 2 }
if (-not (Test-Path $Pack)) { Expand-Archive "$LT\denikson-BepInExPack_Valheim-5.4.2360.zip" (Split-Path $Pack) -Force }
Copy-Item "$Pack\winhttp.dll", "$Pack\doorstop_config.ini" $Game -Force

$Prof = "$Out\profile"
$tr = "$Prof\BepInEx\config\Fatty\Translations"
foreach ($d in 'BepInEx\plugins\Wubarrk-Fatty', 'BepInEx\patchers', 'BepInEx\config') { New-Item -ItemType Directory -Force "$Prof\$d" | Out-Null }
New-Item -ItemType Directory -Force "$tr\Swedish", "$tr\French" | Out-Null
Copy-Item "$Pack\BepInEx\core" "$Prof\BepInEx\" -Recurse
Copy-Item "$Pack\BepInEx\config\BepInEx.cfg" "$Prof\BepInEx\config\"
Copy-Item $Dll "$Prof\BepInEx\plugins\Wubarrk-Fatty\"
if (Test-Path $Pdb) { Copy-Item $Pdb "$Prof\BepInEx\plugins\Wubarrk-Fatty\" }
$utf8 = New-Object System.Text.UTF8Encoding($false)
[IO.File]::WriteAllText("$tr\Swedish\test.json", "{ `"fatty_ledger_stomach`": `"Magen`", `"fatty_not_a_key`": `"x`" }`n", $utf8)
[IO.File]::WriteAllText("$tr\French\broken.json", "{ `"fatty_ledger_stomach`": `"oops", $utf8)

$RegKey = 'HKCU\Software\IronGate'
cmd /c "reg export `"$RegKey`" `"$Out\registry-before.reg`" /y >nul 2>&1"
$used = @(Get-NetUDPEndpoint -ErrorAction SilentlyContinue | ForEach-Object LocalPort)
$Port = @(2660, 2662, 2664, 2666) | Where-Object { $used -notcontains $_ -and $used -notcontains ($_ + 1) } | Select-Object -First 1
if (-not $Port) { Write-Output 'smoke: ports 2660-2667 are all in use'; exit 3 }
"date $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss'); Fatty $Version sha256 $((Get-FileHash $Dll).Hash.ToLower()) ($Dll); port $Port" | Tee-Object "$Out\run-info.txt"

# a rig never returns while a game it started is alive (stop-game.ps1, from PeonsPeasants, 2026-12-13): the server is stopped in a finally,
# its exit waited for, and any Valheim left from THIS rig's own game folder killed and waited out. Nothing outside that folder is touched.
. (Join-Path $PSScriptRoot 'fatty-autotest\stop-game.ps1')
$leftAlive = -1
$env:SteamAppId = '892970'
try {
$p = Start-Process -FilePath "$Game\valheim_server.exe" -WorkingDirectory $Game -PassThru -WindowStyle Hidden -ArgumentList @(
  '--doorstop-enabled', 'true', '--doorstop-target-assembly', "`"$Prof\BepInEx\core\BepInEx.Preloader.dll`"",
  '-nographics', '-batchmode', '-name', 'FattySmoke', '-port', "$Port", '-world', 'FattyDedi', '-password', 'ftsmoke1234',
  '-public', '0', '-savedir', "`"$Out\saves`"", '-logFile', "`"$Out\console.log`"")
Write-Output "smoke: server pid $($p.Id), port $Port, waiting up to ${Wait}s"
$ready = $false; $t0 = Get-Date
while (-not $p.HasExited -and ((Get-Date) - $t0).TotalSeconds -lt $Wait) {
  Start-Sleep -Seconds 5
  if (Select-String -Path "$Out\console.log" -Pattern 'Game server connected|Done generating locations|Opened Steam server' -Quiet -ErrorAction SilentlyContinue) {
    $ready = $true; Write-Output "smoke: server up after ~$([int]((Get-Date) - $t0).TotalSeconds) s; letting zones settle 30 s"; Start-Sleep -Seconds 30; break
  }
}
}
finally {
  $exitedEarly = $p -and $p.HasExited
  $leftAlive = Stop-RigGame $p $Game
  Write-Output "smoke: the server is stopped; Valheim processes from $Game still alive: $leftAlive"
}
Remove-Item Env:\SteamAppId -ErrorAction SilentlyContinue
cmd /c "reg export `"$RegKey`" `"$Out\registry-after.reg`" /y >nul 2>&1"
$regDiff = @(Compare-Object (Get-Content "$Out\registry-before.reg") (Get-Content "$Out\registry-after.reg") | ForEach-Object { $_.InputObject })
$regKeys = @($regDiff | Where-Object { $_ -match '^"' } | ForEach-Object { ($_ -split '=')[0].Trim('"') } | Sort-Object -Unique)
$regForeign = @($regKeys | Where-Object { $_ -notmatch '^(unity\.player_session|unity_connect\.)' })
if ($regDiff.Count -gt 0) { cmd /c "reg delete `"$RegKey`" /f >nul 2>&1"; cmd /c "reg import `"$Out\registry-before.reg`" >nul 2>&1" }
cmd /c "reg export `"$RegKey`" `"$Out\registry-restored.reg`" /y >nul 2>&1"
$regRestored = -not (Compare-Object (Get-Content "$Out\registry-before.reg") (Get-Content "$Out\registry-restored.reg"))

$log = "$Prof\BepInEx\LogOutput.log"
$L = if (Test-Path $log) { @(Get-Content $log -Encoding utf8) } else { @() }
$FL = @($L | Where-Object { $_ -match '^\[\w+\s*:\s*Fatty\]' })
Write-Output '==== Fatty lines (BepInEx log, first 15)'
$FL | Select-Object -First 15
$allErrs = @($L | Where-Object { $_ -match '\[(Error|Fatal)|Exception|NullReference|Feature Lost' })
$errs = @($allErrs | Where-Object { $_ -match 'Fatty' })
Write-Output "==== $($allErrs.Count) error / exception line(s), $($errs.Count) naming Fatty"
$allErrs | Group-Object | ForEach-Object { "  $($_.Count)x $($_.Name)" } | Select-Object -First 30

$nMod = @($L | Where-Object { $_ -match "Loading \[Fatty $([regex]::Escape($Version))\]" }).Count
$loaded = @($FL | Where-Object { $_ -match "Fatty v$([regex]::Escape($Version)) loaded successfully" }).Count -eq 1
$lost = @($L | Where-Object { $_ -match 'Feature Lost' }).Count
$locLine = @($FL | Where-Object { $_ -match 'Localization: ' }) | Select-Object -First 1
$svOk = @($L | Where-Object { $_ -match 'Translation override loaded: Swedish/test\.json' }).Count -eq 1
$unkOk = @($L | Where-Object { $_ -match 'Swedish.test\.json: 1 unknown key\(s\) ignored' -and $_ -match '\[Warning' }).Count -eq 1
$brokenWarn = @($L | Where-Object { $_ -match 'French.broken\.json skipped' -and $_ -match '\[Warning' }).Count -eq 1
$locOk = $locLine -match 'Localization: 11 languages' -and $locLine -match 'Swedish 1' -and $locLine -match "of $Tokens tokens"
$tmpl = Test-Path "$tr\TEMPLATE-English.json"
# D7.2 (1.4.1): with Enable Feast Export at its default (off) nothing is collected and no file exists.
$exportOff = -not (Test-Path "$Prof\BepInEx\config\Fatty\BarrkBOT_feasts.json") -and -not (Test-Path "$Prof\BepInEx\config\Fatty\feasts")
$exportLine = @($FL | Where-Object { $_ -match 'feast export ON' }).Count

$why = ''
if (-not (Test-Path $log)) { $why = 'no BepInEx log: BepInEx never started' }
elseif ($exitedEarly) { $why = 'the server exited by itself before it was stopped' }
elseif (-not $ready) { $why = "the world never came up within ${Wait}s" }
elseif ($nMod -eq 0) { $why = "no 'Loading [Fatty $Version]' line" }
$checks = @(
  @("Fatty $Version loaded on a dedicated server (BepInEx 'Loading' line, and Fatty's own 'loaded successfully' line: $loaded)", ($nMod -eq 1 -and $loaded)),
  @("no 'Feature Lost' line (a Harmony patch or the feast-export RPC registration failing): $lost", ($lost -eq 0)),
  @("9L: 11 languages (10 built in + the Swedish override) of $Tokens tokens: $locLine", [bool]$locOk),
  @('9L: Swedish override loaded', $svOk),
  @('9L: its unknown key ignored with a warning', $unkOk),
  @('9L: broken French file skipped with a warning', $brokenWarn),
  @('9L: TEMPLATE-English.json written beside the overrides', $tmpl),
  @("D7.2: feast export off by default: no BarrkBOT_feasts.json, no feasts folder, no 'feast export ON' line ($exportLine)", ($exportOff -and $exportLine -eq 0)),
  @("0 error / exception lines naming Fatty ($($errs.Count); $($allErrs.Count - $errs.Count) other)", ($errs.Count -eq 0)),
  @("registry $RegKey exactly as before ($(if ($regKeys.Count) { "the run wrote $($regKeys -join ', '); put back" } else { 'untouched' }))", $regRestored),
  @("no Valheim process from this rig's own game folder is left running when the smoke ends ($leftAlive left)", ($leftAlive -eq 0)),
  @("registry: no player setting written ($(if ($regForeign.Count) { $regForeign -join ', ' } else { 'only Unity session bookkeeping' }))", ($regForeign.Count -eq 0))
)
$nf = 0
foreach ($c in $checks) { if (-not $c[1]) { $nf++ }; Write-Output ("{0}  {1}" -f $(if ($c[1]) { 'PASS' } else { 'FAIL' }), $c[0]) }
$v = if ($why) { 'NOT ASSESSED' } elseif ($nf -gt 0) { 'FAIL' } else { 'PASS' }
if ($nf -gt 0) { $v = 'FAIL' }
Write-Output "==== VERDICT: $v  ($nf failed of $($checks.Count) checks; ready=$ready; DLL sha256 $((Get-FileHash $Dll).Hash.ToLower()))"
if ($why) { Write-Output "     not assessed because: $why" }
Write-Output '     note: no client joined (ServerSync handshake and the feast-export pull are not shown here); the shutdown save is not checked'
Write-Output "all output: $Out"
exit $(switch ($v) { 'PASS' { 0 } 'FAIL' { 1 } default { 4 } })
