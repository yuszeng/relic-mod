using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Story;

namespace RelicArchive.Items
{
    /// <summary>
    /// 星象魔晶双线化工系统（100% 对齐原版 ChemicalHelper / MachineChemFinisher）：
    /// 1) 在 OnGameReady() 向原版 Liquid.Liquids / Liquid.LiquidDict 注册 4 种非挥发、不可净化液体：
    ///    - relic_astro_mush（星象晶浆）
    ///    - relic_astro_extract（星象活性精粹）
    ///    - relic_stardust_liq（古代星尘液）
    ///    - relic_ancient_salve_liq（宁神药膏液）
    /// 2) 搅拌机（MachineBlender）：真品「古代星象魔晶」→ 200 mL 星象晶浆 + 按 GetLoss(machine) 生成杂质 + 3% 天然矿尘。
    /// 3) 加热板渐进萃取（40-85°C）：星象晶浆 + 酒精(1:2) → 逐步转化为「星象活性精粹」+ 10% debris。
    /// 4) 瓶内渐进分流合成：
    ///    - 古代星尘液（45-65°C，对标原版 HandleNomoreReaction）：精粹 + 还原剂 + 脂键剂 → 逐步转化为「古代星尘液」+ 15% debris。
    ///    - 宁神药膏液（26-60°C）：精粹 + 碱液(2) + 硫磺(1) → 逐步转化为「宁神药膏液」+ 10% debris。
    /// 5) 高温降解：超过 85°C 成品液开始衰减消失，超过 100°C 晶浆与精粹也开始烧毁降解！
    /// 6) 过滤/净化 + 蒸发机烘干（IsWet == false）→ 化学成品台（MachineChemFinisher）只检查目标活性液 ≥ 20 mL，直接按原版公式评纯度出货。
    /// </summary>
    internal static class RelicAlchemySystem
    {
        public const string LiquidAstroMush = "relic_astro_mush";
        public const string LiquidAstroExtract = "relic_astro_extract";
        public const string LiquidStardust = "relic_stardust_liq";
        public const string LiquidAncientSalve = "relic_ancient_salve_liq";

        public const int CrystalBlendLiquidUl = 200000;
        public const int PowderBatchUl = 20000;
        public const int ExtractAlcoholCostUl = 10000;
        public const int PressBatchVolumeUl = 20000;

        public const double ExtractMinTemp = 40.0;
        public const double StardustMinTemp = 45.0;
        public const double StardustMaxTemp = 65.0;
        public const double SalveMinTemp = 26.0;
        public const double SalveMaxTemp = 60.0;
        public const double ProductDegradeTemp = 70.0;
        public const double BaseDegradeTemp = 85.0;

        public const int PowderPrice = 20;
        public const int StardustPrice = 95;
        public const int SalvePrice = 60;
        public const int FailedSludgePrice = 5;

        private static bool patchesInstalled;
        private static bool recipesRegistered;
        private static bool liquidsRegistered;

        public static void InstallPatches(Harmony harmony)
        {
            if (harmony == null || patchesInstalled)
            {
                return;
            }

            try
            {
                var blendMethod = AccessTools.Method(typeof(MachineBlender), "BlendContents",
                    new[] { typeof(GameItem), typeof(GameGridInventory), typeof(GameSlotInventory), typeof(GameItem) });
                if (blendMethod != null)
                {
                    harmony.Patch(blendMethod, prefix: new HarmonyMethod(typeof(RelicAlchemySystem), nameof(BlendContentsPrefix)));
                }

                var dissolveMethod = AccessTools.Method(typeof(ChemicalHelper), nameof(ChemicalHelper.DissolveInto),
                    new[] { typeof(GameItem), typeof(GameItem) });
                if (dissolveMethod != null)
                {
                    harmony.Patch(dissolveMethod, prefix: new HarmonyMethod(typeof(RelicAlchemySystem), nameof(DissolveIntoPrefix)));
                }

                var reactMethod = AccessTools.Method(typeof(ChemicalHelper), nameof(ChemicalHelper.HandleTemperatureReaction),
                    new[] { typeof(GameItem) });
                if (reactMethod != null)
                {
                    harmony.Patch(reactMethod, postfix: new HarmonyMethod(typeof(RelicAlchemySystem), nameof(HandleTempReactionPostfix)));
                }

                var canOutMethod = AccessTools.Method(typeof(MachineChemFinisher), nameof(MachineChemFinisher.CanOutput),
                    new[] { typeof(GameItem), typeof(GameSlotInventory) });
                if (canOutMethod != null)
                {
                    harmony.Patch(canOutMethod, postfix: new HarmonyMethod(typeof(RelicAlchemySystem), nameof(ChemFinisherCanOutputPostfix)));
                }

                var pressMethod = AccessTools.Method(typeof(MachineChemFinisher), nameof(MachineChemFinisher.PressUses),
                    new[] { typeof(GameItem), typeof(GameItem), typeof(GameInventory), typeof(ChemFinisherRecipe) });
                if (pressMethod != null)
                {
                    harmony.Patch(pressMethod, prefix: new HarmonyMethod(typeof(RelicAlchemySystem), nameof(ChemFinisherPressUsesPrefix)));
                }

                patchesInstalled = true;
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicAlchemySystem InstallPatches failed: " + ex);
            }
        }

        public static void RegisterCustomLiquids()
        {
            if (liquidsRegistered || Liquid.Liquids == null || Liquid.LiquidDict == null)
            {
                return;
            }

            try
            {
                AddOrUpdateLiquid(new Liquid
                {
                    identifier = LiquidAstroMush,
                    part = "PART_" + LiquidAstroMush.ToUpperInvariant(),
                    currentPart = "CURRENT_PART_" + LiquidAstroMush.ToUpperInvariant(),
                    displayName = LocUtil.Get("liquid_relic_astro_mush"),
                    baseMaxPurityFromMachine = 12,
                    basePurifierRemoveAmount = 0,
                    canBeRemovedByPurifier = false,
                    particleSize = 1,
                    euphoria = 0.05,
                    color = "8c6ad9",
                    colorMultiplier = 3,
                    isEvaporative = false
                });

                AddOrUpdateLiquid(new Liquid
                {
                    identifier = LiquidAstroExtract,
                    part = "PART_" + LiquidAstroExtract.ToUpperInvariant(),
                    currentPart = "CURRENT_PART_" + LiquidAstroExtract.ToUpperInvariant(),
                    displayName = LocUtil.Get("liquid_relic_astro_extract"),
                    baseMaxPurityFromMachine = 12,
                    basePurifierRemoveAmount = 0,
                    canBeRemovedByPurifier = false,
                    particleSize = 1,
                    euphoria = 0.35,
                    color = "d9b85c",
                    colorMultiplier = 3,
                    isEvaporative = false
                });

                AddOrUpdateLiquid(new Liquid
                {
                    identifier = LiquidStardust,
                    part = "PART_" + LiquidStardust.ToUpperInvariant(),
                    currentPart = "CURRENT_PART_" + LiquidStardust.ToUpperInvariant(),
                    displayName = LocUtil.Get("liquid_relic_stardust_liq"),
                    baseMaxPurityFromMachine = 12,
                    basePurifierRemoveAmount = 0,
                    canBeRemovedByPurifier = false,
                    particleSize = 1,
                    euphoria = 1.5,
                    color = "7ce8ff",
                    colorMultiplier = 4,
                    isEvaporative = false
                });

                AddOrUpdateLiquid(new Liquid
                {
                    identifier = LiquidAncientSalve,
                    part = "PART_" + LiquidAncientSalve.ToUpperInvariant(),
                    currentPart = "CURRENT_PART_" + LiquidAncientSalve.ToUpperInvariant(),
                    displayName = LocUtil.Get("liquid_relic_ancient_salve_liq"),
                    baseMaxPurityFromMachine = 12,
                    basePurifierRemoveAmount = 0,
                    canBeRemovedByPurifier = false,
                    particleSize = 1,
                    euphoria = 0.0,
                    color = "b88962",
                    colorMultiplier = 3,
                    isEvaporative = false
                });

                liquidsRegistered = true;
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicAlchemySystem RegisterCustomLiquids failed: " + ex);
            }
        }

        private static void AddOrUpdateLiquid(Liquid liquid)
        {
            int idx = Liquid.Liquids.FindIndex(l => l != null && l.identifier == liquid.identifier);
            if (idx >= 0)
            {
                Liquid.Liquids[idx] = liquid;
            }
            else
            {
                Liquid.Liquids.Add(liquid);
            }
            Liquid.LiquidDict[liquid.identifier] = liquid;
        }

        public static void RegisterRecipes()
        {
            if (recipesRegistered || ChemFinisherRecipe.chemFinisherRecipes == null)
            {
                return;
            }

            try
            {
                AddOrUpdateRecipe(new ChemFinisherRecipe
                {
                    identifier = RelicItemIds.AncientStardust,
                    displayName = LocUtil.Get($"item_{RelicItemIds.AncientStardust}_name"),
                    requiredVolume = PressBatchVolumeUl,
                    isRequireDry = true,
                    activeIngredientId = LiquidStardust,
                    usesFromPurity = _ => 1,
                    minimumPurity = 0
                });

                AddOrUpdateRecipe(new ChemFinisherRecipe
                {
                    identifier = RelicItemIds.AncientSalve,
                    displayName = LocUtil.Get($"item_{RelicItemIds.AncientSalve}_name"),
                    requiredVolume = PressBatchVolumeUl,
                    isRequireDry = true,
                    activeIngredientId = LiquidAncientSalve,
                    usesFromPurity = _ => 1,
                    minimumPurity = 0
                });

                recipesRegistered = true;
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicAlchemySystem RegisterRecipes failed: " + ex);
            }
        }

        private static void AddOrUpdateRecipe(ChemFinisherRecipe recipe)
        {
            int idx = ChemFinisherRecipe.chemFinisherRecipes.FindIndex(r => r != null && r.identifier == recipe.identifier);
            if (idx >= 0)
            {
                ChemFinisherRecipe.chemFinisherRecipes[idx] = recipe;
            }
            else
            {
                ChemFinisherRecipe.chemFinisherRecipes.Add(recipe);
            }
        }

        // ---- 物品创建 ----

        public static GameItem CreateAstroPowder()
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.AstroPowder}_name"));
            ModContext.ApplySpriteWithFallback(item, RelicItemIds.AstroPowder, "Items/items_medical", "dream_dust", 1, 1);
            item.SetShape(new GridShapeBuilder(1, 1).SetDataFill(1, 1, 1));
            item.shortDescription = LocUtil.Get($"item_{RelicItemIds.AstroPowder}_desc");
            item.flavorText = LocUtil.Get($"item_{RelicItemIds.AstroPowder}_flavor");
            item.unitValue = PowderPrice;
            item.SetGameItemType("MATERIAL");
            ChemicalHelper.InitChemItem(item, isBlendable: true, isSoluble: true);
            AudioHelper.InitTinyItem(item);
            return item;
        }

        public static GameItem CreateAncientStardust()
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.AncientStardust}_name"));
            ModContext.ApplySpriteWithFallback(item, RelicItemIds.AncientStardust, "Items/items_medical", "dream_dust", 1, 1);
            item.SetShape(new GridShapeBuilder(1, 1).SetDataFill(1, 1, 1));
            item.shortDescription = LocUtil.Get($"item_{RelicItemIds.AncientStardust}_desc");
            item.flavorText = LocUtil.Get($"item_{RelicItemIds.AncientStardust}_flavor");
            item.unitValue = StardustPrice;
            item.SetGameItemType(RelicItemIds.TypeRelic);
            item.SetGameItemType("NARCOTIC");
            item.SetGameItemType("SUBSTANCE");
            item.EnableTag(RelicItemIds.TagRelic);
            ContrabandHelper.InitContrabandItem(item, 2);
            AudioHelper.InitGlassVial(item);
            return item;
        }

        public static GameItem CreateAncientSalve()
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.AncientSalve}_name"));
            ModContext.ApplySpriteWithFallback(item, RelicItemIds.AncientSalve, "Items/items_medical", "salve", 2, 2);
            item.SetShape(new GridShapeBuilder(2, 2).SetDataFill(1, 1, 1).SetDataFill(2, 1, 1).SetDataFill(1, 2, 1).SetDataFill(2, 2, 1));
            item.shortDescription = LocUtil.Get($"item_{RelicItemIds.AncientSalve}_desc");
            item.flavorText = LocUtil.Get($"item_{RelicItemIds.AncientSalve}_flavor");
            item.unitValue = SalvePrice;
            item.SetGameItemType("MEDICAL");
            item.SetGameItemType("LUXURY_ITEM");
            item.SetGameItemType(RelicItemIds.TypeRelic);
            item.EnableTag(RelicItemIds.TagRelic);
            AudioHelper.InitGlassVial(item);
            return item;
        }

        public static GameItem CreateFailedSludge()
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.FailedSludge}_name"));
            ModContext.ApplySpriteWithFallback(item, RelicItemIds.FailedSludge, "Items/items_medical", "nightmare_dust", 1, 1);
            item.SetShape(new GridShapeBuilder(1, 1).SetDataFill(1, 1, 1));
            item.shortDescription = LocUtil.Get($"item_{RelicItemIds.FailedSludge}_desc");
            item.flavorText = LocUtil.Get($"item_{RelicItemIds.FailedSludge}_flavor");
            item.unitValue = FailedSludgePrice;
            AudioHelper.InitTinyItem(item);
            return item;
        }

        // ---- 1) 搅拌机打浆（仿原版带模组损耗杂质 + 3% 天然矿尘） ----

        private static bool BlendContentsPrefix(
            GameItem machine,
            GameGridInventory inputGrid,
            GameSlotInventory containerSlot,
            GameItem except,
            ref bool __result)
        {
            if (inputGrid?.childItems == null || containerSlot?.childItem == null || WaterHelper.IsFull(containerSlot.childItem))
            {
                return true;
            }

            List<GameItem> crystals = inputGrid.childItems
                .Where(item => item != null
                    && item != except
                    && item.identifier == RelicItemIds.EarthAstroCrystal
                    && RelicStateHelper.IsAuthentic(item))
                .ToList();

            if (crystals.Count == 0)
            {
                return true;
            }

            GameItem container = containerSlot.childItem;
            int totalAdded = 0;
            foreach (GameItem crystal in crystals)
            {
                inputGrid.Expel(crystal);
                crystal.Destroy();
                totalAdded += CrystalBlendLiquidUl;
            }

            if (totalAdded > 0)
            {
                RegisterCustomLiquids();
                int lossPct = Math.Clamp(MachineBlender.GetLoss(machine), 0, 100);
                int impurityTotal = (int)Math.Round(totalAdded * (lossPct / 100.0), MidpointRounding.AwayFromZero);
                int mushAmount = Math.Max(0, totalAdded - impurityTotal);

                if (mushAmount > 0)
                {
                    WaterHelper.AddLiquid(container, LiquidAstroMush, mushAmount);
                }
                if (impurityTotal > 0)
                {
                    int mineralAmt = (int)Math.Round(impurityTotal * 0.45, MidpointRounding.AwayFromZero);
                    int physAmt = (int)Math.Round(impurityTotal * 0.35, MidpointRounding.AwayFromZero);
                    int chemAmt = Math.Max(0, impurityTotal - mineralAmt - physAmt);
                    if (mineralAmt > 0) WaterHelper.AddLiquid(container, "mineral", mineralAmt);
                    if (physAmt > 0) WaterHelper.AddLiquid(container, "physical_contaminant", physAmt);
                    if (chemAmt > 0) WaterHelper.AddLiquid(container, "chemical_contaminant", chemAmt);
                }

                // 魔晶自带 ~3% 天然矿尘
                int nativeMineral = (int)Math.Round(totalAdded * 0.03, MidpointRounding.AwayFromZero);
                if (nativeMineral > 0)
                {
                    WaterHelper.AddLiquid(container, "mineral", nativeMineral);
                }

                WaterHelper.RemoveExcessLiquid(container);
                WaterFeatureHelper.UpdateWaterFeature(container, isExpose: false);
                SpriteHelper.UpdateWaterContainerSprite(container);
                container.SyncModifiedState();
                AudioManager.Instance?.Play2("blender");
                __result = true;
            }

            return !WaterHelper.IsFull(container);
        }

        // ---- 2) 兼容旧固体粉末溶解 ----

        private static bool DissolveIntoPrefix(GameItem chemicalItem, GameItem liquidContainer)
        {
            if (chemicalItem == null || liquidContainer == null || chemicalItem.identifier != RelicItemIds.AstroPowder)
            {
                return true;
            }

            RegisterCustomLiquids();
            WaterHelper.AddLiquid(liquidContainer, LiquidAstroMush, PowderBatchUl);
            WaterHelper.RemoveExcessLiquid(liquidContainer);
            chemicalItem.Destroy();
            WaterFeatureHelper.UpdateWaterFeature(liquidContainer, isExpose: false);
            SpriteHelper.UpdateWaterContainerSprite(liquidContainer);
            liquidContainer.SyncModifiedState();
            return false;
        }

        // ---- 3) 瓶内渐进液相反应 & 高温降解 ----

        private static void HandleTempReactionPostfix(GameItem container)
        {
            if (container == null || !container.IsTag("LIQUID_CONTAINER_TAG") || WaterHelper.IsEmpty(container))
            {
                return;
            }

            MigrateLegacyTagsIfNeeded(container);

            double temp = container.ReadTagDouble("CONTAINER_TEMP_TAG");
            bool changed = false;

            changed |= HandleAstroMushExtraction(container, temp);
            changed |= HandleStardustReaction(container, temp);
            changed |= HandleAncientSalveReaction(container, temp);
            changed |= HandleOverheatDegradation(container, temp);

            if (changed)
            {
                WaterFeatureHelper.UpdateWaterFeature(container, isExpose: false);
                SpriteHelper.UpdateWaterContainerSprite(container);
                container.SyncModifiedState();
            }
        }

        private static void MigrateLegacyTagsIfNeeded(GameItem container)
        {
            int legacyPowder = Math.Max(0, container.ReadTagInt(RelicItemIds.TagAstroPowderUl));
            if (legacyPowder > 0)
            {
                container.ModifyTag(RelicItemIds.TagAstroPowderUl, s => s.Enable().SetInt(0), skipValidate: true);
                WaterHelper.AddLiquid(container, LiquidAstroMush, legacyPowder);
            }
            int legacyExtract = Math.Max(0, container.ReadTagInt(RelicItemIds.TagAstroExtractUl));
            if (legacyExtract > 0)
            {
                container.ModifyTag(RelicItemIds.TagAstroExtractUl, s => s.Enable().SetInt(0), skipValidate: true);
                WaterHelper.AddLiquid(container, LiquidAstroExtract, legacyExtract);
            }
        }

        /// <summary>
        /// 步骤 2：星象晶浆 + 酒精（≥ 40°C，每 tick 逐步转化 ~15%）→ 星象活性精粹 + 10% debris
        /// </summary>
        private static bool HandleAstroMushExtraction(GameItem container, double temp)
        {
            if (temp < ExtractMinTemp || temp >= BaseDegradeTemp)
            {
                return false;
            }

            string mushPart = Liquid.GetCurrentPartFromId(LiquidAstroMush);
            string extractPart = Liquid.GetCurrentPartFromId(LiquidAstroExtract);
            string alcoholPart = Liquid.GetCurrentPartFromId("alcohol");
            string debrisPart = Liquid.GetCurrentPartFromId("debris");

            int mushUl = Math.Max(0, container.ReadTagInt(mushPart));
            int alcoholUl = Math.Max(0, container.ReadTagInt(alcoholPart));
            if (mushUl <= 0 || alcoholUl <= 0)
            {
                return false;
            }

            int maxMushByAlcohol = (int)Math.Min(mushUl, (long)alcoholUl * PowderBatchUl / ExtractAlcoholCostUl);
            if (maxMushByAlcohol <= 0)
            {
                return false;
            }

            // 仿原版逐渐转化：每次反应 tick 转化约 15%（最低 2000 μL）
            int toProcess = Math.Max(2000, (int)Math.Round(mushUl * 0.15, MidpointRounding.AwayFromZero));
            toProcess = Math.Min(toProcess, maxMushByAlcohol);
            if (toProcess <= 0)
            {
                return false;
            }

            int consumedAlcohol = (int)Math.Round((double)toProcess * ExtractAlcoholCostUl / PowderBatchUl, MidpointRounding.AwayFromZero);
            consumedAlcohol = Math.Min(alcoholUl, Math.Max(0, consumedAlcohol));
            int debrisProduced = (int)Math.Round(toProcess * 0.10, MidpointRounding.AwayFromZero);
            int extractProduced = Math.Max(0, toProcess - debrisProduced);
            int remainMush = mushUl - toProcess;
            if (remainMush > 0 && remainMush < 100)
            {
                remainMush = 0;
            }

            SetLiquid(container, mushPart, remainMush);
            SetLiquid(container, alcoholPart, alcoholUl - consumedAlcohol);
            AddLiquidRaw(container, extractPart, extractProduced);
            if (debrisProduced > 0) AddLiquidRaw(container, debrisPart, debrisProduced);
            return true;
        }

        /// <summary>
        /// 步骤 3A（对标原版 HandleNomoreReaction）：
        /// 星象活性精粹 + 还原剂 + 脂键剂（45-65°C，每 tick 逐步转化 ~15%）→ 古代星尘液 + 15% debris
        /// </summary>
        private static bool HandleStardustReaction(GameItem container, double temp)
        {
            if (temp < StardustMinTemp || temp > StardustMaxTemp)
            {
                return false;
            }

            string extractPart = Liquid.GetCurrentPartFromId(LiquidAstroExtract);
            string reducingPart = Liquid.GetCurrentPartFromId("reducing_agent");
            string lipobondPart = Liquid.GetCurrentPartFromId("lipobond_agent");
            string stardustPart = Liquid.GetCurrentPartFromId(LiquidStardust);
            string debrisPart = Liquid.GetCurrentPartFromId("debris");

            int extractUl = Math.Max(0, container.ReadTagInt(extractPart));
            int reducingUl = Math.Max(0, container.ReadTagInt(reducingPart));
            int lipobondUl = Math.Max(0, container.ReadTagInt(lipobondPart));
            if (extractUl <= 0 || reducingUl <= 0 || lipobondUl <= 0)
            {
                return false;
            }

            int limiting = Math.Min(extractUl, reducingUl);
            double efficiency = temp >= 52.0 ? 0.15 : 0.08;
            double lipobondFactor = Math.Min(1.0, (double)lipobondUl * 4.0 / Math.Max(1, extractUl));
            int amountToReact = (int)Math.Round(limiting * efficiency * lipobondFactor, MidpointRounding.AwayFromZero);
            amountToReact = Math.Max(amountToReact, Math.Min(limiting, 1000));
            amountToReact = Math.Min(amountToReact, limiting);
            if (amountToReact <= 0)
            {
                return false;
            }

            int debrisProduced = (int)Math.Round(amountToReact * 0.15, MidpointRounding.AwayFromZero);
            int stardustProduced = Math.Max(0, amountToReact - debrisProduced);
            int lipobondUsed = Math.Min(lipobondUl, Math.Max(0, (int)Math.Round(amountToReact * 0.10, MidpointRounding.AwayFromZero)));

            int remainExtract = extractUl - amountToReact;
            if (remainExtract > 0 && remainExtract < 100) remainExtract = 0;
            int remainReducing = reducingUl - amountToReact;
            if (remainReducing > 0 && remainReducing < 100) remainReducing = 0;

            SetLiquid(container, extractPart, remainExtract);
            SetLiquid(container, reducingPart, remainReducing);
            if (lipobondUsed > 0) SetLiquid(container, lipobondPart, lipobondUl - lipobondUsed);
            AddLiquidRaw(container, stardustPart, stardustProduced);
            if (debrisProduced > 0) AddLiquidRaw(container, debrisPart, debrisProduced);
            return true;
        }

        /// <summary>
        /// 步骤 3B：星象活性精粹 + 碱液(2) + 硫磺(1)（26-60°C，每 tick 逐步转化 ~15%）→ 宁神药膏液 + 10% debris
        /// </summary>
        private static bool HandleAncientSalveReaction(GameItem container, double temp)
        {
            if (temp < SalveMinTemp || temp > SalveMaxTemp)
            {
                return false;
            }

            string extractPart = Liquid.GetCurrentPartFromId(LiquidAstroExtract);
            string basePart = Liquid.GetCurrentPartFromId("base");
            string sulfurPart = Liquid.GetCurrentPartFromId("sulfur");
            string salvePart = Liquid.GetCurrentPartFromId(LiquidAncientSalve);
            string debrisPart = Liquid.GetCurrentPartFromId("debris");

            int extractUl = Math.Max(0, container.ReadTagInt(extractPart));
            int baseUl = Math.Max(0, container.ReadTagInt(basePart));
            int sulfurUl = Math.Max(0, container.ReadTagInt(sulfurPart));
            if (extractUl <= 0 || baseUl < 2 || sulfurUl < 1)
            {
                return false;
            }

            int maxByBase = baseUl * 2;
            int maxBySulfur = sulfurUl * 4;
            int limiting = Math.Min(extractUl, Math.Min(maxByBase, maxBySulfur));
            int amountToReact = (int)Math.Round(limiting * 0.15, MidpointRounding.AwayFromZero);
            amountToReact = Math.Max(amountToReact, Math.Min(limiting, 1000));
            amountToReact = Math.Min(amountToReact, limiting);
            if (amountToReact <= 0)
            {
                return false;
            }

            int baseUsed = Math.Min(baseUl, Math.Max(1, (int)Math.Round(amountToReact * 0.50, MidpointRounding.AwayFromZero)));
            int sulfurUsed = Math.Min(sulfurUl, Math.Max(1, (int)Math.Round(amountToReact * 0.25, MidpointRounding.AwayFromZero)));
            int debrisProduced = (int)Math.Round(amountToReact * 0.10, MidpointRounding.AwayFromZero);
            int salveProduced = Math.Max(0, amountToReact - debrisProduced);

            int remainExtract = extractUl - amountToReact;
            if (remainExtract > 0 && remainExtract < 100) remainExtract = 0;
            int remainBase = baseUl - baseUsed;
            if (remainBase > 0 && remainBase < 100) remainBase = 0;
            int remainSulfur = sulfurUl - sulfurUsed;
            if (remainSulfur > 0 && remainSulfur < 100) remainSulfur = 0;

            SetLiquid(container, extractPart, remainExtract);
            SetLiquid(container, basePart, remainBase);
            SetLiquid(container, sulfurPart, remainSulfur);
            AddLiquidRaw(container, salvePart, salveProduced);
            if (debrisProduced > 0) AddLiquidRaw(container, debrisPart, debrisProduced);
            return true;
        }

        /// <summary>
        /// 仿原版高温降解（HandleFantaHeat / HandleDreamCapExtractDegradation）：
        /// 超过 85°C 成品液逐步衰减消失；超过 100°C 晶浆与精粹也逐步衰减烧毁。
        /// </summary>
        private static bool HandleOverheatDegradation(GameItem container, double temp)
        {
            if (temp <= ProductDegradeTemp)
            {
                return false;
            }

            bool changed = false;
            double prodRate = temp >= 80.0 ? 0.10 : 0.04;
            changed |= DegradeLiquid(container, Liquid.GetCurrentPartFromId(LiquidStardust), prodRate);
            changed |= DegradeLiquid(container, Liquid.GetCurrentPartFromId(LiquidAncientSalve), prodRate);

            if (temp >= BaseDegradeTemp)
            {
                changed |= DegradeLiquid(container, Liquid.GetCurrentPartFromId(LiquidAstroExtract), 0.04);
                changed |= DegradeLiquid(container, Liquid.GetCurrentPartFromId(LiquidAstroMush), 0.05);
            }
            return changed;
        }

        private static bool DegradeLiquid(GameItem container, string partTag, double rate)
        {
            int cur = Math.Max(0, container.ReadTagInt(partTag));
            if (cur <= 0)
            {
                return false;
            }
            int loss = Math.Max(100, (int)Math.Ceiling(cur * rate));
            int next = Math.Max(0, cur - loss);
            SetLiquid(container, partTag, next);
            return true;
        }

        // ---- 4) 纯正原版化学成品台：只看干燥的单一目标活性液 ≥ 20 mL ----

        private static bool IsAlchemyRecipeId(string id)
        {
            return id == RelicItemIds.AncientStardust || id == RelicItemIds.AncientSalve;
        }

        private static string GetTargetLiquidForRecipe(string recipeId)
        {
            return recipeId == RelicItemIds.AncientSalve ? LiquidAncientSalve : LiquidStardust;
        }

        private static void ChemFinisherCanOutputPostfix(GameItem machine, GameSlotInventory containerSlot, ref bool __result)
        {
            if (machine == null || containerSlot?.childItem == null || !machine.IsTag(MachineChemFinisher.SELECTED_CHEM_ID_TAG))
            {
                return;
            }

            string selectedId = machine.GetTagReadonly(MachineChemFinisher.SELECTED_CHEM_ID_TAG).GetString();
            if (!IsAlchemyRecipeId(selectedId))
            {
                return;
            }

            GameItem container = containerSlot.childItem;
            if (WaterHelper.IsWet(container))
            {
                __result = false;
                return;
            }

            string targetPart = Liquid.GetCurrentPartFromId(GetTargetLiquidForRecipe(selectedId));
            __result = Math.Max(0, container.ReadTagInt(targetPart)) >= PressBatchVolumeUl;
        }

        private static bool ChemFinisherPressUsesPrefix(
            GameItem machine,
            GameItem container,
            GameInventory outputGrid,
            ChemFinisherRecipe recipe)
        {
            if (recipe == null || !IsAlchemyRecipeId(recipe.identifier))
            {
                return true;
            }

            if (container == null || outputGrid == null || WaterHelper.IsWet(container))
            {
                return false;
            }

            string activeLiquidId = GetTargetLiquidForRecipe(recipe.identifier);
            string activePart = Liquid.GetCurrentPartFromId(activeLiquidId);
            int activeUl = Math.Max(0, container.ReadTagInt(activePart));
            if (activeUl < PressBatchVolumeUl)
            {
                return false;
            }

            int totalVolume = Math.Max(activeUl, WaterHelper.GetTotalVolume(container));
            GameItem output = ItemSpawner.Spawn(recipe.identifier);
            if (output == null)
            {
                return false;
            }

            RegisterCustomLiquids();
            ChemicalHelper.InitChemItem(output, isBlendable: true, isSoluble: true);
            ChemicalHelper.RemoveAllLiquid(output);
            ChemicalHelper.TransferLiquidToChem(container, output, PressBatchVolumeUl);
            MachineChemFinisher.IntroduceImpurity(output, MachineChemFinisher.GetLoss(machine));
            ChemicalProductHelper.InitChemicalProduct(output, activeLiquidId);

            // 若容器总液量极少，确保产出物活性液字段稳定
            if (ChemicalHelper.GetTotalVolume(output) <= 0)
            {
                ChemicalHelper.SetChemContentUL(output, activeLiquidId, PressBatchVolumeUl);
                ChemicalProductHelper.GradeProduct(output);
            }

            GeneralHelper.SetItemOwned(output, true);
            if (GraphUtils.TryAcceptAll(outputGrid, output) > 0)
            {
                GraphUtils.EmporiumTryAdd(output);
            }

            AudioManager.Instance?.Play3("scanner_activate");
            WaterFeatureHelper.OnLiquidContainerPourOutOf(container);
            SpriteHelper.UpdateWaterContainerSprite(container);
            container.SyncModifiedState();
            return false;
        }

        /// <summary>
        /// 为伊芙琳赠送的样品赋予原版实验室纯度（对齐李北文赠药）。
        /// </summary>
        public static void ApplySamplePurity(GameItem item, string activeLiquidId)
        {
            if (item == null || string.IsNullOrEmpty(activeLiquidId))
            {
                return;
            }
            RegisterCustomLiquids();
            ChemicalHelper.InitChemItem(item, isBlendable: true, isSoluble: true);
            ChemicalHelper.RemoveAllLiquid(item);
            ChemicalHelper.SetChemContentUL(item, activeLiquidId, PressBatchVolumeUl);
            ChemicalProductHelper.InitChemicalProduct(item, activeLiquidId);
            item.SyncModifiedState();
        }

        private static void SetLiquid(GameItem container, string partTag, int value)
        {
            container.ModifyTag(partTag, s => s.Enable().SetInt(Math.Max(0, value)), skipValidate: true);
        }

        private static void AddLiquidRaw(GameItem container, string partTag, int amount)
        {
            if (amount <= 0)
            {
                return;
            }
            int cur = Math.Max(0, container.ReadTagInt(partTag));
            container.ModifyTag(partTag, s => s.Enable().SetInt(cur + amount), skipValidate: true);
        }
    }
}
