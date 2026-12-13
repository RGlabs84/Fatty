"""make_shots.py <client run folder> : the README's screenshots from one client autotest run (Fatty 1.4.1, 2026-12-13).

README schema v4.1, sections 2, 5 and 6 (libs-Tools/README-SCHEMA-v4.md). Takes the rig's 1920x1080 frames from
<run>/img/, scales each to 960x540 (never up), saves it as JPEG with NO metadata into screenshots/NN-what.jpg, and writes
screenshots/shots.json's "shots" from the run itself: the staged DLL's hash (the run's dll.sha256), the mod version, the
game version, the date and the rig. Then `forge_readme.py --shots-hash` fills each sha256.

The frame attestation ("overlay/names/paths: none") is a person's word, not this script's: it is written only with --attest,
which is given after looking at every picture (readme-forge skill: "never attest a frame you have not looked at").

    python tools/make_shots.py %USERPROFILE%/valheim-testbed/autotest-fatty/runs/<stamp> [--attest]
Exit 0 written, 1 refused (every reason printed).
"""
import json
import pathlib
import re
import subprocess
import sys

from PIL import Image

ROOT = pathlib.Path(__file__).resolve().parent.parent
LIBS = ROOT.parent / "libs-Tools"
GAME_VERSION = "1.0.32"   # libs-Tools/CURRENT-GAME-VERSION.md; stale at the next game update
RIG = "tools/fatty-autotest/run-autotest.ps1"

# file on the page <- frame from the rig, kind, covers, what is in it, the page's words beside it (feature shots only)
# 05-drunk was dropped by the owner on the review page (2026-12-13, Change, note "drop").
SHOTS = [
    ("01-the-bigger-stomach.jpg", "F-hud-buffs.png", "hero", "hero",
     "the food bar with two Cooked Meat stacked in one slot, a Raspberry in the next, and the Balanced Diet icon at night", "the food bar grows to"),
    ("02-tab-click-opens-the-ledger.jpg", "U-pill-clicked.png", "new-in", "tab-click",
     "The Feast Ledger open after one real mouse click on the FEAST tab, the inventory closed", None),
    ("03-the-feast-ledger.jpg", "U-ledger-window.png", "window", "feast-ledger",
     "The Feast Ledger window centred, with the stomach, Getting Fat and the Lifetime Feast Log open", None),
    ("04-the-ledger-in-german.jpg", "L-German-ledger.png", "feature", "ledger-german",
     "the same Feast Ledger drawn in German after the game language was switched", "It speaks your game's language"),
]


def main(argv):
    if not argv:
        print(__doc__); return 1
    run = pathlib.Path(argv[0])
    attest = "--attest" in argv
    errors = []
    manifest = json.loads((ROOT / "HexiumDist" / "manifest.json").read_text(encoding="utf-8-sig"))
    version = manifest["version_number"]
    staged = (ROOT / "HexiumDist" / "plugins" / "Fatty.dll")
    import hashlib
    staged_hash = hashlib.sha256(staged.read_bytes()).hexdigest()
    ran = (run / "dll.sha256").read_text(encoding="utf-8-sig").lower() if (run / "dll.sha256").exists() else ""
    if staged_hash not in ran:
        errors.append(f"the run did not test the staged DLL {staged_hash[:12]} (its dll.sha256 does not list it)")
    date = re.match(r"(\d{4})(\d{2})(\d{2})-", run.name)
    if not date:
        errors.append(f"cannot read the date from the run folder name {run.name}")
    for _, frame, *_ in SHOTS:
        if not (run / "img" / frame).exists():
            errors.append(f"the run has no img/{frame}")
    if errors:
        for e in errors: print("make_shots: REFUSED:", e)
        return 1

    out = ROOT / "screenshots"
    out.mkdir(exist_ok=True)
    record = json.loads((out / "shots.json").read_text(encoding="utf-8"))
    shots = []
    for name, frame, kind, covers, shows, claim in SHOTS:
        img = Image.open(run / "img" / frame).convert("RGB")
        w, h = img.size
        if w < 1920 or h < 1080:
            errors.append(f"{frame} is {w}x{h}, under the 1920x1080 floor"); continue
        img = img.resize((960, round(960 * h / w)), Image.LANCZOS)
        dest = out / name
        quality = 88
        while True:   # 350 KiB a file at most (v4 section 5)
            img.save(dest, "JPEG", quality=quality, optimize=True, progressive=False)   # PIL writes no EXIF unless given one
            if dest.stat().st_size <= 358_400 or quality <= 60: break
            quality -= 6
        entry = {"file": f"screenshots/{name}", "sha256": "", "kind": kind, "covers": covers, "shows": shows,
                 "mod_version": version, "game_version": GAME_VERSION,
                 "date": f"{date.group(1)}-{date.group(2)}-{date.group(3)}", "resolution": f"{w}x{h}",
                 "method": "autotest", "rig": RIG, "dll_sha256": staged_hash}
        if claim: entry["claim"] = claim
        if attest: entry["frame"] = {"overlay": "none", "names": "none", "paths": "none"}
        shots.append(entry)
        print(f"make_shots: {name} <- {frame} ({dest.stat().st_size} bytes, quality {quality})")
    if errors:
        for e in errors: print("make_shots: REFUSED:", e)
        return 1
    record["shots"] = shots
    (out / "shots.json").write_text(json.dumps(record, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    forge = LIBS / "readme-forge" / "forge_readme.py"
    return subprocess.call([sys.executable, "-X", "utf8", "-I", str(forge), "--shots-hash", str(out / "shots.json")])


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
