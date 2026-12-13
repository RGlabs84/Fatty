// FattyAutoTest, two parties (Fatty 1.4.1, 2026-12-13): a dedicated server and one real client (tools/fatty-autotest/run-mp.ps1).
// Copied from Njord's tools/njord-autotest/src/Multiplayer.cs (the server role, the NjMP_Cmd/NjMP_Reply ask-and-answer, the
// stop-request save, MpJoin); Fatty's checks swapped in. Order of Ops v1 step 9: Fatty has things a second party decides or sees.
//
// Server role: once the world is up it sets the server-owned settings away from their defaults (Food Slots 5, Max Food Stacks 2,
// the feast export ON with the shortest intervals) and answers the client's questions over FtMP_Cmd.
// Client role, session 1 (the numbers below), then the runner stops the server WITH A SAVE and starts it again:
//   session 2 (phase R): the feast record survived the restart, and this character's lifetime counts survived the relog;
//   session 3 (phase V): the server restarted with NO mods at all; Fatty still works for this client on a vanilla server.
// Session 1:
//   1. joins: the ServerSync version handshake accepts 1.4.1 against 1.4.1;
//   2. the server's values, not the client's local defaults, are what the client runs on (hard rule 4);
//   3. a live change on the server reaches the client while it plays;
//   4. the slot and stack limits the server set are the ones the client's stomach obeys;
//   5. the feast export: the SERVER pulls the client's lifetime counts and writes them under the identity it resolved from the
//      sender peer (name and player id), never one the client claimed (FEAST_EXPORT.md; Fatty CLAUDE.md "Feast export").
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Fatty.Configuration;
using Fatty.Progression;
using UnityEngine;

namespace FattyAutoTest
{
    public partial class AutoTest
    {
        static string MpRole => Environment.GetEnvironmentVariable("FT_MP_ROLE") ?? "";
        static string MpTarget => Environment.GetEnvironmentVariable("FT_MP_TARGET");
        static int MpSession => int.TryParse(Environment.GetEnvironmentVariable("FT_MP_SESSION"), out int s) ? s : 1;
        static string MpStateFile => Path.Combine(Environment.GetEnvironmentVariable("FT_MP_STATE") ?? Out, "mp-state.txt");

        // D7.3: what the client's feast export does on its own. Every request the server sends, and every snapshot the client
        // sends, stamped with the time, by Harmony on the two real methods (never a copy of their logic).
        static readonly List<float> feastRequests = new List<float>(), feastSyncs = new List<float>();
        static void OnFeastRequestPrefix() { lock (feastRequests) feastRequests.Add(Time.realtimeSinceStartup); }
        static void InvokeRoutedPrefix(string methodName)
        {
            if (methodName != null && methodName.EndsWith(".FeastSync", StringComparison.Ordinal))
                lock (feastSyncs) feastSyncs.Add(Time.realtimeSinceStartup);
        }

        const int ServerFoodSlots = 5, ServerFoodStacks = 2;   // both away from the defaults (4 and 4)

        // ------------------------------------------------------------------------------------------ server role

        IEnumerator MpServerMain()
        {
            phase = "server";
            Log("server role: waiting for the world");
            yield return WaitFor(() => ZNet.instance != null && ZRoutedRpc.instance != null && ZNet.instance.IsServer() && ZDOMan.instance != null, 900f);
            if (!waitOk) { Result("FAIL", "server up", "no ZNet within 900 s"); yield break; }

            // The server's own settings, the way an admin's cfg would set them. ServerSync sends them to every client that joins.
            ConfigManager.foodSlots.Value = ServerFoodSlots;
            ConfigManager.maxFoodStacks.Value = ServerFoodStacks;
            ConfigManager.feastExportIntervalSeconds.Value = 10;
            ConfigManager.feastSyncIntervalSeconds.Value = 30;
            ConfigManager.enableFeastExport.Value = true;
            ZRoutedRpc.instance.Register<string>("FtMP_Cmd", (sender, cmd) => Self.StartCoroutine(Flat(ServerDo(sender, cmd), "server command")));
            Result("PASS", "server up", $"listening for FtMP_Cmd; Food Slots {ConfigManager.foodSlots.Value}, Max Food Stacks {ConfigManager.maxFoodStacks.Value}, feast export {ConfigManager.enableFeastExport.Value}");

            // A hidden Windows server cannot be sent Ctrl+C: the runner drops stop-request.txt, the server saves and quits (Njord's).
            string stopReq = Path.Combine(Out, "stop-request.txt"), stopSaved = Path.Combine(Out, "stop-saved.txt");
            while (!finished)
            {
                yield return Sec(1f);
                if (!File.Exists(stopReq)) continue;
                try { File.Delete(stopReq); } catch { }
                string how;
                try { ZNet.instance.Save(true); how = "saved (ZNet.Save sync)"; }
                catch (Exception e) { how = "save threw: " + e.Message; }
                Log("server: stop requested; " + how);
                try { File.WriteAllText(stopSaved, how + "\n"); } catch { }
                WriteDone("server stopped by the runner");
                yield return Sec(2f);
                Application.Quit();
                yield break;
            }
        }

        static IEnumerator ServerDo(long sender, string cmd)
        {
            Log($"server: command from {sender}: {cmd}");
            string[] a = cmd.Split(' ');
            string reply;
            if (a[0] == "set" && a.Length == 3)
            {
                int v = int.Parse(a[2], IC);
                if (a[1] == "foodSlots") ConfigManager.foodSlots.Value = v;
                else if (a[1] == "maxFoodStacks") ConfigManager.maxFoodStacks.Value = v;
                reply = $"set: Food Slots {ConfigManager.foodSlots.Value}, Max Food Stacks {ConfigManager.maxFoodStacks.Value}";
            }
            else if (a[0] == "feasts" && a.Length == 2)
            {
                // feasts <name>: what the server's export file says about that player (the file BarrkBOT reads).
                reply = "feasts: " + FeastSummary(a[1]);
            }
            else reply = "unknown command " + a[0];
            yield return null;
            Log("server: " + reply);
            ZRoutedRpc.instance.InvokeRoutedRPC(sender, "FtMP_Reply", reply);
        }

        /// <summary>"file yes; name Fattytester; id 123; Raspberry 1; CookedMeat 2", read from the aggregate the way a reader does.</summary>
        static string FeastSummary(string name)
        {
            string path = FeastRegistry.AggregatePath;
            if (!File.Exists(path)) return "file no (" + path + ")";
            string text = File.ReadAllText(path);
            bool bom = text.Length > 0 && text[0] == '﻿';
            int at = text.IndexOf("\"name\": \"" + name + "\"", StringComparison.Ordinal);
            if (at < 0) return $"file yes; bom {bom}; no player named {name}";
            int end = text.IndexOf("\"name\": \"", at + 10, StringComparison.Ordinal);
            string block = end > 0 ? text.Substring(at, end - at) : text.Substring(at);
            var id = Regex.Match(block, "\"player_id\":\\s*(-?\\d+)");
            var foods = Regex.Matches(block, "\"(Raspberry|Blueberries|CookedMeat|FishCooked|BoarJerky|NeckTailGrilled|Honey)\":\\s*(\\d+)");
            return $"file yes; bom {bom}; name {name}; id {(id.Success ? id.Groups[1].Value : "none")}; " +
                   string.Join("; ", foods.Cast<Match>().Select(m => m.Groups[1].Value + " " + m.Groups[2].Value).Distinct());
        }

        // ------------------------------------------------------------------------------------------ client role

        static string mpReply;

        static IEnumerator Ask(string cmd, float timeout = 30f)
        {
            mpReply = null;
            ZRoutedRpc.instance.InvokeRoutedRPC("FtMP_Cmd", cmd);
            yield return WaitFor(() => mpReply != null, timeout);
            if (mpReply == null) mpReply = "(no reply in " + timeout + " s)";
            Log($"asked '{cmd}': {mpReply}");
        }

        IEnumerator MpJoin()
        {
            var profile = EnsureCharacter();
            Game.SetProfile(profile.GetFilename(), profile.m_fileSource);
            string target = MpTarget;
            int c = target.LastIndexOf(':');
            string pw = Environment.GetEnvironmentVariable("FT_MP_PASSWORD") ?? "";
            typeof(FejdStartup).GetProperty("ServerPassword", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
                .GetSetMethod(true).Invoke(null, new object[] { pw });
            ZNet.m_onlineBackend = OnlineBackendType.Steamworks;
            ZNet.SetServer(false, false, false, "", pw, null);
            ZNet.SetServerHost(target.Substring(0, c), int.Parse(target.Substring(c + 1), IC), OnlineBackendType.Steamworks);
            FejdStartup.instance.LoadMainScene();
            float t0 = Time.realtimeSinceStartup;
            yield return WaitFor(() => Player.m_localPlayer != null && ZoneSystem.instance != null && ZoneSystem.instance.IsActiveAreaLoaded() && !Player.m_localPlayer.IsTeleporting(), 600f);
            if (!waitOk) { Result("FAIL", "join", $"not in the server's world within 600 s (status {ZNet.GetConnectionStatus()})"); yield break; }
            // ServerSync refuses a client whose version the server does not accept before it ever reaches the world, so a join
            // that lands is the handshake passing (1.4.1 requires 1.4.1: ConfigManager's MinimumRequiredVersion).
            Result("PASS", "join: the ServerSync version handshake accepts this client", $"in {target}'s world after {Time.realtimeSinceStartup - t0:0} s as {Player.m_localPlayer.GetPlayerName()} ({Player.m_localPlayer.GetPlayerID()}), Fatty {Fatty.FattyPlugin.PluginVersion}");
            ZRoutedRpc.instance.Register<string>("FtMP_Reply", (sender, r) => mpReply = r);
            yield return Sec(6f);
            Player.m_localPlayer.SetGodMode(true);
            inWorld = true;
        }

        IEnumerator MpClientMain()
        {
            Patch(typeof(Fatty.Patches.FeastExportPatches), "OnFeastRequest", new[] { typeof(long) }, prefix: nameof(OnFeastRequestPrefix));
            Patch(typeof(ZRoutedRpc), nameof(ZRoutedRpc.InvokeRoutedRPC), new[] { typeof(string), typeof(object[]) }, prefix: nameof(InvokeRoutedPrefix));
            yield return RunPhase("J", PhaseTitle("J") + $" (session {MpSession})", MpJoin);
            if (!inWorld) yield break;
            if (MpSession == 1) yield return RunPhase("M", PhaseTitle("M"), MpSession1);
            else if (MpSession == 2) yield return RunPhase("R", PhaseTitle("R"), MpRestarted);
            else yield return RunPhase("V", PhaseTitle("V"), MpVanilla);
        }

        static readonly string[] SevenFoods = { "CookedMeat", "Raspberry", "Blueberries", "FishCooked", "BoarJerky", "NeckTailGrilled", "Honey" };

        IEnumerator MpSession1()
        {
            Player p = Player.m_localPlayer;
            Inventory inv = p.GetInventory();

            // 2. The server's values arrived and are what this client runs on (its local cfg says 4 and 4).
            yield return WaitFor(() => ConfigManager.foodSlots.Value == ServerFoodSlots && ConfigManager.maxFoodStacks.Value == ServerFoodStacks, 30f);
            Check(waitOk, "the server's settings reach the client (Food Slots, Max Food Stacks)",
                $"client sees Food Slots {ConfigManager.foodSlots.Value} (server {ServerFoodSlots}), Max Food Stacks {ConfigManager.maxFoodStacks.Value} (server {ServerFoodStacks}); feast export {ConfigManager.enableFeastExport.Value}");

            // 3. A change made on the server while the client plays.
            yield return Ask("set foodSlots 3");
            yield return WaitFor(() => ConfigManager.foodSlots.Value == 3, 20f);
            bool live = waitOk;
            yield return Ask("set foodSlots " + ServerFoodSlots);
            yield return WaitFor(() => ConfigManager.foodSlots.Value == ServerFoodSlots, 20f);
            Check(live && waitOk, "a live change on the server reaches the client", $"3 seen {live}, back to {ServerFoodSlots} seen {waitOk}; {mpReply}");

            // 4. The stomach obeys the server's limits: 7 different foods, at most 5 slots; a 3rd of one food, at most 2 stacks.
            p.m_foods.Clear();
            yield return Sec(1.5f);
            var eaten = new List<string>();
            foreach (string prefab in SevenFoods)
            {
                ItemDrop.ItemData item = inv.AddItem(prefab, 1, 1, 0, 0L, "", false);
                if (item == null) { eaten.Add(prefab + " missing"); continue; }
                eaten.Add($"{prefab} {(p.ConsumeItem(inv, item) ? "eaten" : "refused")}");
                yield return Sec(0.4f);
            }
            yield return Sec(1.5f);
            int distinct = p.m_foods.Select(f => f.m_item.m_shared.m_name).Distinct().Count();
            Check(distinct == ServerFoodSlots, $"the client holds at most the server's {ServerFoodSlots} different foods",
                $"{distinct} different foods in the stomach; {string.Join(", ", eaten)}");

            p.m_foods.Clear();
            yield return Sec(1.5f);
            var meat = new List<string>();
            for (int i = 0; i < 3; i++)
            {
                ItemDrop.ItemData item = inv.AddItem("CookedMeat", 1, 1, 0, 0L, "", false);
                meat.Add(item != null && p.ConsumeItem(inv, item) ? "eaten" : "refused");
                yield return Sec(0.4f);
            }
            yield return Sec(1.5f);
            int stacks = p.m_foods.Count(f => FoodName(f) == "CookedMeat");
            Check(stacks == ServerFoodStacks && meat[2] == "refused", $"the client stacks one food at most the server's {ServerFoodStacks} times",
                $"Cooked Meat x3: {string.Join(", ", meat)}; {stacks} in the stomach");

            // 5. The feast export: the server asks, this client answers, the server writes it under the name and id IT resolved.
            string me = p.GetPlayerName();
            long id = p.GetPlayerID();
            string want = "id " + id.ToString(IC);
            float t0 = Time.realtimeSinceStartup;
            do
            {
                yield return Sec(5f);
                yield return Ask("feasts " + me);
            } while (!(mpReply.Contains(want) && mpReply.Contains("Raspberry")) && Time.realtimeSinceStartup - t0 < 120f);
            bool written = mpReply.Contains("file yes") && mpReply.Contains("name " + me) && mpReply.Contains(want) && mpReply.Contains("Raspberry");
            Check(written, "the server pulls this player's counts and writes them under the identity it resolved",
                $"after {Time.realtimeSinceStartup - t0:0} s: {mpReply} (want name {me}, {want}, a Raspberry count)");
            Check(mpReply.Contains("bom False"), "the export file has no byte-order mark (a BOM is not valid JSON)", mpReply);

            // D7.3: the client sent only when asked: every snapshot within 2 s after a request, never more snapshots than requests.
            List<float> req, syn;
            lock (feastRequests) req = feastRequests.ToList();
            lock (feastSyncs) syn = feastSyncs.ToList();
            bool onlyAsked = syn.Count > 0 && syn.Count <= req.Count && syn.All(t => req.Any(r => r <= t && t - r <= 2f));
            Check(onlyAsked, "D7.3: the client sends its feast snapshot only when the server asks",
                $"{req.Count} request(s) received, {syn.Count} snapshot(s) sent, each within 2 s after a request: {onlyAsked}");

            // D9.3: lowering Food Slots never takes away food already eaten; it only blocks new foods.
            p.m_foods.Clear();
            yield return Sec(1.5f);
            foreach (string prefab in SevenFoods.Take(ServerFoodSlots)) { ItemDrop.ItemData it = inv.AddItem(prefab, 1, 1, 0, 0L, "", false); if (it != null) p.ConsumeItem(inv, it); yield return Sec(0.3f); }
            int before = p.m_foods.Count;
            yield return Ask("set foodSlots 3");
            yield return WaitFor(() => ConfigManager.foodSlots.Value == 3, 20f);
            yield return Sec(3f);
            int kept = p.m_foods.Count;
            ItemDrop.ItemData extra = inv.AddItem(SevenFoods[ServerFoodSlots], 1, 1, 0, 0L, "", false);
            bool blocked = extra != null && !p.ConsumeItem(inv, extra);
            yield return Ask("set foodSlots " + ServerFoodSlots);
            yield return WaitFor(() => ConfigManager.foodSlots.Value == ServerFoodSlots, 20f);
            Check(before == ServerFoodSlots && kept == before && blocked, "D9.3: lowering Food Slots keeps the food already eaten and blocks new foods",
                $"{before} foods eaten at {ServerFoodSlots} slots; slots lowered to 3: {kept} still in the stomach, a new food refused {blocked}");

            // D6.3: Rebuild Food Data (the rig seeded a hand-edited Fatty_FoodData.json and switched the setting on for this launch).
            string rebuilt = Environment.GetEnvironmentVariable("FT_AUTOTEST_REBUILD_EXPECT");   // "Blueberries=Fish"
            if (string.IsNullOrEmpty(rebuilt))
                Result("SKIP", "D6.3: Rebuild Food Data re-sorts every food once, keeps a .bak, and switches itself off", "NOT ASSESSED: the rig had no earlier Fatty_FoodData.json to seed");
            else
            {
                string[] kv = rebuilt.Split('=');
                string bak = Path.Combine(BepInEx.Paths.ConfigPath, "Fatty_FoodData.json.bak");
                bool bakHasEdit = File.Exists(bak) && Regex.IsMatch(File.ReadAllText(bak), "\"PrefabName\":\\s*\"" + kv[0] + "\"[^}]*\"Category\":\\s*\"" + kv[1] + "\"");
                string now = CategoryManager.GetCategoryForPrefab(kv[0]);
                Check(now != kv[1] && bakHasEdit && !ConfigManager.rebuildFoodData.Value, "D6.3: Rebuild Food Data re-sorts every food once, keeps a .bak, and switches itself off",
                    $"seeded {kv[0]} as {kv[1]}; after the rebuild it is {now}; the .bak holds the edit {bakHasEdit}; the setting now {ConfigManager.rebuildFoodData.Value}");
            }

            // for sessions 2 and 3
            File.WriteAllText(MpStateFile, $"me={me}\nid={id.ToString(IC)}\nlifetime={FoodLifetimeLog.Load(p).Values.Sum()}\n");
            Result("PASS", "state for session 2 written", File.ReadAllText(MpStateFile).Replace("\n", "; "));
            yield return Shot("M-mp-client", null, keepHud: true);
        }

        static Dictionary<string, string> MpState() =>
            File.Exists(MpStateFile) ? File.ReadAllLines(MpStateFile).Where(l => l.Contains('=')).ToDictionary(l => l.Split('=')[0], l => l.Substring(l.IndexOf('=') + 1)) : new Dictionary<string, string>();

        // Session 2: the server was stopped with a save and started again; this character logged out and back in.
        IEnumerator MpRestarted()
        {
            var st = MpState();
            if (!st.ContainsKey("me")) { Result("FAIL", "state from session 1", "no " + MpStateFile); yield break; }
            Player p = Player.m_localPlayer;
            int life = FoodLifetimeLog.Load(p).Values.Sum();
            Check(p.GetPlayerName() == st["me"] && life.ToString(IC) == st["lifetime"], "D5.3: this character's lifetime counts survived the relog and the move to another world",
                $"{p.GetPlayerName()}: lifetime total {life} (session 1 left {st["lifetime"]}); session 1 ran in the server's world, the character file came back from {Environment.GetEnvironmentVariable("FT_AUTOTEST_SAVEDIR")}");
            // Before this session sends anything: ask straight away.
            yield return Ask("feasts " + st["me"]);
            string first = mpReply;
            bool kept = first.Contains("id " + st["id"]) && first.Contains("Raspberry");
            Check(kept, "D7.6: the feast record survived the server restart (read before this session sent anything)", first);
        }

        // Session 3: the same server folder started with BepInEx switched off, so no Fatty and no ServerSync on the server.
        IEnumerator MpVanilla()
        {
            Player p = Player.m_localPlayer;
            Inventory inv = p.GetInventory();
            p.m_foods.Clear();
            yield return Sec(1.5f);
            var eaten = new List<string>();
            foreach (string prefab in new[] { "CookedMeat", "CookedMeat", "Raspberry" })
            {
                ItemDrop.ItemData item = inv.AddItem(prefab, 1, 1, 0, 0L, "", false);
                eaten.Add($"{prefab} {(item != null && p.ConsumeItem(inv, item) ? "eaten" : "refused")}");
                yield return Sec(0.4f);
            }
            yield return Sec(2.5f);
            bool stacked = Fatty.Patches.HudPatches.GroupCount == 2 && p.m_foods.Count == 3;
            bool balanced = p.GetSEMan().HaveStatusEffect(Fatty.Synergies.SynergyEffects.BalancedDietHash);
            Fatty.Patches.FeastLedgerGui.Open();
            yield return Sec(0.8f);
            bool ledger = Fatty.Patches.FeastLedgerGui.IsOpen;
            Fatty.Patches.FeastLedgerGui.Close();
            Check(stacked && balanced && ledger && ConfigManager.foodSlots.Value == 4, "D9.4: on a vanilla server everything a player eats still works",
                $"{string.Join(", ", eaten)}; two slots {stacked}, Balanced Diet {balanced}, the Ledger opens {ledger}; Food Slots is the local {ConfigManager.foodSlots.Value} (no server to replace it)");
        }
    }
}
