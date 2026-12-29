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
                    RelicStateHelper.NormalizeSavedRelic(item);
                    RelicHusbandryHelper.SyncLoadedMutantRat(item);
                    RelicCompactorHelper.NormalizeSavedPack(item);
                }
            }
            var parked = HiddenStashHelper.GetParkedItems();
            if (parked != null)
            {
                foreach (GameItem item in parked)
                {
                    NormalizeSavedModSprite(item);
                    RelicStateHelper.NormalizeSavedRelic(item);
                    RelicHusbandryHelper.SyncLoadedMutantRat(item);
                    RelicCompactorHelper.NormalizeSavedPack(item);
                }
            }
        }

        private static void NormalizeSavedModSprite(GameItem item)
        {
            if (item == null || string.IsNullOrEmpty(item.identifier))
            {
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
                __result = LocUtil.Get("type_relic_display", "旧时代遗物");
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
                    StoreUIManager.Instance?.Notify(LocUtil.Get(
                        "msg_frozen_fruit_luck",
                        "冰凉甘甜的果肉化作暖流，你的幸运值永久提升了 +5！"));
                }
                else
                {
                    StoreUIManager.Instance?.Notify(LocUtil.Get(
                        "msg_frozen_fruit_normal",
                        "果肉清甜爽口，但这次似乎没有感受到什么特殊的变化。"));
                }
            }
            else
            {
                StoreUIManager.Instance?.Notify(LocUtil.Get(
                    "msg_frozen_fruit_fake",
                    "尝起来像冰块兑白水，什么也没有发生。"));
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
                StoreUIManager.Instance?.Notify(LocUtil.Get(
                    "msg_overclock_powder_limit",
                    "神经超频粉每晚仅限生效 1 次，今晚已使用过，请勿过量吸食。"));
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
                StoreUIManager.Instance?.Notify(LocUtil.Get(
                    "msg_overclock_powder_used",
                    "神经超频粉直冲脑海，你的精力瞬间亢奋——今晚可出门次数 +1！"));
            }
            else
            {
                StoreUIManager.Instance?.Notify(LocUtil.Get(
                    "msg_overclock_powder_fake",
                    "吸起来像劣质石灰粉，什么效果也没有。"));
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

            if (item.identifier == RelicItemIds.AncientSoulDice
                && Story.SwapDiceStory.GetStage() == 5
                && Story.SwapDiceStory.IsDiceReturned())
            {
                builder.AddLine(
                    LocUtil.Get("tt_swap_dice_unlocked", "[已解锁 · 命运互换]"),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.Yellow);
                builder.AddLine(
                    LocUtil.Get("tt_swap_dice_ability", "拖至任意非传世遗物，可进行真品与仿制品双向转换（假转真为残缺真品）。"),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightGreen);
                int remaining = Story.SwapDiceStory.GetDiceCooldownRemainingDays();
                int totalDays = Story.SwapDiceStory.DiceSwapCooldownDays;
                int charged = Math.Clamp(totalDays - remaining, 0, totalDays);
                if (remaining <= 0)
                {
                    builder.Add(LocUtil.Get("tt_swap_dice_charge_label", "充能: "), RenderHandler.ColorPalette.LightCyan);
                    builder.AddProgressBar(1f, 8, RenderHandler.ColorPalette.LightCyan, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
                    builder.AddLine(LocUtil.Get("tt_swap_dice_ready_short", "已就绪"), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                }
                else
                {
                    builder.Add(LocUtil.Get("tt_swap_dice_charge_label", "充能: "), RenderHandler.ColorPalette.Yellow);
                    builder.AddProgressBar((float)charged / totalDays, 8, RenderHandler.ColorPalette.Yellow, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
                    builder.AddLine(LocUtil.Format("tt_swap_dice_cooldown_short", "({0}/{1} 天)", charged, totalDays), ignoreEmpty: true, RenderHandler.ColorPalette.Yellow);
                }
            }

            if (RelicStateHelper.IsSealedBlock(item) &&
                RelicCatalog.TryGetSealedBlock(item.identifier, out SealedBlockDefinition block))
            {
                string catText = GetCategoryLabel(block.Category);
                builder.AddLine(LocUtil.Format("tt_sealed_info", "封存类型: {0} | {1} 阶封存", catText, (int)block.Grade), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                if (item.IsTag(RelicItemIds.TagLeylineResonant))
                {
                    builder.AddLine(LocUtil.Get("tt_sealed_leyline_resonant", "地脉共鸣: 切开必不出空，珍稀/传世掉落权重提升"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                if (item.IsTag("TAG_CONSIGN_TARGET_ID"))
                {
                    string consignTargetId = item.ReadTagString("TAG_CONSIGN_TARGET_ID");
                    RelicQuality consignQuality = (RelicQuality)item.ReadTagInt("TAG_CONSIGN_TARGET_QUALITY");
                    string consignName = LocUtil.Get($"item_{consignTargetId}_name", consignTargetId);
                    string consignQualityLabel = RelicStateHelper.GetQualityDisplay(consignQuality);
                    builder.AddLine(LocUtil.Format("tt_sealed_consign_info", "代切委托: {0}（预期: {1}）", consignName, consignQualityLabel), ignoreEmpty: true, RenderHandler.ColorPalette.Yellow);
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

                builder.AddLine(LocUtil.Format("tt_relic_meta", "分类: {0} | 档次: {1}", catText, tierText), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);

                if (item.IsTag("TAG_CONSIGN_RELIC"))
                {
                    RelicQuality expectedQ = (RelicQuality)item.ReadTagInt("TAG_CONSIGN_RELIC");
                    string expectedLabel = RelicStateHelper.GetQualityDisplay(expectedQ);
                    if (realQuality == RelicQuality.Damaged)
                    {
                        builder.AddLine(
                            LocUtil.Format("tt_relic_consign_damaged_mark", "【代切委托件·已切坏】预期: {0}（请勿丢弃，交还残件按 50% 赔偿）", expectedLabel),
                            ignoreEmpty: true,
                            RenderHandler.ColorPalette.LightRed);
                    }
                    else
                    {
                        builder.AddLine(
                            LocUtil.Format("tt_relic_consign_mark", "【代切委托件】约定交付（预期: {0}）", expectedLabel),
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
                            ? LocUtil.Get("tt_relic_auth_genuine", "真品")
                            : LocUtil.Get("tt_relic_auth_counterfeit", "仿制");
                        builder.AddLine(
                            LocUtil.Format("tt_relic_auth_line", "状态: {0}", authText),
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
                        builder.AddLine(LocUtil.Format("tt_relic_quality", "品质: {0}", qualityText), ignoreEmpty: true, qualityColor);
                    }

                    if (unexposedMismatch)
                    {
                        string fakeText = GetQualityLabel(displayedQuality);
                        builder.AddLine(
                            LocUtil.Format("tt_relic_owned_label_mismatch", "当前标签: {0}", fakeText),
                            ignoreEmpty: true,
                            RenderHandler.ColorPalette.Yellow);
                    }
                }

                if (agingNights > 0)
                {
                    long bonus = item.lateUnitValue > 0
                        ? item.lateUnitValue
                        : (long)agingNights * RelicStateHelper.GetAgingValuePerNight(relic);
                    builder.AddLine(LocUtil.Format("tt_relic_aging", "做旧: {0} 晚 (+{1})", agingNights, bonus), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                }
                if (relic.Id == RelicItemIds.IceElecComp)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_repair_comp", "集齐 5 个真品电子组件与 5 个真品金属零件：\n可与「损坏的古代能源电池」或\n「损坏的古代全能模组」互相拖拽修复。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceEnergyCell)
                {
                    AppendRepairProgressTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_repair_battery", "直接拖入真品古代电子组件与古代金属零件（各 5 个）：\n可修复为「古代能量电池」（输出 20 kW）\n残缺/仿制 240kJ(+4/晚)｜普通 300kJ(+6/晚)｜完美 360kJ(+8/晚)。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceNeuralLink)
                {
                    AppendRepairProgressTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_repair_module", "直接拖入真品古代电子组件与古代金属零件（各 5 个）：\n可修复为「古代全能系统模组」\n（性能/效率/质量 +50%）。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceFrozenFruit)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_frozen_fruit", "仅真品可用：\n食用后有小概率永久 +5 幸运。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceNeuralOverclockPowder)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_overclock_powder", "仅真品可用：\n使用后当晚出门次数 +1（每晚限 1 次）。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthLeylineCompass)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_leyline_compass", "仅真品可用：\n拖至封存块赋予「地脉共鸣」。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthIllusionOintment)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_illusion_ointment", "仅真品可用（随品质提升次数与加成）：\n拖至价值≤1000的待售商品赋予「幻光镀层」（残缺+12%-18%/普通+20%-25%/完美+25%-32%）。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceBatteryJuice)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_battery_juice", "仅真品可用（残缺1/普通2/完美3次）：\n拖至未满电的「古代能量电池」应急补电 +120 kJ，\n或放入「古代电池封装机」修复破损电池。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceBatteryBlueprint)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_battery_blueprint", "关键研究遗物（仅真品可用）：\n艾琳娜正在寻找的量产工艺蓝图，可用于解锁「古代电池封装机」。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthAgingSand)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_aging_sand", "仅真品可用（残缺2/普通3/完美4次）：\n拖至未满 10 晚的非消耗品遗物上，\n立刻增加 +2/+3/+4 晚做旧（按晶砂品质，封顶 10 晚）。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthSpiritDew)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_spirit_dew", "仅真品可用（残缺2/普通3/完美4次）：\n「古代地脉重铸仪」专用炼成触媒（每次重铸消耗 1 次）。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthInfusionConduit)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_infusion_conduit", "关键炼成遗物（仅真品可用）：\n伊芙琳正在寻找的「古代地脉重铸仪」常驻核心组件，\n完美品质可大幅提升重铸品质并有 35% 概率不消耗晶露。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthLeylineGunpowder)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_leyline_gunpowder", "仅真品可用（残缺45/普通60/完美75次）：\n放入压弹机火药槽可压制子弹，\n产出附带「地脉装药」词条的高价弹药。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceCryoCatalyst)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_cryo_catalyst", "仅真品可用：\n拖至装液体的容器瓶，清除 80%~100% 重金属/氯/污染物杂质，\n严密保留药物有效成分与溶剂。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceGrowthSyringe)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_growth_syringe", "单次消耗品（仅真品可用）：\n拖至活体老鼠注射，即时显性 60% 良性「巨硕」或 40% 恶性「畸变」。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceQuantumDataCore)
                {
                    builder.AddLine(LocUtil.Format("tt_relic_quantum_aura", "传世特性（真品持有生效）：\n切开冰块与土块永不切空（任意等级切开机均生效），\n且完美品质基础出率 +{0}%。", RelicAuraManager.QuantumPerfectBonusPercent), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceZeroGenePlant)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_zero_gene_aura", "传世特性（真品持有生效）：\n每日结算 25% 概率产出 1 份随机原版食物。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthLostCrown)
                {
                    builder.AddLine(LocUtil.Format("tt_relic_crown_aura", "传世特性（真品持有生效）：\n常驻提升店铺吸引力 +{0}。", RelicAuraManager.CrownAttractivenessBonus), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthImperialSeal)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_mithril_scale_aura", "传世特性（真品持有生效）：\n过夜结算随机消除 0~500 信用点违禁品涉案记录。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthEternalFire || relic.Id == RelicItemIds.IceHighEnergyCore)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_charger_core", "完美真品似乎蕴含足以驱动\n特殊充能装置的能量。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.BrokerExclusive)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_broker_exclusive", "地下赌石暗标孤品（不可仿制）：\n无特殊功能，仅于切石掮客高阶暗标局现世，专供高价典藏与行情套现。"), ignoreEmpty: true, RenderHandler.ColorPalette.Yellow);
                }
                else if (relic.Tier == RelicTier.Top && !relic.AllowFabrication)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_top_collectible_only", "传世稀珍孤品（不可仿制）：\n无特殊功能，专供高价典藏、做旧增值与行情套现。"), ignoreEmpty: true, RenderHandler.ColorPalette.Yellow);
                }
                return;
            }

            if (item.identifier == RelicItemIds.AncientFoldingBox && FoldingBoxItem.IsLocked(item))
            {
                builder.AddLine(LocUtil.Get("tt_ancient_folding_box_locked", "锁定状态：需要原主人的密码或声纹才能开启。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightRed);
                return;
            }

            if (item.identifier == RelicItemIds.SimpleFoldingBox)
            {
                builder.AddLine(LocUtil.Get("tt_simple_folding_box_desc", "折叠保鲜空间 (6×6)：内部食物不会变质。"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                return;
            }

            if (RelicCompactorHelper.IsCompactedPack(item))
            {
                int count = RelicCompactorHelper.GetCount(item);
                string targetRelicId = RelicCompactorHelper.GetRelicIdForPack(item.identifier);
                string targetName = LocUtil.Get($"item_{targetRelicId}_name", targetRelicId);
                builder.AddLine(LocUtil.Format("tt_compacted_relic_count", "{0}: ({1}/{2})", targetName, count, RelicCompactorHelper.MaxPackCount), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                string usageLine = item.identifier == RelicItemIds.CompactedElecComp
                    ? LocUtil.Get("tt_compacted_elec_usage", "仅真品可压入：可直接拖至古代能源电池/全能模组修复或升级切开机，激活可取出 1 件。")
                    : LocUtil.Get("tt_compacted_metal_usage", "仅真品可压入：可直接拖至古代能源电池/全能模组修复，激活可取出 1 件。");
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
                    builder.AddLine(LocUtil.Format("tt_chip_meta", "仿制目标: {0} | {1}", catText, tierText), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                    if (targetRelic.Tier == RelicTier.Top && !SamRouteState.CanFabricate(targetRelic.Tier))
                    {
                        builder.AddLine(LocUtil.Get("tt_chip_sam_blocked", "当前剧情路线禁止制造传世遗物"), ignoreEmpty: true, RenderHandler.ColorPalette.LightRed);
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
                    LocUtil.Format("tt_cutter_effect_damage", "当前损坏率: {0}%", damagePct),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightCyan);

                int qualityBonus = item.GetTagReadonly("TOTAL_PERCENTAGE_QUALITY_BONUS_INT").GetInt();
                int qualityTier = RelicBalance.GetCutterQualityTier(qualityBonus);
                string bonusStr = qualityBonus >= 0 ? $"+{qualityBonus}" : qualityBonus.ToString();
                builder.AddLine(
                    LocUtil.Format(
                        qualityTier > 0 ? "tt_cutter_effect_quality" : "tt_cutter_effect_quality_idle",
                        "质量模组: {0}% ({1}档)",
                        bonusStr,
                        qualityTier),
                    ignoreEmpty: true,
                    qualityTier > 0 ? RenderHandler.ColorPalette.LightGreen : RenderHandler.ColorPalette.LightCyan);

                if (level >= 3)
                {
                    builder.AddLine(
                        LocUtil.Get("tt_cutter_effect_empty_lv3", "空块率: 7%/5%/2%/0%（1-4 阶）"),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.LightGreen);
                }
                else
                {
                    builder.AddLine(
                        LocUtil.Get("tt_cutter_effect_empty_base", "空块率: 15%/10%/5%/0%（1-4 阶）"),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.LightCyan);
                    string matHint = level >= 2
                        ? LocUtil.Get("tt_cutter_mat_lv2", "升级材料: 仅接受真品古代电子组件或其整理盒(+3)")
                        : LocUtil.Get("tt_cutter_mat_low", "升级材料: 拖入线缆/电子元件(+1) 或真品古代电子组件(+3)");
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
                    LocUtil.Format("tt_aging_effect", "当前效果: 仓容 {0}×{1} | 每晚增值 +{2}% (保底 +{3})", gridW, gridH, ratePct, minPerNight),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightCyan);

                if (level < AgingUpgrade.MaxLevel)
                {
                    builder.AddLine(
                        LocUtil.Get("tt_aging_mat", "升级材料: 拖入真品地脉凡品遗物(+1)"),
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
                    LocUtil.Format("tt_charger_effect", "当前效果: 仓容 {0}×{1} | 每晚充能 +{2} kJ", gridW, gridH, chargePerNight),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightCyan);

                if (level < ChargerUpgrade.MaxLevel)
                {
                    builder.AddLine(
                        LocUtil.Get("tt_alloy_upgrade_mat", "升级材料: 拖入真品古代合金锭(+1)"),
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
                    LocUtil.Format("tt_furnace_effect", "当前效果: 输入/输出仓容各 {0}×{1}", gridW, gridH),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightCyan);

                if (level < FurnaceUpgrade.MaxLevel)
                {
                    builder.AddLine(
                        LocUtil.Get("tt_alloy_upgrade_mat", "升级材料: 拖入真品古代合金锭(+1)"),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.Yellow);
                }
                return true;
            }

            return false;
        }

        private static void AppendUpgradeProgressBar(RichTextBuilder builder, int level, int maxLevel, int cur, int req)
        {
            builder.Add(LocUtil.Format("tt_machine_upgrade_level", "升级等级: Lv.{0}/{1}", level, maxLevel).TrimEnd() + " ", RenderHandler.ColorPalette.LightCyan);
            if (level >= maxLevel)
            {
                builder.AddProgressBar(1f, 8, RenderHandler.ColorPalette.LightGreen, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
                builder.AddLine(LocUtil.Get("tt_machine_upgrade_max", "已满级"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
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
            builder.Add(LocHelper.GetLocalizedMechanic("mech_use_count_use_left"), RenderHandler.ColorPalette.LightCyan);
            builder.AddProgressBar((float)charges / maxCharges, 10, RenderHandler.ColorPalette.LightCyan, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
            builder.AddLine($"({charges}/{maxCharges})", ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
        }

        private static void AppendRepairProgressTooltip(RichTextBuilder builder, GameItem item)
        {
            (int comps, int parts) = RelicRepairHelper.GetRepairProgress(item);
            builder.Add(LocUtil.Get("tt_relic_repair_comp_label", "电子组件:").TrimEnd() + " ", RenderHandler.ColorPalette.LightCyan);
            builder.AddProgressBar(comps / 5f, 10, RenderHandler.ColorPalette.LightCyan, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
            builder.AddLine($"({comps}/5)", ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);

            builder.Add(LocUtil.Get("tt_relic_repair_part_label", "金属零件:").TrimEnd() + " ", RenderHandler.ColorPalette.LightCyan);
            builder.AddProgressBar(parts / 5f, 10, RenderHandler.ColorPalette.LightCyan, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
            builder.AddLine($"({parts}/5)", ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
        }

        private static string GetCategoryLabel(RelicCategory category)
        {
            return category == RelicCategory.TechIce
                ? LocUtil.Get("cat_tech_ice", "寒星遗迹")
                : LocUtil.Get("cat_history_earth", "地脉遗迹");
        }

        private static string GetTierLabel(RelicTier tier)
        {
            switch (tier)
            {
                case RelicTier.Low: return LocUtil.Get("tier_low", "凡品");
                case RelicTier.Mid: return LocUtil.Get("tier_mid", "精良");
                case RelicTier.High: return LocUtil.Get("tier_high", "珍稀");
                default: return LocUtil.Get("tier_top", "传世");
            }
        }

        private static string GetQualityLabel(RelicQuality quality)
        {
            switch (quality)
            {
                case RelicQuality.Damaged: return LocUtil.Get("quality_damaged", "残缺");
                case RelicQuality.Counterfeit: return LocUtil.Get("quality_counterfeit", "仿制");
                case RelicQuality.Normal: return LocUtil.Get("quality_normal", "普通");
                default: return LocUtil.Get("quality_perfect", "完美");
            }
        }
    }
}
