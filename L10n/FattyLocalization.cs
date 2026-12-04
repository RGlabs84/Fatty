using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using BepInEx;
using HarmonyLib;

namespace Fatty.L10n
{
    // 9L (libs-Tools/IMPLEMENTATIONS/9L-LOCALIZATION.md, "A mod without Jotunn", after Njord 2.1.2's NjordLocalization):
    // every string a player sees is a "fatty_" token in the player's game language.
    //
    // Fatty has no Jotunn, so it does what Jotunn does by hand: a Localization.SetupLanguage postfix writes Fatty's words
    // into Valheim's own dictionary, English first and the language on top, so a key a language lacks stays English.
    // That is what makes "$fatty_..." work wherever vanilla localizes (status-effect names and tooltips, Player.Message).
    // The Feast Ledger reads FattyText.L directly instead: no LRU churn every frame, and a modded food name with a '$'
    // in it is never read as a token.
    //
    // Where a word comes from (later wins, key by key):
    //   1. English, compiled in below: always there, so a token can never show as "[fatty_...]".
    //   2. Translations/<Language>/fatty.json, embedded in the DLL (the English file is the source for translators).
    //   3. BepInEx/config/Fatty/Translations/<Language>/*.json on the player's machine: fix a word or add a language with
    //      no rebuild. A broken file is a warning and is skipped; unknown keys are ignored.
    // Config names and descriptions and the log stay English (9L trap 6). Fatty sends no text between machines: every
    // message is Player.Message on the local player, so there is no English-on-the-wire swap (9L trap 2).
    // Status effects are keyed by their internal name (StatusEffect.NameHash hashes base.name, decompile 1.0.32
    // StatusEffect.cs:364), never by m_name, so turning m_name into a token moves no save or lookup.
    public static class FattyText
    {
        // The English source. Translations/English/fatty.json must say exactly the same (tools/check_translations.py).
        public static readonly Dictionary<string, string> English = new Dictionary<string, string>
        {
            // diet synergies (status effects)
            { "fatty_se_balanced", "Balanced Diet" },
            { "fatty_se_balanced_tip", "A well-rounded meal.\nHealth & Stamina regeneration greatly increased." },
            { "fatty_se_sugar", "Sugar Rush" },
            { "fatty_se_sugar_tip", "Buzzing with energy!\nMovement speed greatly increased." },
            { "fatty_se_fisher", "Fisherman's Friend" },
            { "fatty_se_fisher_tip", "One with the water.\nImproved swim speed and reduced swim stamina use." },
            { "fatty_se_lumber", "Lumberjack's Feast" },
            { "fatty_se_lumber_tip", "Fed and ready to fell forests.\nBonus carry weight and woodcutting damage." },

            // drink draughts and Drunk (status effects)
            { "fatty_se_arcane", "Arcane Draught" },
            { "fatty_se_arcane_tip", "The old magic runs in you.\nEitr regeneration and magic skills improved." },
            { "fatty_se_warrior", "Warrior's Draught" },
            { "fatty_se_warrior_tip", "Fed for the fight.\nSword and axe skill improved." },
            { "fatty_se_reveler", "Reveler's Draught" },
            { "fatty_se_reveler_tip", "The feast is on.\nStamina regeneration, running and jumping improved." },
            { "fatty_se_seafarer", "Seafarer's Draught" },
            { "fatty_se_seafarer_tip", "Salt in your blood.\nSwimming and fishing improved." },
            { "fatty_se_drunk", "Drunk" },
            { "fatty_se_drunk_tip", "Skal!\nHarder hitting and harder to stagger - but your guard is a rumour." },

            // milestone perks (status effects)
            { "fatty_se_fish1", "Sea Legs I" },
            { "fatty_se_fish1_tip", "A lifetime of fish.\nSwim speed permanently improved." },
            { "fatty_se_fish2", "Sea Legs II" },
            { "fatty_se_fish2_tip", "Practically part fish by now.\nSwim stamina cost permanently reduced." },
            { "fatty_se_fish3", "Sea Legs III" },
            { "fatty_se_fish3_tip", "The sea knows your name.\nSwim speed permanently improved further." },
            { "fatty_se_veg1", "Well Nourished I" },
            { "fatty_se_veg1_tip", "A lifetime of greens and orchard fruit.\nHealth, stamina and eitr regeneration permanently improved." },
            { "fatty_se_veg2", "Well Nourished II" },
            { "fatty_se_veg2_tip", "Your diet is the envy of the village.\nRegeneration permanently improved further." },
            { "fatty_se_veg3", "Well Nourished III" },
            { "fatty_se_veg3_tip", "A truly balanced life.\nRegeneration permanently improved further still." },
            { "fatty_se_meatskill", "Warrior's Build" },
            { "fatty_se_meatskill_tip", "A lifetime of meat.\nSword and axe skill permanently improved." },
            { "fatty_se_staminaregen", "Boundless Energy" },
            { "fatty_se_staminaregen_tip", "A lifetime of sweets.\nStamina regeneration permanently improved." },
            { "fatty_se_eitrregen", "Arcane Constitution" },
            { "fatty_se_eitrregen_tip", "A lifetime of eitr food.\nEitr regeneration permanently improved." },
            { "fatty_se_hpregen", "Iron Constitution" },
            { "fatty_se_hpregen_tip", "A lifetime of eating well.\nHealth regeneration permanently improved." },

            // messages when a food cannot be eaten
            { "fatty_msg_stack_full", "You cannot eat any more of this right now!" },
            { "fatty_msg_drink_full_one", "Drink slot is full!" },
            { "fatty_msg_drink_full_many", "Drink slots are full!" },
            { "fatty_msg_food_full", "Food slots are full!" },

            // the Puke button
            { "fatty_puke_nothing", "There is nothing left to give." },
            { "fatty_puke_one", "You puke it back up." },
            { "fatty_puke_many", "You puke up all $1 of them." },

            // milestones: $1 = a category word below, $2 = tier number, $3 = what the tier gave
            { "fatty_milestone_announce", "You're getting fat! $1 $2 - $3" },
            { "fatty_cat_meat", "Meat" },
            { "fatty_cat_sweet", "Sweet" },
            { "fatty_cat_eitr", "Eitr" },
            { "fatty_cat_fish", "Fish" },
            { "fatty_cat_produce", "Produce" },
            { "fatty_cat_fatness", "Fatness" },
            { "fatty_award_carry", "+$1 carry weight" },
            { "fatty_award_skill", "+$1 Sword & Axe skill" },
            { "fatty_award_stamina_regen", "+$1% stamina regen" },
            { "fatty_award_stamina", "+$1 stamina" },
            { "fatty_award_eitr_regen", "+$1% eitr regen" },
            { "fatty_award_eitr", "+$1 eitr" },
            { "fatty_award_swim_stamina", "-$1% swim stamina cost" },
            { "fatty_award_swim_speed", "+$1% swim speed" },
            { "fatty_award_regen", "+$1% regen" },
            { "fatty_award_hp_regen", "+$1% health regen" },
            { "fatty_award_max_hp", "+$1 max health" },

            // the Feast Ledger
            { "fatty_ledger_title", "THE FEAST LEDGER" },
            { "fatty_ledger_stomach", "Stomach" },
            { "fatty_ledger_puke", "Puke" },
            { "fatty_ledger_puke_armed", "Really? Click again" },
            { "fatty_ledger_puke_tip", "Empties every food and drink slot at once. Click twice to confirm: there is no undo, and what you ate still counts." },
            { "fatty_ledger_empty", "An empty stomach is no way to live." },
            { "fatty_ledger_left", "$1 left" },
            { "fatty_ledger_stack", "(stack $1 @ $2%)" },
            { "fatty_ledger_hp", "+$1 HP" },
            { "fatty_ledger_sta", "+$1 Sta" },
            { "fatty_ledger_eitr", "+$1 Eitr" },
            { "fatty_ledger_group", "$1 x$2  -  empties in $3,  $4 banked" },
            { "fatty_ledger_group_tip", "Click to show or hide each stack of this food." },
            { "fatty_ledger_milestones", "Getting Fat" },
            { "fatty_ledger_milestones_tip", "Lifetime milestones: how much of each kind of food you have eaten, and what it has earned you." },
            { "fatty_ledger_no_player", "(no player)" },
            { "fatty_ledger_eaten", "$1: $2 eaten" },
            { "fatty_ledger_tier", "tier $1" },
            { "fatty_ledger_produce_regen", "+$1% regen (health/stamina/eitr)" },
            { "fatty_ledger_unclassified", "Unclassified: $1 eaten  -  counts toward Fatness only, no category milestone. Set 'Rebuild Food Data' to re-derive, or edit Fatty_FoodData.json." },
            { "fatty_ledger_fatness_all", "Fatness (all foods)" },
            { "fatty_ledger_log", "Lifetime Feast Log" },
            { "fatty_ledger_log_tip", "Every food you have ever eaten, most eaten first." },
            { "fatty_ledger_log_none", "Nothing eaten yet." },
            { "fatty_ledger_pill", "FEAST" },

            // shared window words (menus schema v2)
            { "fatty_ui_close", "Close" },
            { "fatty_ui_close_tip", "Closes this window. Esc closes it too." },
            { "fatty_ui_footer", "Esc closes · drag by any empty part to move · corner grip resizes" },
            { "fatty_ui_resize_tip", "Drag to resize the window." },
        };

        private static Dictionary<string, string> _current = English;

        /// <summary>The language Fatty's words are in now (the last Localization.SetupLanguage).</summary>
        public static string Language { get; private set; } = "English";

        internal static void SetCurrent(string language, Dictionary<string, string> words)
        {
            Language = language ?? "English";
            _current = words ?? English;
        }

        /// <summary>A Fatty word in the player's language, $1.. replaced by <paramref name="words"/>. Never throws; an
        /// unknown key comes back as itself.</summary>
        public static string L(string key, params object[] words)
        {
            if (key == null) return string.Empty;
            if (!_current.TryGetValue(key, out string text) && !English.TryGetValue(key, out text))
                text = key;
            return Insert(text, words);
        }

        /// <summary>One of two keys by count: "_one" for exactly 1, else "_many" (each language words both as it can).</summary>
        public static string Count(string stem, int n, params object[] words)
        {
            var all = new object[(words?.Length ?? 0) + 1];
            all[0] = n;
            if (words != null) Array.Copy(words, 0, all, 1, words.Length);
            return L(stem + (n == 1 ? "_one" : "_many"), all);
        }

        /// <summary>The "$token" form for a field vanilla localizes itself (status-effect m_name, m_tooltip).</summary>
        public static string Token(string key) => "$" + key;

        private static string Insert(string text, object[] words)
        {
            if (words == null) return text;
            // Highest first, so "$1" never eats the start of "$10".
            for (int i = words.Length - 1; i >= 0; i--)
                text = text.Replace("$" + (i + 1), Word(words[i]));
            return text;
        }

        private static string Word(object w)
        {
            if (w == null) return string.Empty;
            if (w is IFormattable f) return f.ToString(null, CultureInfo.InvariantCulture);
            return w.ToString();
        }
    }

    public static class FattyLocalization
    {
        public const string ResourcePrefix = "Fatty.Translations.";
        public const string TemplateFile = "TEMPLATE-English.json";
        public static string OverrideDir => Path.Combine(Paths.ConfigPath, "Fatty", "Translations");

        /// <summary>Every language Fatty knows and its words: English, the built-in nine, and the player's overrides.</summary>
        public static readonly Dictionary<string, Dictionary<string, string>> Languages =
            new Dictionary<string, Dictionary<string, string>>();

        /// <summary>Languages and token counts loaded, for the log.</summary>
        public static readonly Dictionary<string, int> Loaded = new Dictionary<string, int>();

        private static readonly AccessTools.FieldRef<global::Localization, Dictionary<string, string>> Translations =
            AccessTools.FieldRefAccess<global::Localization, Dictionary<string, string>>("m_translations");

        private static bool _setUp;

        /// <summary>From FattyPlugin.Awake: reads the built-in and the override files once. Harmless on a headless server.</summary>
        public static void Setup()
        {
            if (_setUp) return;
            _setUp = true;

            Languages.Clear();
            Languages["English"] = new Dictionary<string, string>(FattyText.English);

            try { LoadEmbedded(); }
            catch (Exception e) { Warn($"Built-in translations not loaded (English stays): {e.Message}"); }

            try { LoadOverrides(); }
            catch (Exception e) { Warn($"Translation overrides not loaded: {e.Message}"); }

            Loaded.Clear();
            var parts = new List<string>();
            foreach (var kv in Languages)
            {
                Loaded[kv.Key] = kv.Value.Count;
                parts.Add($"{kv.Key} {kv.Value.Count}");
            }
            FattyPlugin.Instance?.Log.LogInfo(
                $"Localization: {Loaded.Count} languages ({string.Join(", ", parts)}) of {FattyText.English.Count} tokens.");

            WriteTemplate();
        }

        /// <summary>The words for <paramref name="language"/>: English under the language.</summary>
        public static Dictionary<string, string> WordsFor(string language)
        {
            var words = new Dictionary<string, string>(FattyText.English);
            if (!string.IsNullOrEmpty(language) && language != "English" && Languages.TryGetValue(language, out var lang))
                foreach (var kv in lang) words[kv.Key] = kv.Value;
            else if (Languages.TryGetValue("English", out var en))
                foreach (var kv in en) words[kv.Key] = kv.Value;   // an English override file
            return words;
        }

        /// <summary>From the Localization.SetupLanguage postfix and from Awake: puts Fatty's words for
        /// <paramref name="language"/> into Valheim's dictionary and empties its cache.</summary>
        public static void Apply(global::Localization loc, string language)
        {
            if (!_setUp) Setup();

            if (string.IsNullOrEmpty(language))
            {
                try { language = loc?.GetSelectedLanguage(); } catch { language = null; }
                if (string.IsNullOrEmpty(language)) language = FattyText.Language;
            }

            Dictionary<string, string> words = WordsFor(language);
            FattyText.SetCurrent(language, words);

            if (loc == null) return;

            try
            {
                Dictionary<string, string> map = Translations(loc);
                foreach (var kv in words)
                    map[kv.Key] = kv.Value;

                // Localize keeps an LRU cache of what it has already translated; flush it so a language switch
                // cannot leave an old word on screen.
                object cache = AccessTools.Field(typeof(global::Localization), "m_cache")?.GetValue(loc);
                cache?.GetType().GetMethod("EvictAll")?.Invoke(cache, null);
            }
            catch (Exception e)
            {
                Warn($"Could not add Fatty's words: {e.Message}");
            }
        }

        private static void LoadEmbedded()
        {
            Assembly asm = typeof(FattyLocalization).Assembly;
            foreach (string name in asm.GetManifestResourceNames())
            {
                if (!name.StartsWith(ResourcePrefix, StringComparison.Ordinal) || !name.EndsWith(".json", StringComparison.Ordinal))
                    continue;
                string lang = name.Substring(ResourcePrefix.Length, name.Length - ResourcePrefix.Length - ".json".Length);
                try
                {
                    using (Stream s = asm.GetManifestResourceStream(name))
                    using (var r = new StreamReader(s, Encoding.UTF8))
                        Merge(lang, r.ReadToEnd(), "built-in " + lang);
                }
                catch (Exception e)
                {
                    Warn($"Built-in {lang} translation skipped: {e.Message}");
                }
            }
        }

        private static void LoadOverrides()
        {
            string root = OverrideDir;
            if (!Directory.Exists(root)) return;

            foreach (string dir in Directory.GetDirectories(root))
            {
                string lang = Path.GetFileName(dir);
                foreach (string file in Directory.GetFiles(dir, "*.json"))
                {
                    try
                    {
                        Merge(lang, File.ReadAllText(file, Encoding.UTF8), file);
                        FattyPlugin.Instance?.Log.LogInfo($"Translation override loaded: {lang}/{Path.GetFileName(file)}");
                    }
                    catch (Exception e)
                    {
                        FattyPlugin.Instance?.Log.LogWarning($"Translation override {file} skipped: {e.Message}");
                    }
                }
            }
        }

        private static void Merge(string lang, string json, string source)
        {
            if (string.IsNullOrEmpty(lang) || !char.IsUpper(lang[0]))
            {
                FattyPlugin.Instance?.Log.LogWarning(
                    $"{source}: '{lang}' is not a Valheim language name (e.g. German, Portuguese_Brazilian); skipped.");
                return;
            }

            Dictionary<string, string> parsed = FlatJson.Parse(json);
            if (!Languages.TryGetValue(lang, out var words))
                Languages[lang] = words = new Dictionary<string, string>();

            int unknown = 0;
            foreach (var kv in parsed)
            {
                string key = kv.Key.TrimStart('$');
                if (string.IsNullOrEmpty(kv.Value)) continue;            // empty = "not translated yet": English shows
                if (!FattyText.English.ContainsKey(key)) { unknown++; continue; }
                words[key] = kv.Value;
            }
            if (unknown > 0)
                FattyPlugin.Instance?.Log.LogWarning($"{source}: {unknown} unknown key(s) ignored.");
        }

        // The current English source next to the overrides, for anyone writing a translation. It sits at the folder's top
        // level, where nothing is loaded from, and is rewritten only when the English changed. No BOM (CLAUDE.md).
        private static void WriteTemplate()
        {
            try
            {
                string text = FlatJson.Write(FattyText.English);
                string path = Path.Combine(OverrideDir, TemplateFile);
                if (File.Exists(path) && File.ReadAllText(path, Encoding.UTF8) == text) return;
                Directory.CreateDirectory(OverrideDir);
                File.WriteAllText(path, text, new UTF8Encoding(false));
            }
            catch (Exception e)
            {
                Warn($"Translation template not written (non-fatal): {e.Message}");
            }
        }

        private static void Warn(string msg) => FattyPlugin.Instance?.Log.LogWarning($"Fatty [Localization] {msg}");
    }

    /// <summary>Puts Fatty's words into every language Valheim sets up (at load and on a language change).</summary>
    [HarmonyPatch(typeof(global::Localization), nameof(global::Localization.SetupLanguage))]
    public static class Localization_SetupLanguage_Patch
    {
        [HarmonyPostfix]
        public static void Postfix(global::Localization __instance, string language)
        {
            try { FattyLocalization.Apply(__instance, language); }
            catch (Exception e) { FattyPlugin.Instance?.Log.LogWarning($"Fatty [Localization] {e.Message}"); }
        }
    }

    /// <summary>
    /// A JSON object of string values, nothing more: what a translation file is. Copied from Njord 2.1.2 (Fatty's
    /// Newtonsoft is a separate dependency it does not need here). Anything else (a nested object, a number, a
    /// trailing comma) is an error, and the file is skipped with a warning.
    /// </summary>
    public static class FlatJson
    {
        public static Dictionary<string, string> Parse(string json)
        {
            var result = new Dictionary<string, string>();
            int i = 0;
            if (json == null) throw new FormatException("empty file");
            if (json.Length > 0 && json[0] == '﻿') i++;   // a BOM is tolerated here; check_translations refuses it in the repo

            Skip(json, ref i);
            Expect(json, ref i, '{');
            Skip(json, ref i);
            if (Peek(json, i) == '}') { i++; return End(json, i, result); }

            while (true)
            {
                Skip(json, ref i);
                string key = ReadString(json, ref i);
                Skip(json, ref i);
                Expect(json, ref i, ':');
                Skip(json, ref i);
                string value = ReadString(json, ref i);
                result[key] = value;
                Skip(json, ref i);
                char c = Peek(json, i);
                if (c == ',') { i++; continue; }
                if (c == '}') { i++; return End(json, i, result); }
                throw new FormatException($"',' or '}}' expected at character {i}");
            }
        }

        private static Dictionary<string, string> End(string json, int i, Dictionary<string, string> result)
        {
            Skip(json, ref i);
            if (i < json.Length) throw new FormatException($"text after the closing '}}' at character {i}");
            return result;
        }

        private static char Peek(string s, int i) => i < s.Length ? s[i] : '\0';

        private static void Skip(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }

        private static void Expect(string s, ref int i, char c)
        {
            if (Peek(s, i) != c) throw new FormatException($"'{c}' expected at character {i}");
            i++;
        }

        private static string ReadString(string s, ref int i)
        {
            Expect(s, ref i, '"');
            var sb = new StringBuilder();
            while (true)
            {
                if (i >= s.Length) throw new FormatException("a string never ends");
                char c = s[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                if (i >= s.Length) throw new FormatException("a string never ends");
                char e = s[i++];
                switch (e)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (i + 4 > s.Length) throw new FormatException("a \\u escape is cut short");
                        sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        i += 4;
                        break;
                    default: throw new FormatException($"unknown escape \\{e} at character {i - 1}");
                }
            }
        }

        public static string Write(Dictionary<string, string> words)
        {
            var sb = new StringBuilder("{\n");
            int n = 0;
            foreach (var kv in words)
            {
                sb.Append("  ").Append(Quote(kv.Key)).Append(": ").Append(Quote(kv.Value));
                sb.Append(++n < words.Count ? ",\n" : "\n");
            }
            return sb.Append("}\n").ToString();
        }

        private static string Quote(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.Append('"').ToString();
        }
    }
}
