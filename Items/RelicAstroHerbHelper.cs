using System;
using HarmonyLib;
using RelicArchive.Core;

namespace RelicArchive.Items
{
    /// <summary>
    /// 「星晶菇种子」与「星晶菇」衍生植物系统：
    /// - 完成伊芙琳 3 阶段委托后获赠（老存档进店补发一次）；解锁后可在遗物工坊复购（280）。
    /// - 收获时固定返还 1 颗同款种子（不自动扩种）+ 3 朵星晶菇。
    /// - 基因锁定：禁止放入原版 DNA 编辑机（既不能提取也不能写入基因）。
    /// - 收获的「星晶菇」自带 CHEM_ITEM_TAG + BLENDABLE_TAG，直接放进原版搅拌机即可打出 50 mL 星象晶浆（含微量矿尘/物理杂质）。
    /// </summary>
    internal static class RelicAstroHerbHelper
    {
        public const string PlantId = RelicItemIds.AstroHerbSeed;
        private const string VanillaHydroponicAtlas = "Items/items_hydroponic_plant";
        private static bool plantRegistered;
        private static bool patchesInstalled;

        public static void InstallPatches(Harmony harmony)
        {
            if (harmony == null || patchesInstalled)
            {
                return;
            }
            try
            {
                var compatMethod = AccessTools.Method(typeof(PlantGeneticsHelper), nameof(PlantGeneticsHelper.IsDiskCompatibleWithSeed),
                    new[] { typeof(GameItem), typeof(GameItem) });
                if (compatMethod != null)
                {
                    harmony.Patch(compatMethod, prefix: new HarmonyMethod(typeof(RelicAstroHerbHelper), nameof(BlockGeneEditCompatPrefix)));
                }

                var extractMethod = AccessTools.Method(typeof(PlantGeneticsHelper), nameof(PlantGeneticsHelper.CanExtractOntoDisk),
                    new[] { typeof(GameItem), typeof(GameItem), typeof(string).MakeByRefType() });
                if (extractMethod != null)
                {
                    harmony.Patch(extractMethod, prefix: new HarmonyMethod(typeof(RelicAstroHerbHelper), nameof(BlockGeneEditExtractPrefix)));
                }
                patchesInstalled = true;
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicAstroHerbHelper InstallPatches failed: " + ex);
            }
        }

        private static bool IsAstroSeed(GameItem item)
        {
            return item != null && item.identifier == RelicItemIds.AstroHerbSeed;
        }

        private static bool BlockGeneEditCompatPrefix(GameItem disk, GameItem seed, ref bool __result)
        {
            if (IsAstroSeed(seed))
            {
                __result = false;
                return false;
            }
            return true;
        }

        private static bool BlockGeneEditExtractPrefix(GameItem seed, GameItem disk, out string reason, ref bool __result)
        {
            reason = null;
            if (IsAstroSeed(seed))
            {
                reason = LocUtil.Get("msg_astro_seed_gene_locked");
                __result = false;
                return false;
            }
            return true;
        }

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

                PlantDefinition def = new PlantDefinition(PlantId, "Astral Crystal Cap", "dream_cap", 30, 3)
                    .Nutriment(150, 100, 50)
                    .Water(100)
                    .ReturnsSeeds()
                    .Innate("complex_genome", 2)
                    .Innate("bountiful", 1)
                    .Innate("hardy", 1)
                    .OnHarvest(HarvestAstroHerb);

                PlantRegistry.Add(def);
                plantRegistered = true;
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicAstroHerbHelper RegisterPlantDefinition failed: " + ex);
            }
        }

        public static GameItem CreateSeed()
        {
            RegisterPlantDefinition();

            GameItem seed = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.AstroHerbSeed}_name"));

            ModContext.ApplySpriteWithFallback(
                seed,
                RelicItemIds.AstroHerbSeed,
                VanillaHydroponicAtlas,
                "dream_cap_seed",
                1,
                1);

            seed.SetShape(new GridShapeBuilder(1, 1).SetDataFill(1, 1, 1));
            seed.shortDescription = LocUtil.Get($"item_{RelicItemIds.AstroHerbSeed}_desc");
            seed.flavorText = LocUtil.Get($"item_{RelicItemIds.AstroHerbSeed}_flavor");
            seed.identifier = RelicItemIds.AstroHerbSeed;
            seed.SetGameItemType("SEED");
            seed.unitValue = 60;

            HydroponicHelper.InitSeedItem(seed, PlantId);
            PlantGeneticsHelper.SetTraitRank(seed, "infertile", 0);

            seed.onLoaded = (Action<GameItem>)Delegate.Combine(seed.onLoaded, new Action<GameItem>(OnSeedLoaded));
            return seed;
        }

        public static GameItem CreateHerb()
        {
            RelicAlchemySystem.RegisterCustomLiquids();

            GameItem herb = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.AstroHerb}_name"));

            ModContext.ApplySpriteWithFallback(
                herb,
                RelicItemIds.AstroHerb,
                VanillaHydroponicAtlas,
                "dream_cap",
                1,
                2);

            herb.SetShape(new GridShapeBuilder(1, 2).SetDataFill(1, 1, 1).SetDataFill(1, 2, 1));
            herb.identifier = RelicItemIds.AstroHerb;
            herb.shortDescription = LocUtil.Get($"item_{RelicItemIds.AstroHerb}_desc");
            herb.flavorText = LocUtil.Get($"item_{RelicItemIds.AstroHerb}_flavor");
            herb.unitValue = 35;
            herb.SetGameItemType("CHEMICAL_SUPPLIES");
            herb.SetGameItemType(RelicItemIds.TypeRelic);
            herb.EnableTag(RelicItemIds.TagRelic);

            ChemicalHelper.InitChemItem(herb, isBlendable: true, isSoluble: false);
            ChemicalHelper.SetChemContentML(herb, RelicAlchemySystem.LiquidAstroMush, 50.0);
            ChemicalHelper.SetChemContentML(herb, "mineral", 4.0);
            ChemicalHelper.SetChemContentML(herb, "physical_contaminant", 3.0);
            AudioHelper.InitProduce(herb);
            GeneralHelper.SetItemOwned(herb, true);
            return herb;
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
                && ModContext.TryGetModSprite(RelicItemIds.AstroHerbSeed, out _))
            {
                seed.SetSpriteAndShapeFromMod(ModContext.ModId, RelicItemIds.AstroHerbSeed);
            }
        }

        private static void HarvestAstroHerb(PlantHarvestContext ctx)
        {
            // 固定只返还 1 颗母本种子，避免指数级免费扩种；需扩产可在遗物工坊复购
            ctx.OutputById(PlantId, 1);

            int count = Math.Max(1, ctx.harvestCount);
            for (int i = 0; i < count; i++)
            {
                GameItem herb = CreateHerb();
                if (herb != null)
                {
                    ctx.Output(herb);
                }
            }
        }
    }
}
