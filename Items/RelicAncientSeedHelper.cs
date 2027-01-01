using System;
using RelicArchive.Core;
using RelicArchive.Domain;

namespace RelicArchive.Items
{
    /// <summary>
    /// 「古代复苏营养果种子」衍生植物辅助模块（不占用常规 24+24 图鉴槽位）：
    /// - 数值与词条完全对标原版 nutrifruit_seed（价值 40、工作量 23、产量 5、耗水 100、营养 150±100/50），移除 infertile（不育）词条。
    /// - 收获时固定返还 1 颗同款种子（25% 概率额外产出第 2 颗），且仅产出一种作物：原版超大营养果（CreateNutrifruitHuge）。
    /// - harvestItemId 设为 "nutrifruit"，原生复用原版水培机与寒星古代水培机的 nutrifruit_p 覆盖层、水肥污染、斧头铲除与存档持久化。
    /// </summary>
    internal static class RelicAncientSeedHelper
    {
        public const string PlantId = RelicItemIds.AncientNutrifruitSeed;
        private const string VanillaHydroponicAtlas = "Items/items_hydroponic_plant";
        private static bool plantRegistered;

        public static void RegisterPlantDefinition()
        {
            if (plantRegistered)
            {
                return;
            }
            try
            {
                if (PlantRegistry.Contains(PlantId))
                {
                    plantRegistered = true;
                    return;
                }

                PlantDefinition def = new PlantDefinition(PlantId, "Ancient Nutrifruit", "nutrifruit", 35, 5)
                    .Nutriment(225, 150, 75)
                    .Water(150)
                    .ReturnsSeeds()
                    .Innate("complex_genome", 2)
                    .Innate("fast_grower", 2)
                    .Innate("nutritious", 1)
                    .Innate("bountiful", 2)
                    .Innate("hardy", 1)
                    .OnHarvest(HarvestAncientNutrifruit);

                PlantRegistry.Add(def);
                plantRegistered = true;
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicAncientSeedHelper RegisterPlantDefinition failed: " + ex);
            }
        }

        public static GameItem CreateSeed()
        {
            RegisterPlantDefinition();

            GameItem seed = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.AncientNutrifruitSeed}_name", "古代复苏营养果种子"));

            ModContext.ApplySpriteWithFallback(
                seed,
                RelicItemIds.AncientNutrifruitSeed,
                VanillaHydroponicAtlas,
                "nutrifruit_modified_seed",
                1,
                1);

            seed.shortDescription = LocUtil.Get($"item_{RelicItemIds.AncientNutrifruitSeed}_desc", string.Empty);
            seed.flavorText = LocUtil.Get($"item_{RelicItemIds.AncientNutrifruitSeed}_flavor", string.Empty);
            seed.identifier = RelicItemIds.AncientNutrifruitSeed;
            seed.SetGameItemType("SEED");
            seed.unitValue = PlantList.NUTRIFRUIT_SEED_VALUE;

            HydroponicHelper.InitSeedItem(seed, PlantId);
            PlantGeneticsHelper.SetTraitRank(seed, "infertile", 0);

            seed.onLoaded = (Action<GameItem>)Delegate.Combine(seed.onLoaded, new Action<GameItem>(OnSeedLoaded));
            return seed;
        }

        public static GameItem CreateSeedForReviverQuality(RelicQuality reviverQuality)
        {
            GameItem seed = CreateSeed();
            if (seed != null)
            {
                seed.SyncModifiedState();
            }
            return seed;
        }

        private static void OnSeedLoaded(GameItem seed)
        {
            if (seed == null)
            {
                return;
            }
            RegisterPlantDefinition();
            if (seed.useSpriteFromMod
                && seed.spriteAtlasPath != ModContext.ModId
                && ModContext.TryGetModSprite(RelicItemIds.AncientNutrifruitSeed, out _))
            {
                seed.SetSpriteAndShapeFromMod(ModContext.ModId, RelicItemIds.AncientNutrifruitSeed);
            }
        }

        public static GameItem CreateFruit()
        {
            return CreateFruitSized("relic_ancient_nutrifruit", "nutrifruit", 2, 2, 18L, 375f, 360, $"item_{RelicItemIds.AncientNutrifruit}_name", "古代复苏营养果");
        }

        public static GameItem CreateFruitSmall()
        {
            return CreateFruitSized("relic_ancient_nutrifruit_s", "nutrifruit_s", 1, 1, 11L, 225f, 216, $"item_{RelicItemIds.AncientNutrifruit}_s_name", "小号古代复苏营养果");
        }

        public static GameItem CreateFruitLarge()
        {
            return CreateFruitSized("relic_ancient_nutrifruit_l", "nutrifruit_l", 2, 2, 27L, 600f, 576, $"item_{RelicItemIds.AncientNutrifruit}_l_name", "大号古代复苏营养果");
        }

        public static GameItem CreateFruitHuge()
        {
            return CreateFruitSized("relic_ancient_nutrifruit_xl", "nutrifruit_xl", 3, 3, 48L, 1200f, 1152, $"item_{RelicItemIds.AncientNutrifruit}_xl_name", "超大古代复苏营养果");
        }

        private static GameItem CreateFruitSized(
            string spriteKey,
            string fallbackSprite,
            int gridW,
            int gridH,
            long unitValue,
            float potatoAmount,
            int calories,
            string nameKey,
            string fallbackName)
        {
            string displayName = LocUtil.Get(nameKey, fallbackName);

            GameItem fruit = ItemDirectory.CreateEmptyItem().SetName(displayName);
            ModContext.ApplySpriteWithFallback(fruit, spriteKey, VanillaHydroponicAtlas, fallbackSprite, gridW, gridH);
            fruit.identifier = RelicItemIds.AncientNutrifruit;

            FoodItemDirectory.TransformEdible(fruit, 100);
            fruit.shortDescription = LocUtil.Get($"item_{RelicItemIds.AncientNutrifruit}_desc", string.Empty);
            fruit.flavorText = LocUtil.Get($"item_{RelicItemIds.AncientNutrifruit}_flavor", string.Empty);
            fruit.unitValue = unitValue;
            fruit.SetGameItemType("FOOD");
            ChemicalHelper.InitChemItem(fruit, isBlendable: true, isSoluble: true);
            ChemicalCompositionHelper.SetPotatoComposition(fruit, potatoAmount);
            FoodItemHelper.SetCalories(fruit, calories);
            AudioHelper.InitProduce(fruit);
            PlantGeneticsHelper.ApplyFactoryGenetics(fruit, "nutrifruit_seed");
            GeneralHelper.SetItemOwned(fruit, true);
            return fruit;
        }

        private static void HarvestAncientNutrifruit(PlantHarvestContext ctx)
        {
            ctx.OutputById(PlantId, 1);
            if (RNG.Roll(25))
            {
                ctx.OutputById(PlantId, 1);
            }
            PlantHarvest.SizeSplit split = PlantHarvest.SplitByHealth(
                ctx.harvestCount + ctx.CountModule("farm_module_nutrifruit"),
                ctx.health,
                qualityBonus: ModuleHelper.GetAjustedQuality(ctx.hydroponic),
                reduceCount: false,
                allowHuge: true);

            PlantHarvest.OutputSplit(
                ctx,
                split,
                CreateFruitSmall,
                CreateFruit,
                CreateFruitLarge,
                CreateFruitHuge);
        }
    }
}
