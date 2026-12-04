// Into a single-player world without the menus, and the player helpers every phase uses.
// Copied from Njord's tools/njord-autotest/src/WorldEntry.cs (2026-12-04) without its open-water search: Fatty needs
// only a player standing in a loaded world.
using System;
using System.Collections;
using UnityEngine;

namespace FattyAutoTest
{
    public partial class AutoTest
    {
        static PlayerProfile EnsureCharacter()
        {
            var profile = new PlayerProfile(CharacterFile, FileHelpers.FileSource.Local);
            if (!profile.Load())
            {
                profile = new PlayerProfile(CharacterFile, FileHelpers.FileSource.Local);
                profile.SetName("Fattytester");
            }
            profile.m_firstSpawn = false;
            profile.Save();
            return profile;
        }

        IEnumerator PhaseA()
        {
            const string guid = "wubarrk.fatty";
            bool loaded = BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey(guid);
            Check(loaded, "plugin loaded", loaded ? guid + " " + BepInEx.Bootstrap.Chainloader.PluginInfos[guid].Metadata.Version : "not in Chainloader.PluginInfos");
            string want = Environment.GetEnvironmentVariable("FT_AUTOTEST_VERSION");
            if (loaded && !string.IsNullOrEmpty(want))
            {
                string got = BepInEx.Bootstrap.Chainloader.PluginInfos[guid].Metadata.Version.ToString();
                Check(got == want, "the version under test is the one packed", $"loaded {got}, csproj {want}");
            }
            yield break;
        }

        IEnumerator EnterWorld()
        {
            inWorld = false;
            var profile = EnsureCharacter();
            Game.SetProfile(profile.GetFilename(), profile.m_fileSource);
            SaveSystem.ClearWorldListCache(true);

            global::World world;
            if (SaveSystem.TryGetSaveByName(WorldName, SaveDataType.World, out var save) && !save.IsDeleted)
            {
                world = global::World.LoadWorld(save);
                if (world.m_dataError != global::World.SaveDataError.None)
                {
                    Result("FAIL", "load world", $"{WorldName}: data error {world.m_dataError}");
                    yield break;
                }
            }
            else
            {
                world = new global::World(WorldName, WorldSeed) { m_fileSource = FileHelpers.FileSource.Local };
                SaveSystem.SetSaveNumber(0u);
                world.SaveWorldFWLData(DateTime.Now);
                Log($"world {WorldName} created (seed {WorldSeed})");
            }

            FejdStartup.instance.m_world = world;
            ZNet.m_onlineBackend = OnlineBackendType.Steamworks;
            ZNet.SetServer(true, false, false, world.m_name, "", world);
            ZNet.ResetServerHost();
            FejdStartup.instance.LoadMainScene();

            float t0 = Time.realtimeSinceStartup;
            yield return WaitFor(() => Player.m_localPlayer != null && ZoneSystem.instance != null && ZoneSystem.instance.IsActiveAreaLoaded()
                                       && !Player.m_localPlayer.IsTeleporting(), 900f);
            if (!waitOk)
            {
                Result("FAIL", "spawn", "no player in a loaded world within 900 s");
                yield break;
            }
            Result("PASS", "spawn", $"player in the world after {Time.realtimeSinceStartup - t0:0} s");
            yield return Sec(8f);

            Player p = Player.m_localPlayer;
            p.SetGodMode(true);
            inWorld = Player.m_localPlayer != null;
        }

        // ------------------------------------------------------------------------------------------ helpers

        internal static string V(Vector3 v) => $"({v.x.ToString("0.0", IC)}, {v.y.ToString("0.0", IC)}, {v.z.ToString("0.0", IC)})";

        static void Face(Vector3 dir)
        {
            Player p = Player.m_localPlayer;
            if (p == null || dir.sqrMagnitude < 1e-6f) return;
            var flat = new Vector3(dir.x, 0f, dir.z).normalized;
            p.m_lookYaw = Quaternion.LookRotation(flat);
            p.m_lookPitch = 0f;
            p.SetLookDir(flat);
            p.transform.rotation = Quaternion.LookRotation(flat);
        }

        static bool OnScreen(Rect r) =>
            r.x >= 0f && r.y >= 0f && r.xMax <= Screen.width + 0.5f && r.yMax <= Screen.height + 0.5f && r.height <= Screen.height;

        static string R(Rect r) => $"({r.x:0},{r.y:0} {r.width:0}x{r.height:0})";
    }
}
