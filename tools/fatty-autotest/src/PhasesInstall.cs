// SSRG v1.3 steps 9 and 10 for Fatty 1.4.1 (2026-12-13), driven by tools/fatty-autotest/run-install.ps1. These phases run only
// when FT_AUTOTEST_ONLY names them; the client autotest never runs them.
//   I  a clean install of the packed zip: the DLL Fatty loaded is the zip's (by hash), the config was written fresh with every
//      default, then the FEAST pill and F8 with the real mouse and key (PillByRealCursor).
//   S  SEED, run under the PUBLISHED 1.4.0 zip: eat and stack, a drink in the slot (Barley Wine, which gives 1.4.0 no draught),
//      move the Feast Pill, write what was there to a state file, and log out (the game saves the character and the world).
//      Only members 1.4.0 already had are touched here (ConfigManager.feastPillX/Y, FoodLifetimeLog, MilestoneStore): the
//      driver is built against 1.4.1, and .NET compiles a method only when it first runs, so nothing else of 1.4.1 is reached.
//   O  OLD SAVES, run under 1.4.1 on the same saves and the same config folder: the stomach (foods and stack timers), the
//      lifetime log and the Getting Fat counts as saved, the moved pill spot read without loss, and the 1.4.0 Barley Wine now
//      granting the Reveler's Draught.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using BepInEx;
using BepInEx.Configuration;
using Fatty.Configuration;
using Fatty.Patches;
using Fatty.Progression;
using UnityEngine;

namespace FattyAutoTest
{
    public partial class AutoTest
    {
        static string InstallState => Environment.GetEnvironmentVariable("FT_INSTALL_STATE");
        const float SeedPillX = 500f, SeedPillY = 300f;
        static readonly string[] SeedMeal = { "CookedMeat", "CookedMeat", "Raspberry", "BarleyWine" };

        // ------------------------------------------------------------------------------------------ I: clean install

        IEnumerator PhaseI()
        {
            string want = (Environment.GetEnvironmentVariable("FT_EXPECT_DLL_SHA") ?? "").ToLowerInvariant();
            string path = typeof(Fatty.FattyPlugin).Assembly.Location;
            string got;
            using (var sha = SHA256.Create()) got = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
            Check(want.Length == 64 && got == want, "I: the Fatty DLL that loaded is the zip's (by sha256)", $"{Path.GetFileName(Path.GetDirectoryName(path))}\\{Path.GetFileName(path)} {got} (zip's {want})");

            // The config was written fresh, and every entry holds its default.
            string cfg = Path.Combine(Paths.ConfigPath, "wubarrk.fatty.cfg");
            bool seededBefore = Environment.GetEnvironmentVariable("FT_INSTALL_CFG_EXISTED") == "1";
            ConfigFile file = Fatty.FattyPlugin.Instance.Config;
            var off = new List<string>(); int n = 0;
            foreach (ConfigDefinition def in file.Keys)
            {
                n++;
                ConfigEntryBase e = file[def];
                if (!Equals(e.BoxedValue, e.DefaultValue)) off.Add($"{def.Key}={e.BoxedValue} (default {e.DefaultValue})");
            }
            Check(File.Exists(cfg) && !seededBefore && n > 0 && off.Count == 0, "I: the config was written fresh with every default",
                $"{Path.GetFileName(cfg)} exists {File.Exists(cfg)}, existed before the launch {seededBefore}; {n - off.Count} of {n} entries at their default" + (off.Count > 0 ? ": off " + string.Join(", ", off.Take(6)) : ""));
            yield return Sec(0.5f);

            // The pill and F8, with the real mouse and key (the same steps as phase U's).
            yield return PillByRealCursor();
        }

        // ------------------------------------------------------------------------------------------ S: seed under 1.4.0

        IEnumerator PhaseS()
        {
            Player p = Player.m_localPlayer;
            Inventory inv = p.GetInventory();
            p.m_foods.Clear();
            yield return Sec(1.5f);
            var ate = new List<string>();
            foreach (string prefab in SeedMeal)
            {
                ItemDrop.ItemData item = inv.AddItem(prefab, 1, 1, 0, 0L, "", false);
                ate.Add($"{prefab} {(item != null && p.ConsumeItem(inv, item) ? "eaten" : "refused")}");
                yield return Sec(0.5f);
            }
            ConfigManager.feastPillX.Value = SeedPillX;
            ConfigManager.feastPillY.Value = SeedPillY;
            yield return Sec(3f);

            var foods = p.m_foods.Select(f => $"{FoodName(f)}@{f.m_time.ToString("0.0", IC)}").ToList();
            var life = FoodLifetimeLog.Load(p);
            var counts = MilestoneStore.Load(p);
            string version = LoadedFattyVersion();
            var lines = new List<string>
            {
                "version=" + version,
                "foods=" + string.Join(",", foods),
                "life=" + string.Join(",", life.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => k.Key + ":" + k.Value)),
                "counts=" + string.Join(",", counts.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => k.Key + ":" + k.Value)),
                "pill=" + ConfigManager.feastPillX.Value.ToString(IC) + "," + ConfigManager.feastPillY.Value.ToString(IC),
            };
            File.WriteAllText(InstallState, string.Join("\n", lines) + "\n");
            Check(version == "1.4.0" && foods.Count == 4 && life.Values.Sum() >= 4, "S: under the published 1.4.0, a meal and a drink are in the stomach, counted, and the pill moved",
                $"Fatty {version}; {string.Join(", ", ate)}; state: {string.Join(" | ", lines)}");
        }

        // ------------------------------------------------------------------------------------------ O: the 1.4.0 saves under 1.4.1

        /// <summary>The version in BepInEx's own "Loading [Fatty x.y.z]" line of this launch's LogOutput.log (opened shared: BepInEx
        /// holds it open for writing).</summary>
        static string BepInExLoadingLine()
        {
            try
            {
                using (var fs = new FileStream(Path.Combine(Paths.BepInExRootPath, "LogOutput.log"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var r = new StreamReader(fs))
                {
                    var m = System.Text.RegularExpressions.Regex.Match(r.ReadToEnd(), @"Loading \[Fatty ([0-9.]+)\] \(wubarrk\.fatty\)");
                    return m.Success ? m.Groups[1].Value : "(no line)";
                }
            }
            catch (Exception e) { return "(unreadable: " + e.Message + ")"; }
        }

        IEnumerator PhaseO()
        {
            Player p = Player.m_localPlayer;
            if (InstallState == null || !File.Exists(InstallState)) { Result("FAIL", "O: the 1.4.0 state file", "no " + InstallState); yield break; }
            var st = File.ReadAllLines(InstallState).Where(l => l.Contains('=')).ToDictionary(l => l.Substring(0, l.IndexOf('=')), l => l.Substring(l.IndexOf('=') + 1));
            yield return Sec(3f);

            string version = LoadedFattyVersion();
            Check(st.TryGetValue("version", out string seeded) && seeded == "1.4.0" && version == "1.4.1", "O: the saves were made by the published 1.4.0 and are loaded by 1.4.1",
                $"seeded under {seeded}, loaded under {version}");

            // The zip's entry time (owner, 2026-12-13: "The build time"). BepInEx reuses its cached plugin entry when the DLL's
            // path and write time match (TypeLoader.FindPluginTypes), so with every release stamped 1980-01-01 the update ran
            // 1.4.1's code under 1.4.0's cached metadata. With the build-time stamp both of BepInEx's own reports name the update.
            // FT_EXPECT_STALE_META=1 (run-install.ps1 -ExpectStaleMetadata, the retired 1980-stamped zip) records the old behaviour.
            string meta = BepInEx.Bootstrap.Chainloader.PluginInfos["wubarrk.fatty"].Metadata.Version.ToString();
            string logSays = BepInExLoadingLine();
            if (Environment.GetEnvironmentVariable("FT_EXPECT_STALE_META") == "1")
                Check(meta == seeded && logSays == seeded, "O: RECORD of the old behaviour: with the 1980-stamped zip, BepInEx's log and Chainloader.PluginInfos still name 1.4.0 over 1.4.1's code",
                    $"PluginInfos {meta}; log \"Loading [Fatty {logSays}]\"; the code is {version}");
            else
                Check(meta == version && logSays == version, "O: after the update BepInEx's log and Chainloader.PluginInfos name 1.4.1 (the zip's build-time stamp made BepInEx read the DLL again)",
                    $"PluginInfos {meta}; log \"Loading [Fatty {logSays}]\"; the code is {version}");

            // The stomach: the same foods, each timer at or a little under what was saved (timers run only in the game).
            var saved = st["foods"].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Split('@')).Select(a => (prefab: a[0], time: float.Parse(a[1], IC))).ToList();
            var now = p.m_foods.Select(f => (prefab: FoodName(f), time: f.m_time)).ToList();
            bool samePrefabs = saved.Select(x => x.prefab).OrderBy(x => x).SequenceEqual(now.Select(x => x.prefab).OrderBy(x => x));
            var savedSorted = saved.OrderBy(x => x.prefab).ThenBy(x => x.time).ToList();
            var nowSorted = now.OrderBy(x => x.prefab).ThenBy(x => x.time).ToList();
            bool timersKept = samePrefabs && savedSorted.Zip(nowSorted, (a, b) => b.time <= a.time + 1f && b.time >= a.time - 180f).All(x => x);
            Check(samePrefabs && timersKept, "O: the stomach and its stack timers are as 1.4.0 saved them",
                $"saved {st["foods"]}; now {string.Join(",", now.Select(x => x.prefab + "@" + x.time.ToString("0.0", IC)))}");

            string life = string.Join(",", FoodLifetimeLog.Load(p).OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => k.Key + ":" + k.Value));
            Check(life == st["life"], "O: the Lifetime Feast Log is as 1.4.0 saved it", $"saved {st["life"]}; now {life}");

            var countsNow = MilestoneStore.Load(p);
            int savedTotal = st["counts"].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Sum(kv => int.Parse(kv.Split(':')[1], IC));
            Check(countsNow.Values.Sum() >= savedTotal && savedTotal > 0, "O: the Getting Fat counts and Fatness are kept (a re-sort may move a food between categories, never lose it)",
                $"saved {st["counts"]} (total {savedTotal}); now {string.Join(",", countsNow.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => k.Key + ":" + k.Value))} (total {countsNow.Values.Sum()})");

            string pill = ConfigManager.feastPillX.Value.ToString(IC) + "," + ConfigManager.feastPillY.Value.ToString(IC);
            Rect r = FeastLedgerGui._pillRect;
            Check(pill == st["pill"] && Mathf.Approximately(r.x, SeedPillX) && Mathf.Approximately(r.y, SeedPillY), "O: the 1.4.0 config is read without loss (the moved Feast Pill spot)",
                $"config Feast Pill {pill} (saved {st["pill"]}); the pill drawn at {r.x},{r.y}");

            bool reveler = p.GetSEMan().HaveStatusEffect("SE_Fatty_RevelersDraught".GetStableHashCode());
            Check(reveler, "O: the Barley Wine drunk under 1.4.0 now grants the Reveler's Draught under 1.4.1",
                $"Reveler's Draught active {reveler}; stomach {string.Join(",", now.Select(x => x.prefab))}");
        }
    }
}
