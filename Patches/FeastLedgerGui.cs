using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Fatty.Configuration;
using Fatty.L10n;
using Fatty.Progression;
using Fatty.UI;
using SharedUI;

namespace Fatty.Patches
{
    // The Feast Ledger, menus schema v2 (1.4.0; libs-Tools/IMPLEMENTATIONS/MENUS-SCHEMA-V2.md, owner 2026-12-04).
    //
    // Two pieces:
    //   - the LEDGER, a modal FattyWindow (UI/FattyWindow.cs): opened with F8 or by clicking the pill, it closes the
    //     inventory as it opens (owner's choice, 2026-12-04), frees the cursor and holds the player's input while open
    //     (Patches/GuiInputPatches.cs, rule 8a), and closes itself on Esc, its Close button, a vanilla menu, or the
    //     player's death (rules 6, 8b, 9, 12). It keeps the corner resize grip it always had (owner, 2026-12-04).
    //   - the PILL ("▲ FEAST"), a HUD readout that takes rules 3 and 4 only: it stays on screen while the Ledger is shut,
    //     drags anywhere, remembers its own spot, and opens the Ledger when clicked (clickable whenever the cursor is free).
    //
    // Before 1.4.0 the pill and the panel were one window that could only be clicked while the inventory freed the cursor,
    // so clicks on it also landed in the inventory beneath it. The 1.1.x click-handling fixes (hardware cursor, identity
    // GUI.matrix) are kept: the pill's click is still tracked from the hardware cursor, and FattyWindow applies the matrix
    // fix inside its callback.
    //
    // Rule 10b: a GUI.Window callback runs AFTER the OnGUI that called GUI.Window returns. Anything the Ledger's body
    // decides (open a foldout, puke) is queued in _pending and run at the start of the next LAYOUT pass (rule 11), so the
    // control list never changes between a pass's Layout and its event.
    internal static class FeastLedgerGui
    {
        private const float MinWidth = 340f, MaxWidth = 900f;
        private const float MinHeight = 280f, MaxHeight = 1200f;
        private const float PillWidth = 110f, PillHeight = 30f;
        private const float ClickSlop = 4f;   // move further than this and it was a drag, not a click
        private const int InventoryGraceFrames = 30;
        private const float IconSize = 18f;

        private static readonly int PillWindowId = "Fatty_FeastPill".GetStableHashCode();

        private static FattyWindow _window;
        private static bool _open;

        public static bool IsOpen => _open;

        /// <summary>The frame Esc closed the Ledger: Menu.Show is refused on it (rule 8b, GuiInputPatches).</summary>
        public static int ClosedByEscFrame = -1;

        // InventoryGui.IsVisible() stays true for ~2 frames after Hide() (it counts m_hiddenFrames <= 1), so the Ledger
        // that just closed the inventory must not read that as "a vanilla menu opened" and close itself (rule 9).
        private static int _inventoryGrace;

        // Rule 11: one queued change, run at the start of the next Layout pass.
        private static Action _pending;

        // ---- the pill (HUD readout: rules 3 and 4) ----
        private static Rect _pillRect = new Rect(1f, 2f, PillWidth, PillHeight);
        private static bool _pillInit;
        private static bool _pillPositionDirty;
        private static bool _pillPressed;
        private static bool _pillDragging;
        private static Vector2 _pillPressPos;
        private static Vector2 _pillRectAtPress;
        private static bool _pillHovering;

        // ---- body state ----
        private static bool _milestonesOpen;
        private static bool _feastLogOpen;
        private static readonly Dictionary<string, bool> _stomachExpanded = new Dictionary<string, bool>();

        private static bool _stylesReady;
        private static GUIStyle _pillStyle;
        private static GUIStyle _pukeBtnStyle;
        private static GUIStyle _pukeArmedStyle;
        private static GUIStyle _foldoutStyle;
        private static GUIStyle _smallLabelStyle;
        private static GUIStyle _feastLogStyle;
        private static GUIStyle _wrappingValueStyle;
        private static GUIStyle _wrappingHeaderStyle;

        private static readonly StringBuilder _sb = new StringBuilder(256);
        private static Dictionary<string, GameObject> _itemPrefabCache;

        // ---- open / close ----------------------------------------------------

        /// <summary>F8 (HudPatches) and the pill: shut if open, else open.</summary>
        internal static void Toggle()
        {
            if (_open) Close();
            else Open();
        }

        /// <summary>Opens the Ledger, closing the inventory first. Refused while the pause menu is up or with no player.</summary>
        internal static void Open()
        {
            if (_open) return;
            Player player = Player.m_localPlayer;
            if (player == null || player.IsDead()) return;
            if (Menu.IsVisible() || Minimap.IsOpen()) return;

            if (InventoryGui.IsVisible())
            {
                InventoryGui.instance?.Hide();
                _inventoryGrace = InventoryGraceFrames;
            }

            if (_window == null)
            {
                _window = new FattyWindow("FeastLedger", MinWidth, MaxWidth, MinHeight, MaxHeight,
                    () => ConfigManager.feastLedgerX, () => ConfigManager.feastLedgerY,
                    () => ConfigManager.feastLedgerWidth, () => ConfigManager.feastLedgerHeight);
            }
            _window.Open();
            _pending = null;
            _open = true;
        }

        /// <summary>Closes properly: saves a spot that was dragged but not released, drops queued actions, and (through
        /// IsOpen) releases the input gate.</summary>
        internal static void Close()
        {
            if (!_open) return;
            _open = false;
            _pending = null;
            _inventoryGrace = 0;
            try { _window?.Closing(); }
            catch (Exception ex) { FattyPlugin.Instance?.Log.LogWarning($"Fatty [Ledger] close: {ex.Message}"); }
        }

        /// <summary>From FattyPlugin.Update (every Update runs before any OnGUI): rules 8b, 9 and 12.</summary>
        internal static void Tick()
        {
            if (!_open) return;

            Player player = Player.m_localPlayer;
            if (player == null || player.IsDead())          // rule 12: the Ledger's target is the local player
            {
                Close();
                return;
            }

            if (ZInput.GetKeyDown(KeyCode.Escape))           // rule 8b: Esc closes ours, and Menu.Show is refused this frame
            {
                ClosedByEscFrame = Time.frameCount;
                Close();
                return;
            }

            bool inventory = InventoryGui.IsVisible();
            if (_inventoryGrace > 0)
            {
                _inventoryGrace--;
                if (!inventory) _inventoryGrace = 0;
                inventory = false;
            }

            if (inventory || Menu.IsVisible() || Minimap.IsOpen())   // rule 9: never under a vanilla menu
                Close();
        }

        // ---- drawing -----------------------------------------------------------

        /// <summary>Called every OnGUI pass from FattyPlugin.OnGUI.</summary>
        internal static void Draw()
        {
            if (Player.m_localPlayer == null)
            {
                if (_open) Close();
                return;
            }

            GiltFrameTheme.EnsureBuilt(GiltFrameTheme.Gold, 1f, ConfigManager.feastLedgerFontSizeDelta.Value);
            EnsureStyles();

            // Rules 10b + 11: what the previous pass's callback decided runs here, before this pass lays anything out.
            if (_pending != null && Event.current != null && Event.current.type == EventType.Layout)
            {
                Action run = _pending;
                _pending = null;
                try { run(); }
                catch (Exception ex) { FattyPlugin.Instance?.Log.LogWarning($"Fatty [Ledger] {ex.Message}"); }
            }

            if (_open)
            {
                GuiInputPatches.EnforceFreeCursor();
                if (_window.Draw(FattyText.L("fatty_ledger_title"), null, DrawBody, null))
                    Close();
            }
            else
            {
                DrawPill();
            }
        }

        // ---- the pill ----------------------------------------------------------

        private static void DrawPill()
        {
            if (!_pillInit)
            {
                _pillInit = true;
                _pillRect.x = ConfigManager.feastPillX.Value;
                _pillRect.y = ConfigManager.feastPillY.Value;
            }

            // 1.4.1: the pill is ONE press -> drag -> release state machine, driven where the events really arrive. The
            // 1.4.0 pill used GUI.DragWindow over the whole pill and decided "click" in an OnGUI handler outside the window:
            // IMGUI hands a mouse event over a GUI.Window to that window, so the outer handler saw neither the press nor the
            // release (in-game run 2026-12-13: "pressed=True" stuck, never opened), and DragWindow's own delta disagreed with
            // the hardware-cursor mousePosition the window uses (a click crept the pill 2 px; a 40 px drag moved 36).
            //   press:   only the pill window's own MouseDown (DrawPillWindow), so a press another window took never starts it;
            //   drag:    once the hardware cursor is past ClickSlop from the press, the pill follows it; inside the slop it
            //            does not move at all;
            //   release: the window's MouseUp, OR this per-frame poll (a release outside the pill, or over another window,
            //            never reaches the callback), whichever comes first. A press that never dragged opens the Ledger.
            //            _pillPressed is always cleared.
            if (_pillPressed && !Input.GetMouseButton(0)) PillRelease("poll");
            if (_pillPressed)
            {
                Vector2 delta = FattyWindow.MouseScreen() - _pillPressPos;
                if (!_pillDragging && delta.sqrMagnitude > ClickSlop * ClickSlop) _pillDragging = true;
                if (_pillDragging)
                {
                    _pillRect.position = _pillRectAtPress + delta;
                    _pillPositionDirty = true;
                }
            }
            ClampPill();

            LogPillEvents(_pillRect);

            // The GUI.Window stays: it is what keeps a click on the pill from reaching the game underneath. No DragWindow.
            GUI.Window(PillWindowId, _pillRect, DrawPillWindow, GUIContent.none, GUIStyle.none);

            if (_pillPositionDirty && !_pillPressed && !Input.GetMouseButton(0))
            {
                _pillPositionDirty = false;
                float nx = Mathf.Round(_pillRect.x), ny = Mathf.Round(_pillRect.y);
                if (ConfigManager.feastPillX.Value != nx) ConfigManager.feastPillX.Value = nx;
                if (ConfigManager.feastPillY.Value != ny) ConfigManager.feastPillY.Value = ny;
            }
        }

        private static void DrawPillWindow(int id)
        {
            Matrix4x4 prevMatrix = GUI.matrix;
            Event ev = Event.current;
            Vector2 prevMouse = ev != null ? ev.mousePosition : Vector2.zero;
            GUI.matrix = Matrix4x4.identity;
            if (ev != null) ev.mousePosition = FattyWindow.MouseScreen() - _pillRect.position;
            try
            {
                Rect r = new Rect(0f, 0f, PillWidth, PillHeight);
                GUI.Box(r, "▲ " + FattyText.L("fatty_ledger_pill"), _pillStyle);
                if (ev == null || ev.button != 0) return;
                if (ev.type == EventType.MouseDown && !_pillPressed && r.Contains(ev.mousePosition) && Cursor.visible)
                {
                    _pillPressed = true;
                    _pillDragging = false;
                    _pillPressPos = FattyWindow.MouseScreen();
                    _pillRectAtPress = _pillRect.position;
                    if (ConfigManager.debugMode.Value) LogPill("press", ev, _pillRect, true);
                    ev.Use();
                }
                else if ((ev.type == EventType.MouseUp || ev.rawType == EventType.MouseUp) && _pillPressed)
                {
                    PillRelease("window");
                    if (ev.type == EventType.MouseUp) ev.Use();
                }
            }
            finally
            {
                GUI.matrix = prevMatrix;
                if (ev != null) ev.mousePosition = prevMouse;
            }
        }

        // The one way out of a press. A press that never dragged is a click: the Ledger opens on the next Layout pass (rule
        // 11; Open adds and removes whole windows). A drag leaves the new spot dirty for DrawPill's commit-on-release.
        private static void PillRelease(string by)
        {
            bool click = !_pillDragging;
            _pillPressed = false;
            _pillDragging = false;
            if (ConfigManager.debugMode.Value && Event.current != null) LogPill($"release ({by}) -> {(click ? "open" : "drag ends")}", Event.current, _pillRect, true);
            if (click)
            {
                _pillRect.position = _pillRectAtPress;   // a click never moves the pill
                Action prev = _pending;
                _pending = prev == null ? (Action)Open : prev + Open;
            }
        }

        // Rule 4 for the pill: wholly on screen (it is small, so all of it, not just a band).
        private static void ClampPill()
        {
            if (Screen.width < 1 || Screen.height < 1) return;
            _pillRect.width = PillWidth;
            _pillRect.height = PillHeight;
            _pillRect.x = Mathf.Clamp(_pillRect.x, 0f, Mathf.Max(0f, Screen.width - PillWidth));
            _pillRect.y = Mathf.Clamp(_pillRect.y, 0f, Mathf.Max(0f, Screen.height - PillHeight));
        }

        // Debug Mode only, and changes nothing: the outer handler's view of the pointer and the mouse events. Its 1.4.0 press
        // and release branches are gone (they could never fire: the events go to the pill's window), so it cannot act twice.
        private static void LogPillEvents(Rect pill)
        {
            if (!ConfigManager.debugMode.Value) return;
            Event e = Event.current;
            if (e == null) return;
            bool inside = pill.Contains(FattyWindow.MouseScreen());
            if (inside != _pillHovering)
            {
                _pillHovering = inside;
                LogPill(inside ? "hover ENTER" : "hover EXIT", e, pill, inside);
            }
            if (e.type == EventType.MouseDown || e.type == EventType.MouseUp ||
                e.rawType == EventType.MouseDown || e.rawType == EventType.MouseUp)
                LogPill($"outer {e.type}/{e.rawType} btn={e.button}", e, pill, inside);
        }

        // Debug Mode only: IMGUI's pointer next to the hardware one, so a pill that will not open says why.
        private static void LogPill(string what, Event e, Rect pill, bool inside)
        {
            Vector3 hw = Input.mousePosition;
            FattyPlugin.Instance.Log.LogInfo(
                $"Fatty pill [{what}]: imgui={e.mousePosition} input={(Vector2)hw} flipped={FattyWindow.MouseScreen()} " +
                $"screen={Screen.width}x{Screen.height} pill={pill} inside={inside} pressed={_pillPressed} " +
                $"cursorVisible={Cursor.visible} lockState={Cursor.lockState} hotControl={GUIUtility.hotControl} open={_open}");
        }

        // ---- the Ledger's body (window-local GUILayout, inside FattyWindow's scroll view) ----------

        private static void DrawBody()
        {
            DrawStomachSection();
            GUILayout.Space(8f);
            DrawMilestoneSection();
            GUILayout.Space(8f);
            DrawFeastLogSection();
            GUILayout.Space(4f);
        }

        // Stomach breakdown: one row per distinct food, stacked items collapsed behind a header that expands into the
        // per-stack detail on click.
        private static void DrawStomachSection()
        {
            // The Puke button lives on the heading of the section it acts on.
            GUILayout.BeginHorizontal();
            GUILayout.Label(FattyText.L("fatty_ledger_stomach"), GiltFrameTheme.Header);
            if (PukeAction.Enabled && HudPatches.GroupCount > 0)
            {
                GUILayout.FlexibleSpace();
                // Two clicks: this throws away every slot at once and there is no undo. Queued (rule 11): emptying the
                // stomach removes rows below this button in the same pass.
                bool armed = PukeAction.Armed;
                var content = new GUIContent(FattyText.L(armed ? "fatty_ledger_puke_armed" : "fatty_ledger_puke"),
                    FattyText.L("fatty_ledger_puke_tip"));
                if (GUILayout.Button(content, armed ? _pukeArmedStyle : _pukeBtnStyle))
                    _pending = PukeAction.Click;
            }
            GUILayout.EndHorizontal();

            if (HudPatches.GroupCount == 0)
            {
                GUILayout.Label(FattyText.L("fatty_ledger_empty"), GiltFrameTheme.Note);
                return;
            }

            for (int gi = 0; gi < HudPatches.GroupCount; gi++)
            {
                HudPatches.FoodGroup g = HudPatches.Groups[gi];
                if (g?.Rep == null || g.Members.Count == 0) continue;

                string name = FoodBreakdownUI.ResolveDisplayName(g.Rep);
                TryGetIcon(g.Rep, out Texture2D icon, out Rect iconUv);

                if (g.Count <= 1)
                {
                    PlayerPatches.FoodContribution only = g.Members[0];
                    GUILayout.BeginHorizontal();
                    DrawIcon(icon, iconUv);
                    GUILayout.Label(FormatMemberLine(name + "  -  ", only, -1, 0f), _wrappingValueStyle);
                    GUILayout.EndHorizontal();
                    continue;
                }

                string key = PlayerPatches.ResolvePrefabName(g.Rep) ?? name;
                bool expanded = _stomachExpanded.TryGetValue(key, out bool v) && v;

                string header = (expanded ? "▼ " : "▶ ") + FattyText.L("fatty_ledger_group", name, g.Count,
                    FoodBreakdownUI.FormatTime(g.ActiveTime), FoodBreakdownUI.FormatTime(g.TotalTime));

                GUILayout.BeginHorizontal();
                DrawIcon(icon, iconUv);
                if (GUILayout.Button(new GUIContent(header, FattyText.L("fatty_ledger_group_tip")), _foldoutStyle))
                    _pending = () => _stomachExpanded[key] = !expanded;
                GUILayout.EndHorizontal();

                if (!expanded) continue;

                for (int i = 0; i < g.Members.Count; i++)
                {
                    PlayerPatches.FoodContribution c = g.Members[i];
                    string prefix = "     " + (i + 1) + ". ";
                    GUILayout.Label(FormatMemberLine(prefix, c, c.StackIndex, c.Multiplier), _smallLabelStyle);
                }
            }
        }

        // Icons come straight off the eaten item's own Sprite, drawn by texcoord crop because Valheim packs item icons
        // into a shared atlas.
        private static bool TryGetIcon(Player.Food food, out Texture2D tex, out Rect uv)
        {
            tex = null;
            uv = default;

            Sprite sprite = food?.m_item?.GetIcon();
            if (sprite == null || sprite.texture == null) return false;

            tex = sprite.texture;
            // textureRect, not rect: Valheim's item icons are packed into a sprite atlas, where sprite.rect is the sprite's
            // place in its ORIGINAL texture and textureRect its place in the atlas texture that sprite.texture returns. Using
            // rect drew a sliver of some other part of the atlas (an in-game screenshot, 2026-12-04, showed a corner mark
            // instead of the food). textureRect throws for a tightly packed sprite; rect is right for an unpacked one.
            Rect r;
            try { r = sprite.packed ? sprite.textureRect : sprite.rect; }
            catch { r = sprite.rect; }
            uv = new Rect(r.x / tex.width, r.y / tex.height, r.width / tex.width, r.height / tex.height);
            return true;
        }

        private static void DrawIcon(Texture2D tex, Rect uv)
        {
            Rect r = GUILayoutUtility.GetRect(IconSize, IconSize, GUILayout.Width(IconSize), GUILayout.Height(IconSize));
            if (tex != null) GUI.DrawTextureWithTexCoords(r, tex, uv);
        }

        private static string FormatMemberLine(string prefix, PlayerPatches.FoodContribution c, int stackIndex, float multiplier)
        {
            _sb.Clear();
            _sb.Append(prefix).Append(FattyText.L("fatty_ledger_left", FoodBreakdownUI.FormatTime(c.Food.m_time)));
            if (stackIndex >= 0)
                _sb.Append("  ").Append(FattyText.L("fatty_ledger_stack", stackIndex + 1, Mathf.RoundToInt(multiplier * 100f)));
            if (c.Hp > 0.01f) _sb.Append("  ").Append(FattyText.L("fatty_ledger_hp", c.Hp.ToString("0.#")));
            if (c.Stamina > 0.01f) _sb.Append("  ").Append(FattyText.L("fatty_ledger_sta", c.Stamina.ToString("0.#")));
            if (c.Eitr > 0.01f) _sb.Append("  ").Append(FattyText.L("fatty_ledger_eitr", c.Eitr.ToString("0.#")));
            return _sb.ToString();
        }

        private static void DrawMilestoneSection()
        {
            var foldout = new GUIContent((_milestonesOpen ? "▼ " : "▶ ") + FattyText.L("fatty_ledger_milestones"),
                FattyText.L("fatty_ledger_milestones_tip"));
            if (GUILayout.Button(foldout, _foldoutStyle))
                _pending = () => _milestonesOpen = !_milestonesOpen;

            if (!_milestonesOpen) return;

            Player player = Player.m_localPlayer;
            if (player == null)
            {
                GUILayout.Label(FattyText.L("fatty_ledger_no_player"), GiltFrameTheme.Note);
                return;
            }

            var counts = MilestoneStore.Load(player);

            // Meat/Sweet/Eitr/Fish alternate reward types across their 3 tiers, so each earned tier's own award is listed.
            DrawAlternatingMilestoneLine(FoodMilestones.CategoryLabel(FoodMilestones.CategoryMeat), counts, FoodMilestones.CategoryMeat);
            DrawAlternatingMilestoneLine(FoodMilestones.CategoryLabel(FoodMilestones.CategorySweet), counts, FoodMilestones.CategorySweet);
            DrawAlternatingMilestoneLine(FoodMilestones.CategoryLabel(FoodMilestones.CategoryEitr), counts, FoodMilestones.CategoryEitr);
            DrawAlternatingMilestoneLine(FoodMilestones.CategoryLabel(FoodMilestones.CategoryFish), counts, FoodMilestones.CategoryFish);

            // Produce grants the SAME reward type on every tier, so one cumulative total reads better.
            int vegEaten = MilestoneStore.Get(counts, FoodMilestones.CategoryProduce);
            int vegTiers = FoodMilestones.TiersEarned(vegEaten);
            _sb.Clear();
            _sb.Append(FattyText.L("fatty_ledger_eaten", FoodMilestones.CategoryLabel(FoodMilestones.CategoryProduce), vegEaten));
            if (vegTiers > 0)
            {
                float mult = 1f;
                for (int t = 1; t <= vegTiers; t++) mult *= FoodMilestones.RegenForTier(t);
                _sb.Append("  -  ").Append(FattyText.L("fatty_ledger_tier", vegTiers)).Append(", ")
                   .Append(FattyText.L("fatty_ledger_produce_regen", ((mult - 1f) * 100f).ToString("0.#")));
            }
            GUILayout.Label(_sb.ToString(), _wrappingValueStyle);

            GUILayout.Space(4f);

            int totalEaten = 0;
            foreach (var kv in counts) totalEaten += kv.Value;

            // Unclassified food counts toward Fatness, so it is shown whenever there is any: otherwise the axis totals
            // never add up to the Fatness line with nothing on screen to explain the gap.
            int unknownEaten = MilestoneStore.Get(counts, CategoryManager.UnknownCategory);
            if (unknownEaten > 0)
                GUILayout.Label(FattyText.L("fatty_ledger_unclassified", unknownEaten), _wrappingValueStyle);

            DrawAlternatingMilestoneLine(FattyText.L("fatty_ledger_fatness_all"), null, "Fatness", totalEatenOverride: totalEaten,
                tiersOverride: FoodMilestones.FatnessTiersEarned(totalEaten), bold: true);
        }

        // "<label>: N eaten  -  tier T, <tier1 award>, <tier2 award>, ..." joined from FoodMilestones.DescribeTierAward, so
        // the display always matches whatever each tier actually grants.
        private static void DrawAlternatingMilestoneLine(string label, Dictionary<string, int> counts, string category,
            int totalEatenOverride = -1, int tiersOverride = -1, bool bold = false)
        {
            int eaten = totalEatenOverride >= 0 ? totalEatenOverride : MilestoneStore.Get(counts, category);
            int tiers = tiersOverride >= 0 ? tiersOverride : FoodMilestones.TiersEarned(eaten);

            _sb.Clear();
            _sb.Append(FattyText.L("fatty_ledger_eaten", label, eaten));
            if (tiers > 0)
            {
                _sb.Append("  -  ").Append(FattyText.L("fatty_ledger_tier", tiers)).Append(", ");
                for (int t = 1; t <= tiers; t++)
                {
                    if (t > 1) _sb.Append(", ");
                    _sb.Append(FoodMilestones.DescribeTierAward(category, t));
                }
            }
            GUILayout.Label(_sb.ToString(), bold ? _wrappingHeaderStyle : _wrappingValueStyle);
        }

        private static void DrawFeastLogSection()
        {
            var foldout = new GUIContent((_feastLogOpen ? "▼ " : "▶ ") + FattyText.L("fatty_ledger_log"),
                FattyText.L("fatty_ledger_log_tip"));
            if (GUILayout.Button(foldout, _foldoutStyle))
                _pending = () => _feastLogOpen = !_feastLogOpen;

            if (!_feastLogOpen) return;

            Player player = Player.m_localPlayer;
            if (player == null)
            {
                GUILayout.Label(FattyText.L("fatty_ledger_no_player"), GiltFrameTheme.Note);
                return;
            }

            Dictionary<string, int> counts = FoodLifetimeLog.Load(player);
            if (counts.Count == 0)
            {
                GUILayout.Label(FattyText.L("fatty_ledger_log_none"), GiltFrameTheme.Note);
                return;
            }

            var entries = new List<KeyValuePair<string, int>>(counts);
            entries.Sort((a, b) => b.Value.CompareTo(a.Value));

            EnsureItemCache();
            foreach (var kv in entries)
                GUILayout.Label(ResolveLifetimeDisplayName(kv.Key) + "   x" + kv.Value, _feastLogStyle);
        }

        private static string ResolveLifetimeDisplayName(string prefabName)
        {
            if (_itemPrefabCache != null && _itemPrefabCache.TryGetValue(prefabName, out GameObject prefab) && prefab != null)
            {
                var itemData = prefab.GetComponent<ItemDrop>()?.m_itemData;
                if (itemData?.m_shared != null)
                    return FoodBreakdownUI.Localize(itemData.m_shared.m_name);
            }
            return prefabName;
        }

        // Built lazily on first open: by then the player has spawned and ObjectDB is fully populated (modded food too).
        private static void EnsureItemCache()
        {
            if (_itemPrefabCache != null && _itemPrefabCache.Count > 0) return;

            var db = ObjectDB.instance;
            if (db == null || db.m_items == null) return;

            _itemPrefabCache = new Dictionary<string, GameObject>();
            foreach (GameObject item in db.m_items)
            {
                if (item == null) continue;
                _itemPrefabCache[item.name] = item;
            }
        }

        // ---- styles ------------------------------------------------------------

        private static void EnsureStyles()
        {
            if (_stylesReady && _pillStyle?.normal.background != null) return;

            _pillStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = GiltFrameTheme.Header.fontSize,
                fontStyle = FontStyle.Bold,
                font = GiltFrameTheme.Header.font,
                alignment = TextAnchor.MiddleCenter
            };
            _pillStyle.normal.textColor = GiltFrameTheme.Gold;
            _pillStyle.normal.background = MakeTex(new Color(0.05f, 0.045f, 0.03f, 0.95f));
            _pillStyle.hover.textColor = GiltFrameTheme.GoldBright;
            _pillStyle.hover.background = _pillStyle.normal.background;
            _pillStyle.active.textColor = GiltFrameTheme.GoldBright;
            _pillStyle.active.background = _pillStyle.normal.background;

            // Puke: a real button (the one destructive control in the window), sickly green, blood-red once armed.
            _pukeBtnStyle = new GUIStyle(GiltFrameTheme.Button)
            {
                fontSize = Mathf.Max(6, GiltFrameTheme.Value.fontSize),
                padding = new RectOffset(10, 10, 3, 3)
            };
            _pukeBtnStyle.normal.textColor = new Color(0.62f, 0.78f, 0.36f);
            _pukeBtnStyle.hover.textColor = new Color(0.78f, 0.95f, 0.45f);
            _pukeArmedStyle = new GUIStyle(_pukeBtnStyle);
            _pukeArmedStyle.normal.textColor = new Color(0.95f, 0.35f, 0.30f);
            _pukeArmedStyle.hover.textColor = new Color(1f, 0.5f, 0.42f);

            // A clickable row that reads like plain text, not a button. Wraps: a long food name in German must not clip.
            _foldoutStyle = new GUIStyle(GiltFrameTheme.Header)
            {
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(2, 2, 2, 2),
                wordWrap = true
            };
            _foldoutStyle.normal.background = null;
            _foldoutStyle.hover.textColor = GiltFrameTheme.GoldBright;
            _foldoutStyle.hover.background = null;
            _foldoutStyle.active.textColor = GiltFrameTheme.GoldBright;
            _foldoutStyle.active.background = null;

            // Per-stack rows and Feast Log rows: Value's bright parchment, a size down (CLAUDE.md, 1.1.5).
            _smallLabelStyle = new GUIStyle(GiltFrameTheme.Value) { fontSize = Mathf.Max(6, GiltFrameTheme.Value.fontSize - 1), wordWrap = true };
            _feastLogStyle = new GUIStyle(GiltFrameTheme.Value) { fontSize = Mathf.Max(6, GiltFrameTheme.Value.fontSize - 1) };

            // GiltFrameTheme's text styles are wordWrap=false/clipping=Clip; milestone lines and translations run long.
            _wrappingValueStyle = new GUIStyle(GiltFrameTheme.Value) { wordWrap = true };
            _wrappingHeaderStyle = new GUIStyle(GiltFrameTheme.Header) { wordWrap = true };

            // Claimed at the END: set first, anything throwing partway left permanently-null styles (1.1.10).
            _stylesReady = true;
        }

        // HideAndDontSave: without it Unity collects these on the next scene load and the pill draws from a destroyed
        // texture for the rest of the session (1.1.10). The pill is the way into the Ledger, so it must not vanish.
        private static Texture2D MakeTex(Color c)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixel(0, 0, c);
            tex.Apply();
            return tex;
        }
    }
}
