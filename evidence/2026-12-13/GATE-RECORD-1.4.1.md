# Fatty 1.4.1: the gate record (Order of Ops v1 steps 1-12, SSRG steps 9 and 10)

## THE RELEASE: the gate on DLL f9289be3 (the tooltip fix), 2026-12-13

Every step below ran on the staged DLL **sha256 f9289be3cae21a98f0429b01c0ac632233e585ee73c9ebfa69133963f3b76542**: Fatty 1.4.1
with the owner's tooltip ruling ("Amend; Fatty now too"), commit `5b53fb8`. Evidence: `evidence/2026-12-13/f9289be3/`.

| Step | Verdict line | Where it comes from |
|:--|:--|:--|
| 1 build, Release | PASS (exit 0), 0 Error(s) | chain-20261213-145648 |
| 2 reference check, client and dedicated server | PASS (exit 0), 5943 references and 41 Harmony targets each, RESULT: OK | chain-20261213-145648 |
| 3 offline translation checker | PASS (exit 0), 0 failed of 4807 checks | chain-20261213-145648 |
| 4 stage the DLL and PDB | PASS, DLL sha256 f9289be3...6542 | chain-20261213-145648 |
| 5 build the driver | PASS (exit 0), 0 Error(s) | chain-20261213-145648 (rebuilt since for the U14 flow fix, driver only) |
| 6 server smoke on the staged DLL | `VERDICT: PASS (0 failed of 12 checks; ready=True; DLL sha256 f9289be3...6542)` | chain-20261213-145648 |
| 7 joint test | not applicable: Fatty needs no second mod | chain-20261213-145648 |
| 8 client autotest, 1920 x 1080 | `VERDICT: PASS (102 pass, 0 fail, 0 skipped of 102 checks; 0 error lines)`, U13 and U14 PASS, the pointer unmoved at 1240,870 | run 20261213-155141, rerun alone (see below) |
| 9 two-player test | `VERDICT: PASS (39 pass, 0 fail of 39 checks)`, recomputed offline (see below); the run's own count of Fatty error lines across the client and server logs: 0 | run 20261213-160137 |
| 10 pictures | the owner's verdicts read back from the review page: 6 approve, 2 change of 8. The four approved pictures hold on this build: each carries `rebuilt_ok` (none shows a tooltip; commit `6518d71`) | `readme-shots-verdicts.jsonl` |
| 11 design check | `53 claims - 50 pass, 0 broken, 0 missing, 3 not assessed` (exit 0), citing runs 20261213-155141 and 20261213-160137 | gate job fatty-design-check; `step11-design-check.txt` |
| 12 fold, then the hash check | fold exit 0: forge 4 of 4 shots, shot build match 4 of 4, store texts 3 of 3. `PASS  step 12: the zip's DLL is the staged and tested DLL` | gate job fatty-fold; `RELEASE-FOLDS.tsv` |

- **Why steps 1-7 cite the chain and step 8 its own rerun:** the chain's step 8 (run 20261213-152138) failed 1 of 98 on U14. That was a
  fault in the new check, not the mod: closing the Ledger outright handed input back to the game, which re-centred the pointer
  (959,540, "unmoved False"). The fix was in the driver (commit `26900cf`); the mod DLL was not rebuilt (still f9289be3, file time
  15:01:13). On the lead's word, steps 1-7 were not run again and step 8 was rerun alone.
- **Why step 9's verdict is recomputed:** run 20261213-160137 printed `VERDICT: FAIL (38 pass, 1 fail of 39 checks; 0 Fatty error lines
  ...)`. Its one failing line was the new phase check misreading the dedicated server's one-row results file (fixed in commit
  `04315bc`). **Verdict recomputed offline by the corrected phase check from the run's own result files; the run was not repeated**
  (lead's ruling): `VERDICT: PASS (39 pass, 0 fail of 39 checks)`. The original `results.txt` is kept beside `results-recomputed.txt`.
  The check was shown able to fail: a copy with the server's one row removed gives `FAIL (37 pass, 1 fail of 38 checks)`, naming the
  server phase; a copy with phase C removed fails naming C.
- **Phases:** step 8: A 2, W 1, F 4, U 27, C 22, L 44. Step 9: server 1; sessions A 1, J 1 and then M 10, R 2, V 1.

### The package that ships (the zip that was tested; never refold it)

- `HexiumDist/Fatty-v1.4.1.zip`, 734110 bytes, sha256 **83293f696c132b0db1feef080d4c1b8f26bd82603cbe9abce70c2d23091645ed**.
- Every entry stamped 2026-12-13 17:01:22, local time. The DLL inside hashes to f9289be3cae21a98f0429b01c0ac632233e585ee73c9ebfa69133963f3b76542
  (`PASS  step 12: the zip's DLL is the staged and tested DLL`); the DLL was not rebuilt.
- Folded after one change the owner asked for (commit `7276ecf`): the manifest's `website_url` became `https://wubarrk.rossgilsonlabs.dev`.
- Retired: bb8eb16d8df3f4ca3cd1e9f81737cdf8bf1de43a62c48966984558289007eaec (f9289be3 with the old website link; steps 9 and 10
  passed on it too: runs clean-20261213-161743, seed-20261213-162707, old-20261213-163206), b8806f99...01f8e6 (on 37c44be8) and
  a2e4216b...a617e (the 1980 stamp).

### SSRG step 9 and step 10 on that zip (83293f69)

| Run | What | Verdict line |
|:--|:--|:--|
| clean-20261213-170125 | step 9: a fresh BepInEx and only what the zip unpacks to | `VERDICT: PASS (18 pass, 0 fail, 0 skipped of 18 checks; 0 error lines)`; phases A 2, W 1, I 7 |
| seed-20261213-170240 | step 10, first launch under the published 1.4.0 | `VERDICT: PASS (12 pass, 0 fail, 0 skipped of 12 checks; 0 error lines)`; phases A 2, W 1, S 1 |
| old-20261213-170345 | step 10, those saves loaded under 1.4.1 | `VERDICT: PASS (18 pass, 0 fail, 0 skipped of 18 checks; 0 error lines)`; phases A 2, W 1, O 7; BepInEx names 1.4.1 after the update (`log "Loading [Fatty 1.4.1]"`) |

These runs unzip with `Expand-Archive` and place with `Copy-Item`, which keep the zip's times: the manual-install and server-panel
case. Every run in this section (and step 8) also passed "no Valheim process from this rig's own game folder is left running (0 left)"
and "every phase this run planned wrote a result line". Evidence: `f9289be3/*zip83293f69*`.

### NOT ASSESSED

- D9.4, the vanilla-client half: it needs a second Steam account. The vanilla-server half passed in session 3.
- D2.7, clicking a stack row: there is no row hook to click.
- D4.3's look: the owner skipped it.
- The shot addresses: pinned to tag v1.4.1, checked by `--check-shots-live` only after the tag is pushed.
- The Hexium installer and r2modman: whether they keep the zip's entry times (Gale does not: it writes the time it extracted).

---

## HISTORY: the gate on DLL 37c44be8, 2026-12-13 (superseded by the tooltip fix; this build does not ship)

Written 2026-12-13. Every step below passed on the staged DLL
**sha256 37c44be8235420a2f4c53a897c3e7d1b2833c73af8ddf78b7379e8c7652c212e**. A result counts only for the DLL it ran on.

### The chain was not run again (the owner's word, 2026-12-13)

The last whole-chain run, `chain-20261213-100450`, ended with this closing line:
`==== CHAIN: FAIL at step 11 design check (11 of 12 steps reported; ...)`.

- **Why it failed:** that run's step 11 cited the two-player test's combined `results.txt`. In that file every line starts `[client-1] PASS`, so the design check could not read any line as a PASS, and refused S4.
- **The fix:** `gate-run.ps1` was fixed in commit e61dce6 to cite each session's own `results.txt` instead.
- **Step 11 again:** it was then run alone, as its own gate job, and passed (see the table).
- **No rerun:** the owner chose "Skip the extra run (Recommended)" in the lead's pop-up, so the chain was not run from step 1 again. Each step's pass therefore comes from the run named in the table.

### Order of Ops steps

| Step | Verdict line | Where it comes from |
|:--|:--|:--|
| 1 build, Release | PASS (exit 0), 0 Error(s) | chain-20261213-100450 |
| 2 reference check, client and dedicated server | PASS (exit 0), 5933 references and 41 Harmony targets each, RESULT: OK | chain-20261213-100450 |
| 3 offline translation checker | PASS (exit 0), 0 failed of 4807 checks | chain-20261213-100450; `offline-check-translations.txt` |
| 4 stage the DLL and PDB | PASS, DLL sha256 37c44be8...c212e | chain-20261213-100450 |
| 5 build the driver | PASS (exit 0), 0 Error(s) | chain-20261213-100450 (rebuilt since for the rig fixes, see below) |
| 6 server smoke on the staged DLL | `VERDICT: PASS (0 failed of 11 checks; ready=True; DLL sha256 37c44be8...c212e)` | run server-20261213-101223; `server-smoke-1.4.1.txt` |
| 7 joint test | not applicable: Fatty needs no second mod (BarrkBOT reads a file Fatty writes; it is not a mod) | chain-20261213-100450 |
| 8 client autotest, 1920 x 1080 | `VERDICT: PASS (98 pass, 0 fail, 0 skipped of 98 checks; 0 error lines)` | run 20261213-104803; `client-autotest-1.4.1-results.txt` |
| 9 two-player test | `VERDICT: PASS (34 pass, 0 fail of 34 checks; 0 Fatty error lines ...)` | run 20261213-111208; `two-player-1.4.1-*.txt` |
| 10 pictures | the owner's verdicts read back from the review page: 6 approve, 2 change of 8. 05-drunk was removed; the blur look was skipped ("Just skip that item") | `readme-shots-verdicts.jsonl` |
| 11 design check | `53 claims - 50 pass, 0 broken, 0 missing, 3 not assessed` (exit 0) | gate job fatty-design-check, 2026-12-13 14:17:51, on the saved evidence; `design-check-1.4.1.txt` |
| 12 fold, then the hash check | fold exit 0 (gate job fatty-fold, 13:40:34): forge 4 of 4 shots, store texts 3 of 3, PDB match. `PASS step 12: the zip's DLL is the staged and tested DLL` | `RELEASE-FOLDS.tsv` |

#### Phases of the cited runs

The phase audit asked on 2026-12-13 found no phase silently skipped:
- **Run 20261213-104803:** A 3, W 2, F 5, U 26, C 23, L 45 lines, plus 1 end line.
- **Run 20261213-111208:** the server wrote 1 line.
  - Each client session ran A 2 and J 2.
  - Then session 1 ran M 11, session 2 R 3 and session 3 V 2.

Since that audit, the driver's one `PhaseTable` holds every phase, including the install phases I, S and O. The runners FAIL, by name, any planned phase that wrote no result line (`phase-check.ps1`).

### The package tested then (zip b8806f99, retired: it does not ship)

- **Name and size:** `HexiumDist/Fatty-v1.4.1.zip`, 733,894 bytes.
- **Hashes:** zip sha256 **b8806f995a0f85bfe9614e26d9cebbb71632b861f490aeaaf29137e3da01f8e6**. The DLL inside it hashes to 37c44be8235420a2f4c53a897c3e7d1b2833c73af8ddf78b7379e8c7652c212e, the staged DLL.
- **Entry time:** every entry is stamped 2026-12-13 13:40:34, local time (the owner's ruling of 2026-12-13: "The build time").
- **Windows' own extractors:** Explorer, `Expand-Archive` and `tar` each give the 1.4.1 DLL a later write time than the 1.4.0 one. 3 of 3 PASS: `zip-stamp-extract-check.txt`.
- **Retired:** the earlier 1.4.1 zip, sha256 a2e4216b2836cd8b25528116aa1243da0f2ee092921f48aac2b9d1efe20a617e, stamped 1980-01-01. A copy is kept outside the repo only for the record run below.

### SSRG step 9 (clean install) and step 10 (old saves), on zip b8806f99 (retired)

How these runs install: `run-install.ps1` unzips with `Expand-Archive` and places the files with `Copy-Item`. Both keep the zip's times, so these runs show the manual-install and server-panel case. A Gale install writes the time it extracted instead.

| Run | What | Verdict line |
|:--|:--|:--|
| clean-20261213-140415 | step 9: a fresh BepInEx and only what the zip unpacks to | `VERDICT: PASS (18 pass, 0 fail, 0 skipped of 18 checks; 0 error lines)`; phases A 2, W 1, I 7 |
| seed-20261213-143106 | step 10, first launch: saves made under the published 1.4.0 | `VERDICT: PASS (12 pass, 0 fail, 0 skipped of 12 checks; 0 error lines)`; phases A 2, W 1, S 1 |
| old-20261213-144250 | step 10, second launch: those saves loaded under 1.4.1 from the shipping zip | `VERDICT: PASS (18 pass, 0 fail, 0 skipped of 18 checks; 0 error lines)`; phases A 2, W 1, O 7 |

What the second launch (old-20261213-144250) showed, all from the saves the 1.4.0 launch made:
- BepInEx's log and `Chainloader.PluginInfos` name 1.4.1: log "Loading [Fatty 1.4.1]".
- The stomach and its timers are as saved.
- The Lifetime Feast Log is equal.
- The Getting Fat counts are Meat 2 and Produce 2, a total of 4.
- The moved Feast Pill spot is read and drawn at 500,300.
- The Barley Wine drunk under 1.4.0 now gives the Reveler's Draught.

Every one of these five runs also passed two rig lines: no Valheim was left running from the rig's own folder (0 left), and every planned phase wrote a result line.

**The record of the old behaviour** (runs seed-20261213-141757, then old-20261213-142319, on the retired 1980-stamped zip with `-ExpectStaleMetadata`):
- Both runs: `VERDICT: PASS` (12 of 12 checks, then 18 of 18).
- 1.4.1's code ran, but BepInEx logged "Loading [Fatty 1.4.0]" and `PluginInfos` said 1.4.0, read from its cache.
- The first step-10 attempt, old-20261213-132642, FAILED 3 of 13 checks. The fault was in the test driver, not the mod: it read the version from BepInEx's cached entry and read the stomach's food names from `m_dropPrefab`, which is empty after a reload. Both were fixed in the driver.

### NOT ASSESSED

- **D9.4, the vanilla-client half:** it needs a second Steam account. The vanilla-server half passed in session 3.
- **D2.7:** clicking a stack row; there is no row hook to click.
- **D4.3's look:** the owner skipped it.
- **The shot addresses:** they are pinned to tag v1.4.1 and are checked by `--check-shots-live` only after the tag is pushed.
- **The Hexium installer, and r2modman:** whether they keep the zip's entry times. Gale was checked: it writes the time it extracted, seen once for Alice 0.15.0 and once for Fatty 1.4.0.
