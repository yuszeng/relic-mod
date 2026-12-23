using System;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;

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
                directory.Add(captured.ChipId, () => RelicChipFactory.CreateChip(captured));
            }
        }

        public void OnEnable()
        {
            RelicStateHelper.RegisterLabelerConditions();
            ModHook.OnCreateTooltipLate += AppendTooltip;
            try
            {
                harmony = new Harmony("com.relicarchive.items");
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
            harmony?.UnpatchAll(harmony.Id);
            harmony = null;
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
            return item;
        }

        private static void AppendTooltip(RichTextBuilder builder, GameItem item)
        {
            if (builder == null || item == null)
            {
                return;
            }

            if (RelicStateHelper.IsSealedBlock(item) &&
                RelicCatalog.TryGetSealedBlock(item.identifier, out SealedBlockDefinition block))
            {
                string catText = GetCategoryLabel(block.Category);
                builder.AddLine(LocUtil.Format("tt_sealed_info", "封存类型: {0} | {1} 阶封存", catText, (int)block.Grade), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                return;
            }

            if (RelicStateHelper.IsRelic(item) &&
                RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition relic))
            {
                RelicQuality quality = RelicStateHelper.GetQuality(item);
                int agingNights = RelicStateHelper.GetAgingNights(item);
                string catText = GetCategoryLabel(relic.Category);
                string tierText = GetTierLabel(relic.Tier);
                string qualityText = GetQualityLabel(quality);
                var qualityColor = quality == RelicQuality.Perfect
                    ? RenderHandler.ColorPalette.LightGreen
                    : (quality == RelicQuality.Normal
                        ? RenderHandler.ColorPalette.LightCyan
                        : RenderHandler.ColorPalette.LightRed);

                builder.AddLine(LocUtil.Format("tt_relic_meta", "分类: {0} | 档次: {1}", catText, tierText), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                builder.AddLine(LocUtil.Format("tt_relic_quality", "品质: {0}", qualityText), ignoreEmpty: true, qualityColor);
                if (agingNights > 0)
                {
                    long bonus = (long)agingNights * RelicBalance.AgingValuePerNight;
                    builder.AddLine(LocUtil.Format("tt_relic_aging", "做旧: {0} 晚 (+{1})", agingNights, bonus), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                }
                return;
            }

            if (item.IsTag(RelicItemIds.TagRelicChip))
            {
                string targetId = item.GetTagReadonly(RelicItemIds.TagChipTargetRelic).GetString();
                if (RelicCatalog.TryGetRelic(targetId, out RelicDefinition targetRelic))
                {
                    string catText = GetCategoryLabel(targetRelic.Category);
                    string tierText = GetTierLabel(targetRelic.Tier);
                    builder.AddLine(LocUtil.Format("tt_chip_meta", "仿制目标: {0} | {1}", catText, tierText), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                    if (targetRelic.Tier == RelicTier.Top && !SamRouteState.CanFabricate(targetRelic.Tier))
                    {
                        builder.AddLine(LocUtil.Get("tt_chip_sam_blocked", "当前剧情路线禁止制造顶级遗物"), ignoreEmpty: true, RenderHandler.ColorPalette.LightRed);
                    }
                }
            }
        }

        private static string GetCategoryLabel(RelicCategory category)
        {
            return category == RelicCategory.TechIce
                ? LocUtil.Get("cat_tech_ice", "冰块科技遗物")
                : LocUtil.Get("cat_history_earth", "土块历史收藏");
        }

        private static string GetTierLabel(RelicTier tier)
        {
            switch (tier)
            {
                case RelicTier.Low: return LocUtil.Get("tier_low", "低档");
                case RelicTier.Mid: return LocUtil.Get("tier_mid", "中档");
                case RelicTier.High: return LocUtil.Get("tier_high", "高档");
                default: return LocUtil.Get("tier_top", "顶级");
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
