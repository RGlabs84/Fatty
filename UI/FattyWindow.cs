using System;
using BepInEx.Configuration;
using Fatty.L10n;
using SharedUI;
using UnityEngine;

namespace Fatty.UI
{
    /// <summary>
    /// Menus schema v2 (1.4.0; libs-Tools/IMPLEMENTATIONS/MENUS-SCHEMA-V2.md): the window Fatty's Feast Ledger is drawn in.
    /// Copied from Njord 2.1.2's HUD/NjordWindow.cs (with its rule-10b fix to Draw) and changed in three places:
    ///   - a corner resize grip (Fatty's Ledger always had one, and its lists run long): width and height are two more
    ///     local config entries, written once when the grip is let go;
    ///   - the display-scale fix from 1.1.10 (GUI.matrix reset + hardware-cursor mouse) is applied INSIDE the callback,
    ///     because Unity runs the callback after the OnGUI that called GUI.Window has returned (rule 10b), so a fix
    ///     applied around the GUI.Window call alone never reached the controls;
    ///   - Fatty's text (FattyText) and the shared theme with Fatty's own font delta.
    /// Rules held here: 1 (real GUI.Window, theme draws the frame), 2 (drag by any empty part, DragWindow last),
    /// 3 (spot written once, on release), 4 (kept on screen), 5 (never taller or wider than the screen, body scrolls),
    /// 6 (Close + footer), 7 (floating tooltip), 10b (flags read at the start of the next Draw).
    /// Rules 8, 9, 11, 12 belong to the owner (FeastLedgerGui + Patches/GuiInputPatches).
    /// </summary>
    public sealed class FattyWindow
    {
        private const float GripSize = 16f;

        private readonly int _id;
        private readonly float _minWidth, _maxWidth, _minHeight, _maxHeight;
        private readonly Func<ConfigEntry<float>> _x, _y, _w, _h;

        private Rect _rect;
        private bool _positionDirty;
        private Vector2 _bodyScroll;
        private Action _header, _body;
        private string _title, _status;
        private bool _closeClicked;

        // Resize: the press is taken in the callback, the drag is followed from the hardware cursor in Draw (the cursor
        // leaves the window while the grip is dragged outward, so the window's own events cannot follow it).
        private bool _resizePressed;
        private bool _resizing;
        private Vector2 _resizeStartMouse;
        private Vector2 _resizeStartSize;

        private static GUIStyle _statusStyle, _tooltipStyle, _gripStyle;
        private static Texture2D _tooltipBg, _gripTex;

        public FattyWindow(string name, float minWidth, float maxWidth, float minHeight, float maxHeight,
            Func<ConfigEntry<float>> x, Func<ConfigEntry<float>> y, Func<ConfigEntry<float>> w, Func<ConfigEntry<float>> h)
        {
            _id = ("Fatty_" + name).GetStableHashCode();
            _minWidth = minWidth; _maxWidth = maxWidth;
            _minHeight = minHeight; _maxHeight = maxHeight;
            _x = x; _y = y; _w = w; _h = h;
            _rect = new Rect(0f, 0f, minWidth, minHeight);
        }

        public Rect Rect => _rect;

        /// <summary>Where it was left (or centred), at the size it was left; then onto the screen.</summary>
        public void Open()
        {
            _bodyScroll = Vector2.zero;
            _positionDirty = false;
            _closeClicked = false;
            _resizePressed = false;
            _resizing = false;

            _rect.width = Mathf.Clamp(_w()?.Value ?? _minWidth, _minWidth, _maxWidth);
            _rect.height = Mathf.Clamp(_h()?.Value ?? _minHeight, _minHeight, _maxHeight);
            FitSize();
            float x = _x()?.Value ?? -1f;
            float y = _y()?.Value ?? -1f;
            _rect.x = x >= 0f ? x : (Screen.width - _rect.width) * 0.5f;
            _rect.y = y >= 0f ? y : (Screen.height - _rect.height) * 0.5f;
            FitToScreen();
        }

        /// <summary>From the owner's close: keeps a spot that was dragged but never released over the window.</summary>
        public void Closing()
        {
            if (_resizing) EndResize();
            SavePositionIfMoved();
        }

        /// <summary>
        /// Draws the window. <paramref name="header"/> (may be null) stays put at the top; <paramref name="body"/> lays out
        /// the contents (GUILayout, window-local) in a scroll view; <paramref name="status"/> (may be null) sits under it,
        /// above the Close button. Returns true when Close was clicked (in an earlier pass: rule 10b): the caller closes
        /// AFTER this returns, never inside the layout.
        /// </summary>
        public bool Draw(string title, Action header, Action body, string status)
        {
            GiltFrameTheme.EnsureBuilt(GiltFrameTheme.Gold, 1f, Configuration.ConfigManager.feastLedgerFontSizeDelta.Value);

            _title = title;
            _header = header;
            _body = body;
            _status = status;

            // Rule 10b: the callback of pass N ran after pass N's Draw returned, so its flags are read here, in pass N+1.
            bool closeClicked = _closeClicked;
            _closeClicked = false;
            if (_resizePressed)
            {
                _resizePressed = false;
                _resizing = true;
            }
            if (_resizing) FollowResize();

            FitToScreen();
            Rect before = _rect;
            _rect = GUI.Window(_id, _rect, DrawWindow, GUIContent.none, GUIStyle.none);
            if (_rect.x != before.x || _rect.y != before.y)
            {
                FitToScreen();
                _positionDirty = true;
            }
            if (_positionDirty && !Input.GetMouseButton(0))
                SavePositionIfMoved();

            return closeClicked;
        }

        private void DrawWindow(int id)
        {
            // 1.4.1: GUI.tooltip is IMGUI's ONE global string, not this window's. Nothing cleared it, so with the mouse still a
            // tip left by a closed window (any mod's, Fatty's own included) was drawn by this one until the mouse moved (found in
            // Away from Home, f164d54). Cleared first, a tip is drawn only when a control set it in this window's own pass.
            GUI.tooltip = string.Empty;
            // 1.1.10's display-scale fix, here because this is where the controls hit-test (see the class comment). In a
            // loaded profile a mouse-event pass can arrive with GUI.matrix carrying a 1.1 scale and a skewed pointer while
            // repaints do not, so buttons highlighted but would not click. Identity matrix + the hardware cursor in
            // window-local coordinates makes hover and click agree; both are put back for whatever draws next.
            Matrix4x4 prevMatrix = GUI.matrix;
            Event ev = Event.current;
            Vector2 prevMouse = ev != null ? ev.mousePosition : Vector2.zero;
            GUI.matrix = Matrix4x4.identity;
            if (ev != null) ev.mousePosition = MouseScreen() - _rect.position;

            try
            {
                Rect win = new Rect(0f, 0f, _rect.width, _rect.height);
                GiltFrameTheme.DrawWindow(win, _title);

                Rect body = GiltFrameTheme.Body(win);
                GUILayout.BeginArea(body);
                GUILayout.BeginVertical();

                // A fixed header, the body in a scroll view that takes the room that is left, then a fixed status line.
                try { _header?.Invoke(); }
                catch (Exception e) { Warn(e); }

                _bodyScroll = GUILayout.BeginScrollView(_bodyScroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar,
                    GUIStyle.none, GUILayout.ExpandHeight(true));
                try { _body?.Invoke(); }
                catch (Exception e) { Warn(e); }
                GUILayout.EndScrollView();

                if (!string.IsNullOrEmpty(_status))
                {
                    GUILayout.Space(4f);
                    GUILayout.Label(_status, StatusStyle);
                }

                GUILayout.Space(4f);
                GUILayout.BeginHorizontal();
                GUILayout.FlexibleSpace();
                string close = FattyText.L("fatty_ui_close");
                float closeWidth = Mathf.Max(140f, GiltFrameTheme.Button.CalcSize(new GUIContent(close)).x + 24f);
                if (GUILayout.Button(new GUIContent(close, FattyText.L("fatty_ui_close_tip")), GiltFrameTheme.Button, GUILayout.Width(closeWidth)))
                    _closeClicked = true;
                GUILayout.Space(GripSize + 4f);   // keep the button clear of the resize grip
                GUILayout.EndHorizontal();

                GUILayout.EndVertical();
                GUILayout.EndArea();

                // The frame's own footer strip, where every VikingOS window puts its dismissal hint.
                GUI.Label(GiltFrameTheme.FooterLine(win), FattyText.L("fatty_ui_footer"), GiltFrameTheme.Footer);

                DrawResizeGrip(win);
                DrawFloatingTooltip(win);

                // LAST, over the whole window: only a press on empty panel (title, frame, labels, gaps) starts a drag.
                GUI.DragWindow(new Rect(0f, 0f, win.width, win.height));
            }
            finally
            {
                GUI.matrix = prevMatrix;
                if (ev != null) ev.mousePosition = prevMouse;
            }
        }

        // Inside the frame's band, bottom-right. Drawn before DragWindow and it Uses its own MouseDown, so a press on the
        // grip resizes rather than drags.
        private void DrawResizeGrip(Rect win)
        {
            Rect grip = new Rect(win.width - GiltFrameTheme.Band - GripSize, win.height - GiltFrameTheme.Band - GripSize,
                GripSize, GripSize);
            GUI.Box(grip, new GUIContent(string.Empty, FattyText.L("fatty_ui_resize_tip")), GripStyle);

            Event e = Event.current;
            if (e != null && e.type == EventType.MouseDown && e.button == 0 && grip.Contains(e.mousePosition))
            {
                _resizePressed = true;
                _resizeStartMouse = MouseScreen();
                _resizeStartSize = new Vector2(_rect.width, _rect.height);
                e.Use();
            }
        }

        private void FollowResize()
        {
            if (!Input.GetMouseButton(0))
            {
                EndResize();
                return;
            }
            Vector2 delta = MouseScreen() - _resizeStartMouse;
            _rect.width = Mathf.Clamp(_resizeStartSize.x + delta.x, _minWidth, _maxWidth);
            _rect.height = Mathf.Clamp(_resizeStartSize.y + delta.y, _minHeight, _maxHeight);
            FitSize();
        }

        // Written once, on release, and only when the rounded value changed (rule 3's reason applies to size too).
        private void EndResize()
        {
            _resizing = false;
            ConfigEntry<float> w = _w(), h = _h();
            float nw = Mathf.Round(_rect.width), nh = Mathf.Round(_rect.height);
            if (w != null && w.Value != nw) w.Value = nw;
            if (h != null && h.Value != nh) h.Value = nh;
        }

        // Rule 5: never wider or taller than the screen (the body scrolls instead).
        private void FitSize()
        {
            if (Screen.width < 1 || Screen.height < 1) return;   // alt-tab can report a 0-sized screen for a frame
            _rect.width = Mathf.Min(_rect.width, Mathf.Max(_minWidth * 0.5f, Screen.width));
            _rect.height = Mathf.Min(_rect.height, Mathf.Max(200f, Screen.height));
        }

        // Rule 4: kept on the screen. Bounds ordered with Max so repeated application settles (Mathf.Clamp with
        // min > max alternates, which would defeat the write-on-release gate; CLAUDE.md, 1.1.10).
        private void FitToScreen()
        {
            if (Screen.width < 1 || Screen.height < 1) return;
            FitSize();
            _rect.x = Mathf.Clamp(_rect.x, 0f, Mathf.Max(0f, Screen.width - _rect.width));
            _rect.y = Mathf.Clamp(_rect.y, 0f, Mathf.Max(0f, Screen.height - _rect.height));
        }

        private void SavePositionIfMoved()
        {
            if (!_positionDirty) return;
            _positionDirty = false;

            ConfigEntry<float> x = _x(), y = _y();
            if (x == null || y == null) return;

            float nx = Mathf.Round(_rect.x), ny = Mathf.Round(_rect.y);
            if (x.Value != nx) x.Value = nx;
            if (y.Value != ny) y.Value = ny;
        }

        /// <summary>The hardware cursor in IMGUI screen space (top-down): no GUI matrix between it and the driver.</summary>
        public static Vector2 MouseScreen()
        {
            Vector3 hw = Input.mousePosition;
            return new Vector2(hw.x, Screen.height - hw.y);
        }

        // GUI.tooltip is only filled in the repaint pass AFTER the hovered control drew, so this runs last in the window.
        // Window-local coordinates, clamped inside the window, flipped above the cursor when there is no room below.
        /// <summary>The last tip this window drew on a Repaint, and the frame, for the client autotest (U13, U14).</summary>
        internal static string LastTipDrawn;
        internal static int LastTipFrame = -1;

        private static void DrawFloatingTooltip(Rect win)
        {
            if (string.IsNullOrEmpty(GUI.tooltip)) return;
            if (Event.current.type == EventType.Repaint) { LastTipDrawn = GUI.tooltip; LastTipFrame = Time.frameCount; }

            if (_tooltipStyle == null || _tooltipBg == null || _tooltipStyle.font != GiltFrameTheme.Note.font)
            {
                if (_tooltipBg == null)
                {
                    _tooltipBg = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                    _tooltipBg.SetPixel(0, 0, new Color(0.10f, 0.08f, 0.05f, 0.97f));
                    _tooltipBg.Apply();
                }
                _tooltipStyle = new GUIStyle(GiltFrameTheme.Note)
                {
                    wordWrap = true,
                    padding = new RectOffset(9, 9, 7, 7),
                };
                _tooltipStyle.normal.background = _tooltipBg;
                _tooltipStyle.normal.textColor = new Color(0.92f, 0.87f, 0.74f, 1f);
            }

            var content = new GUIContent(GUI.tooltip);
            float width = Mathf.Min(300f, win.width - 24f);
            float height = _tooltipStyle.CalcHeight(content, width);
            Vector2 mouse = Event.current.mousePosition;

            var box = new Rect(mouse.x + 16f, mouse.y + 24f, width, height);
            if (box.xMax > win.width - 8f) box.x = Mathf.Max(8f, win.width - 8f - width);
            if (box.yMax > win.height - 8f) box.y = mouse.y - height - 10f;

            GUI.Label(box, content, _tooltipStyle);
        }

        /// <summary>The status line: wrapped, so a long translation stays inside.</summary>
        private static GUIStyle StatusStyle
        {
            get
            {
                if (_statusStyle == null || _statusStyle.font != GiltFrameTheme.Key.font || _statusStyle.fontSize != GiltFrameTheme.Key.fontSize)
                    _statusStyle = new GUIStyle(GiltFrameTheme.Key) { wordWrap = true };
                return _statusStyle;
            }
        }

        // HideAndDontSave: without it Unity collects the texture on the next scene load and the grip draws from a
        // destroyed texture for the rest of the session (CLAUDE.md, 1.1.10).
        private static GUIStyle GripStyle
        {
            get
            {
                if (_gripStyle == null || _gripTex == null)
                {
                    if (_gripTex == null)
                    {
                        _gripTex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                        _gripTex.SetPixel(0, 0, GiltFrameTheme.Metal(0.85f));
                        _gripTex.Apply();
                    }
                    _gripStyle = new GUIStyle { border = new RectOffset(0, 0, 0, 0) };
                    _gripStyle.normal.background = _gripTex;
                }
                return _gripStyle;
            }
        }

        private static void Warn(Exception e) => FattyPlugin.Instance?.Log.LogWarning($"Fatty [Window] {e.Message}");
    }
}
