using System.Collections.Generic;
using BepInEx.Bootstrap;
using Fatty.Configuration;

namespace Fatty.Scanners
{
    public static class Integrations
    {
        // The real BepInPlugin GUID (confirmed by grepping ValheimCuisine.dll's strings table - the
        // old "com.rocker.valheimcuisine" never matched anything, so this whole block was dead code
        // and every VC_ item fell through to the word-heuristic in FoodScanner alone).
        //
        // Matched IGNORING CASE through PluginLookup. The GUID above was read out of a strings table, and a
        // mod author is free to re-case their own GUID in the next release without it looking like a breaking
        // change to them - which is exactly how this block would go quietly dead a second time.
        public static bool IsValheimCuisineInstalled => PluginLookup.IsLoaded("XutzBR.ValheimCuisine");

        // A hand-authored drink with a hand-authored diet.
        private static void AddDrink(string category, string prefabName)
        {
            CategoryManager.AddHardcodedCategory(category, prefabName);
            CategoryManager.MarkHardcodedDrink(prefabName);
        }

        public static void MapHardcodedIntegrations(Dictionary<string, List<string>> categories)
        {
            if (IsValheimCuisineInstalled)
            {
                FattyPlugin.Instance.Log.LogInfo("Valheim Cuisine detected! Injecting hardcoded categories...");

                // Most VC dish names are Norse/thematic titles ("Fensalir Skause", "Bonemaw Chowder")
                // with no recognizable food keyword in them at all, so FoodScanner's name-heuristic
                // silently defaults them all to Vegetable - not wrong exactly, just uninformed. These
                // overrides come from cross-referencing every real scanned VC_ prefab (Fatty_FoodData.json)
                // against VC's own published recipe doc (dish name -> actual ingredients), not guessing -
                // e.g. "Fensalir Skause" contains Deer Meat -> Meat, "Pike Fillets" contains Pike -> Fish.
                // Matters for gameplay: the Balanced Diet / Fisherman's Friend / Lumberjack's Feast
                // synergies require specific category combinations to trigger.

                // Meat
                CategoryManager.AddHardcodedCategory("Meat","VC_NeckSoup");
                CategoryManager.AddHardcodedCategory("Meat","VC_ForestSkewer");
                CategoryManager.AddHardcodedCategory("Meat","VC_TrollStew");
                CategoryManager.AddHardcodedCategory("Meat","VC_BoarStew");
                CategoryManager.AddHardcodedCategory("Meat","VC_NeckStew");
                CategoryManager.AddHardcodedCategory("Meat","VC_SmokedBearStew");
                CategoryManager.AddHardcodedCategory("Meat","VC_FensalirSkause");
                CategoryManager.AddHardcodedCategory("Meat","VC_BloodyBroth");
                CategoryManager.AddHardcodedCategory("Meat","VC_TrollJerky");
                CategoryManager.AddHardcodedCategory("Meat","VC_ColdCuredNeck");
                CategoryManager.AddHardcodedCategory("Meat","VC_YdalirSkause");
                CategoryManager.AddHardcodedCategory("Meat","VC_UlvTailStew");
                CategoryManager.AddHardcodedCategory("Meat","VC_HatchlingSoup");
                CategoryManager.AddHardcodedCategory("Meat","VC_LoxJerky");
                CategoryManager.AddHardcodedCategory("Meat","VC_NeckBarleyStew");
                CategoryManager.AddHardcodedCategory("Meat","VC_AlfablotStew");
                CategoryManager.AddHardcodedCategory("Meat","VC_JarnbjornStew");
                CategoryManager.AddHardcodedCategory("Meat","VC_HareJerky");
                CategoryManager.AddHardcodedCategory("Meat","VC_TrollAspic");
                CategoryManager.AddHardcodedCategory("Meat","VC_ChickenStew");
                CategoryManager.AddHardcodedCategory("Meat","VC_HareStew");
                CategoryManager.AddHardcodedCategory("Meat","VC_DvergrMageBroth");
                CategoryManager.AddHardcodedCategory("Meat","VC_MorgenJerky");
                CategoryManager.AddHardcodedCategory("Meat","VC_Biksemad");
                CategoryManager.AddHardcodedCategory("Meat","VC_BonemawStew");
                CategoryManager.AddHardcodedCategory("Meat","VC_VarangianStew");
                CategoryManager.AddHardcodedCategory("Meat","VC_BonemawChowder");
                CategoryManager.AddHardcodedCategory("Meat","VC_SerpentChowder");
                CategoryManager.AddHardcodedCategory("Meat","VC_LyngbakrChowder");
                CategoryManager.AddHardcodedCategory("Meat","VC_RegalPorridge");
                CategoryManager.AddHardcodedCategory("Meat","VC_FolkvangrNattmal");
                CategoryManager.AddHardcodedCategory("Meat","VC_WolfWraps");
                CategoryManager.AddHardcodedCategory("Meat","VC_DvergrDagmal");
                CategoryManager.AddHardcodedCategory("Meat","VC_Bacon");
                CategoryManager.AddHardcodedCategory("Meat","VC_SmokedBoarHam");
                CategoryManager.AddHardcodedCategory("Meat","VC_SmokedDrakeHeart");
                CategoryManager.AddHardcodedCategory("Meat","VC_BoarHam");
                CategoryManager.AddHardcodedCategory("Meat","VC_BonemawHakarl");
                CategoryManager.AddHardcodedCategory("Meat","VC_Hakarl");
                CategoryManager.AddHardcodedCategory("Meat","VC_UncuredWolfSalami");
                CategoryManager.AddHardcodedCategory("Meat","VC_PickledEntrails");
                CategoryManager.AddHardcodedCategory("Meat","VC_UnfermentedPickledEntrails");

                // Fish
                CategoryManager.AddHardcodedCategory("Fish","VC_PikeFillets");
                CategoryManager.AddHardcodedCategory("Fish","VC_PerchSteak"); // "steak" would otherwise win it as Meat - it's Perch, a fish
                CategoryManager.AddHardcodedCategory("Fish","VC_BloodmoonStew");
                CategoryManager.AddHardcodedCategory("Fish","VC_GrouperPottage");
                CategoryManager.AddHardcodedCategory("Fish","VC_CrispyPuffers");
                CategoryManager.AddHardcodedCategory("Fish","VC_DeepNorthRagout");
                CategoryManager.AddHardcodedCategory("Fish","VC_MunarvagrSkause");
                CategoryManager.AddHardcodedCategory("Fish","VC_JomsvikingStew");
                CategoryManager.AddHardcodedCategory("Fish","VC_Gravlaks");
                CategoryManager.AddHardcodedCategory("Fish","VC_HighlanderDagmal");
                CategoryManager.AddHardcodedCategory("Fish","VC_Stockfish");
                CategoryManager.AddHardcodedCategory("Fish","VC_PickledHerring");
                CategoryManager.AddHardcodedCategory("Fish","VC_UnfermentedPickledHerring");
                CategoryManager.AddHardcodedCategory("Fish","VC_UnfermentedRakfisk");
                CategoryManager.AddHardcodedCategory("Fish","VC_UnfermentedLutefisk");

                // Sweet
                CategoryManager.AddHardcodedCategory("Sweet","VC_EctoplasmSoup");
                CategoryManager.AddHardcodedCategory("Sweet","VC_Lefse");
                CategoryManager.AddHardcodedCategory("Sweet","VC_Multekrem");
                CategoryManager.AddHardcodedCategory("Sweet","VC_CreamBastarde");
                CategoryManager.AddHardcodedCategory("Sweet","VC_Blodplattar");
                CategoryManager.AddHardcodedCategory("Sweet","VC_FruitBowl");
                CategoryManager.AddHardcodedCategory("Sweet","VC_HerbalRemedy");

                // 1.4.2: the dishes that were still Unknown on a full mod pack (a scan of Valheim Cuisine 2.3.7: 91 of 368), sorted by the
                // ingredients in its own recipes and approved by the owner on a review page, 2026-12-25. Left without a diet on purpose:
                // the philters, decoctions, cordials, extracts, drops, warding potions and ointments. They are medicine, not food.
                CategoryManager.AddHardcodedCategory("Meat","VC_MyrkvidrSkause");
                CategoryManager.AddHardcodedCategory("Meat","VC_Blodpolse");
                CategoryManager.AddHardcodedCategory("Meat","VC_MountainHotpot");
                CategoryManager.AddHardcodedCategory("Meat","VC_Aebleflaesk");
                CategoryManager.AddHardcodedCategory("Meat","VC_WarriorPottage");
                CategoryManager.AddHardcodedCategory("Meat","VC_JarnvidrSkause");
                CategoryManager.AddHardcodedCategory("Meat","VC_MimameidrSkause");
                CategoryManager.AddHardcodedCategory("Meat","VC_KettleWorms");
                CategoryManager.AddHardcodedCategory("Meat","VC_VigridrSkause");
                CategoryManager.AddHardcodedCategory("Meat","VC_Hvidpolse");
                CategoryManager.AddHardcodedCategory("Meat","VC_GalgvidrSkause");
                CategoryManager.AddHardcodedCategory("Meat","VC_SmokedGoods");
                CategoryManager.AddHardcodedCategory("Meat","VC_ManagarmrChop");
                CategoryManager.AddHardcodedCategory("Meat","VC_Saehrimnir");
                CategoryManager.AddHardcodedCategory("Meat","VC_SveigdirMeal");
                CategoryManager.AddHardcodedCategory("Meat","VC_HrodvitnirStewpot");
                CategoryManager.AddHardcodedCategory("Meat","VC_EljudnirBanquet");
                CategoryManager.AddHardcodedCategory("Meat","VC_DragonslayerDagmal");
                CategoryManager.AddHardcodedCategory("Meat","VC_ValhallaFeast");
                CategoryManager.AddHardcodedCategory("Meat","VC_SkilfingarMeal");
                CategoryManager.AddHardcodedCategory("Meat","VC_ColdCuts");
                CategoryManager.AddHardcodedCategory("Meat","VC_Morrpolse");
                CategoryManager.AddHardcodedCategory("Meat","VC_Butter"); // milk foods sit with eggs and lox cheese, which are Meat
                CategoryManager.AddHardcodedCategory("Meat","VC_UnfermentedBogButter");
                CategoryManager.AddHardcodedCategory("Meat","VC_UnfermentedSkyr");
                CategoryManager.AddHardcodedCategory("Meat","VC_Skyr");
                CategoryManager.AddHardcodedCategory("Fish","VC_IcelandicFritters");
                CategoryManager.AddHardcodedCategory("Fish","VC_CookedBarnacles"); // barnacles count as seafood
                CategoryManager.AddHardcodedCategory("Fish","VC_BraisedBarnacles");
                CategoryManager.AddHardcodedCategory("Fish","VC_NjordFavorite");
                CategoryManager.AddHardcodedCategory("Fish","VC_NoatunFeast");
                CategoryManager.AddHardcodedCategory("Fish","VC_Smorrebrod"); // the fermented trout on it
                CategoryManager.AddHardcodedCategory("Sweet","VC_IdunnConfiture");
                CategoryManager.AddHardcodedCategory("Sweet","VC_Aebleskiver");
                CategoryManager.AddHardcodedCategory("Sweet","VC_Krumkakes");
                CategoryManager.AddHardcodedCategory("Sweet","VC_Rommegrot");
                CategoryManager.AddHardcodedCategory("Sweet","VC_Snowballls");
                CategoryManager.AddHardcodedCategory("Sweet","VC_HindarfjallPlatter"); // lefse and eyescream
                CategoryManager.AddHardcodedCategory("Sweet","VC_Ollebrod"); // a beer porridge, but it is eaten
                CategoryManager.AddHardcodedCategory("Produce","VC_Pottage");
                CategoryManager.AddHardcodedCategory("Produce","VC_Gruel");
                CategoryManager.AddHardcodedCategory("Produce","VC_Surkal");
                CategoryManager.AddHardcodedCategory("Produce","VC_PickleSoup");
                CategoryManager.AddHardcodedCategory("Produce","VC_RugbraudDough");
                CategoryManager.AddHardcodedCategory("Produce","VC_PaltbrodDough");
                CategoryManager.AddHardcodedCategory("Produce","VC_Rugbraud");
                CategoryManager.AddHardcodedCategory("Produce","VC_UnfermentedSappedEyes");

                // Drinks: these take the dedicated drink slot (dishes whose standout ingredient is a
                // mead/ale/perry, e.g. stews and "Dagmál" platters flavored with one). This only sets
                // the SLOT - the diet category is still derived from the item's own stats and name, so
                // VC_ElivagarTea lands as an Eitr drink and VC_ShroomBeer as a Vegetable one without
                // either being spelled out here.
                CategoryManager.MarkHardcodedDrink("VC_PerryBroth");
                CategoryManager.MarkHardcodedDrink("VC_GlowingStew");
                CategoryManager.MarkHardcodedDrink("VC_PerryPorridge");
                CategoryManager.MarkHardcodedDrink("VC_MistyFondue");
                CategoryManager.MarkHardcodedDrink("VC_Bragafull");
                CategoryManager.MarkHardcodedDrink("VC_PeasantDagmal");
                CategoryManager.MarkHardcodedDrink("VC_VarangianDagmal");
                CategoryManager.MarkHardcodedDrink("VC_SpicedPerry");
                CategoryManager.MarkHardcodedDrink("VC_ShroomBeer");
                CategoryManager.MarkHardcodedDrink("VC_UnfermentedSpicedPerry"); // matches its fermented counterpart, VC_SpicedPerry
                CategoryManager.MarkHardcodedDrink("VC_Blaand");
                CategoryManager.MarkHardcodedDrink("VC_FulingBeer");
                CategoryManager.MarkHardcodedDrink("VC_FulingBlaand");
                CategoryManager.MarkHardcodedDrink("VC_Booze");
                CategoryManager.MarkHardcodedDrink("VC_Tunnelrumbler");
                CategoryManager.MarkHardcodedDrink("VC_Nogginfog");

                // 1.4.2: horns, eggnog and the like. The diet is spelled out by what each one says it does, instead of leaving it to
                // ClassifyDrinkByEffect: moving and stamina is Sweet (Reveler's), the sea is Fish (Seafarer's), carrying and immunities are Meat (Warrior's).
                AddDrink("Sweet","VC_BloodmoonHorn");
                AddDrink("Sweet","VC_HermodrWaterskin");
                AddDrink("Sweet","VC_VorEggnog");
                AddDrink("Fish","VC_RanEmbrace");
                AddDrink("Fish","VC_AegirBlessing");
                AddDrink("Meat","VC_SvadilfariWater");
                AddDrink("Meat","VC_VaettirTears");
                AddDrink("Meat","VC_EirGlogg");
                AddDrink("Meat","VC_TorrablotHorn");
                AddDrink("Sweet","VC_EinherjarKeg");
            }
        }
    }
}
