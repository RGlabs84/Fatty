# Fatty: design

Written 2026-12-13 for 1.4.1, from what the store README (`HexiumDist/README.md`) and the code promise today (hard rule 1:
Fatty had no design document, so the design check had nothing to check against). It states what Fatty does; it is not a
plan. Every numbered line is a claim that `DESIGN-CHECK.tsv` checks with the same ID (`D3.2` = section 3, second line).
When the README or the code changes what Fatty does, this file changes in the same commit.

## 1. The bigger stomach

1. With `No Food Decay` on (the default), a food gives every point of its stats until its timer ends; off restores vanilla's fade.
2. The food bar has `Food Slots` food slots (default 4, 1 to 10) and `Drink Slots` drink slots (default 1, 0 to 4).
3. Food cannot take a drink slot, and a drink cannot push out food. With `Drink Slots` 0, drinks share the food slots.
4. Eating the same food again stacks it in its slot, up to `Max Food Stacks` (default 4); copies are worth 100%, 30%, 20%, 10%.
5. Only the newest copy in a stack counts down; older copies wait, frozen, until it runs out.
6. Food lasts `Food Duration Multiplier` times as long (default 2.0); with blacks7ar's FoodDurationMultiplier installed, that mod's value is used instead and the two never multiply.
7. With `Scale Regen With Pool` on, stamina and eitr refill at least as fast as vanilla however big the bars get, capped at `Max Regen Scale`.
8. The food icons have a gold frame, and a ×N badge (or, with `Use Segmented Stack Bar`, a segmented bar) shows each stack.
9. Drinking is never blocked: with the drink slot busy, a mead works as in vanilla and gives no draught. The mead cooldown is untouched; Tasty Mead is the one exception.

## 2. The Feast Ledger

1. The ▲ FEAST tab, clicked, and F8 (rebindable, `Breakdown Panel Hotkey`) both open the Feast Ledger, also with the inventory open, and the inventory closes. (1.4.1: the click works again.)
2. Dragging the ▲ FEAST tab moves it and does not open the Ledger; its spot is remembered.
3. The Ledger opens centred until moved; it can be dragged by any empty part and resized by its corner grip, remembers both after a restart, and is never taller or wider than the screen.
4. A spot saved off the screen is pulled back on, for the Ledger and for the tab.
5. While the Ledger is open the player stands still and the mouse wheel scrolls the Ledger, not the camera.
6. Esc, the Close button, or the inventory or map opening closes it; Esc does not also open the pause menu.
7. Clicking a stack opens it out: each item's time left, its place on the stacking ladder, and what it gives now.
8. The Ledger shows Getting Fat progress and the Lifetime Feast Log (every food ever eaten on this character, and how often).
9. The Puke button (shown while there is something to bring up, and while `Allow Puke Button` is on) arms on the first click and empties every food and drink slot on the second; left alone it disarms.
10. Puke never removes a drink's vanilla status effect (the mead cooldown stays), and never refunds lifetime counts.
11. The Ledger wears the shared gilt frame (VikingOS's), and `Feast Ledger Font Size Delta` changes its text size.

## 3. Diet synergies

1. 1 Meat + 1 Produce switches on Balanced Diet (health and stamina regen).
2. 3 Sweets + 1 Drink switches on Sugar Rush (movement speed).
3. 2 Fish + 1 Produce switches on Fisherman's Friend (faster, cheaper swimming).
4. 3 Meat + 1 Drink switches on Lumberjack's Feast (carry weight and woodcutting damage).
5. Each synergy's icon counts down to the moment the diet stops qualifying.
6. One activation of any food-driven effect lasts at most `Max Effect Duration` minutes (default 30; 0 = no ceiling) and returns only after its recipe stops and is met again.

## 4. Mead and drunkenness

1. The drink in the drink slot picks a draught by what it does: eitr = Arcane, meat = Warrior's, sweet = Reveler's, fish = Seafarer's; every mead grants one.
2. A drink slot full of Tasty Mead (as many as `Max Food Stacks`) makes the player Drunk: more damage, far less stagger, much worse blocking.
3. While Drunk the screen takes heavy motion blur that fades in and out, even with the game's Motion Blur off, and the player's own setting comes back afterwards; `Drunk Motion Blur` turns it off.

## 5. Getting Fat

1. Every food eaten counts, by category, for the life of the character; tiers at 50, 200 and 500 (`Tier 1/2/3 Count`) give permanent bonuses matched to the category.
2. Fatness counts every food eaten (tiers 150, 600, 1,500) and raises base max health.
3. Progress lives on the character: it survives relogs, follows the character between worlds, and is never lost when foods are re-sorted.
4. Turning `Enable Milestones` off removes the bonuses but keeps the tally.

## 6. Any food mod

1. Every food from the base game or any mod is scanned and given a category (Meat, Fish, Produce, Sweet, Eitr, Unknown) and a drink flag.
2. Fatty writes `BepInEx/config/Fatty_FoodData.json` and rewrites it only for new foods, so hand edits are kept.
3. `Rebuild Food Data` re-sorts every food once, backs the old file up as `Fatty_FoodData.json.bak`, and switches itself off.

## 7. The feast records

1. With the server's `Enable Feast Export` on, the server writes every player's lifetime food counts to `BepInEx/config/Fatty/BarrkBOT_feasts.json`.
2. Off (the default) means nothing is collected, nothing is sent and no file exists.
3. The server asks each player for a snapshot; a player's game never sends on its own.
4. The server records a snapshot under the name and player id it resolved from the sender, never one the payload claims.
5. The file is written atomically and with no byte-order mark.
6. Records survive relogs and server restarts; a player's whole history arrives on the first sync.

## 8. Languages (9L)

1. Every word a player sees (buff names, tooltips, messages, the whole Ledger) follows the game language: English plus German, French, Spanish, Brazilian Portuguese, Russian, Polish, Chinese (Simplified), Korean and Japanese.
2. A player can fix a word or add a language with no rebuild, from `BepInEx/config/Fatty/Translations/<Language>/`, starting from `TEMPLATE-English.json`; a broken file is skipped with a warning, and a missing word stays English.

## 9. Multiplayer

1. A server running Fatty accepts only the same Fatty version (ServerSync's version handshake).
2. The server's gameplay settings replace every player's and change live with no relog; `Lock Configuration` keeps them admin-only.
3. Lowering `Food Slots` never takes away food already eaten.
4. Everything a player eats works with vanilla servers and players; only the feast records need Fatty on both ends.

## 10. Status-effect icons

1. All 19 Fatty status effects have an embedded painted icon, 128 px, see-through at the corners, with a mip chain.
