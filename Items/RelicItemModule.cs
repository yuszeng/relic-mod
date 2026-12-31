using System;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Machines;

namespace RelicArchive.Items
{
    /// <summary>
    /// 阶段 1 模块：注册 8 种封存物品与 20 种旧时代遗物，
    /// 并负责遗物与封存块的 Tooltip 展示（类别、档次、品质、做旧晚数）与 RELIC 类型本地化补丁。
    /// </summary>
    public sealed class RelicItemModule : IRelicModule
    {
        private Harmony harmony;

        public string ModuleName => "RelicItems";

        public void RegisterItems(ModItemDirectory directory)
        {
            foreach (SealedBlockDefinition block in RelicCatalog.SealedBlocks)
            {
                SealedBlockDefinition captured = block;
                directory.Add(captured.Id, () => CreateSealedBlock(captured));
            }

            foreach (RelicDefinition relic in RelicCatalog.Relics)
            {
                RelicDefinition captured = relic;
                directory.Add(captured.Id, () => CreateRelic(captured));
                if (captured.AllowFabrication)
                {
                    directory.Add(captured.ChipId, () => RelicChipFactory.CreateChip(captured));
                }
            }

            directory.Add(RelicItemIds.RepairedEnergyCell, RelicRepairHelper.CreateRepairedEnergyCell);
            directory.Add(RelicItemIds.RepairedNeuralModule, RelicRepairHelper.CreateRepairedNeuralModule);
            directory.Add(RelicItemIds.MutantMeat, RelicHusbandryHelper.CreateMutantMeat);
            directory.Add(RelicItemIds.CompactedElecComp, RelicCompactorHelper.CreateCompactedElecComp);
            directory.Add(RelicItemIds.CompactedMetalPart, RelicCompactorHelper.CreateCompactedMetalPart);
            directory.Add(RelicItemIds.ProgrammableRelicChip, RelicProgrammableChipHelper.Create);
            HeteroRelicSystem.RegisterItems(directory);
        }

        public void OnEnable()
        {
            ModHook.OnCreateTooltipLate += AppendTooltip;
            ModHook.OnGameLoadedLate += NormalizeAllSavedRelics;
            try
            {
                harmony = new Harmony("com.relicarchive.items");
                RelicRepairHelper.InstallPatches(harmony);
                RelicCompactorHelper.InstallPatches(harmony);
                RelicConsumableTargetHelper.InstallPatches(harmony);
                RelicAmmoPressHelper.InstallPatches(harmony);
                RelicHusbandryHelper.InstallPatches(harmony);
                RelicEncyclopediaService.InstallPatches(harmony);
                HeteroRelicSystem.InstallPatches(harmony);
                var mechMethod = AccessTools.Method(typeof(LocHelper), nameof(LocHelper.GetLocalizedMechanic), new[] { typeof(string), typeof(object[]) });
                if (mechMethod != null)
                {
                    harmony.Patch(mechMethod, prefix: new HarmonyMethod(typeof(RelicItemModule), nameof(LocalizedMechanicPrefix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicItemModule LocalizedMechanicPrefix failed: " + ex);
            }
        }

        public void OnDisable()
        {
            ModHook.OnCreateTooltipLate -= AppendTooltip;
            ModHook.OnGameLoadedLate -= NormalizeAllSavedRelics;
            harmony?.UnpatchAll(harmony.Id);
            harmony = null;
        }

        private static void NormalizeAllSavedRelics()
        {
            if (EmporiumEntry.Instance == null)
            {
                return;
            }
            var items = EmporiumEntry.Instance.GetAllItems();
            if (items != null)
            {
                foreach (GameItem item in items)
                {
                    NormalizeSavedModSprite(item);
                    NormalizeLegacySingleUseConsumable(item);
                    RelicStateHelper.NormalizeSavedRelic(item);
                    RelicHusbandryHelper.SyncLoadedMutantRat(item);
                    RelicCompactorHelper.NormalizeSavedPack(item);
                    if (HeteroRelicSystem.IsNirvanaCore(item))
                    {
                        HeteroRelicSystem.SyncCoreStateAndSprite(item);
                    }
                    RelicConsumableTargetHelper.SyncDepletedVisual(item);
                }
            }
            var parked = HiddenStashHelper.GetParkedItems();
            if (parked != null)
            {
                foreach (GameItem item in parked)
                {
                    NormalizeSavedModSprite(item);
                    NormalizeLegacySingleUseConsumable(item);
                    RelicStateHelper.NormalizeSavedRelic(item);
                    RelicHusbandryHelper.SyncLoadedMutantRat(item);
                    RelicCompactorHelper.NormalizeSavedPack(item);
                    if (HeteroRelicSystem.IsNirvanaCore(item))
                    {
                        HeteroRelicSystem.SyncCoreStateAndSprite(item);
                    }
                    RelicConsumableTargetHelper.SyncDepletedVisual(item);
                }
            }
        }

        private static void NormalizeLegacySingleUseConsumable(GameItem item)
        {
            if (item == null)
            {
                return;
            }
            if (item.identifier == RelicItemIds.IceBatteryJuice
                && item.IsTag(RelicItemIds.TagUseCharges)
                && RelicConsumableTargetHelper.GetRemainingCharges(item, 2) <= 0)
            {
                item.parentInventory?.Expel(item);
                item.Destroy();
                return;
            }
            if (!RelicConsumableTargetHelper.IsSingleUseConsumableId(item.identifier))
            {
                return;
            }
            if (!item.IsTag(RelicItemIds.TagUseCharges))
            {
                return;
            }
            item.DisableTag(RelicItemIds.TagUseCharges, skipValidate: true);
            if (RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition def))
            {
                item.unitValue = def.BaseValue;
            }
            item.SyncModifiedState();
        }

        private static void NormalizeSavedModSprite(GameItem item)
        {
            if (item == null || string.IsNullOrEmpty(item.identifier))
            {
                return;
            }
            if (item.identifier == RelicItemIds.NirvanaThunderCore)
            {
                string desiredKey = !HeteroRelicSystem.IsCoreFull(item)
                    ? HeteroRelicSystem.CoreSpriteDepleted
                    : HeteroRelicSystem.CoreSpriteFull;
                if (item.useSpriteFromMod
                    && (item.spriteAtlasPath != ModContext.ModId || item.spritePath != desiredKey)
                    && ModContext.TryGetModSprite(desiredKey, out _))
                {
                    item.SetSpriteAndShapeFromMod(ModContext.ModId, desiredKey);
                }
                return;
            }
            if (item.useSpriteFromMod
                && item.spriteAtlasPath != ModContext.ModId
                && ModContext.TryGetModSprite(item.identifier, out _))
            {
                item.SetSpriteAndShapeFromMod(ModContext.ModId, item.identifier);
            }
        }

        private static bool LocalizedMechanicPrefix(string key, ref string __result)
        {
            if (key == "type_relic")
            {
                __result = LocUtil.Get("type_relic_display");
                return false;
            }
            return true;
        }

        public void OnGameReady()
        {
            RelicStateHelper.RegisterLabelerConditions();
        }

        private static GameItem CreateSealedBlock(SealedBlockDefinition def)
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{def.Id}_name", def.Id));

            ModContext.ApplySpriteWithFallback(
                item,
                def.Id,
                def.FallbackAtlas,
                def.FallbackSprite,
                def.GridW,
                def.GridH);

            item.shortDescription = LocUtil.Get($"item_{def.Id}_desc", string.Empty);
            item.flavorText = LocUtil.Get($"item_{def.Id}_flavor", string.Empty);
            item.unitValue = RelicBalance.GetScavengerPrice(def.Grade);

            item.EnableTag(RelicItemIds.TagSealedBlock);
            item.EnableTag(def.Category == RelicCategory.TechIce
                ? RelicItemIds.TagIceCategory
                : RelicItemIds.TagEarthCategory);
            item.ModifyTag(RelicItemIds.TagCategory, t => t.valueInt = (int)def.Category, skipValidate: true);
            item.ModifyTag(RelicItemIds.TagSealedGrade, t => t.valueInt = (int)def.Grade, skipValidate: true);
            item.SyncModifiedState();

            return item;
        }

        private static GameItem CreateRelic(RelicDefinition def)
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{def.Id}_name", def.Id));

            ModContext.ApplySpriteWithFallback(
                item,
                def.Id,
                def.FallbackAtlas,
                def.FallbackSprite,
                def.GridW,
                def.GridH);

            item.shortDescription = LocUtil.Get($"item_{def.Id}_desc", string.Empty);
            item.flavorText = LocUtil.Get($"item_{def.Id}_flavor", string.Empty);
            item.SetGameItemType(RelicItemIds.TypeRelic);

            item.EnableTag(RelicItemIds.TagRelic);
            item.EnableTag(def.Category == RelicCategory.TechIce
                ? RelicItemIds.TagIceCategory
                : RelicItemIds.TagEarthCategory);

            RelicStateHelper.ApplyState(item, def, RelicQuality.Normal, 0);

            if (def.Id == RelicItemIds.IceFrozenFruit)
            {
                item.mayActivateSlotItemFunc = (curItem, _, __) => GeneralHelper.IsItemOwned(curItem) && RelicStateHelper.IsAuthentic(curItem);
                item.canActivateSlotItemFunc = (curItem, _, __) => GeneralHelper.IsItemOwned(curItem) && RelicStateHelper.IsAuthentic(curItem);
                item.onActivateSlotItemFunc = (curItem, curInv, _) => ConsumeFrozenFruit(curItem, curInv);
            }
            else if (def.Id == RelicItemIds.IceNeuralOverclockPowder)
            {
                item.mayActivateSlotItemFunc = (curItem, _, __) => GeneralHelper.IsItemOwned(curItem) && RelicStateHelper.IsAuthentic(curItem);
                item.canActivateSlotItemFunc = (curItem, _, __) => GeneralHelper.IsItemOwned(curItem) && RelicStateHelper.IsAuthentic(curItem);
                item.onActivateSlotItemFunc = (curItem, curInv, _) => ConsumeOverclockPowder(curItem, curInv);
            }
            else if (def.Id == RelicItemIds.EarthLeylineCompass
                || def.Id == RelicItemIds.EarthIllusionOintment
                || def.Id == RelicItemIds.IceCryoCatalyst
                || def.Id == RelicItemIds.EarthAgingSand
                || def.Id == RelicItemIds.EarthSpiritDew)
            {
                RelicConsumableTargetHelper.InitCharges(item, RelicConsumableTargetHelper.DefaultCharges);
                if (def.Id == RelicItemIds.EarthLeylineCompass)
                {
                    item.maySelectSlotItemFunc = (curItem, _, __) => GeneralHelper.IsItemOwned(curItem);
                    item.canSelectSlotItemFunc = (curItem, _, __) =>
                        GeneralHelper.IsItemOwned(curItem)
                        && RelicStateHelper.IsAuthentic(curItem)
                        && RelicConsumableTargetHelper.GetRemainingCharges(curItem) > 0;
                }
            }
            else if (def.Id == RelicItemIds.IceBatteryJuice)
            {
                RelicConsumableTargetHelper.InitCharges(item, 2);
            }
            else if (def.Id == RelicItemIds.EarthLeylineGunpowder)
            {
                RelicConsumableTargetHelper.InitCharges(item, RelicAmmoPressHelper.MaxCharges);
            }

            return item;
        }

        private static void ConsumeFrozenFruit(GameItem item, GameInventory inventory)
        {
            if (item == null || !GeneralHelper.IsItemOwned(item) || !RelicStateHelper.IsAuthentic(item))
            {
                return;
            }

            bool isAuthentic = RelicStateHelper.IsAuthentic(item);
            inventory?.Expel(item);
            item.Destroy();

            if (isAuthentic)
            {
                if (UnityEngine.Random.Range(0, 100) < 20)
                {
                    if (PlayerStore.Instance?.healthData != null)
                    {
                        PlayerStore.Instance.healthData.luck += 5;
                    }
                    StoreUIManager.Instance?.Notify(LocUtil.Get("msg_frozen_fruit_luck"));
                }
                else
                {
                    StoreUIManager.Instance?.Notify(LocUtil.Get("msg_frozen_fruit_normal"));
                }
            }
            else
            {
                StoreUIManager.Instance?.Notify(LocUtil.Get("msg_frozen_fruit_fake"));
            }
        }

        private static void ConsumeOverclockPowder(GameItem item, GameInventory inventory)
        {
            if (item == null || !GeneralHelper.IsItemOwned(item) || !RelicStateHelper.IsAuthentic(item))
            {
                return;
            }

            const string LastDayKey = "overclock_powder_last_day";
            int today = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            if (RelicSaveData.GetInt(LastDayKey, -1) == today)
            {
                StoreUIManager.Instance?.Notify(LocUtil.Get("msg_overclock_powder_limit"));
                return;
            }

            bool isAuthentic = RelicStateHelper.IsAuthentic(item);
            inventory?.Expel(item);
            item.Destroy();

            if (isAuthentic)
            {
                RelicSaveData.SetInt(LastDayKey, today);
                if (PlayerStore.Instance != null)
                {
                    PlayerStore.Instance.visitLeftTonight += 1;
                }
                StoreUIManager.Instance?.Notify(LocUtil.Get("msg_overclock_powder_used"));
            }
            else
            {
                StoreUIManager.Instance?.Notify(LocUtil.Get("msg_overclock_powder_fake"));
            }
        }

        private static void AppendTooltip(RichTextBuilder builder, GameItem item)
        {
            if (builder == null || item == null)
            {
                return;
            }

            if (TryAppendMachineUpgradeTooltip(builder, item))
            {
                return;
            }

            if (HeteroRelicSystem.IsNirvanaCore(item))
            {
                HeteroRelicSystem.AppendCoreTooltip(builder, item);
                return;
            }

            if (item.identifier == RelicItemIds.IceCouplerHalf
                || item.identifier == RelicItemIds.EarthDynastyPedestal
                || item.identifier == RelicItemIds.IceOverloadTeslaTube
                || item.identifier == RelicItemIds.EarthWeakPhoenixFlame)
            {
                HeteroRelicSystem.AppendPartTooltip(builder, item);
                return;
            }

            if (item.identifier == RelicItemIds.AncientSoulDice
                && Story.SwapDiceStory.GetStage() == 5
                && Story.SwapDiceStory.IsDiceReturned())
            {
                builder.AddLine(
                    LocUtil.Get("tt_swap_dice_unlocked"),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.Yellow);
                builder.AddLine(
                    LocUtil.Get("tt_swap_dice_ability"),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightGreen);
                int remaining = Story.SwapDiceStory.GetDiceCooldownRemainingDays();
                int totalDays = Story.SwapDiceStory.DiceSwapCooldownDays;
                int charged = Math.Clamp(totalDays - remaining, 0, totalDays);
                if (remaining <= 0)
                {
                    builder.Add(LocUtil.Get("tt_swap_dice_charge_label"), RenderHandler.ColorPalette.LightCyan);
                    builder.AddProgressBar(1f, 8, RenderHandler.ColorPalette.LightCyan, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
                    builder.AddLine(LocUtil.Get("tt_swap_dice_ready_short"), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                }
                else
                {
                    builder.Add(LocUtil.Get("tt_swap_dice_charge_label"), RenderHandler.ColorPalette.Yellow);
                    builder.AddProgressBar((float)charged / totalDays, 8, RenderHandler.ColorPalette.Yellow, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
                    builder.AddLine(LocUtil.Format("tt_swap_dice_cooldown_short", null, charged, totalDays), ignoreEmpty: true, RenderHandler.ColorPalette.Yellow);
                }
            }

            if (RelicStateHelper.IsSealedBlock(item) &&
                RelicCatalog.TryGetSealedBlock(item.identifier, out SealedBlockDefinition block))
            {
                string catText = GetCategoryLabel(block.Category);
                builder.AddLine(LocUtil.Format("tt_sealed_info", null, catText, (int)block.Grade), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                if (item.IsTag(RelicItemIds.TagLeylineResonant))
                {
                    builder.AddLine(LocUtil.Get("tt_sealed_leyline_resonant"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                if (item.IsTag("TAG_CONSIGN_TARGET_ID"))
                {
                    string consignTargetId = item.ReadTagString("TAG_CONSIGN_TARGET_ID");
                    RelicQuality consignQuality = (RelicQuality)item.ReadTagInt("TAG_CONSIGN_TARGET_QUALITY");
                    string consignName = LocUtil.Get($"item_{consignTargetId}_name", consignTargetId);
                    string consignQualityLabel = RelicStateHelper.GetQualityDisplay(consignQuality);
                    builder.AddLine(LocUtil.Format("tt_sealed_consign_info", null, consignName, consignQualityLabel), ignoreEmpty: true, RenderHandler.ColorPalette.Yellow);
                }
                return;
            }

            if (RelicStateHelper.IsRelic(item) &&
                RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition relic))
            {
                RelicQuality realQuality = RelicStateHelper.GetQuality(item);
                RelicQuality displayedQuality = RelicStateHelper.GetDisplayedQuality(item);
                bool unexposedMismatch = RelicStateHelper.IsUnexposedDeceptiveLabel(item);
                bool isOwned = GeneralHelper.IsItemOwned(item);
                bool scannerActive = RelicScannerHelper.IsScannerActive();
                // 严格对齐原版基因扫描仪体验：
                // 1. 未买下的柜台遗物：Tooltip 绝不显示真实品质/真伪（仅保留原版 [标签]），需拖鉴定仪扫描；
                // 2. 已拥有的遗物：仅当手持鉴定仪切换开启时，Tooltip 才显示真实品质/真伪，关闭或未持有时不显示。
                bool showRealQualityInTooltip = isOwned && scannerActive;

                int agingNights = RelicStateHelper.GetAgingNights(item);
                string catText = GetCategoryLabel(relic.Category);
                string tierText = GetTierLabel(relic.Tier);

                builder.AddLine(LocUtil.Format("tt_relic_meta", null, catText, tierText), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);

                if (item.IsTag("TAG_CONSIGN_RELIC"))
                {
                    RelicQuality expectedQ = (RelicQuality)item.ReadTagInt("TAG_CONSIGN_RELIC");
                    string expectedLabel = RelicStateHelper.GetQualityDisplay(expectedQ);
                    if (realQuality == RelicQuality.Damaged)
                    {
                        builder.AddLine(
                            LocUtil.Format("tt_relic_consign_damaged_mark", null, expectedLabel),
                            ignoreEmpty: true,
                            RenderHandler.ColorPalette.LightRed);
                    }
                    else
                    {
                        builder.AddLine(
                            LocUtil.Format("tt_relic_consign_mark", null, expectedLabel),
                            ignoreEmpty: true,
                            RenderHandler.ColorPalette.Yellow);
                    }
                }

                if (showRealQualityInTooltip)
                {
                    if (RelicStateHelper.IsTopTier(relic))
                    {
                        bool genuine = realQuality != RelicQuality.Counterfeit;
                        string authText = genuine
                            ? LocUtil.Get("tt_relic_auth_genuine")
                            : LocUtil.Get("tt_relic_auth_counterfeit");
                        builder.AddLine(
                            LocUtil.Format("tt_relic_auth_line", null, authText),
                            ignoreEmpty: true,
                            genuine ? RenderHandler.ColorPalette.LightGreen : RenderHandler.ColorPalette.LightRed);
                    }
                    else
                    {
                        string qualityText = GetQualityLabel(realQuality);
                        var qualityColor = realQuality == RelicQuality.Perfect
                            ? RenderHandler.ColorPalette.LightGreen
                            : (realQuality == RelicQuality.Normal
                                ? RenderHandler.ColorPalette.LightCyan
                                : RenderHandler.ColorPalette.LightRed);
                        builder.AddLine(LocUtil.Format("tt_relic_quality", null, qualityText), ignoreEmpty: true, qualityColor);
                    }

                    if (unexposedMismatch)
                    {
                        string fakeText = GetQualityLabel(displayedQuality);
                        builder.AddLine(
                            LocUtil.Format("tt_relic_owned_label_mismatch", null, fakeText),
                            ignoreEmpty: true,
                            RenderHandler.ColorPalette.Yellow);
                    }
                }

                if (agingNights > 0)
                {
                    long bonus = item.lateUnitValue > 0
                        ? item.lateUnitValue
                        : (long)agingNights * RelicStateHelper.GetAgingValuePerNight(relic);
                    builder.AddLine(LocUtil.Format("tt_relic_aging", null, agingNights, bonus), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                }
                if (relic.Id == RelicItemIds.IceElecComp)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_repair_comp"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceEnergyCell)
                {
                    AppendRepairProgressTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_repair_battery"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceNeuralLink)
                {
                    AppendRepairProgressTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_repair_module"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceFrozenFruit)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_frozen_fruit"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceNeuralOverclockPowder)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_overclock_powder"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthLeylineCompass)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_leyline_compass"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthIllusionOintment)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_illusion_ointment"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceBatteryJuice)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_battery_juice"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceBatteryBlueprint)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_battery_blueprint"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthAgingSand)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_aging_sand"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthSpiritDew)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_spirit_dew"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthInfusionConduit)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_infusion_conduit"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthLeylineGunpowder)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_leyline_gunpowder"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceCryoCatalyst)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_cryo_catalyst"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceGrowthSyringe)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_growth_syringe"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceQuantumDataCore)
                {
                    builder.AddLine(LocUtil.Format("tt_relic_quantum_aura", null, RelicAuraManager.QuantumPerfectBonusPercent), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceZeroGenePlant)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_zero_gene_aura"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthLostCrown)
                {
                    builder.AddLine(LocUtil.Format("tt_relic_crown_aura", null, RelicAuraManager.CrownAttractivenessBonus), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthImperialSeal)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_mithril_scale_aura"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthEternalFire || relic.Id == RelicItemIds.IceHighEnergyCore)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_charger_core"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                return;
            }

            if (item.identifier == RelicItemIds.AncientFoldingBox && FoldingBoxItem.IsLocked(item))
            {
                builder.AddLine(LocUtil.Get("tt_ancient_folding_box_locked"), ignoreEmpty: true, RenderHandler.ColorPalette.LightRed);
                return;
            }

            if (item.identifier == RelicItemIds.SimpleFoldingBox)
            {
                builder.AddLine(LocUtil.Get("tt_simple_folding_box_desc"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                return;
            }

            if (RelicCompactorHelper.IsCompactedPack(item))
            {
                int count = RelicCompactorHelper.GetCount(item);
                string targetRelicId = RelicCompactorHelper.GetRelicIdForPack(item.identifier);
                string targetName = LocUtil.Get($"item_{targetRelicId}_name", targetRelicId);
                builder.AddLine(LocUtil.Format("tt_compacted_relic_count", null, targetName, count, RelicCompactorHelper.MaxPackCount), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                string usageLine = item.identifier == RelicItemIds.CompactedElecComp
                    ? LocUtil.Get("tt_compacted_elec_usage")
                    : LocUtil.Get("tt_compacted_metal_usage");
                builder.AddLine(usageLine, ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                return;
            }

            if (item.IsTag(RelicItemIds.TagRelicChip))
            {
                RelicProgrammableChipHelper.CreateTooltip(builder, item);
                string targetId = item.GetTagReadonly(RelicItemIds.TagChipTargetRelic).GetString();
                if (RelicCatalog.TryGetRelic(targetId, out RelicDefinition targetRelic))
                {
                    string catText = GetCategoryLabel(targetRelic.Category);
                    string tierText = GetTierLabel(targetRelic.Tier);
                    builder.AddLine(LocUtil.Format("tt_chip_meta", null, catText, tierText), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                    if (targetRelic.Tier == RelicTier.Top && !SamRouteState.CanFabricate(targetRelic.Tier))
                    {
                        builder.AddLine(LocUtil.Get("tt_chip_sam_blocked"), ignoreEmpty: true, RenderHandler.ColorPalette.LightRed);
                    }
                }
            }
        }

        private static bool TryAppendMachineUpgradeTooltip(RichTextBuilder builder, GameItem item)
        {
            if (item.identifier == RelicItemIds.CutterMachine)
            {
                int level = CutterUpgrade.GetLevel(item);
                int cur = CutterUpgrade.GetPoints(item);
                int req = CutterUpgrade.GetNextLevelRequirement(level);
                AppendUpgradeProgressBar(builder, level, CutterUpgrade.MaxLevel, cur, req);

                int damagePct = RelicDropTable.GetDamageChancePercent(level);
                builder.AddLine(
                    LocUtil.Format("tt_cutter_effect_damage", null, damagePct),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightCyan);

                int qualityBonus = item.GetTagReadonly("TOTAL_PERCENTAGE_QUALITY_BONUS_INT").GetInt();
                int qualityTier = RelicBalance.GetCutterQualityTier(qualityBonus);
                string bonusStr = qualityBonus >= 0 ? $"+{qualityBonus}" : qualityBonus.ToString();
                builder.AddLine(
                    LocUtil.Format(
                        qualityTier > 0 ? "tt_cutter_effect_quality" : "tt_cutter_effect_quality_idle",
                        null,
                        bonusStr,
                        qualityTier),
                    ignoreEmpty: true,
                    qualityTier > 0 ? RenderHandler.ColorPalette.LightGreen : RenderHandler.ColorPalette.LightCyan);

                if (level >= 3)
                {
                    builder.AddLine(
                        LocUtil.Get("tt_cutter_effect_empty_lv3"),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.LightGreen);
                }
                else
                {
                    builder.AddLine(
                        LocUtil.Get("tt_cutter_effect_empty_base"),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.LightCyan);
                    string matHint = level >= 2
                        ? LocUtil.Get("tt_cutter_mat_lv2")
                        : LocUtil.Get("tt_cutter_mat_low");
                    builder.AddLine(matHint, ignoreEmpty: true, RenderHandler.ColorPalette.Yellow);
                }
                return true;
            }

            if (item.identifier == RelicItemIds.AgingMachine)
            {
                int level = AgingUpgrade.GetLevel(item);
                int cur = AgingUpgrade.GetPoints(item);
                int req = AgingUpgrade.GetNextLevelRequirement(level);
                AppendUpgradeProgressBar(builder, level, AgingUpgrade.MaxLevel, cur, req);

                (int gridW, int gridH) = AgingUpgrade.GetGridSize(item);
                int ratePct = AgingUpgrade.GetRatePercent(item);
                long minPerNight = AgingUpgrade.GetMinPerNight(item);
                builder.AddLine(
                    LocUtil.Format("tt_aging_effect", null, gridW, gridH, ratePct, minPerNight),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightCyan);

                if (level < AgingUpgrade.MaxLevel)
                {
                    builder.AddLine(
                        LocUtil.Get("tt_aging_mat"),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.Yellow);
                }
                return true;
            }

            if (item.identifier == RelicItemIds.ChargerMachine)
            {
                int level = ChargerUpgrade.GetLevel(item);
                int cur = ChargerUpgrade.GetPoints(item);
                int req = ChargerUpgrade.GetNextLevelRequirement(level);
                AppendUpgradeProgressBar(builder, level, ChargerUpgrade.MaxLevel, cur, req);

                int gridW = ChargerUpgrade.BaseGridWidth;
                int gridH = ChargerUpgrade.GetGridHeight(item);
                int chargePerNight = ChargerUpgrade.GetChargePerNight(item);
                builder.AddLine(
                    LocUtil.Format("tt_charger_effect", null, gridW, gridH, chargePerNight),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightCyan);

                if (level < ChargerUpgrade.MaxLevel)
                {
                    builder.AddLine(
                        LocUtil.Get("tt_alloy_upgrade_mat"),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.Yellow);
                }
                return true;
            }

            if (item.identifier == RelicItemIds.FurnaceMachine)
            {
                int level = FurnaceUpgrade.GetLevel(item);
                int cur = FurnaceUpgrade.GetPoints(item);
                int req = FurnaceUpgrade.GetNextLevelRequirement(level);
                AppendUpgradeProgressBar(builder, level, FurnaceUpgrade.MaxLevel, cur, req);

                int gridW = FurnaceUpgrade.BaseGridWidth;
                int gridH = FurnaceUpgrade.GetGridHeight(item);
                builder.AddLine(
                    LocUtil.Format("tt_furnace_effect", null, gridW, gridH),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightCyan);

                if (level < FurnaceUpgrade.MaxLevel)
                {
                    builder.AddLine(
                        LocUtil.Get("tt_alloy_upgrade_mat"),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.Yellow);
                }
                return true;
            }

            return false;
        }

        private static void AppendUpgradeProgressBar(RichTextBuilder builder, int level, int maxLevel, int cur, int req)
        {
            builder.Add(LocUtil.Format("tt_machine_upgrade_level", null, level, maxLevel).TrimEnd() + " ", RenderHandler.ColorPalette.LightCyan);
            if (level >= maxLevel)
            {
                builder.AddProgressBar(1f, 8, RenderHandler.ColorPalette.LightGreen, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
                builder.AddLine(LocUtil.Get("tt_machine_upgrade_max"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
            }
            else
            {
                float ratio = req > 0 ? Math.Clamp((float)cur / req, 0f, 1f) : 0f;
                builder.AddProgressBar(ratio, 8, RenderHandler.ColorPalette.LightCyan, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
                builder.AddLine($"({cur}/{req})", ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
            }
        }

        private static void AppendUseCountTooltip(RichTextBuilder builder, GameItem item)
        {
            int maxCharges = RelicConsumableTargetHelper.GetMaxChargesForQuality(item, RelicStateHelper.GetQuality(item));
            int charges = RelicConsumableTargetHelper.GetRemainingCharges(item, maxCharges);
            if (charges <= 0)
            {
                builder.Add(LocHelper.GetLocalizedMechanic("mech_use_count_use_left"), RenderHandler.ColorPalette.LightRed);
                builder.AddProgressBar(0f, 10, RenderHandler.ColorPalette.LightRed, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
                builder.AddLine(LocUtil.Format("tt_consumable_depleted", null, maxCharges), ignoreEmpty: true, RenderHandler.ColorPalette.LightRed);
                builder.AddLine(LocUtil.Get("tt_consumable_depleted_hint"), ignoreEmpty: true, RenderHandler.ColorPalette.Yellow);
                return;
            }
            builder.Add(LocHelper.GetLocalizedMechanic("mech_use_count_use_left"), RenderHandler.ColorPalette.LightCyan);
            builder.AddProgressBar((float)charges / maxCharges, 10, RenderHandler.ColorPalette.LightCyan, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
            builder.AddLine($"({charges}/{maxCharges})", ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
        }

        private static void AppendRepairProgressTooltip(RichTextBuilder builder, GameItem item)
        {
            (int comps, int parts) = RelicRepairHelper.GetRepairProgress(item);
            builder.Add(LocUtil.Get("tt_relic_repair_comp_label").TrimEnd() + " ", RenderHandler.ColorPalette.LightCyan);
            builder.AddProgressBar(comps / 5f, 10, RenderHandler.ColorPalette.LightCyan, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
            builder.AddLine($"({comps}/5)", ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);

            builder.Add(LocUtil.Get("tt_relic_repair_part_label").TrimEnd() + " ", RenderHandler.ColorPalette.LightCyan);
            builder.AddProgressBar(parts / 5f, 10, RenderHandler.ColorPalette.LightCyan, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
            builder.AddLine($"({parts}/5)", ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
        }

        private static string GetCategoryLabel(RelicCategory category)
        {
            return category == RelicCategory.TechIce
                ? LocUtil.Get("cat_tech_ice")
                : LocUtil.Get("cat_history_earth");
        }

        private static string GetTierLabel(RelicTier tier)
        {
            switch (tier)
            {
                case RelicTier.Low: return LocUtil.Get("tier_low");
                case RelicTier.Mid: return LocUtil.Get("tier_mid");
                case RelicTier.High: return LocUtil.Get("tier_high");
                default: return LocUtil.Get("tier_top");
            }
        }

        private static string GetQualityLabel(RelicQuality quality)
        {
            switch (quality)
            {
                case RelicQuality.Damaged: return LocUtil.Get("quality_damaged");
                case RelicQuality.Counterfeit: return LocUtil.Get("quality_counterfeit");
                case RelicQuality.Normal: return LocUtil.Get("quality_normal");
                default: return LocUtil.Get("quality_perfect");
            }
        }
    }
}
