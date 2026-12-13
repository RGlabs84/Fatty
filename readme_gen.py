"""Generated blocks for README.src.md (called by libs-Tools/readme-forge/forge_readme.py). Fatty 1.4.1, 2026-12-13.

Copied in shape from Njord's readme_gen.py. Everything here is read from the code, so the store page shows what the DLL ships
with:
- settings_synced() / settings_local(): every setting, by section, with its default, parsed from Configuration/ConfigManager.cs;
- set_<Key_With_Underscores>: one setting's default as shown to a player ("Food_Slots" -> the default of "Food Slots");
- pct_<Key>: a fraction setting as a percentage (0.3 -> 30%).
A config section with no line in SECTION_WHAT stops the forge, so a new section can never reach the page undescribed.
"""
import os
import re

HERE = os.path.dirname(os.path.abspath(__file__))

# What each rune seals on this page (the rune legend's last column).
RUNE_SEALS = {
    "ᛟ": "the name, and the credits: the homestead, the table you come home to",
    "ᛞ": "what is new",
    "ᚾ": "what you need to know first",
    "ᛒ": "the bigger stomach: growth",
    "ᚨ": "the Feast Ledger: a message, what it tells you",
    "ᛜ": "diet synergies: the seed, what grows from the right mix",
    "ᛚ": "mead and drunkenness, and the settings: the flow you tune",
    "ᛏ": "Getting Fat: the steady climb",
    "ᛇ": "any food mod: what endures",
    "ᚱ": "the feast records: the road a message takes",
    "ᚠ": "the toolbox: wealth earned",
    "ᚷ": "multiplayer: give and take",
    "ᛗ": "other mods: the folk",
}

# One line per config section: what the section is for. The forge fails on a section missing here.
SECTION_WHAT = {
    "1 - General": "only admins change synced settings",
    "2 - Core": "decay, how many foods and drinks, stacking, the Puke button, and the one-time re-sort",
    "3 - Stacking": "what each extra copy in a stack is worth",
    "4 - Synergies": "the four diet buffs, how strong each is, and the ceiling on one activation (minutes)",
    "5 - Debug": "log how each food was sorted",
    "6 - Regen": "stamina and eitr refill keeps pace with bigger bars, up to a cap",
    "7 - Duration": "how long food lasts (1 = vanilla)",
    "8 - Milestones": "Getting Fat: the tiers per category and for Fatness, and what each tier gives",
    "9 - Drink Buffs": "the four draughts, the least time a drink holds the slot (seconds), and Drunk's trade",
    "10 - HUD Panels": "the F8 key, the Ledger's text size, the segmented stack bar, and where the Ledger and the tab sit (set by dragging)",
    "11 - Feast Export": "the server's feast records for a bot, and how often",
    "12 - Effects": "the Drunk blur",
}

LOCKING = {"Lock Configuration"}   # bound with config.Bind but synced: ServerSync's locking entry


def _read(rel):
    with open(os.path.join(HERE, rel), encoding="utf-8-sig") as fh:
        return fh.read()


def _args(src, start):
    """The comma-separated top-level arguments of the call whose '(' is at src[start]."""
    depth, i, cur, out, quote = 0, start, [], [], None
    while i < len(src):
        c = src[i]
        if quote:
            cur.append(c)
            if c == "\\":
                cur.append(src[i + 1]); i += 1
            elif c == quote:
                quote = None
        elif c in "\"'":
            quote = c; cur.append(c)
        elif c == "(":
            depth += 1
            if depth > 1:
                cur.append(c)
        elif c == ")":
            depth -= 1
            if depth == 0:
                out.append("".join(cur).strip()); return out
            cur.append(c)
        elif c == "," and depth == 1:
            out.append("".join(cur).strip()); cur = []
        else:
            cur.append(c)
        i += 1
    raise SystemExit("readme_gen: unbalanced call")


def _value(v):
    v = v.strip()
    if v.startswith('"'):
        return v[1:-1]
    m = re.fullmatch(r"new KeyboardShortcut\(\s*KeyCode\.(\w+)((?:\s*,\s*KeyCode\.\w+)*)\s*\)", v)
    if m:
        mods = re.findall(r"KeyCode\.(\w+)", m.group(2))
        return " + ".join(mods + [m.group(1)])
    v = re.sub(r"(?<=\d)f$", "", v)
    if re.fullmatch(r"-?\d+\.0+", v):
        v = v.split(".")[0]
    if re.fullmatch(r"-?\d+\.\d*?0+", v):
        v = v.rstrip("0")
    return v


def entries():
    """[(section, key, default, synced)] for every setting, in code order."""
    out = []
    src = _read("Configuration/ConfigManager.cs")
    for m in re.finditer(r"\b(BindSynced|BindLocalRanged|BindLocal|config\.Bind)\s*\(", src):
        a = _args(src, m.end() - 1)
        if m.group(1) == "config.Bind":
            if len(a) < 3 or not a[0].startswith('"'):
                continue
            sec, key, d = _value(a[0]), _value(a[1]), _value(a[2])
            out.append((sec, key, d, key in LOCKING))
        else:
            if len(a) < 4 or not a[1].startswith('"'):
                continue   # the helper's own declaration
            out.append((_value(a[1]), _value(a[2]), _value(a[3]), m.group(1) == "BindSynced"))
    if len(out) < 70:
        raise SystemExit(f"readme_gen: read only {len(out)} settings from the code")
    return out


def _default(d):
    if d in ("true", "false"):
        return "on" if d == "true" else "off"
    return d if d else "empty"


def _sections(synced):
    rows, order = {}, []
    for sec, key, d, s in entries():
        if s != synced:
            continue
        if sec not in rows:
            rows[sec] = []; order.append(sec)
        rows[sec].append(f"`{key}` ({_default(d)})")
    missing = [s for s in order if s not in SECTION_WHAT]
    if missing:
        raise SystemExit(f"readme_gen: no SECTION_WHAT line for {missing}")
    return order, rows


def _table(synced):
    order, rows = _sections(synced)
    lines = ["| Section | Settings (default) | What they do |", "|---|---|---|"]
    for sec in order:
        lines.append(f"| {sec.replace(' - ', ' – ')} | {' · '.join(rows[sec])} | {SECTION_WHAT[sec]} |")
    return "\n".join(lines)


def settings_synced(forge):
    return _table(True)


def settings_local(forge):
    return _table(False)


def _setting(key):
    for sec, k, d, s in entries():
        if k == key:
            return d
    raise SystemExit(f"readme_gen: no setting {key}")


def __getattr__(name):   # PEP 562: set_<Key> and pct_<Key> resolve to a function of the forge ("_" stands for a space)
    if name.startswith("set_"):
        key = name[4:].replace("_", " ")
        return lambda forge: _default(_setting(key))
    if name.startswith("pct_"):
        key = name[4:].replace("_", " ")
        return lambda forge: f"{round(float(_setting(key)) * 100)}%"
    raise AttributeError(name)
