# Fatty 1.4.2: the gate record

The DLL that ships: **sha256 568c212543bcd5bd5ecee2fa2514cda39b53d6e296ac5daee1cba8f6137e8e81**, built 2026-12-25. It is the file that was tested, never rebuilt since.
The package: `Fatty-v1.4.2.zip`, sha256 c15a651c7bd222b38bd8de631221a2816a26f262bdbec16affd1f2cba701050b, entries stamped 2026-12-25 07:44:38.
What changed since 1.4.1: `Scanners/Integrations.cs` (57 more Valheim Cuisine foods on the built-in list) and `Configuration/CategoryManager.cs` (the player's own file wins over the built-in lists).
The sorting was approved by the owner on a review page, 12 of 13 cards; the 13th (Crunchy Seeker Skewer) has no verdict and stays without a group.

| Step | Result | Where it comes from |
|:--|:--|:--|
| 1 build, Release | PASS, 0 warnings, 0 errors | 2026-12-25 |
| 2 reference check, client and server | PASS on both, 5,943 references, 41 Harmony targets | 2026-12-25 |
| 2b offline checks | PASS: translations 0 failed of 4,807 checks | 2026-12-25 |
| 3 headless server: Fatty's own food scan with Valheim Cuisine 2.3.7, four starts (1.4.1, 1.4.2, 1.4.2 on 1.4.1's file with four hand edits, 1.4.1 on the same) | PASS, 9 of 9, 0 error lines in 4 starts: 57 of 57 foods as approved, 33 of 33 potions left alone, 468 of 468 other foods unmoved, hand edits kept | `food-test-568c2125.txt`, `tools/food-test/` |
| 4 client autotest, 4b windows and languages | NOT ASSESSED: no run with the real client; nothing that draws was changed and no text was added. The owner's word to release came after hearing that this run was missing | |
| 5 design check | NOT ASSESSED: not run again | |
| 5b server authority and sync | PASS: no RPC and no setting was added or changed; Fatty accepts only its own version, so server and players update together | the diff since v1.4.1 |
| 6 leftovers | PASS: no log line, test hook or TODO in the lines added | same |
| 7 credits | PASS: no new library or borrowed file | same |
| 7b manifest | PASS 5 of 5: 1.4.2 free on both stores, both dependencies current on both, link 200, icon 256 x 256, description re-read and still true | 2026-12-25 |
| 8 fold | PASS: 30 badges, store texts 3 of 3, PDB matches, the zip's DLL is the tested DLL. Pictures: 3 of 3 carried from 1.4.1 with the reason recorded (nothing that draws changed) | 2026-12-25 |
| 9 clean install by a mod manager, 10 an old character, 11 two players | NOT ASSESSED: no run with the real client. The old food file is covered by step 3 | |

**NOT ASSESSED, in plain words:** a player eating one of these dishes in the real game and seeing the group, the milestone or the draught.
