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
            // the Ledger is 700 px tall on a 720 px test screen, so rule 4 clamps any y above 20 (the 2026-12-04 first run
            // asked for 45 and correctly got 20).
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

            ConfigManager.feastLedgerX.Value = wasX;
            ConfigManager.feastLedgerY.Value = wasY;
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
