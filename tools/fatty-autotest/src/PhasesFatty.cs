// Fatty's phases (2026-12-04, Fatty 1.4.0):
//   F  a real meal through the game's own path (Inventory -> Player.ConsumeItem -> CanEat -> EatFood): two Cooked Meat
//      stack into one slot, a Raspberry takes a second, the Ledger groups them into two rows, Balanced Diet switches on.
//   U  menus schema v2 for the Feast Ledger (libs-Tools/IMPLEMENTATIONS/MENUS-SCHEMA-V2.md, checklist step 7, after
//      Njord's PhasesU.cs): centred at -1, remembers its spot, an off-screen spot pulled back, never taller than the
//      screen, resize written on release, input gate on and off, the wheel patch bound, the inventory closes it, opening
//      it from the inventory closes the inventory and stays open, the pause menu is refused while open and on the Esc
//      frame, a Close click closes it (rule 10b), a queued change runs (rule 11), F8's Toggle opens and closes it.
//   L  9L, after Njord's PhasesL.cs: every token in ten languages both ways Fatty shows it (FattyText.L for the Ledger,
//      Localization.Localize for names Valheim draws), a status-effect name as the HUD draws it, a message with $1, the
//      player's override folder, a broken file skipped, the English fallback, the Ledger photographed in German, Russian,
//      Chinese, Japanese and Korean, and the language put back.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx;
using Fatty.Configuration;
using Fatty.L10n;
using Fatty.Patches;
using Fatty.Progression;
using Fatty.Synergies;
using HarmonyLib;
using UnityEngine;

namespace FattyAutoTest
{
    public partial class AutoTest
    {
        // ------------------------------------------------------------------------------------------ F: a meal

        IEnumerator PhaseF()
        {
            Player p = Player.m_localPlayer;
            Inventory inv = p.GetInventory();
            p.m_foods.Clear();
            yield return Sec(1.5f);

            string[] menu = { "CookedMeat", "CookedMeat", "Raspberry" };
            var eaten = new List<string>();
            foreach (string prefab in menu)
            {
                ItemDrop.ItemData item = inv.AddItem(prefab, 1, 1, 0, 0L, "", false);
                if (item == null) { Result("FAIL", "F: " + prefab + " into the inventory", "AddItem returned null (prefab missing?)"); continue; }
                bool ok = p.ConsumeItem(inv, item);
                eaten.Add($"{prefab} {(ok ? "eaten" : "refused")}");
                yield return Sec(0.4f);
            }
            yield return Sec(2.5f);   // UpdateFood ticks every second; the HUD groups on its next frame

            int foods = p.m_foods.Count;
            Check(foods == 3, "F: three eats, three stomach entries", $"{string.Join(", ", eaten)}; m_foods {foods}");
            Check(HudPatches.GroupCount == 2, "F: the two Cooked Meat stack into one slot, the Raspberry takes another",
                $"HUD groups {HudPatches.GroupCount} (want 2)");
            bool balanced = p.GetSEMan().HaveStatusEffect(SynergyEffects.BalancedDietHash);
            Check(balanced, "F: meat + produce switches on Balanced Diet", balanced ? "SE_Fatty_BalancedDiet active" :
                "not active; categories: " + string.Join(", ", p.m_foods.Select(f => PlayerPatches.ResolvePrefabName(f) + "=" + CategoryManager.GetCategoryForPrefab(PlayerPatches.ResolvePrefabName(f)))));

            // 1.4.0 icons: every Fatty status effect carries an EMBEDDED painted icon (not the code-drawn fallback, whose
            // texture is named Fatty_SynergyIcon), 128 px with a mip chain, and transparent at the corner (no backdrop).
            var fattySes = ObjectDB.instance.m_StatusEffects.Where(se => se != null && se.name.StartsWith("SE_Fatty_", StringComparison.Ordinal)).ToList();
            var iconBad = new List<string>();
            foreach (StatusEffect se in fattySes)
            {
                Texture2D t = se.m_icon != null ? se.m_icon.texture : null;
                if (t == null) { iconBad.Add(se.name + ": no icon"); continue; }
                if (t.name == "Fatty_SynergyIcon") { iconBad.Add(se.name + ": code-drawn fallback, no embedded PNG"); continue; }
                float corner;
                try { corner = t.GetPixel(0, 0).a; } catch (Exception e) { iconBad.Add(se.name + ": unreadable " + e.Message); continue; }
                if (t.width != 128 || t.height != 128 || t.mipmapCount < 2 || corner > 0.01f)
                    iconBad.Add($"{se.name}: {t.name} {t.width}x{t.height} mips {t.mipmapCount} corner alpha {corner:0.00}");
            }
            Check(fattySes.Count == 19 && iconBad.Count == 0, "F: all 19 Fatty status effects show an embedded, see-through 128 px icon",
                iconBad.Count == 0 ? $"{fattySes.Count} of {fattySes.Count} (want 19)" : $"{iconBad.Count} of {fattySes.Count} wrong: " + string.Join(" || ", iconBad.Take(6)));
            yield return Shot("F-hud-buffs", null, keepHud: true);
        }

        // ------------------------------------------------------------------------------------------ U: the Ledger window

        IEnumerator PhaseU()
        {
            Player p = Player.m_localPlayer;
            if (FeastLedgerGui.IsOpen) FeastLedgerGui.Close();
            yield return Sec(0.3f);
            bool inputBefore = p.TakeInput();
            float wasX = ConfigManager.feastLedgerX.Value, wasY = ConfigManager.feastLedgerY.Value;
            float wasW = ConfigManager.feastLedgerWidth.Value, wasH = ConfigManager.feastLedgerHeight.Value;

            // Centred at -1.
            ConfigManager.feastLedgerX.Value = -1f;
            ConfigManager.feastLedgerY.Value = -1f;
            FeastLedgerGui._milestonesOpen = true;
            FeastLedgerGui._feastLogOpen = true;
            FeastLedgerGui._stomachExpanded["CookedMeat"] = true;
            FeastLedgerGui.Open();
            yield return Sec(0.6f);
            Check(FeastLedgerGui.IsOpen, "U: Open() opens the Ledger", FeastLedgerGui.IsOpen ? "open" : "still shut");
            Rect r = FeastLedgerGui._window.Rect;
            float cx = r.x + r.width / 2f, cy = r.y + r.height / 2f;
            Check(Mathf.Abs(cx - Screen.width / 2f) <= 2f && Mathf.Abs(cy - Screen.height / 2f) <= 2f, "U: opens centred when no spot is saved",
                $"{R(r)} on a {Screen.width}x{Screen.height} screen");
            Check(OnScreen(r), "U: the window is on the screen and no taller than it", R(r));
            yield return Shot("U-ledger-window", null, keepHud: true);

            // Rule 8 (a): the input gate.
            Check(!p.TakeInput() && Cursor.lockState == CursorLockMode.None && Cursor.visible, "U: while open the cursor is free and the player takes no input",
                $"Player.TakeInput {p.TakeInput()} (before {inputBefore}), cursor {Cursor.lockState} visible {Cursor.visible}");
            var wheel = Harmony.GetPatchInfo(AccessTools.Method(typeof(ZInput), "Internal_GetMouseScrollWheel"));
            bool wheelBound = wheel != null && wheel.Postfixes.Any(x => x.owner == "wubarrk.fatty");
            Check(wheelBound, "U: the camera-wheel patch is bound (rule 8a)",
                wheel == null ? "no patches on ZInput.Internal_GetMouseScrollWheel" : "postfix owners: " + string.Join(", ", wheel.Postfixes.Select(x => x.owner)));
            Check(ZInput.GetMouseScrollWheel() == 0f, "U: the game reads the wheel as 0 while open", $"GetMouseScrollWheel {ZInput.GetMouseScrollWheel()}");

            // Rule 3: a moved window writes its spot once the button is up. The spot has to be one the window can sit at:
            // the 2026-12-04 runs used a 720 px screen, where the 700 px Ledger clamps any y above 20 (asked 45, correctly got 20).
            // Since 1.4.1 the client is 1920 x 1080 (Autotester Standard v2.2); y = 10 is legal on both.
            FeastLedgerGui._window._rect.x = 123f;
            FeastLedgerGui._window._rect.y = 10f;
            FeastLedgerGui._window._positionDirty = true;
            yield return Sec(0.4f);
            Check(ConfigManager.feastLedgerX.Value == 123f && ConfigManager.feastLedgerY.Value == 10f, "U: a moved window remembers its spot",
                $"config X {ConfigManager.feastLedgerX.Value}, Y {ConfigManager.feastLedgerY.Value} (want 123, 10)");

            // Resize, written on release (the grip's release path: FollowResize with the button up ends the resize).
            FeastLedgerGui._window._rect.width = 500f;
            FeastLedgerGui._window._rect.height = 400f;
            FeastLedgerGui._window._resizing = true;
            yield return Sec(0.4f);
            Check(!FeastLedgerGui._window._resizing && ConfigManager.feastLedgerWidth.Value == 500f && ConfigManager.feastLedgerHeight.Value == 400f,
                "U: a resize is written once, on release", $"config {ConfigManager.feastLedgerWidth.Value}x{ConfigManager.feastLedgerHeight.Value} (want 500x400), resizing {FeastLedgerGui._window._resizing}");
            FeastLedgerGui.Close();
            yield return null;

            // Rule 4: reopens where it was left; a spot far off the screen comes back on.
            FeastLedgerGui.Open();
            yield return Sec(0.4f);
            Rect back = FeastLedgerGui._window.Rect;
            Check(back.x == 123f && back.y == 10f && back.width == 500f && back.height == 400f, "U: it opens where and as big as it was left", R(back));
            FeastLedgerGui.Close();
            ConfigManager.feastLedgerX.Value = 99999f;
            ConfigManager.feastLedgerY.Value = 99999f;
            FeastLedgerGui.Open();
            yield return Sec(0.4f);
            Check(OnScreen(FeastLedgerGui._window.Rect), "U: a spot saved off the screen is pulled back on", $"saved 99999, 99999 -> {R(FeastLedgerGui._window.Rect)}");
            FeastLedgerGui.Close();

            // Rule 5: never taller than the screen.
            ConfigManager.feastLedgerWidth.Value = 900f;
            ConfigManager.feastLedgerHeight.Value = 1200f;
            ConfigManager.feastLedgerX.Value = -1f;
            ConfigManager.feastLedgerY.Value = -1f;
            FeastLedgerGui.Open();
            yield return Sec(0.4f);
            Rect big = FeastLedgerGui._window.Rect;
            Check(big.height <= Screen.height && big.width <= Screen.width && OnScreen(big), "U: a saved size bigger than the screen opens inside it",
                $"saved 900x1200 -> {R(big)} on {Screen.width}x{Screen.height}");
            FeastLedgerGui.Close();
            ConfigManager.feastLedgerWidth.Value = wasW;
            ConfigManager.feastLedgerHeight.Value = wasH;
            ConfigManager.feastLedgerX.Value = -1f;
            ConfigManager.feastLedgerY.Value = -1f;

            // Rule 9: the inventory opening closes it.
            FeastLedgerGui.Open();
            yield return Sec(0.4f);
            InventoryGui.instance.Show(null);
            yield return Sec(0.6f);
            bool closedByInventory = !FeastLedgerGui.IsOpen;
            Check(closedByInventory, "U: the inventory opening closes it", closedByInventory ? "closed" : "still open with the inventory up");

            // Owner's choice: opening it FROM the inventory closes the inventory, and the Ledger stays open (the ~2 frames
            // InventoryGui.IsVisible stays true after Hide must not close it again).
            FeastLedgerGui.Open();
            yield return Sec(1.0f);
            Check(FeastLedgerGui.IsOpen && !InventoryGui.IsVisible(), "U: opening it over the inventory closes the inventory and stays open",
                $"Ledger open {FeastLedgerGui.IsOpen}, inventory visible {InventoryGui.IsVisible()}");
            if (InventoryGui.IsVisible()) InventoryGui.instance.Hide();
            if (!FeastLedgerGui.IsOpen) FeastLedgerGui.Open();
            yield return Sec(0.3f);

            // Rule 8b: the pause menu is refused while it is open, and on the frame Esc closed it. Read Menu.IsActive (the root
            // object's activeSelf, set by Show at once), NOT Menu.IsVisible: IsVisible goes through m_hiddenFrames > 2 and
            // still reads false right after a Show, so a same-frame check on it can never fail (Sailwright's menus-v2 lesson,
            // relayed 2026-12-04).
            Menu.instance.Show();
            bool refusedOpen = !Menu.IsActive() && FeastLedgerGui.IsOpen;
            yield return Sec(0.4f);
            refusedOpen &= !Menu.IsActive() && !Menu.IsVisible() && FeastLedgerGui.IsOpen;
            FeastLedgerGui.ClosedByEscFrame = Time.frameCount;   // what Tick does on Esc
            FeastLedgerGui.Close();
            Menu.instance.Show();
            bool refusedEscFrame = !Menu.IsActive();
            yield return Sec(0.3f);
            Menu.instance.Show();
            bool showsLater = Menu.IsActive();
            yield return Sec(0.4f);
            if (Menu.IsActive()) Menu.instance.Hide();
            yield return Sec(0.4f);
            Check(refusedOpen && refusedEscFrame && showsLater, "U: Esc closes the Ledger, not the pause menu as well (rule 8b)",
                $"Menu.Show while open refused {refusedOpen}, on the Esc frame refused {refusedEscFrame}, a frame later shows {showsLater} (Menu.IsActive)");
            Result("INFO", "U: the Esc KEY itself", "not pressed by the driver: Tick's ZInput.GetKeyDown(Escape) branch is what sets ClosedByEscFrame; the frame guard and Close are what is checked above");

            // Rule 10b: a Close click (set in the window callback) closes it in a later pass.
            FeastLedgerGui.Open();
            yield return Sec(0.4f);
            FeastLedgerGui._window._closeClicked = true;
            yield return Sec(0.4f);
            Check(!FeastLedgerGui.IsOpen, "U: a Close click closes the window", FeastLedgerGui.IsOpen ? "still open after the click" : "closed");
            if (FeastLedgerGui.IsOpen) FeastLedgerGui.Close();

            // Rule 11: a queued change (a foldout) runs on a later Layout pass.
            FeastLedgerGui.Open();
            yield return Sec(0.3f);
            bool before = FeastLedgerGui._feastLogOpen;
            FeastLedgerGui._pending = () => FeastLedgerGui._feastLogOpen = !FeastLedgerGui._feastLogOpen;
            yield return Sec(0.4f);
            Check(FeastLedgerGui._feastLogOpen != before && FeastLedgerGui._pending == null, "U: a queued change runs on the next Layout pass (rule 11)",
                $"Feast Log open {before} -> {FeastLedgerGui._feastLogOpen}, queue empty {FeastLedgerGui._pending == null}");
            FeastLedgerGui._feastLogOpen = true;

            // F8's path.
            FeastLedgerGui.Toggle();
            yield return Sec(0.3f);
            bool shutByToggle = !FeastLedgerGui.IsOpen;
            FeastLedgerGui.Toggle();
            yield return Sec(0.3f);
            bool openByToggle = FeastLedgerGui.IsOpen;
            Check(shutByToggle && openByToggle, "U: F8's Toggle closes and opens it", $"closed {shutByToggle}, reopened {openByToggle}");
            FeastLedgerGui.Close();
            yield return Sec(0.6f);

            Check(!FeastLedgerGui.IsOpen && p.TakeInput() == inputBefore, "U: after closing, the player takes input again",
                $"Ledger open {FeastLedgerGui.IsOpen}, Player.TakeInput {p.TakeInput()} (before: {inputBefore})");
            yield return Shot("U-pill", null, keepHud: true);
            Result("INFO", "U: player death closes it (rule 12)", "not driven (god mode); Tick closes on Player.IsDead()");

            // 1.4.1: the pill with the REAL cursor. Every check above opens the Ledger by calling Open()/Toggle(), which is how
            // 1.4.0 passed 71 of 71 while a click on the pill did nothing. These two steps go through the OS, Unity's input and
            // IMGUI's window dispatch (RealCursor.cs); a posted Event would skip the dispatch, where the bug was.
            yield return PillByRealCursor();

            // 1.4.1: the tooltip is IMGUI's one global string (UI/FattyWindow.cs DrawWindow clears it first). U13 and U14.
            yield return TooltipChecks();

            ConfigManager.feastLedgerX.Value = wasX;
            ConfigManager.feastLedgerY.Value = wasY;
        }

        // 1.4.1: the FEAST pill with the REAL cursor and the real F8 key, through the OS, Unity's input and IMGUI's window
        // dispatch (RealCursor.cs). Six checks: a click opens the Ledger and moves the pill 0 px; a second click after the
        // Ledger closes opens it again; a 40 px drag moves it 40 and opens nothing; a press released far away opens nothing
        // and leaves nothing pressed; the F8 key opens and closes it. Every check quotes Fatty's own "Fatty pill [...]" lines.
        static string PillLines(int mark) { var l = PillLog.Since(mark); return l.Count == 0 ? "no pill lines" : string.Join(" || ", l.Take(8)); }

        static bool lastClickLanded;

        /// <summary>Puts the real cursor on a point and makes sure it STAYS there before pressing: the 2026-12-13 10:00 run's
        /// first click found the cursor at (1097, 260) for a pill centred at (1015, 285), so no press reached the pill at all
        /// (something moved the mouse between the move and the press). Up to 3 tries, each re-read 0.25 s after the move.</summary>
        static IEnumerator LandOn(Vector2 at)
        {
            lastClickLanded = false;
            for (int i = 0; i < 3 && !lastClickLanded; i++)
            {
                RealCursor.MoveToGui(at);
                yield return Sec(0.25f);
                lastClickLanded = (RealCursor.UnityGui() - at).magnitude <= 2f;
            }
        }

        static IEnumerator RealClick(Vector2 at)
        {
            yield return LandOn(at);
            RealCursor.Down();
            yield return null; yield return null; yield return null; yield return Sec(0.1f);   // a few frames held
            RealCursor.Up();
            yield return Sec(1.0f);
        }

        static IEnumerator F8() { RealCursor.KeyDown(0x77); yield return null; yield return null; yield return null; RealCursor.KeyUp(0x77); yield return null; }

        IEnumerator PillByRealCursor()
        {
            PillLog.Install();
            bool debugWas = ConfigManager.debugMode.Value;
            float pillXWas = ConfigManager.feastPillX.Value, pillYWas = ConfigManager.feastPillY.Value;
            ConfigManager.debugMode.Value = true;   // Fatty logs every pill press and release ("Fatty pill [...]")
            if (FeastLedgerGui.IsOpen) FeastLedgerGui.Close();

            // Somewhere free in the middle of the screen, saved, so nothing else's window is under the pill.
            FeastLedgerGui._pillRect.x = Mathf.Round(Screen.width * 0.5f);
            FeastLedgerGui._pillRect.y = Mathf.Round(Screen.height * 0.25f);
            FeastLedgerGui._pillPositionDirty = true;
            InventoryGui.instance.Show(null);   // the cursor is free while the inventory is up: where a player clicks the pill
            yield return Sec(1.0f);

            bool front = RealCursor.Front();
            yield return Sec(0.5f);
            const string clickName = "U: a real click on the FEAST pill opens the Ledger, closes the inventory and moves the pill 0 px (1.4.1)";
            if (!front)
            {
                // A click on a window that is not in front only activates it: refuse rather than click blind.
                Check(false, clickName, "NOT CLICKED: the game window could not be brought to the front");
                if (InventoryGui.IsVisible()) InventoryGui.instance.Hide();
                ConfigManager.debugMode.Value = debugWas;
                yield break;
            }

            // 1. A click.
            Rect pill = FeastLedgerGui._pillRect;
            float cfgX = ConfigManager.feastPillX.Value, cfgY = ConfigManager.feastPillY.Value;
            int mark = PillLog.Mark();
            yield return RealClick(pill.center);
            Vector2 seen = RealCursor.UnityGui();
            Rect afterClick = FeastLedgerGui._pillRect;
            bool opened = FeastLedgerGui.IsOpen, invShut = !InventoryGui.IsVisible();
            bool still = afterClick.x == pill.x && afterClick.y == pill.y && ConfigManager.feastPillX.Value == cfgX && ConfigManager.feastPillY.Value == cfgY;
            Check(lastClickLanded && opened && invShut && still && !FeastLedgerGui._pillPressed, clickName,
                $"window in front {front}; cursor on the pill before the press {lastClickLanded}, at {seen} after, for pill centre {pill.center}; Ledger open {opened}, inventory shut {invShut}; pill {R(pill)} -> {R(afterClick)}, " +
                $"config Feast Pill {cfgX},{cfgY} -> {ConfigManager.feastPillX.Value},{ConfigManager.feastPillY.Value}; pressed after {FeastLedgerGui._pillPressed}; log: {PillLines(mark)}");
            if (opened) yield return Shot("U-pill-clicked", null, keepHud: true);

            // 2. A second click right after the Ledger is closed.
            if (FeastLedgerGui.IsOpen) FeastLedgerGui.Close();
            yield return Sec(0.5f);
            InventoryGui.instance.Show(null);
            yield return Sec(1.0f);
            RealCursor.Front();
            mark = PillLog.Mark();
            yield return RealClick(FeastLedgerGui._pillRect.center);
            bool again = FeastLedgerGui.IsOpen;
            Check(again && !FeastLedgerGui._pillPressed, "U: a second click on the pill after the Ledger closed opens it again (1.4.1)",
                $"Ledger open {again}, pressed after {FeastLedgerGui._pillPressed}; log: {PillLines(mark)}");
            if (FeastLedgerGui.IsOpen) FeastLedgerGui.Close();
            yield return Sec(0.5f);

            // 3. A drag: press, move 40 px in steps, release. The pill follows 40 of 40, the Ledger stays shut, the spot is saved.
            InventoryGui.instance.Show(null);
            yield return Sec(1.0f);
            bool front3 = RealCursor.Front();
            yield return Sec(0.3f);
            pill = FeastLedgerGui._pillRect;
            Vector2 centre = pill.center;
            mark = PillLog.Mark();
            RealCursor.MoveToGui(centre);
            yield return Sec(0.25f);
            RealCursor.Down();
            yield return null; yield return null;
            for (int i = 1; i <= 8; i++)
            {
                RealCursor.MoveToGui(centre + new Vector2(5f * i, 0f));
                yield return null; yield return null;
            }
            yield return Sec(0.1f);
            RealCursor.Up();
            yield return Sec(0.8f);
            Rect after = FeastLedgerGui._pillRect;
            float dx = after.x - pill.x, dy = after.y - pill.y;
            bool followed = Mathf.Abs(dx - 40f) <= 1f && Mathf.Abs(dy) <= 1f;
            bool saved = ConfigManager.feastPillX.Value == Mathf.Round(after.x) && ConfigManager.feastPillY.Value == Mathf.Round(after.y);
            Check(front3 && followed && !FeastLedgerGui.IsOpen && saved && !FeastLedgerGui._pillPressed, "U: dragging the pill 40 px with the real cursor moves it 40 and does not open the Ledger (1.4.1)",
                $"window in front {front3}; pill {R(pill)} -> {R(after)} (moved {dx}, {dy}; want 40, 0 within 1), Ledger open {FeastLedgerGui.IsOpen}, " +
                $"config Feast Pill {ConfigManager.feastPillX.Value},{ConfigManager.feastPillY.Value}, pressed after {FeastLedgerGui._pillPressed}; log: {PillLines(mark)}");

            // 4. A press on the pill released far away (one jump of 300 px): no Ledger, nothing left pressed.
            RealCursor.Front();
            pill = FeastLedgerGui._pillRect;
            mark = PillLog.Mark();
            RealCursor.MoveToGui(pill.center);
            yield return Sec(0.25f);
            RealCursor.Down();
            yield return null; yield return null;
            RealCursor.MoveToGui(pill.center + new Vector2(-300f, 300f));
            yield return null; yield return null; yield return Sec(0.1f);
            RealCursor.Up();
            yield return Sec(0.8f);
            Check(!FeastLedgerGui.IsOpen && !FeastLedgerGui._pillPressed, "U: a press on the pill released far away opens nothing and leaves nothing pressed (1.4.1)",
                $"Ledger open {FeastLedgerGui.IsOpen}, pressed after {FeastLedgerGui._pillPressed}, pill {R(pill)} -> {R(FeastLedgerGui._pillRect)}; log: {PillLines(mark)}");
            if (FeastLedgerGui.IsOpen) FeastLedgerGui.Close();
            if (InventoryGui.IsVisible()) InventoryGui.instance.Hide();
            yield return Sec(1.0f);

            // 5. The real F8 key (no menu up: F8 is only taken then, HudPatches.CanAcceptHotkey).
            RealCursor.Front();
            yield return F8();
            yield return Sec(0.8f);
            bool f8Open = FeastLedgerGui.IsOpen;
            yield return F8();
            yield return Sec(0.8f);
            bool f8Shut = !FeastLedgerGui.IsOpen;
            Check(f8Open && f8Shut, "U: the real F8 key opens the Ledger and closes it again", $"after one F8: open {f8Open}; after a second: closed {f8Shut}");

            if (FeastLedgerGui.IsOpen) FeastLedgerGui.Close();
            if (InventoryGui.IsVisible()) InventoryGui.instance.Hide();
            ConfigManager.feastPillX.Value = pillXWas;
            ConfigManager.feastPillY.Value = pillYWas;
            FeastLedgerGui._pillRect.x = pillXWas;
            FeastLedgerGui._pillRect.y = pillYWas;
            ConfigManager.debugMode.Value = debugWas;
            yield return Sec(0.5f);
        }

        // 1.4.1, U13-U14 (copied from Away from Home's, f164d54): IMGUI's GUI.tooltip is ONE global string, so a tip left by a
        // closed window was drawn by the next one until the mouse moved. U13: a control's tip IS still drawn while the real
        // pointer rests on it (clearing it first did not kill tips). U14: the Ledger closed with the pointer left exactly
        // there, then opened again where the pointer is not over it, with no pointer move by the rig: the old tip is NOT drawn.
        // Fatty has one window that draws tips, so "the next window" is the Ledger opened again elsewhere; without the fix it
        // drew the stale tip, clamped inside the window. FattyWindow.LastTipDrawn/LastTipFrame record each Repaint's tip.
        IEnumerator TooltipChecks()
        {
            if (FeastLedgerGui.IsOpen) FeastLedgerGui.Close();
            if (InventoryGui.IsVisible()) InventoryGui.instance.Hide();
            float tipWasX = ConfigManager.feastLedgerX.Value, tipWasY = ConfigManager.feastLedgerY.Value;
            yield return Sec(0.5f);
            FeastLedgerGui.Open();
            yield return Sec(1.0f);
            bool front = RealCursor.Front();
            yield return Sec(0.3f);

            // U13: rest the real pointer along the window's bottom row (the Close button carries a tip) until a tip is drawn.
            string tip = null;
            Rect w = FeastLedgerGui._window.Rect;
            for (float fy = 0.97f; fy >= 0.80f && tip == null; fy -= 0.01f)
                for (float fx = 0.95f; fx >= 0.40f && tip == null; fx -= 0.05f)
                {
                    RealCursor.MoveToGui(new Vector2(w.x + w.width * fx, w.y + w.height * fy));
                    int f0 = Time.frameCount;
                    for (int k = 0; k < 4; k++) yield return null;
                    if (Fatty.UI.FattyWindow.LastTipFrame > f0 && !string.IsNullOrEmpty(Fatty.UI.FattyWindow.LastTipDrawn)) tip = Fatty.UI.FattyWindow.LastTipDrawn;
                }
            Check(tip != null, "U13: a control's tip is drawn in the Ledger while the real pointer rests on it (1.4.1)",
                tip != null ? $"'{tip}'" : $"no tip found over the Ledger's bottom row (game window in front {front})");

            // U14: close it with the pointer left where it is; open it again where the pointer is not over it; watch the tips.
            // Closed the way a player does from a menu: opening the inventory closes the Ledger (rule 9) and keeps the cursor
            // free. FeastLedgerGui.Close() alone hands input back to the game, which locks the cursor and centres it (run
            // 20261213-152138 found the pointer at 959,540), and a moved pointer cannot show a stale tip either way.
            Vector2 rest = RealCursor.UnityGui();
            InventoryGui.instance.Show(null);
            for (int k = 0; k < 120 && FeastLedgerGui.IsOpen; k++) yield return null;
            bool closedByInventory = !FeastLedgerGui.IsOpen;
            yield return Sec(0.3f);
            ConfigManager.feastLedgerX.Value = rest.x > Screen.width * 0.5f ? 10f : Mathf.Max(10f, Screen.width - w.width - 10f);
            ConfigManager.feastLedgerY.Value = 10f;
            int open0 = Time.frameCount;
            FeastLedgerGui.Open();
            yield return Sec(1.5f);
            Rect w2 = FeastLedgerGui._window.Rect;
            Vector2 now = RealCursor.UnityGui();
            bool pointerOff = !w2.Contains(now);
            bool stillPut = (now - rest).magnitude <= 2f;
            bool stale = Fatty.UI.FattyWindow.LastTipFrame > open0 && Fatty.UI.FattyWindow.LastTipDrawn == tip;
            Check(tip != null && closedByInventory && FeastLedgerGui.IsOpen && pointerOff && stillPut && !stale,
                "U14: a closed window's tip is not drawn by the next window while the pointer stays put (1.4.1)",
                tip == null ? "U13 found no tip to carry over"
                    : $"closed by the inventory {closedByInventory}; Ledger open again {FeastLedgerGui.IsOpen} at {w2.x:0},{w2.y:0}; pointer {rest.x:0},{rest.y:0} before the close, {now.x:0},{now.y:0} after the reopen, off the window {pointerOff}, unmoved {stillPut}; " +
                      $"last tip drawn since it opened: {(Fatty.UI.FattyWindow.LastTipFrame > open0 ? "'" + Fatty.UI.FattyWindow.LastTipDrawn + "'" : "none")}");

            FeastLedgerGui.Close();
            ConfigManager.feastLedgerX.Value = tipWasX;
            ConfigManager.feastLedgerY.Value = tipWasY;
            yield return Sec(0.5f);
        }

        // ------------------------------------------------------------------------------------------ L: 9L

        static readonly string[] Langs9L = { "English", "German", "French", "Spanish", "Portuguese_Brazilian", "Russian", "Polish", "Chinese", "Korean", "Japanese" };
        static readonly HashSet<string> ShotLangs = new HashSet<string> { "German", "Russian", "Chinese", "Japanese", "Korean", "Polish" };
        static readonly Regex MissingToken = new Regex(@"\[[A-Za-z0-9_]+\]");

        IEnumerator PhaseL()
        {
            Localization loc = Localization.instance;
            string was = loc.GetSelectedLanguage();
            string dir = Environment.GetEnvironmentVariable("FT_AUTOTEST_TRANSLATIONS");

            var expect = new Dictionary<string, Dictionary<string, string>>();
            foreach (string lang in Langs9L)
            {
                string path = dir != null ? Path.Combine(dir, lang, "fatty.json") : null;
                if (path != null && File.Exists(path))
                    expect[lang] = FlatJson.Parse(File.ReadAllText(path, Encoding.UTF8));
            }
            Check(expect.Count == Langs9L.Length, "9L: expected words read", $"{expect.Count} of {Langs9L.Length} language files from {dir ?? "(FT_AUTOTEST_TRANSLATIONS not set)"}");
            if (expect.Count == 0) yield break;

            var loaded = FattyLocalization.Loaded;
            bool allTen = Langs9L.All(l => loaded.TryGetValue(l, out int n) && n == FattyText.English.Count);
            Check(allTen, "9L: all ten languages loaded, every key",
                string.Join(", ", loaded.Select(kv => $"{kv.Key} {kv.Value}")) + $" (of {FattyText.English.Count})");
            Check(loaded.TryGetValue("Swedish", out int sw) && sw == 1, "9L: a player's override folder adds a language",
                $"Swedish: {(loaded.ContainsKey("Swedish") ? sw.ToString() : "not loaded")} key(s), want 1 (the unknown key in the same file is ignored)");
            string bep = ReadBepLog();
            Check(bep.Contains("broken.json skipped"), "9L: a broken translation file is skipped with a warning, never an error",
                bep.Contains("broken.json skipped") ? "warning logged" : "no 'broken.json skipped' line in LogOutput.log");
            Check(bep.Contains("Localization: 11 languages"), "9L: the log names the languages", Line(bep, "Localization: "));

            StatusEffect balanced = ObjectDB.instance != null ? ObjectDB.instance.GetStatusEffect(SynergyEffects.BalancedDietHash) : null;
            Check(balanced != null && balanced.m_name == "$fatty_se_balanced", "9L: a status effect's name is a token",
                balanced != null ? balanced.m_name : "SE_Fatty_BalancedDiet not in ObjectDB");

            FeastLedgerGui._milestonesOpen = true;
            FeastLedgerGui._feastLogOpen = true;
            FeastLedgerGui._stomachExpanded["CookedMeat"] = true;

            foreach (string lang in Langs9L)
            {
                if (!expect.TryGetValue(lang, out var want)) continue;
                loc.SetLanguage(lang);
                yield return null;

                var bad = new List<string>();
                int n = 0;
                foreach (var kv in FattyText.English)
                {
                    n++;
                    string exp = want.TryGetValue(kv.Key, out string w) && !string.IsNullOrEmpty(w) ? w : kv.Value;
                    string own = FattyText.L(kv.Key);
                    string game = loc.Localize("$" + kv.Key);
                    if (own != exp) bad.Add($"{kv.Key}: L '{own}' want '{exp}'");
                    else if (game != exp) bad.Add($"{kv.Key}: Localize '{game}' want '{exp}'");
                }
                Check(bad.Count == 0 && FattyText.Language == lang, $"9L {lang}: every word as the file says",
                    bad.Count == 0 ? $"{n} of {n} tokens (FattyText.Language {FattyText.Language})" : $"{bad.Count} of {n} wrong: " + string.Join(" || ", bad.Take(5)));

                string puke = FattyText.L("fatty_puke_many", 3);
                string award = FoodMilestones.DescribeTierAward(FoodMilestones.CategoryMeat, 1);
                Check(puke.Contains("3") && !puke.Contains("$") && !award.Contains("$") && award.Any(char.IsDigit), $"9L {lang}: messages with $1 filled in",
                    $"'{puke}'; '{award}'");

                string seName = balanced != null ? loc.Localize(balanced.m_name) : null;
                string seWant = want.TryGetValue("fatty_se_balanced", out string sv) && !string.IsNullOrEmpty(sv) ? sv : FattyText.English["fatty_se_balanced"];
                Check(seName == seWant && !MissingToken.IsMatch(seName ?? "["), $"9L {lang}: a buff's name as the HUD draws it", $"'{seName}'");

                if (ShotLangs.Contains(lang))
                {
                    FeastLedgerGui.Open();
                    yield return Sec(0.8f);
                    yield return Shot($"L-{lang}-ledger", null, keepHud: true);
                    FeastLedgerGui.Close();
                    Result("INFO", $"9L {lang}: window font", FontReport(want));
                }
            }

            // The player's override (Swedish, one key) and the English under it.
            loc.SetLanguage("Swedish");
            yield return null;
            string svStomach = FattyText.L("fatty_ledger_stomach");
            string svClose = FattyText.L("fatty_ui_close");
            Check(svStomach == "Magen" && svClose == FattyText.English["fatty_ui_close"], "9L: a missing key falls back to English",
                $"Swedish 'Stomach' '{svStomach}' (from the override), 'Close' '{svClose}' (English)");

            loc.SetLanguage(was);
            yield return null;
            Check(loc.GetSelectedLanguage() == was && FattyText.Language == was, "9L: language put back", $"{loc.GetSelectedLanguage()}, Close '{FattyText.L("fatty_ui_close")}'");
        }

        static string ReadBepLog()
        {
            try
            {
                string path = Path.Combine(Paths.BepInExRootPath, "LogOutput.log");
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var r = new StreamReader(fs, Encoding.UTF8))
                    return r.ReadToEnd();
            }
            catch (Exception e) { return "(LogOutput.log unreadable: " + e.Message + ")"; }
        }

        static string Line(string text, string marker)
        {
            int i = text.IndexOf(marker, StringComparison.Ordinal);
            if (i < 0) return $"no '{marker}' line";
            int end = text.IndexOf('\n', i);
            return text.Substring(i, (end < 0 ? text.Length : end) - i).Trim();
        }

        /// <summary>Which font the Ledger draws with and whether it reports every glyph of the language's words. A dynamic
        /// font may still draw a glyph it reports missing (the OS fills it in): the screenshots decide.</summary>
        static string FontReport(Dictionary<string, string> want)
        {
            try
            {
                Font font = SharedUI.GiltFrameTheme.Value?.font ?? GUI.skin?.font;
                if (font == null) return "no font on the theme or the skin";
                string all = string.Concat(want.Values);
                font.RequestCharactersInTexture(all, 13);
                var missing = all.Where(c => !char.IsWhiteSpace(c) && !font.HasCharacter(c)).Distinct().Take(12).ToArray();
                return $"{font.name} (dynamic {font.dynamic}): {(missing.Length == 0 ? "every glyph reported" : $"reports missing {new string(missing)}")}";
            }
            catch (Exception e) { return "font check threw: " + e.Message; }
        }
    }
}
