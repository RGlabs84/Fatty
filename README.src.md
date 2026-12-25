<!-- README schema v4.1 -->
<!--
  SOURCE of the store README (README schema v4.1 since 1.4.1, libs-Tools/README-SCHEMA-v4.md). Edit THIS file, never
  HexiumDist/README.md: fold-package.py forges that page from this one with ../libs-Tools/readme-forge/forge_readme.py --schema 4.
  Numbers that live in code come from readme_gen.py ({{gen ...}}); every setting name goes through {{key ...}}, so a renamed
  setting stops the fold instead of leaving a stale page. ONE what's-new section (the current NEW IN); older notes live in
  HexiumDist/CHANGELOG.md only. Pictures: only {{shot screenshots/NN-what.ext | alt | caption}}, each recorded in
  screenshots/shots.json (taken by tools/fatty-autotest at 1920x1080 on the DLL that ships); the forge writes the address
  pinned to the release tag.
-->
# 🍖 Fatty

{{rune ᛟ | FATTY | STOP SURVIVING, START FEASTING | c9a227}}
{{badge VERSION | {{version}} | 8b1e1e}}
{{badge CLIENT-SIDE | SERVER OPTIONAL | 1f4e79}}

| 🍽️ **{{gen set_Food_Slots}} + {{gen set_Drink_Slots}}** | 🥞 **×{{gen set_Max_Food_Stacks}}** | ⏳ **×{{gen set_Food_Duration_Multiplier}}** | 🔒 **Synced** |
|:-:|:-:|:-:|:-:|
| food slots + a drink slot | the same food stacks | food lasts longer | every gameplay number, from the server |

> *The skald gave up counting the plates at forty. "He eats as if Fenrir were coming for the leftovers," muttered the jarl's wife. The Viking reached for a fifth bowl of stew, belched loudly enough to scatter the goats, and said that Fenrir would have to wait his turn like everybody else.*

### Eat. Keep every point of it. Get bigger forever.

Fatty rebuilds Valheim's food. Stats stop fading, the food bar grows to **{{gen set_Food_Slots}} food slots and a drink slot of its own**, and the same food stacks into one slot for more. Food lasts {{gen set_Food_Duration_Multiplier}} times as long, and stamina and eitr refill as fast as vanilla however big your bars get.

Then it rewards *how* you eat. The right mix of foods switches on a buff, whatever is in your drink slot picks a draught, a slot full of Tasty Mead gets you **Drunk**, and every meal counts toward permanent stats for the life of your character. Every buff has its own icon, every food mod's food is sorted for you, and **The Feast Ledger** shows exactly what is in your stomach, in your game's language.

{{shot screenshots/01-the-bigger-stomach.jpg | A Viking at night among standing stones, a food bar of stacked meals and the Balanced Diet icon | Two Cooked Meat stacked in one slot, a Raspberry in the next, and Balanced Diet switched on.}}

---

{{rune ᛞ | NEW IN {{version}} | ROOM FOR THE WHOLE CUISINE | 8b1e1e}}

**57 more Valheim Cuisine dishes and drinks have a food group.** Skause, sausages, porridges, skyr, barnacles and the great feasts used to make you fat and count for nothing else. They are sorted by the ingredients in Cuisine's own recipes now, so they work toward your milestones and your food buffs.

| You eat or drink | It counts as |
|---|---|
| skause, sausages, stews, skyr, the banquets | **Meat** |
| barnacles, fish fritters, Njörðr's Favorite, Smørrebrød | **Fish** |
| confiture, æbleskiver, krumkakes, honey porridge | **Sweet** |
| pottage, gruel, pickle soup, rye bread | **Produce** |
| the ceremonial horns, eggnog, gløgg, the mead keg | **a drink**, with a draught of its own |

Potions, cordials and ointments stay medicine: no group, and they work as before.

**A food you sort by hand stays where you put it.** An edit in `Fatty_FoodData.json` used to be undone at the next start for the Cuisine dishes on Fatty's own list. Your file wins now.

---

{{rune ᚾ | BEFORE YOU INSTALL | READ THIS | b8860b}}

| | If… | Then… |
|---|---|---|
| 🤝 | you play on a **server** | server and players update together — it only accepts the same version, and its gameplay settings replace yours. |
| ⏱️ | you run **blacks7ar's FoodDurationMultiplier** | Fatty uses that mod's food duration instead of its own. The two never multiply. |
| 🍖 | you want **vanilla food timers** | food lasts **{{gen set_Food_Duration_Multiplier}} times as long** out of the box — set {{key Food Duration Multiplier}} to 1. |
| 📁 | you **hand-edit** `Fatty_FoodData.json` | {{key Rebuild Food Data}} overwrites your edits. The old file is kept as `Fatty_FoodData.json.bak`. |
| 🌀 | screen blur makes you **queasy** | switch {{key Drunk Motion Blur}} off, or turn {{key Drunk Blur Strength}} down. |

---

{{rune ᛒ | I | THE BIGGER STOMACH | c9a227}}

**More slots, no decay, and the same food stacks.**

| | |
|---|---|
| 🛑 **No decay** | a food gives every point until its timer ends — no slow fade ({{key No Food Decay}}) |
| 🍽️ **{{gen set_Food_Slots}} food slots + {{gen set_Drink_Slots}} drink slot** | foods and a drink at once; food can't take the drink slot, and a drink can't push out food. Admins set both: {{key Food Slots}} (1 to 10) and {{key Drink Slots}} (0 to 4; 0 = drinks share the food slots and still give their draught) |
| 🥞 **Stacking** | eat the same food again and it stacks in its slot, up to {{key Max Food Stacks}} ({{gen set_Max_Food_Stacks}}) — each copy worth less: 100% · {{gen pct_Stack_2_Multiplier}} · {{gen pct_Stack_3_Multiplier}} · {{gen pct_Stack_4+_Multiplier}} |
| ⏳ **Longer meals** | food lasts {{gen set_Food_Duration_Multiplier}} times as long out of the box, no second mod needed |
| ⚡ **Regen keeps up** | stamina and eitr refill as fast as vanilla however big Fatty makes the bars — never slower ({{key Scale Regen With Pool}}, capped by {{key Max Regen Scale}}) |
| ✨ **Gold trim** | the food icons get a gold frame, and a **×N** badge shows each stack ({{key Use Segmented Stack Bar}} swaps it for a thin bar) |

<details>
<summary>📖 <b>Read the saga</b> — stacks, timers and the drink slot</summary>

**Only the newest copy in a stack counts down.** Older copies wait in reserve, frozen, until the active one runs out; then the next one takes over. A slot showing "×4, 75m" means *the one you just ate* empties in 75 minutes, and the three behind it are banked, not draining.

**The drink slot takes every drink**, including meads that only give a timed effect, like Frost Resistance or Tasty Mead. A mead holds the slot for its own effect's length or {{key Default Drink Duration}} ({{gen set_Default_Drink_Duration}} seconds), whichever is longer, so a health mead's draught doesn't vanish seconds after you drink it.

**Drinking is never blocked.** If the drink slot is busy, the mead works exactly as in vanilla — it just gives no Fatty draught, so you can never be locked out of a health mead mid-fight. **Nor can you drink more often than vanilla**: the cooldown between meads is untouched. Tasty Mead is the one exception, because its effect does nothing at all — see Drunk.

**Lowering the slots never takes food away.** An admin who sets {{key Food Slots}} lower blocks new foods until enough slots empty; what you have eaten stays.

</details>

---

{{rune ᚨ | II | THE FEAST LEDGER | c9a227}}

**Everything in your stomach, on one gilt page.**

| You | It |
|---|---|
| **Click the ▲ FEAST tab** or press **{{gen set_Breakdown_Panel_Hotkey}}** | closes the inventory and opens The Feast Ledger in the middle of the screen, with your own cursor |
| **Click a stack** — "Tasty Mead ×4" | opens it out: each item's time left, its place on the stacking ladder, and the health, stamina and eitr it gives right now |
| **Getting Fat** | your progress toward every permanent perk |
| **Lifetime Feast Log** | every food you've ever eaten on this character, and how many times |
| **Puke**, twice | empties every food and drink slot — the first click arms it, a second within a few seconds empties them, leave it and it disarms ({{key Allow Puke Button}}) |
| **Drag any empty part** · **the corner grip** | moves it · resizes it; it remembers both, and is never taller or wider than your screen |
| **Esc**, **Close**, or the inventory or map opening | closes it; Esc no longer pops the pause menu up as well |

{{shot screenshots/03-the-feast-ledger.jpg | The Feast Ledger window with the stomach, Getting Fat and the Lifetime Feast Log open | The Feast Ledger: your stomach, Getting Fat and the Lifetime Feast Log on one gilt page.}}

<details>
<summary>📖 <b>Read the saga</b> — the frame, the language, the tab and Puke</summary>

The Ledger sits in the same gilt frame as VikingOS's windows. Its text runs a couple of points larger than the theme's base size; {{key Feast Ledger Font Size Delta}} makes it bigger, smaller or plain. While it is open you stand still, and the mouse wheel scrolls the Ledger instead of zooming the camera.

**It speaks your game's language**: buff names and tooltips, messages and the whole Ledger follow it — English, German, French, Spanish, Brazilian Portuguese, Russian, Polish, Chinese (Simplified), Korean and Japanese. The nine besides English are machine translations no native speaker has checked yet. Fix a word yourself, no rebuild: copy `BepInEx/config/Fatty/Translations/TEMPLATE-English.json` into a folder named after the language (`.../Translations/German/`), keep the keys, change the words. Setting names stay English.

{{shot screenshots/04-the-ledger-in-german.jpg | The Feast Ledger drawn in German with the same stomach and sections | The same Ledger, with the game set to German.}}

The **▲ FEAST** tab and the Ledger can each be dragged anywhere and never leave the screen — a position saved on a monitor you no longer have is pulled back into view. The {{gen set_Breakdown_Panel_Hotkey}} key is rebindable with {{key Breakdown Panel Hotkey}}.

**Puke never takes back your history** and never strips a mead's own effect, so the cooldown between meads stays: what you ate stays eaten.

</details>

---

{{rune ᛜ | III | DIET SYNERGIES | c9a227}}

**Eat the right mix and a buff appears. Nothing to craft, nothing to click.**

| You're eating | You get |
|---|---|
| **1 Meat + 1 Produce** | 🟢 **Balanced Diet** — health and stamina regen ×{{gen set_Balanced_Diet_Regen_Multiplier}} |
| **3 Sweets + 1 Drink** | 🩷 **Sugar Rush** — movement speed ×{{gen set_Sugar_Rush_Speed_Multiplier}} |
| **2 Fish + 1 Produce** | 🔵 **Fisherman's Friend** — swimming for {{gen pct_Fisherman_Swim_Stamina_Reduction}} less stamina |
| **3 Meat + 1 Drink** | 🟤 **Lumberjack's Feast** — +{{gen set_Lumberjack_Carry_Weight_Bonus}} carry weight, and an axe that bites {{gen pct_Lumberjack_Woodcutting_Damage}} deeper into trees |

<details>
<summary>📖 <b>Read the saga</b> — countdowns and the ceiling</summary>

**Each buff's icon counts down to the moment your diet stops qualifying** — eat more of what is about to run out and the timer pushes back out. Banked copies of a food count in the order they will actually burn.

**One activation lasts {{gen set_Max_Effect_Duration}} minutes at most.** Every food-driven effect — the four synergies, the four draughts and Drunk — ends at {{key Max Effect Duration}} even if your diet still qualifies, and comes back only once its recipe stops being met and is met again. Set it to 0 for no ceiling. Getting Fat's perks are permanent and never touched by it.

</details>

---

{{rune ᛚ | IV | MEAD AND DRUNKENNESS | c9a227}}

**Your drink picks your draught. A slot full of Tasty Mead picks a fight.**

| In your drink slot | You get |
|---|---|
| **An eitr drink** | 🟣 **Arcane Draught** — eitr regen, Elemental and Blood Magic |
| **A meat drink** | 🔴 **Warrior's Draught** — Swords and Axes |
| **A sweet drink**, or a fruit one such as Barley Wine | 🟠 **Reveler's Draught** — stamina regen, Run and Jump |
| **A fish drink** | 🩵 **Seafarer's Draught** — Swim and Fishing, faster swimming |
| **A slot full of Tasty Mead** | 🍯 **Drunk** — you hit harder and barely stagger, your guard falls apart, and the world starts to smear |

<details>
<summary>📖 <b>Read the saga</b> — draughts, Drunk, and the blur</summary>

**The draught is chosen by what the drink does**, not guessed from its name: an eitr mead gives Arcane, a stamina mead Reveler's, a swimming mead Seafarer's. Every mead grants something, so your one drink slot is never wasted. Each draught also adds bonus max health ({{key Max Health Per Drink}}) that grows with the stacks you commit, and its icon counts down to the moment the slot runs dry.

**Drunk is a trade, not a freebie.** You deal more damage and are far harder to stagger, but your blocking skill craters and blocking burns much more stamina. Tasty Mead is the one drink you can knock back one after another, because its own effect does nothing. It takes a drink slot full of mead ({{key Drunk Stacks Required}}, never more than {{key Max Food Stacks}}).

**The room swims.** While you are Drunk the screen takes on heavy motion blur, fading in as you get drunk and out as you sober up. It works even with Motion Blur switched off in Valheim's graphics settings, and puts your own setting back afterwards.

</details>

---

{{rune ᛏ | V | GETTING FAT | c9a227}}

**Every meal counts, forever — and a varied diet counts most.**

| Eat a lot of… | Tiers 1 and 3 | Tier 2 |
|---|---|---|
| 🥩 **Meat** | carry weight | Swords and Axes skill |
| 🍬 **Sweet** | base stamina | stamina regen |
| 🔮 **Eitr** | max eitr | eitr regen |
| 🐟 **Fish** | swim speed | cheaper swimming |
| 🥕 **Produce** — vegetables and fruit | health, stamina and eitr regen | *(regen on every tier)* |
| 🍔 **Everything** — your Fatness | base max health | health regen |

<details>
<summary>📖 <b>Read the saga</b> — tiers, Fatness, and why nothing is ever lost</summary>

Fatty counts every food you eat, by category, for the life of your character. Cross a threshold and a small, permanent bonus matched to that food's flavour is yours. A category's tiers come at **{{gen set_Tier_1_Count}}, {{gen set_Tier_2_Count}} and {{gen set_Tier_3_Count}}** eaten; Fatness, everything you have ever eaten together, at **{{gen set_Fatness_Tier_1_Count}}, {{gen set_Fatness_Tier_2_Count}} and {{gen set_Fatness_Tier_3_Count}}**.

**Your progress lives on your character**, so it survives relogs and follows you between worlds. Turning {{key Enable Milestones}} off removes the bonuses but keeps the tally. When Fatty's sorting improves and a food moves to a better category, what you have already eaten of it moves too. And Puke never takes any of it back.

</details>

---

{{rune ᛇ | VI | ANY FOOD MOD | c9a227}}

**Every food in the game sorted — from any mod — with no list to keep up.**

| | |
|---|---|
| 🔎 **Automatic** | every food from the base game or any mod is scanned and given a category: Meat, Fish, Produce, Sweet, Eitr or Unknown |
| 🔮 **Mage food by its stats** | a food is Eitr when its eitr outweighs its health or its stamina |
| 🍲 **Valheim Cuisine** | pre-sorted from its own recipe ingredients, not guessed from names |
| 🫐 **Produce is vegetables and fruit** | raw berries are Produce; a berry *pie* is Sweet |
| 📁 **Your word is final** | anything filed wrong, you fix in `BepInEx/config/Fatty_FoodData.json`; Fatty rewrites it only for new foods, so your edits are kept |

---

{{rune ᚱ | VII | THE FEAST RECORDS | c9a227}}

**Who is the biggest glutton on the server? A Discord bot can tell you.**

| | |
|---|---|
| 📊 **One file on the server** | everyone's lifetime food counts, in `BepInEx/config/Fatty/BarrkBOT_feasts.json` |
| 🔒 **Off by default** | off means nothing is collected, nothing is sent, and no file exists ({{key Enable Feast Export}}) |
| 📜 **History counts** | a player's whole Lifetime Feast Log arrives the first time they play there |
| 🚪 **Logging off keeps your place** | records survive relogs and server restarts |

<details>
<summary>📖 <b>Read the saga</b> — what gets sent, and why the server asks</summary>

**For players:** nothing to install and nothing to switch on. What your game sends is exactly what your Lifetime Feast Log shows — food names and counts — to the server you are playing on, and only when that server asks. The server names the record from who sent it, never from anything in the message.

**For bot authors:** the file is written atomically with no byte-order mark; fields are added, never renamed; counts are absolute lifetime totals; `favourite_food` is `null` on a tie. {{key Feast Export Interval Seconds}} sets how often the file is written, {{key Feast Sync Interval Seconds}} how often each player is asked (a player who has just joined is asked at once).

</details>

---

{{rune ᚠ | THE TOOLBOX | QUICK START · KEYS · HOW-TO | 1b1b1b | 8b1e1e}}

**First ten minutes:** install with your mod manager → eat a Cooked Meat and a Carrot Soup and watch **Balanced Diet** appear → eat two more Cooked Meat and see **×3** on the slot → click the **▲ FEAST** tab and click the stack → drink a mead and meet its draught → open **Getting Fat**.

<details>
<summary>🔧 <b>Fix a food in the wrong category</b></summary>

**Let Fatty re-sort everything:** set {{key Rebuild Food Data}} to true and launch once. Fatty backs up `Fatty_FoodData.json` to `Fatty_FoodData.json.bak`, sorts every food from scratch, and switches the setting back off. Hand edits are overwritten — copy them back from the `.bak`.

**Or fix one food by hand:** open `BepInEx/config/Fatty_FoodData.json`, find the food by its prefab name, set its category to `Meat`, `Fish`, `Produce`, `Sweet`, `Eitr` or `Unknown`, and set `IsDrink`. Fatty respects it from the next launch. {{key Enable Debug Mode}} logs how each food was sorted.

</details>

---

{{rune ᚷ | MULTIPLAYER | YOUR STOMACH · THE SERVER'S RULES | 1f4e79}}

| Works with vanilla players and servers | Needs Fatty on the server | Needs Fatty on both ends |
|---|---|---|
| everything you eat — slots, stacking, synergies, draughts, Drunk, Getting Fat, The Feast Ledger, Puke | the server's gameplay settings replace yours and change live with no relog; {{key Lock Configuration}} keeps them admin-only | the feast records — the server asks, your game answers |

> ⚠️ **Versions must match.** A server running Fatty accepts only the same version. Update the server and its players together. Single player and vanilla servers do not care.

---

{{rune ᛗ | COMPATIBILITY | EATS WELL WITH OTHERS | 2e5e3a}}

| Mod | |
|---|---|
| **blacks7ar's FoodDurationMultiplier** | Fatty uses its duration instead of its own — never both multiplied together — and applies its Health, Stamina and Eitr Benefits sliders itself. |
| **Valheim Cuisine** | Recognised: its meats, fish, sweets and drinks are pre-sorted from its own recipe ingredients. |
| **Any other food mod** | Scanned and sorted automatically. Anything filed wrong is one JSON edit away. |
| **VikingOS** | The Feast Ledger wears the same gilt frame as VikingOS's windows. |

---

{{rune ᛚ | SETTINGS | F1 IN GAME | b8860b}}

All safe to leave alone. **Configuration Manager** (`F1`) in game, or `BepInEx/config/wubarrk.fatty.cfg`.

<details>
<summary>🔒 <b>Server-synced</b> — set on the server, applied to everyone</summary>

{{gen settings_synced}}

</details>

<details>
<summary>🖥️ <b>Local to your game</b> — yours alone</summary>

{{gen settings_local}}

</details>

---

{{rune ᛟ | CREDITS | THANK YOU | 1b1b1b | c9a227}}

**Needs:** [BepInExPack Valheim](https://valheim.thunderstore.io/package/denikson/BepInExPack_Valheim/) · [JsonDotNET](https://valheim.thunderstore.io/package/ValheimModding/JsonDotNET/) — your mod manager installs both. ServerSync by blaxxun (MIT-0) is built in; there is nothing else to download. **Design input and testing** by Jaga.

> 🔗 Also by me: **VikingOS**, which rebuilds Valheim's interface; **TortalPortal**, a complete overhaul of Valheim's portal network; and **Mists of Avalor**, in open beta on [Hexium](https://valheim.hexium.gg/mods/Wubarrk/Mists_of_Avalor_BETA).

*Made by Wubarrk. Bug reports and abuse welcome on [Discord](https://discord.com/invite/GTTCnGS6Ym).* **License:** MIT — use, change and share it freely, commercially too; just keep the copyright notice. Full text in `LICENSE.md`.

<details>
<summary>ᛟ <b>The runes on this page</b></summary>

{{runes}}

</details>
