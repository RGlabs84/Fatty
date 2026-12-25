<!-- README schema v3 -->
<!-- README schema v3.1 -->
<!-- README schema v4 -->
<!-- README schema v4.1 -->
# 🍖 Fatty

![ᛟ FATTY · STOP SURVIVING, START FEASTING](https://img.shields.io/badge/FATTY-STOP_SURVIVING%2C_START_FEASTING-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMiAxM0w4IDZMNSAyTDIgNkw4IDEzIiBmaWxsPSJub25lIiBzdHJva2U9IiNlMWNiODgiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)
![VERSION · 1.4.2](https://img.shields.io/badge/VERSION-1.4.2-8b1e1e?style=for-the-badge&labelColor=1b1b1b)
![CLIENT-SIDE · SERVER OPTIONAL](https://img.shields.io/badge/CLIENT--SIDE-SERVER_OPTIONAL-1f4e79?style=for-the-badge&labelColor=1b1b1b)

| 🍽️ **4 + 1** | 🥞 **×4** | ⏳ **×2** | 🔒 **Synced** |
|:-:|:-:|:-:|:-:|
| food slots + a drink slot | the same food stacks | food lasts longer | every gameplay number, from the server |

> *The skald gave up counting the plates at forty. "He eats as if Fenrir were coming for the leftovers," muttered the jarl's wife. The Viking reached for a fifth bowl of stew, belched loudly enough to scatter the goats, and said that Fenrir would have to wait his turn like everybody else.*

### Eat. Keep every point of it. Get bigger forever.

Fatty rebuilds Valheim's food. Stats stop fading, the food bar grows to **4 food slots and a drink slot of its own**, and the same food stacks into one slot for more. Food lasts 2 times as long, and stamina and eitr refill as fast as vanilla however big your bars get.

Then it rewards *how* you eat. The right mix of foods switches on a buff, whatever is in your drink slot picks a draught, a slot full of Tasty Mead gets you **Drunk**, and every meal counts toward permanent stats for the life of your character. Every buff has its own icon, every food mod's food is sorted for you, and **The Feast Ledger** shows exactly what is in your stomach, in your game's language.

![A Viking at night among standing stones, a food bar of stacked meals and the Balanced Diet icon](https://raw.githubusercontent.com/RGlabs84/Fatty/v1.4.2/screenshots/01-the-bigger-stomach.jpg)

*Two Cooked Meat stacked in one slot, a Raspberry in the next, and Balanced Diet switched on.*

---

![ᛞ NEW IN 1.4.2 · ROOM FOR THE WHOLE CUISINE](https://img.shields.io/badge/NEW_IN_1.4.2-ROOM_FOR_THE_WHOLE_CUISINE-8b1e1e?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAyVjEyTDkgMlYxMkwxIDIiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2JmODM4MyIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)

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

![ᚾ BEFORE YOU INSTALL · READ THIS](https://img.shields.io/badge/BEFORE_YOU_INSTALL-READ_THIS-b8860b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxVjEzTTIgNUw4IDkiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2Q3YmM3OCIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)

| | If… | Then… |
|---|---|---|
| 🤝 | you play on a **server** | server and players update together — it only accepts the same version, and its gameplay settings replace yours. |
| ⏱️ | you run **blacks7ar's FoodDurationMultiplier** | Fatty uses that mod's food duration instead of its own. The two never multiply. |
| 🍖 | you want **vanilla food timers** | food lasts **2 times as long** out of the box — set `Food Duration Multiplier` to 1. |
| 📁 | you **hand-edit** `Fatty_FoodData.json` | `Rebuild Food Data` overwrites your edits. The old file is kept as `Fatty_FoodData.json.bak`. |
| 🌀 | screen blur makes you **queasy** | switch `Drunk Motion Blur` off, or turn `Drunk Blur Strength` down. |

---

![ᛒ I · THE BIGGER STOMACH](https://img.shields.io/badge/I-THE_BIGGER_STOMACH-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxVjEzTTMgMUw4IDRMMyA3TDggMTBMMyAxMyIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZTFjYjg4IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

**More slots, no decay, and the same food stacks.**

| | |
|---|---|
| 🛑 **No decay** | a food gives every point until its timer ends — no slow fade (`No Food Decay`) |
| 🍽️ **4 food slots + 1 drink slot** | foods and a drink at once; food can't take the drink slot, and a drink can't push out food. Admins set both: `Food Slots` (1 to 10) and `Drink Slots` (0 to 4; 0 = drinks share the food slots and still give their draught) |
| 🥞 **Stacking** | eat the same food again and it stacks in its slot, up to `Max Food Stacks` (4) — each copy worth less: 100% · 30% · 20% · 10% |
| ⏳ **Longer meals** | food lasts 2 times as long out of the box, no second mod needed |
| ⚡ **Regen keeps up** | stamina and eitr refill as fast as vanilla however big Fatty makes the bars — never slower (`Scale Regen With Pool`, capped by `Max Regen Scale`) |
| ✨ **Gold trim** | the food icons get a gold frame, and a **×N** badge shows each stack (`Use Segmented Stack Bar` swaps it for a thin bar) |

<details>
<summary>📖 <b>Read the saga</b> — stacks, timers and the drink slot</summary>

**Only the newest copy in a stack counts down.** Older copies wait in reserve, frozen, until the active one runs out; then the next one takes over. A slot showing "×4, 75m" means *the one you just ate* empties in 75 minutes, and the three behind it are banked, not draining.

**The drink slot takes every drink**, including meads that only give a timed effect, like Frost Resistance or Tasty Mead. A mead holds the slot for its own effect's length or `Default Drink Duration` (600 seconds), whichever is longer, so a health mead's draught doesn't vanish seconds after you drink it.

**Drinking is never blocked.** If the drink slot is busy, the mead works exactly as in vanilla — it just gives no Fatty draught, so you can never be locked out of a health mead mid-fight. **Nor can you drink more often than vanilla**: the cooldown between meads is untouched. Tasty Mead is the one exception, because its effect does nothing at all — see Drunk.

**Lowering the slots never takes food away.** An admin who sets `Food Slots` lower blocks new foods until enough slots empty; what you have eaten stays.

</details>

---

![ᚨ II · THE FEAST LEDGER](https://img.shields.io/badge/II-THE_FEAST_LEDGER-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTTMgMUw4IDVNMyA1TDggOSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZTFjYjg4IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

**Everything in your stomach, on one gilt page.**

| You | It |
|---|---|
| **Click the ▲ FEAST tab** or press **F8** | closes the inventory and opens The Feast Ledger in the middle of the screen, with your own cursor |
| **Click a stack** — "Tasty Mead ×4" | opens it out: each item's time left, its place on the stacking ladder, and the health, stamina and eitr it gives right now |
| **Getting Fat** | your progress toward every permanent perk |
| **Lifetime Feast Log** | every food you've ever eaten on this character, and how many times |
| **Puke**, twice | empties every food and drink slot — the first click arms it, a second within a few seconds empties them, leave it and it disarms (`Allow Puke Button`) |
| **Drag any empty part** · **the corner grip** | moves it · resizes it; it remembers both, and is never taller or wider than your screen |
| **Esc**, **Close**, or the inventory or map opening | closes it; Esc no longer pops the pause menu up as well |

![The Feast Ledger window with the stomach, Getting Fat and the Lifetime Feast Log open](https://raw.githubusercontent.com/RGlabs84/Fatty/v1.4.2/screenshots/03-the-feast-ledger.jpg)

*The Feast Ledger: your stomach, Getting Fat and the Lifetime Feast Log on one gilt page.*

<details>
<summary>📖 <b>Read the saga</b> — the frame, the language, the tab and Puke</summary>

The Ledger sits in the same gilt frame as VikingOS's windows. Its text runs a couple of points larger than the theme's base size; `Feast Ledger Font Size Delta` makes it bigger, smaller or plain. While it is open you stand still, and the mouse wheel scrolls the Ledger instead of zooming the camera.

**It speaks your game's language**: buff names and tooltips, messages and the whole Ledger follow it — English, German, French, Spanish, Brazilian Portuguese, Russian, Polish, Chinese (Simplified), Korean and Japanese. The nine besides English are machine translations no native speaker has checked yet. Fix a word yourself, no rebuild: copy `BepInEx/config/Fatty/Translations/TEMPLATE-English.json` into a folder named after the language (`.../Translations/German/`), keep the keys, change the words. Setting names stay English.

![The Feast Ledger drawn in German with the same stomach and sections](https://raw.githubusercontent.com/RGlabs84/Fatty/v1.4.2/screenshots/04-the-ledger-in-german.jpg)

*The same Ledger, with the game set to German.*

The **▲ FEAST** tab and the Ledger can each be dragged anywhere and never leave the screen — a position saved on a monitor you no longer have is pulled back into view. The F8 key is rebindable with `Breakdown Panel Hotkey`.

**Puke never takes back your history** and never strips a mead's own effect, so the cooldown between meads stays: what you ate stays eaten.

</details>

---

![ᛜ III · DIET SYNERGIES](https://img.shields.io/badge/III-DIET_SYNERGIES-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxTDkgN0w1IDEzTDEgN1oiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2UxY2I4OCIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)

**Eat the right mix and a buff appears. Nothing to craft, nothing to click.**

| You're eating | You get |
|---|---|
| **1 Meat + 1 Produce** | 🟢 **Balanced Diet** — health and stamina regen ×2 |
| **3 Sweets + 1 Drink** | 🩷 **Sugar Rush** — movement speed ×2 |
| **2 Fish + 1 Produce** | 🔵 **Fisherman's Friend** — swimming for 80% less stamina |
| **3 Meat + 1 Drink** | 🟤 **Lumberjack's Feast** — +175 carry weight, and an axe that bites 45% deeper into trees |

<details>
<summary>📖 <b>Read the saga</b> — countdowns and the ceiling</summary>

**Each buff's icon counts down to the moment your diet stops qualifying** — eat more of what is about to run out and the timer pushes back out. Banked copies of a food count in the order they will actually burn.

**One activation lasts 30 minutes at most.** Every food-driven effect — the four synergies, the four draughts and Drunk — ends at `Max Effect Duration` even if your diet still qualifies, and comes back only once its recipe stops being met and is met again. Set it to 0 for no ceiling. Getting Fat's perks are permanent and never touched by it.

</details>

---

![ᛚ IV · MEAD AND DRUNKENNESS](https://img.shields.io/badge/IV-MEAD_AND_DRUNKENNESS-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTDggNSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZTFjYjg4IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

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

**The draught is chosen by what the drink does**, not guessed from its name: an eitr mead gives Arcane, a stamina mead Reveler's, a swimming mead Seafarer's. Every mead grants something, so your one drink slot is never wasted. Each draught also adds bonus max health (`Max Health Per Drink`) that grows with the stacks you commit, and its icon counts down to the moment the slot runs dry.

**Drunk is a trade, not a freebie.** You deal more damage and are far harder to stagger, but your blocking skill craters and blocking burns much more stamina. Tasty Mead is the one drink you can knock back one after another, because its own effect does nothing. It takes a drink slot full of mead (`Drunk Stacks Required`, never more than `Max Food Stacks`).

**The room swims.** While you are Drunk the screen takes on heavy motion blur, fading in as you get drunk and out as you sober up. It works even with Motion Blur switched off in Valheim's graphics settings, and puts your own setting back afterwards.

</details>

---

![ᛏ V · GETTING FAT](https://img.shields.io/badge/V-GETTING_FAT-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxM1YxTTEgNUw1IDFMOSA1IiBmaWxsPSJub25lIiBzdHJva2U9IiNlMWNiODgiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)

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

Fatty counts every food you eat, by category, for the life of your character. Cross a threshold and a small, permanent bonus matched to that food's flavour is yours. A category's tiers come at **50, 200 and 500** eaten; Fatness, everything you have ever eaten together, at **150, 600 and 1500**.

**Your progress lives on your character**, so it survives relogs and follows you between worlds. Turning `Enable Milestones` off removes the bonuses but keeps the tally. When Fatty's sorting improves and a food moves to a better category, what you have already eaten of it moves too. And Puke never takes any of it back.

</details>

---

![ᛇ VI · ANY FOOD MOD](https://img.shields.io/badge/VI-ANY_FOOD_MOD-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxVjEzTTUgMUw4IDRNNSAxM0wyIDEwIiBmaWxsPSJub25lIiBzdHJva2U9IiNlMWNiODgiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)

**Every food in the game sorted — from any mod — with no list to keep up.**

| | |
|---|---|
| 🔎 **Automatic** | every food from the base game or any mod is scanned and given a category: Meat, Fish, Produce, Sweet, Eitr or Unknown |
| 🔮 **Mage food by its stats** | a food is Eitr when its eitr outweighs its health or its stamina |
| 🍲 **Valheim Cuisine** | pre-sorted from its own recipe ingredients, not guessed from names |
| 🫐 **Produce is vegetables and fruit** | raw berries are Produce; a berry *pie* is Sweet |
| 📁 **Your word is final** | anything filed wrong, you fix in `BepInEx/config/Fatty_FoodData.json`; Fatty rewrites it only for new foods, so your edits are kept |

---

![ᚱ VII · THE FEAST RECORDS](https://img.shields.io/badge/VII-THE_FEAST_RECORDS-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTDggNEwzIDdMOCAxMyIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZTFjYjg4IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

**Who is the biggest glutton on the server? A Discord bot can tell you.**

| | |
|---|---|
| 📊 **One file on the server** | everyone's lifetime food counts, in `BepInEx/config/Fatty/BarrkBOT_feasts.json` |
| 🔒 **Off by default** | off means nothing is collected, nothing is sent, and no file exists (`Enable Feast Export`) |
| 📜 **History counts** | a player's whole Lifetime Feast Log arrives the first time they play there |
| 🚪 **Logging off keeps your place** | records survive relogs and server restarts |

<details>
<summary>📖 <b>Read the saga</b> — what gets sent, and why the server asks</summary>

**For players:** nothing to install and nothing to switch on. What your game sends is exactly what your Lifetime Feast Log shows — food names and counts — to the server you are playing on, and only when that server asks. The server names the record from who sent it, never from anything in the message.

**For bot authors:** the file is written atomically with no byte-order mark; fields are added, never renamed; counts are absolute lifetime totals; `favourite_food` is `null` on a tie. `Feast Export Interval Seconds` sets how often the file is written, `Feast Sync Interval Seconds` how often each player is asked (a player who has just joined is asked at once).

</details>

---

![ᚠ THE TOOLBOX · QUICK START · KEYS · HOW-TO](https://img.shields.io/badge/THE_TOOLBOX-QUICK_START_%C2%B7_KEYS_%C2%B7_HOW--TO-1b1b1b?style=for-the-badge&labelColor=8b1e1e&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTTMgNUw4IDFNMyA5TDggNSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjODE4MTgxIiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

**First ten minutes:** install with your mod manager → eat a Cooked Meat and a Carrot Soup and watch **Balanced Diet** appear → eat two more Cooked Meat and see **×3** on the slot → click the **▲ FEAST** tab and click the stack → drink a mead and meet its draught → open **Getting Fat**.

<details>
<summary>🔧 <b>Fix a food in the wrong category</b></summary>

**Let Fatty re-sort everything:** set `Rebuild Food Data` to true and launch once. Fatty backs up `Fatty_FoodData.json` to `Fatty_FoodData.json.bak`, sorts every food from scratch, and switches the setting back off. Hand edits are overwritten — copy them back from the `.bak`.

**Or fix one food by hand:** open `BepInEx/config/Fatty_FoodData.json`, find the food by its prefab name, set its category to `Meat`, `Fish`, `Produce`, `Sweet`, `Eitr` or `Unknown`, and set `IsDrink`. Fatty respects it from the next launch. `Enable Debug Mode` logs how each food was sorted.

</details>

---

![ᚷ MULTIPLAYER · YOUR STOMACH · THE SERVER'S RULES](https://img.shields.io/badge/MULTIPLAYER-YOUR_STOMACH_%C2%B7_THE_SERVER%27S_RULES-1f4e79?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAxTDkgMTNNOSAxTDEgMTMiIGZpbGw9Im5vbmUiIHN0cm9rZT0iIzgzOWRiNSIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D)

| Works with vanilla players and servers | Needs Fatty on the server | Needs Fatty on both ends |
|---|---|---|
| everything you eat — slots, stacking, synergies, draughts, Drunk, Getting Fat, The Feast Ledger, Puke | the server's gameplay settings replace yours and change live with no relog; `Lock Configuration` keeps them admin-only | the feast records — the server asks, your game answers |

> ⚠️ **Versions must match.** A server running Fatty accepts only the same version. Update the server and its players together. Single player and vanilla servers do not care.

---

![ᛗ COMPATIBILITY · EATS WELL WITH OTHERS](https://img.shields.io/badge/COMPATIBILITY-EATS_WELL_WITH_OTHERS-2e5e3a?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAxM1YxTDkgN005IDEzVjFMMSA3IiBmaWxsPSJub25lIiBzdHJva2U9IiM4Y2E2OTIiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)

| Mod | |
|---|---|
| **blacks7ar's FoodDurationMultiplier** | Fatty uses its duration instead of its own — never both multiplied together — and applies its Health, Stamina and Eitr Benefits sliders itself. |
| **Valheim Cuisine** | Recognised: its meats, fish, sweets and drinks are pre-sorted from its own recipe ingredients. |
| **Any other food mod** | Scanned and sorted automatically. Anything filed wrong is one JSON edit away. |
| **VikingOS** | The Feast Ledger wears the same gilt frame as VikingOS's windows. |

---

![ᛚ SETTINGS · F1 IN GAME](https://img.shields.io/badge/SETTINGS-F1_IN_GAME-b8860b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTDggNSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZDdiYzc4IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B)

All safe to leave alone. **Configuration Manager** (`F1`) in game, or `BepInEx/config/wubarrk.fatty.cfg`.

<details>
<summary>🔒 <b>Server-synced</b> — set on the server, applied to everyone</summary>

| Section | Settings (default) | What they do |
|---|---|---|
| 1 – General | `Lock Configuration` (on) | only admins change synced settings |
| 2 – Core | `No Food Decay` (on) · `Max Food Stacks` (4) · `Food Slots` (4) · `Drink Slots` (1) · `Allow Puke Button` (on) | decay, how many foods and drinks, stacking, the Puke button, and the one-time re-sort |
| 3 – Stacking | `Stack 2 Multiplier` (0.3) · `Stack 3 Multiplier` (0.2) · `Stack 4+ Multiplier` (0.1) | what each extra copy in a stack is worth |
| 4 – Synergies | `Enable Synergies` (on) · `Max Effect Duration` (30) · `Balanced Diet Regen Multiplier` (2) · `Sugar Rush Speed Multiplier` (2) · `Fisherman Swim Stamina Reduction` (0.8) · `Lumberjack Carry Weight Bonus` (175) · `Lumberjack Woodcutting Damage` (0.45) | the four diet buffs, how strong each is, and the ceiling on one activation (minutes) |
| 6 – Regen | `Scale Regen With Pool` (on) · `Max Regen Scale` (2) | stamina and eitr refill keeps pace with bigger bars, up to a cap |
| 7 – Duration | `Food Duration Multiplier` (2) | how long food lasts (1 = vanilla) |
| 8 – Milestones | `Enable Milestones` (on) · `Tier 1 Count` (50) · `Tier 2 Count` (200) · `Tier 3 Count` (500) · `Fatness Tier 1 Count` (150) · `Fatness Tier 2 Count` (600) · `Fatness Tier 3 Count` (1500) · `Fatness Tier 1 Health` (5) · `Fatness Tier 2 Health Regen` (0.05) · `Fatness Tier 3 Health` (10) · `Fatness Health Cap` (50) · `Meat Tier 1 Carry Weight` (10) · `Meat Tier 2 Skill Bonus` (10) · `Meat Tier 3 Carry Weight` (20) · `Meat Carry Weight Cap` (40) · `Sweet Tier 1 Stamina` (5) · `Sweet Tier 2 Stamina Regen` (0.05) · `Sweet Tier 3 Stamina` (10) · `Sweet Stamina Cap` (20) · `Eitr Tier 1 Eitr` (5) · `Eitr Tier 2 Eitr Regen` (0.05) · `Eitr Tier 3 Eitr` (10) · `Eitr Eitr Cap` (20) · `Fish Tier 1 Swim Speed` (0.02) · `Fish Tier 2 Swim Stamina Reduction` (0.1) · `Fish Tier 3 Swim Speed` (0.06) · `Produce Tier 1 Regen Multiplier` (1.02) · `Produce Tier 2 Regen Multiplier` (1.04) · `Produce Tier 3 Regen Multiplier` (1.06) | Getting Fat: the tiers per category and for Fatness, and what each tier gives |
| 9 – Drink Buffs | `Enable Drink Buffs` (on) · `Skill Level Bonus` (15) · `Arcane Eitr Regen Multiplier` (1.5) · `Reveler Stamina Regen Multiplier` (1.5) · `Max Health Per Drink` (5) · `Default Drink Duration` (600) · `Enable Drunk` (on) · `Drunk Stacks Required` (6) · `Drunk Damage Bonus` (0.15) · `Drunk Stagger Resistance` (0.25) · `Drunk Blocking Penalty` (20) · `Drunk Block Stamina Penalty` (0.5) | the four draughts, the least time a drink holds the slot (seconds), and Drunk's trade |
| 11 – Feast Export | `Enable Feast Export` (off) · `Feast Export Interval Seconds` (60) · `Feast Sync Interval Seconds` (300) | the server's feast records for a bot, and how often |

</details>

<details>
<summary>🖥️ <b>Local to your game</b> — yours alone</summary>

| Section | Settings (default) | What they do |
|---|---|---|
| 2 – Core | `Rebuild Food Data` (off) | decay, how many foods and drinks, stacking, the Puke button, and the one-time re-sort |
| 5 – Debug | `Enable Debug Mode` (off) | log how each food was sorted |
| 10 – HUD Panels | `Feast Ledger X` (-1) · `Feast Ledger Y` (-1) · `Feast Ledger Width` (622) · `Feast Ledger Height` (700) · `Feast Pill X` (1) · `Feast Pill Y` (2) · `Use Segmented Stack Bar` (off) · `Breakdown Panel Hotkey` (F8) · `Feast Ledger Font Size Delta` (2) | the F8 key, the Ledger's text size, the segmented stack bar, and where the Ledger and the tab sit (set by dragging) |
| 12 – Effects | `Drunk Motion Blur` (on) · `Drunk Blur Strength` (0.6) | the Drunk blur |

</details>

---

![ᛟ CREDITS · THANK YOU](https://img.shields.io/badge/CREDITS-THANK_YOU-1b1b1b?style=for-the-badge&labelColor=c9a227&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMiAxM0w4IDZMNSAyTDIgNkw4IDEzIiBmaWxsPSJub25lIiBzdHJva2U9IiM4MTgxODEiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D)

**Needs:** [BepInExPack Valheim](https://valheim.thunderstore.io/package/denikson/BepInExPack_Valheim/) · [JsonDotNET](https://valheim.thunderstore.io/package/ValheimModding/JsonDotNET/) — your mod manager installs both. ServerSync by blaxxun (MIT-0) is built in; there is nothing else to download. **Design input and testing** by Jaga.

> 🔗 Also by me: **VikingOS**, which rebuilds Valheim's interface; **TortalPortal**, a complete overhaul of Valheim's portal network; and **Mists of Avalor**, in open beta on [Hexium](https://valheim.hexium.gg/mods/Wubarrk/Mists_of_Avalor_BETA).

*Made by Wubarrk. Bug reports and abuse welcome on [Discord](https://discord.com/invite/GTTCnGS6Ym).* **License:** MIT — use, change and share it freely, commercially too; just keep the copyright notice. Full text in `LICENSE.md`.

<details>
<summary>ᛟ <b>The runes on this page</b></summary>

| Rune | Means | Seals |
|---|---|---|
| ![ᛟ Othala](https://img.shields.io/badge/-OTHALA-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMiAxM0w4IDZMNSAyTDIgNkw4IDEzIiBmaWxsPSJub25lIiBzdHJva2U9IiNlMWNiODgiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) | the homestead, heritage | the name, and the credits: the homestead, the table you come home to |
| ![ᛞ Dagaz](https://img.shields.io/badge/-DAGAZ-8b1e1e?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAyVjEyTDkgMlYxMkwxIDIiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2JmODM4MyIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | dawn, a new day | what is new |
| ![ᚾ Nauthiz](https://img.shields.io/badge/-NAUTHIZ-b8860b?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxVjEzTTIgNUw4IDkiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2Q3YmM3OCIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | need, what must be | what you need to know first |
| ![ᛒ Berkano](https://img.shields.io/badge/-BERKANO-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxVjEzTTMgMUw4IDRMMyA3TDggMTBMMyAxMyIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZTFjYjg4IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | the birch, growth | the bigger stomach: growth |
| ![ᚨ Ansuz](https://img.shields.io/badge/-ANSUZ-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTTMgMUw4IDVNMyA1TDggOSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZTFjYjg4IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | Odin's word, a message | the Feast Ledger: a message, what it tells you |
| ![ᛜ Ingwaz](https://img.shields.io/badge/-INGWAZ-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxTDkgN0w1IDEzTDEgN1oiIGZpbGw9Im5vbmUiIHN0cm9rZT0iI2UxY2I4OCIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | the seed, a thing complete | diet synergies: the seed, what grows from the right mix |
| ![ᛚ Laguz](https://img.shields.io/badge/-LAGUZ-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTDggNSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZTFjYjg4IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | water, the flow | mead and drunkenness, and the settings: the flow you tune |
| ![ᛏ Tiwaz](https://img.shields.io/badge/-TIWAZ-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxM1YxTTEgNUw1IDFMOSA1IiBmaWxsPSJub25lIiBzdHJva2U9IiNlMWNiODgiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) | Tyr, law and justice | Getting Fat: the steady climb |
| ![ᛇ Eihwaz](https://img.shields.io/badge/-EIHWAZ-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNNSAxVjEzTTUgMUw4IDRNNSAxM0wyIDEwIiBmaWxsPSJub25lIiBzdHJva2U9IiNlMWNiODgiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) | the yew, endurance | any food mod: what endures |
| ![ᚱ Raidho](https://img.shields.io/badge/-RAIDHO-c9a227?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTDggNEwzIDdMOCAxMyIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZTFjYjg4IiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | the ride, the road | the feast records: the road a message takes |
| ![ᚠ Fehu](https://img.shields.io/badge/-FEHU-1b1b1b?style=for-the-badge&labelColor=8b1e1e&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMyAxM1YxTTMgNUw4IDFNMyA5TDggNSIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjODE4MTgxIiBzdHJva2Utd2lkdGg9IjIuNCIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIi8%2BPC9zdmc%2B) | cattle, wealth earned | the toolbox: wealth earned |
| ![ᚷ Gebo](https://img.shields.io/badge/-GEBO-1f4e79?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAxTDkgMTNNOSAxTDEgMTMiIGZpbGw9Im5vbmUiIHN0cm9rZT0iIzgzOWRiNSIgc3Ryb2tlLXdpZHRoPSIyLjQiIHN0cm9rZS1saW5lY2FwPSJyb3VuZCIgc3Ryb2tlLWxpbmVqb2luPSJyb3VuZCIvPjwvc3ZnPg%3D%3D) | the gift, give and take | multiplayer: give and take |
| ![ᛗ Mannaz](https://img.shields.io/badge/-MANNAZ-2e5e3a?style=for-the-badge&labelColor=1b1b1b&logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9Ii0xIC0xIDEyIDE2Ij48cGF0aCBkPSJNMSAxM1YxTDkgN005IDEzVjFMMSA3IiBmaWxsPSJub25lIiBzdHJva2U9IiM4Y2E2OTIiIHN0cm9rZS13aWR0aD0iMi40IiBzdHJva2UtbGluZWNhcD0icm91bmQiIHN0cm9rZS1saW5lam9pbj0icm91bmQiLz48L3N2Zz4%3D) | humankind, the folk | other mods: the folk |

</details>
