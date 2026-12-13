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
            if (loaded)
            {
                // BepInEx's Metadata.Version can be stale: BepInEx reuses its cached plugin entry when the DLL's path and
                // write time match (TypeLoader.FindPluginTypes), and fold-package stamps every zip entry 1980-01-01, so a DLL
                // updated in place over an older one keeps the older version's metadata. The loaded CODE's version is the
                // constant read from the loaded assembly (step 10, run old-20261213-132642).
                string meta = BepInEx.Bootstrap.Chainloader.PluginInfos[guid].Metadata.Version.ToString();
                string code = LoadedFattyVersion();
                if (meta != code) Result("INFO", "BepInEx's cached plugin metadata", $"says {meta}; the loaded code is {code} (a stale BepInEx\\cache entry)");
                string want = Environment.GetEnvironmentVariable("FT_AUTOTEST_VERSION");
                if (!string.IsNullOrEmpty(want))
                    Check(code == want, "the version under test is the one packed", $"loaded {code}, csproj {want}");
            }
            yield break;
        }

        /// <summary>FattyPlugin.PluginVersion as the LOADED assembly carries it, read by reflection: naming the const
        /// directly would compile this driver's copy of it in.</summary>
        internal static string LoadedFattyVersion() =>
            (string)typeof(Fatty.FattyPlugin).GetField("PluginVersion", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static).GetRawConstantValue();

        /// <summary>A stomach entry's prefab name. Player.Load leaves m_item.m_dropPrefab null on every restored food
        /// (Fatty's Patches/PlayerPatches.cs:126), and Food.m_name holds the prefab name, as vanilla writes it.</summary>
        internal static string FoodName(Player.Food f) =>
            !string.IsNullOrEmpty(f.m_name) && !f.m_name.StartsWith("$") ? f.m_name : f.m_item?.m_dropPrefab?.name;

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
