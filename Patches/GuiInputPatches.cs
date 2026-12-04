using HarmonyLib;
using UnityEngine;

namespace Fatty.Patches
{
    // Menus schema v2 rule 8, option (a) (libs-Tools/IMPLEMENTATIONS/MENUS-SCHEMA-V2.md), copied from Let It Grow 0.4.1's
    // Patches/GuiInputPatches.cs: while the Feast Ledger is open it is MODAL on its own. The cursor is free and visible,
    // the player cannot move, attack, use the hotbar or look, and the mouse wheel does not zoom the camera.
    //
    // Before 1.4.0 the Ledger had no gate at all: it was only clickable while the inventory freed the cursor, so every
    // click on it also reached the inventory underneath (Let It Grow's "dropped outside" bug, same cause). Now the Ledger
    // closes the inventory when it opens and closes itself when any vanilla menu comes up (rule 9, FeastLedgerGui).
    //
    // Option (b) (a StoreGui.IsVisible postfix) is for windows that are shops; the Ledger is not one.
    public static class GuiInputPatches
    {
        public static bool AnyOpen => FeastLedgerGui.IsOpen;

        // Vanilla relocks the cursor every frame unless one of ITS OWN windows is visible. Skip vanilla's body while the
        // Ledger is open instead of letting it lock and then unlocking after it: a lock-then-unlock flip within one frame
        // makes remote-play hosts re-capture the pointer (Let It Grow 0.0.10 field report).
        [HarmonyPatch(typeof(GameCamera), nameof(GameCamera.UpdateMouseCapture))]
        public static class GameCamera_UpdateMouseCapture_Patch
        {
            [HarmonyPrefix]
            public static bool Prefix()
            {
                if (!AnyOpen) return true;
                EnforceFreeCursor();
                return false;
            }

            [HarmonyPostfix]
            public static void Postfix() => EnforceFreeCursor();
        }

        // Also called from FattyPlugin.OnGUI, which runs after every Update/LateUpdate writer in the frame, so it wins
        // against another mod's per-frame relock too. Writes only on change: a no-op Cursor write is still an engine call
        // a streaming layer may react to.
        public static void EnforceFreeCursor()
        {
            if (!AnyOpen) return;
            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;
        }

        // Player.TakeInput gates attacks, hotbar, interaction AND camera look; PlayerController's gates movement.
        [HarmonyPatch(typeof(Player), "TakeInput")]
        public static class Player_TakeInput_Patch
        {
            [HarmonyPostfix]
            public static void Postfix(ref bool __result) => __result &= !AnyOpen;
        }

        [HarmonyPatch(typeof(PlayerController), "TakeInput")]
        public static class PlayerController_TakeInput_Patch
        {
            [HarmonyPostfix]
            public static void Postfix(ref bool __result) => __result &= !AnyOpen;
        }

        // GameCamera.UpdateCamera reads the wheel for zoom without asking TakeInput, so scrolling the Ledger's lists would
        // also zoom the camera. The wheel reads 0 to the game while the Ledger is open; IMGUI scroll views read
        // Event.ScrollWheel, not ZInput, so they still scroll. Patched on the private Internal_ method, not the public
        // one-line wrapper, which is small enough for the JIT to inline past a patch.
        [HarmonyPatch(typeof(ZInput), "Internal_GetMouseScrollWheel")]
        public static class ZInput_MouseScrollWheel_Patch
        {
            [HarmonyPostfix]
            public static void Postfix(ref float __result)
            {
                if (AnyOpen) __result = 0f;
            }
        }

        // Rule 8b: Esc closes the Ledger, not the Ledger AND the pause menu. Menu.Update reads the same Esc (decompile
        // 1.0.32 Menu.cs:388-391), and Plugin.Update may run before or after it, so Menu.Show is refused both while the
        // Ledger is open and on the frame Esc closed it.
        [HarmonyPatch(typeof(Menu), nameof(Menu.Show))]
        public static class Menu_Show_Patch
        {
            [HarmonyPrefix]
            public static bool Prefix() => !AnyOpen && Time.frameCount != FeastLedgerGui.ClosedByEscFrame;
        }
    }
}
