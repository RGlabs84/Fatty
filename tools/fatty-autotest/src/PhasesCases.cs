// Phase C (Fatty 1.4.1, 2026-12-13): a test case for every DESIGN.md claim that had none (hard rule 1, the design check's
// first count). Each case runs through the game's own path where one exists (Inventory -> Player.ConsumeItem), restores what
// it changed, and names its DESIGN.md claim in the check's name ("C D3.2: ...") so DESIGN-CHECK.tsv can cite the PASS line.
// Foods are picked by Fatty's own category from ObjectDB, never by a hard-coded list, so a renamed or re-sorted prefab shows
// up as a FAIL with the reason instead of a silent skip.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Fatty.Configuration;
using Fatty.Patches;
using Fatty.Progression;
using Fatty.Scanners;
using Fatty.Synergies;
using UnityEngine;

namespace FattyAutoTest
{
    public partial class AutoTest
    {
        static int SeHash(string name) => name.GetStableHashCode();
        static bool HasSe(Player p, string name) => p.GetSEMan().HaveStatusEffect(SeHash(name));

        static bool IsFoodItem(ItemDrop d) =>
            d != null && d.m_itemData.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable &&
            (d.m_itemData.m_shared.m_food > 0f || d.m_itemData.m_shared.m_foodStamina > 0f || d.m_itemData.m_shared.m_foodEitr > 0f);

        /// <summary>Base-game foods (no mod in this rig) of one Fatty category, solid or drink, in a stable order.</summary>
        static List<string> FoodsOf(string category, bool drink) =>
            ObjectDB.instance.m_items.Select(g => g != null ? g.GetComponent<ItemDrop>() : null)
                .Where(d => IsFoodItem(d) && CategoryManager.GetCategoryForPrefab(d.name) == category && CategoryManager.IsDrinkPrefab(d.name) == drink)
                .Select(d => d.name).OrderBy(n => n, StringComparer.Ordinal).ToList();

        static List<string> AllDrinks() =>
            ObjectDB.instance.m_items.Select(g => g != null ? g.GetComponent<ItemDrop>() : null)
                .Where(d => d != null && d.m_itemData.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable && CategoryManager.IsDrinkPrefab(d.name))
                .Select(d => d.name).OrderBy(n => n, StringComparer.Ordinal).ToList();

        /// <summary>Eat or drink one, through the game's own path.</summary>
        static bool Eat(Player p, string prefab)
        {
            Inventory inv = p.GetInventory();
            ItemDrop.ItemData item = inv.AddItem(prefab, 1, 1, 0, 0L, "", false);
            if (item == null) return false;
            bool ok = p.ConsumeItem(inv, item);
            if (!ok) inv.RemoveItem(item);
            return ok;
        }

        /// <summary>An empty stomach and no vanilla potion or mead effect (their shared cooldown would refuse the next mead).</summary>
        static IEnumerator Empty(Player p)
        {
            p.m_foods.Clear();
            SEMan sm = p.GetSEMan();
            foreach (StatusEffect se in sm.GetStatusEffects().ToList())
                if (!se.name.StartsWith("SE_Fatty_", StringComparison.Ordinal)) sm.RemoveStatusEffect(se.NameHash(), true);
            p.UpdateFood(0f, true);
            yield return Sec(1.5f);
        }

        static string Stomach(Player p) => string.Join(", ", p.m_foods.Select(f => PlayerPatches.ResolvePrefabName(f) + $"({f.m_time:0})"));

        IEnumerator PhaseC()
        {
            Player p = Player.m_localPlayer;
            int slotsWas = ConfigManager.foodSlots.Value, drinksWas = ConfigManager.drinkSlots.Value, stacksWas = ConfigManager.maxFoodStacks.Value;
            float ceilingWas = ConfigManager.maxEffectDuration.Value;
            bool decayWas = ConfigManager.noFoodDecay.Value, milesWas = ConfigManager.enableMilestones.Value, scaleWas = ConfigManager.scaleRegenWithPool.Value;
            int tier1Was = ConfigManager.milestoneTier1Count.Value, fat1Was = ConfigManager.fatnessTier1Count.Value;
            try
            {
                List<string> meat = FoodsOf("Meat", false), produce = FoodsOf("Produce", false), sweet = FoodsOf("Sweet", false),
                    fish = FoodsOf("Fish", false), drinks = AllDrinks();
                Result("INFO", "C: foods by Fatty category in this ObjectDB",
                    $"meat {meat.Count}, produce {produce.Count}, sweet {sweet.Count}, fish {fish.Count}, drinks {drinks.Count}");

                // ---- D6.1: every food is scanned and filed (an entry of its own, not the Unknown fallback by absence)
                var foods = ObjectDB.instance.m_items.Select(g => g != null ? g.GetComponent<ItemDrop>() : null).Where(IsFoodItem).Select(d => d.name).ToList();
                var unfiled = foods.Where(n => !CategoryManager._categoryByPrefab.ContainsKey(n)).ToList();
                int unknown = foods.Count(n => CategoryManager.GetCategoryForPrefab(n) == "Unknown");
                Check(FoodScanner.ScanComplete && foods.Count > 0 && unfiled.Count == 0, "C D6.1: every food in the game is scanned and given a category",
                    $"{foods.Count - unfiled.Count} of {foods.Count} filed ({unknown} as Unknown); scan complete {FoodScanner.ScanComplete}" + (unfiled.Count > 0 ? "; not filed: " + string.Join(", ", unfiled.Take(8)) : ""));

                // ---- D6.2: a hand edit in Fatty_FoodData.json is kept (run-autotest.ps1 seeds the file from the previous run)
                string seeded = Environment.GetEnvironmentVariable("FT_AUTOTEST_SEEDED_EDIT");   // "Blueberries=Fish"
                if (string.IsNullOrEmpty(seeded))
                    Result("SKIP", "C D6.2: a hand edit in Fatty_FoodData.json is kept", "NOT ASSESSED: the rig had no earlier Fatty_FoodData.json to seed (the first run on a fresh client copy)");
                else
                {
                    string[] kv = seeded.Split('=');
                    string now = CategoryManager.GetCategoryForPrefab(kv[0]);
                    Check(now == kv[1], "C D6.2: a hand edit in Fatty_FoodData.json is kept", $"seeded {kv[0]} as {kv[1]}; Fatty files it as {now}");
                    // put it back for the cases below, and build the food lists again: they were read while the edit stood
                    // (the 2026-12-13 run picked Blueberries as one of the "2 Fish" and failed D3.3 for it)
                    CategoryManager.Classify(kv[0], "Produce", false);
                    meat = FoodsOf("Meat", false); produce = FoodsOf("Produce", false); sweet = FoodsOf("Sweet", false);
                    fish = FoodsOf("Fish", false); drinks = AllDrinks();
                }

                // ---- D1.6: a food lasts Food Duration Multiplier times its burn time
                yield return Empty(p);
                ItemDrop meatDrop = ObjectDB.instance.GetItemPrefab("CookedMeat").GetComponent<ItemDrop>();
                bool ate = Eat(p, "CookedMeat");
                yield return Sec(1f);
                float want = meatDrop.m_itemData.m_shared.m_foodBurnTime * ConfigManager.foodDurationMultiplier.Value;
                float got = p.m_foods.Count > 0 ? p.m_foods[0].m_time : -1f;
                Check(ate && Mathf.Abs(got - want) <= 5f, "C D1.6: food lasts Food Duration Multiplier times as long",
                    $"Cooked Meat burn {meatDrop.m_itemData.m_shared.m_foodBurnTime:0} s x {ConfigManager.foodDurationMultiplier.Value} = {want:0} s; timer reads {got:0} s");

                // ---- D1.1: no decay - full stats until the timer ends; off restores the fade
                ConfigManager.noFoodDecay.Value = true;
                yield return Sec(1.5f);
                float fullHp = p.GetMaxHealth();
                if (p.m_foods.Count > 0) p.m_foods[0].m_time = want * 0.05f;   // 5% of its time left
                yield return Sec(1.5f);
                float lateHp = p.GetMaxHealth();
                ConfigManager.noFoodDecay.Value = false;
                yield return Sec(1.5f);
                float fadedHp = p.GetMaxHealth();
                ConfigManager.noFoodDecay.Value = decayWas;
                Check(Mathf.Abs(lateHp - fullHp) < 0.5f && fadedHp < lateHp - 1f, "C D1.1: with No Food Decay on a food gives every point until its timer ends; off restores the fade",
                    $"max health fresh {fullHp:0.0}, at 5% time left {lateHp:0.0} (decay off: {fadedHp:0.0})");

                // ---- D1.5: only the newest copy in a stack counts down
                yield return Empty(p);
                Eat(p, "CookedMeat"); yield return Sec(0.5f); Eat(p, "CookedMeat");
                yield return Sec(1f);
                float[] t0 = p.m_foods.Select(f => f.m_time).ToArray();
                yield return Sec(4f);
                float[] t1 = p.m_foods.Select(f => f.m_time).ToArray();
                int moving = t0.Length == t1.Length ? t0.Zip(t1, (a, b) => a - b > 2f ? 1 : 0).Sum() : -1;
                int frozen = t0.Length == t1.Length ? t0.Zip(t1, (a, b) => Mathf.Abs(a - b) < 0.5f ? 1 : 0).Sum() : -1;
                Check(t0.Length == 2 && moving == 1 && frozen == 1, "C D1.5: only the newest copy in a stack counts down",
                    $"two Cooked Meat, timers {string.Join("/", t0.Select(x => x.ToString("0")))} -> {string.Join("/", t1.Select(x => x.ToString("0")))} after 4 s: {moving} counting, {frozen} frozen");

                // ---- D3.2-D3.4: the three other synergies (Balanced Diet is phase F's)
                yield return Synergy(p, "C D3.2: 3 Sweets + 1 Drink switches on Sugar Rush", SynergyEffects.SugarRushHash, sweet.Take(3), drinks.Where(d => d != DrinkBuffs.TastyMeadPrefab).Take(1));
                yield return Synergy(p, "C D3.3: 2 Fish + 1 Produce switches on Fisherman's Friend", SynergyEffects.FishermanHash, fish.Take(2).Concat(produce.Take(1)), Enumerable.Empty<string>());
                yield return Synergy(p, "C D3.4: 3 Meat + 1 Drink switches on Lumberjack's Feast", SynergyEffects.LumberjackHash, meat.Take(3), drinks.Where(d => d != DrinkBuffs.TastyMeadPrefab).Take(1));

                // ---- D3.5: a synergy's icon counts down to when the diet stops qualifying
                yield return Empty(p);
                Eat(p, "CookedMeat"); Eat(p, produce.FirstOrDefault() ?? "Raspberry");
                yield return Sec(2.5f);
                StatusEffect bd = p.GetSEMan().GetStatusEffect(SynergyEffects.BalancedDietHash);
                float left = bd != null ? bd.GetRemaningTime() : -1f, shortest = p.m_foods.Count > 0 ? p.m_foods.Min(f => f.m_time) : 0f;
                Check(bd != null && left > 0f && left <= shortest + 2f, "C D3.5: a synergy's icon counts down to when the diet stops qualifying",
                    $"Balanced Diet shows {left:0} s left; the food that ends it has {shortest:0} s");

                // ---- D3.6: one activation lasts at most Max Effect Duration, and returns only after the recipe lapses
                ConfigManager.maxEffectDuration.Value = 0.05f;   // 3 seconds
                yield return Sec(5f);
                bool cut = !p.GetSEMan().HaveStatusEffect(SynergyEffects.BalancedDietHash);
                yield return Sec(2f);
                bool staysCut = !p.GetSEMan().HaveStatusEffect(SynergyEffects.BalancedDietHash);
                ConfigManager.maxEffectDuration.Value = ceilingWas;
                yield return Empty(p);   // the recipe lapses
                Eat(p, "CookedMeat"); Eat(p, produce.FirstOrDefault() ?? "Raspberry");
                yield return Sec(2.5f);
                bool back = p.GetSEMan().HaveStatusEffect(SynergyEffects.BalancedDietHash);
                Check(cut && staysCut && back, "C D3.6: one activation lasts at most Max Effect Duration and returns only after its recipe lapses",
                    $"ceiling 3 s: ended {cut}, stayed off while still qualifying {staysCut}, back after the recipe lapsed and was met again {back}");

                // ---- D4.1: the drink picks a draught by what it does; every mead grants one
                var draughts = new[] { "SE_Fatty_ArcaneDraught", "SE_Fatty_WarriorsDraught", "SE_Fatty_RevelersDraught", "SE_Fatty_SeafarersDraught" };
                var perDrink = new List<string>(); int granted = 0, tried = 0;
                foreach (string d in drinks.Where(d => d != DrinkBuffs.TastyMeadPrefab))
                {
                    yield return Empty(p);
                    if (!Eat(p, d)) { perDrink.Add(d + " refused"); continue; }
                    tried++;
                    yield return Sec(2f);
                    string which = draughts.FirstOrDefault(n => HasSe(p, n));
                    if (which != null) granted++;
                    perDrink.Add($"{d} ({CategoryManager.GetCategoryForPrefab(d)}) -> {which?.Substring(9) ?? "NONE"}");
                }
                bool rightKind = perDrink.All(s => !s.Contains("(Eitr)") || s.Contains("Arcane")) && perDrink.All(s => !s.Contains("(Sweet)") || s.Contains("Reveler"))
                              && perDrink.All(s => !s.Contains("(Meat)") || s.Contains("Warrior")) && perDrink.All(s => !s.Contains("(Fish)") || s.Contains("Seafarer"))
                              && perDrink.All(s => !s.Contains("(Produce)") || s.Contains("Reveler"));   // 1.4.1, the owner's verdict
                Check(tried > 0 && granted == tried && rightKind, "C D4.1: every mead grants the draught its kind picks",
                    $"{granted} of {tried} drinks granted a draught: " + string.Join("; ", perDrink));

                // ---- D1.9: with the drink slot busy a mead still works as in vanilla and gives no draught
                yield return Empty(p);
                var two = drinks.Where(d => d != DrinkBuffs.TastyMeadPrefab).Take(2).ToList();
                if (two.Count == 2 && Eat(p, two[0]))
                {
                    yield return Sec(1.5f);
                    int drinksIn = p.m_foods.Count(f => CategoryManager.IsDrinkPrefab(PlayerPatches.ResolvePrefabName(f)));
                    // the first mead's vanilla effect is what blocks a second mead in vanilla: lift only that, as its cooldown ending would
                    foreach (StatusEffect se in p.GetSEMan().GetStatusEffects().ToList())
                        if (!se.name.StartsWith("SE_Fatty_", StringComparison.Ordinal)) p.GetSEMan().RemoveStatusEffect(se.NameHash(), true);
                    bool drank = Eat(p, two[1]);
                    yield return Sec(1.5f);
                    StatusEffect vanillaSe = ObjectDB.instance.GetItemPrefab(two[1]).GetComponent<ItemDrop>().m_itemData.m_shared.m_consumeStatusEffect;
                    bool itsEffect = vanillaSe == null || p.GetSEMan().HaveStatusEffect(vanillaSe.NameHash());
                    int drinksAfter = p.m_foods.Count(f => CategoryManager.IsDrinkPrefab(PlayerPatches.ResolvePrefabName(f)));
                    Check(drank && itsEffect && drinksIn == 1 && drinksAfter == 1, "C D1.9: with the drink slot busy a mead still works as in vanilla, without a second draught",
                        $"{two[0]} in the slot ({drinksIn} drink); {two[1]} drunk {drank}, its own effect on {itsEffect}; drinks in the stomach after {drinksAfter}");
                }
                else Check(false, "C D1.9: with the drink slot busy a mead still works as in vanilla, without a second draught", "could not drink a first mead: " + string.Join(", ", two));

                // ---- D1.3: food cannot take the drink slot, a drink cannot push out food; Drink Slots 0 shares the food slots
                ConfigManager.foodSlots.Value = 4; ConfigManager.drinkSlots.Value = 1;
                yield return Empty(p);
                var four = meat.Take(2).Concat(produce.Take(2)).ToList();
                foreach (string f in four) Eat(p, f);
                string fifthFood = sweet.FirstOrDefault() ?? fish.FirstOrDefault();
                bool fifthRefused = !Eat(p, fifthFood);
                bool drinkFits = Eat(p, two.FirstOrDefault() ?? "MeadTasty");
                yield return Sec(1f);
                string withSlot = Stomach(p);
                ConfigManager.drinkSlots.Value = 0;
                yield return Empty(p);
                foreach (string f in four.Take(3)) Eat(p, f);
                bool sharedDrink = Eat(p, two.FirstOrDefault() ?? "MeadTasty");
                bool fullNow = !Eat(p, four[3]);
                yield return Sec(1f);
                Check(four.Count == 4 && fifthRefused && drinkFits && sharedDrink && fullNow, "C D1.3: food never takes the drink slot; with Drink Slots 0 drinks share the food slots",
                    $"slots 4+1: a 5th food refused {fifthRefused}, the drink still fits {drinkFits} [{withSlot}]; slots 4+0: 3 foods + a drink {sharedDrink}, then a 4th food refused {fullNow} [{Stomach(p)}]");
                ConfigManager.drinkSlots.Value = drinksWas; ConfigManager.foodSlots.Value = slotsWas;

                // ---- D4.2 / D4.3: a slot full of Tasty Mead makes you Drunk, with the blur, put back after
                ConfigManager.maxFoodStacks.Value = 4;
                yield return Empty(p);
                int tasty = 0;
                for (int i = 0; i < 4; i++) { if (Eat(p, DrinkBuffs.TastyMeadPrefab)) tasty++; yield return Sec(0.3f); }
                yield return Sec(3f);
                bool drunk = p.GetSEMan().HaveStatusEffect(DrinkBuffs.DrunkHash);
                bool blurOn = DrunkVision._overriding;
                Check(tasty == 4 && drunk, "C D4.2: a drink slot full of Tasty Mead makes you Drunk", $"{tasty} of 4 Tasty Mead drunk; Drunk {drunk}");
                if (drunk) yield return Shot("C-drunk", null, keepHud: true);
                yield return Empty(p);
                yield return Sec(4f);
                Check(blurOn && !DrunkVision._overriding, "C D4.3: while Drunk the camera takes Fatty's motion blur, and the player's own setting comes back after",
                    $"blur override while Drunk {blurOn}; after sobering {DrunkVision._overriding} (the look itself is the owner's, on the shots page)");
                ConfigManager.maxFoodStacks.Value = stacksWas;

                // ---- D2.9 / D2.10: Puke arms on the first click, empties on the second, disarms when left; never strips a mead's
                // vanilla effect, never refunds lifetime counts
                yield return Empty(p);
                Eat(p, "CookedMeat"); Eat(p, produce.FirstOrDefault() ?? "Raspberry");
                string mead = two.FirstOrDefault();
                bool meadIn = mead != null && Eat(p, mead);
                yield return Sec(1.5f);
                StatusEffect meadSe = mead != null ? ObjectDB.instance.GetItemPrefab(mead).GetComponent<ItemDrop>().m_itemData.m_shared.m_consumeStatusEffect : null;
                int life0 = FoodLifetimeLog.Load(p).Values.Sum();
                PukeAction.Click();
                bool armed = PukeAction.Armed && p.m_foods.Count == 3;
                yield return Sec(3.5f);
                bool disarmed = !PukeAction.Armed && p.m_foods.Count == 3;
                PukeAction.Click(); PukeAction.Click();
                yield return Sec(1.5f);
                bool emptied = p.m_foods.Count == 0;
                bool meadKept = meadSe == null || p.GetSEMan().HaveStatusEffect(meadSe.NameHash());
                int life1 = FoodLifetimeLog.Load(p).Values.Sum();
                Check(armed && disarmed && emptied, "C D2.9: Puke arms on the first click, empties every slot on the second, and disarms when left",
                    $"first click: armed {armed} (3 in the stomach); left 3.5 s: disarmed {disarmed}; two clicks: emptied {emptied}");
                Check(meadIn && meadKept && life1 == life0, "C D2.10: Puke keeps the mead's vanilla effect (its cooldown) and refunds no lifetime count",
                    $"{mead}'s own effect still on {meadKept}; lifetime total {life0} -> {life1}");

                // ---- D5.1 / D5.2 / D5.4: Getting Fat - a tier gives its bonus; Fatness raises max health; milestones off keeps the tally
                ConfigManager.enableMilestones.Value = true;
                yield return Empty(p);
                var counts0 = MilestoneStore.Load(p);
                int meat0 = MilestoneStore.Get(counts0, "Meat"), total0 = counts0.Values.Sum();
                float carry0 = p.m_maxCarryWeight, hp0 = p.m_baseHP;
                ConfigManager.milestoneTier1Count.Value = meat0 + 2;
                ConfigManager.fatnessTier1Count.Value = total0 + 2;
                yield return Sec(1f);
                Eat(p, "CookedMeat"); yield return Sec(0.5f); Eat(p, "CookedMeat");
                yield return Sec(2.5f);
                var counts1 = MilestoneStore.Load(p);
                float carry1 = p.m_maxCarryWeight, hp1 = p.m_baseHP;
                Check(MilestoneStore.Get(counts1, "Meat") == meat0 + 2 && carry1 > carry0, "C D5.1: eating a category's tier count gives its permanent bonus (Meat: carry weight)",
                    $"Meat eaten {meat0} -> {MilestoneStore.Get(counts1, "Meat")} (tier 1 at {meat0 + 2}); carry weight {carry0:0} -> {carry1:0}");
                Check(counts1.Values.Sum() >= total0 + 2 && hp1 > hp0, "C D5.2: Fatness counts every food and raises base max health",
                    $"eaten in total {total0} -> {counts1.Values.Sum()} (Fatness tier 1 at {total0 + 2}); base health {hp0:0} -> {hp1:0}");
                ConfigManager.enableMilestones.Value = false;
                yield return Sec(2f);
                Eat(p, "CookedMeat");
                yield return Sec(2f);
                var counts2 = MilestoneStore.Load(p);
                bool bonusGone = p.m_maxCarryWeight <= carry0 + 0.1f;
                Check(bonusGone && MilestoneStore.Get(counts2, "Meat") == meat0 + 3, "C D5.4: Enable Milestones off removes the bonuses and keeps the tally",
                    $"carry weight {carry1:0} -> {p.m_maxCarryWeight:0} (base {carry0:0}); Meat still counted {meat0 + 2} -> {MilestoneStore.Get(counts2, "Meat")}");
                ConfigManager.enableMilestones.Value = milesWas;

                // ---- D1.7: regen keeps up with a bigger pool (never slower than with the scaling off)
                yield return Empty(p);
                foreach (string f in meat.Take(2).Concat(sweet.Take(2))) Eat(p, f);
                yield return Sec(2f);
                p.SetGodMode(false);
                float Gain()
                {
                    float before = p.GetStamina();
                    return before;
                }
                ConfigManager.scaleRegenWithPool.Value = true;
                p.UseStamina(p.GetStamina());
                yield return Sec(1.5f);
                float s0 = Gain(); yield return Sec(3f); float on = p.GetStamina() - s0;
                ConfigManager.scaleRegenWithPool.Value = false;
                p.UseStamina(p.GetStamina());
                yield return Sec(1.5f);
                s0 = Gain(); yield return Sec(3f); float off = p.GetStamina() - s0;
                ConfigManager.scaleRegenWithPool.Value = scaleWas;
                p.SetGodMode(true);
                Check(on > 0f && on >= off * 0.98f, "C D1.7: with Scale Regen With Pool on, stamina refills at least as fast as with it off",
                    $"max stamina {p.GetMaxStamina():0}; refilled in 3 s: on {on:0.0}, off {off:0.0}");
            }
            finally
            {
                ConfigManager.foodSlots.Value = slotsWas; ConfigManager.drinkSlots.Value = drinksWas; ConfigManager.maxFoodStacks.Value = stacksWas;
                ConfigManager.maxEffectDuration.Value = ceilingWas; ConfigManager.noFoodDecay.Value = decayWas;
                ConfigManager.enableMilestones.Value = milesWas; ConfigManager.scaleRegenWithPool.Value = scaleWas;
                ConfigManager.milestoneTier1Count.Value = tier1Was; ConfigManager.fatnessTier1Count.Value = fat1Was;
                if (Player.m_localPlayer != null) Player.m_localPlayer.SetGodMode(true);
            }
            yield return Empty(p);
        }

        IEnumerator Synergy(Player p, string name, int hash, IEnumerable<string> foods, IEnumerable<string> drinks)
        {
            yield return Empty(p);
            var list = foods.Concat(drinks).ToList();
            var eaten = new List<string>();
            foreach (string f in list) { eaten.Add($"{f}({CategoryManager.GetCategoryForPrefab(f)}) {(Eat(p, f) ? "eaten" : "refused")}"); yield return Sec(0.3f); }
            yield return Sec(2.5f);
            bool on = hash != 0 && p.GetSEMan().HaveStatusEffect(hash);
            Check(on, name, $"{string.Join(", ", eaten)}; effect on {on}");
        }
    }
}
