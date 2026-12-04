# gate-run.ps1: Fatty's release-gate chain as ONE heavy job (build, fold, driver, in-game test), so the shared heavy queue is
# taken once instead of four times. Run it through the RAM gate:
#     & "$env:USERPROFILE\valheim-testbed\heavy.ps1" 6G fatty-gate powershell -NoProfile -ExecutionPolicy Bypass -File tools\fatty-autotest\gate-run.ps1
# Stops at the first failing step. The test runs on the PACKED zip (mod-release: test the build you ship).
# -ForceFold rebuilds a zip that already exists: only for a version that was NEVER uploaded.
param([switch]$ForceFold)
$ErrorActionPreference = "Stop"
$Mod = (Resolve-Path "$PSScriptRoot\..\..").Path
Set-Location $Mod
$Version = ([xml](Get-Content "$Mod\Fatty.csproj" -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$Zip = "$Mod\HexiumDist\Fatty-v$Version.zip"

function Step($name, [scriptblock]$body) {
    Write-Output "==== GATE STEP: $name"
    & $body
    if ($LASTEXITCODE -ne 0) { Write-Output "==== GATE STOPPED: $name failed (exit $LASTEXITCODE)"; exit $LASTEXITCODE }
}

Step "build Fatty $Version (Release)" { dotnet build "$Mod\Fatty.csproj" -c Release --nologo -v minimal }
Step "fold" { if ($ForceFold) { python "$Mod\fold-package.py" --force } else { python "$Mod\fold-package.py" } }
Step "build the test driver against the built DLL" { dotnet build "$Mod\tools\fatty-autotest\FattyAutoTest.csproj" -c Release --nologo -v minimal }
Write-Output "packed DLL md5: $((Get-FileHash "$Mod\HexiumDist\plugins\Fatty.dll" -Algorithm MD5).Hash), bin DLL md5: $((Get-FileHash "$Mod\bin\Release\net48\Fatty.dll" -Algorithm MD5).Hash)"
Step "in-game test on $Zip" { powershell -NoProfile -ExecutionPolicy Bypass -File "$Mod\tools\fatty-autotest\run-autotest.ps1" -Zip $Zip }
Write-Output "==== GATE CHAIN DONE"
