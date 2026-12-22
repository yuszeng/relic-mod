using System;
using RelicArchive.Core;
using RelicArchive.Items;

namespace RelicArchive.Domain
{
    /// <summary>
    /// 遗物实例状态与价格计算单一入口：
    /// - 品质、做旧晚数通过 TagSystem 写入 GameItem.state（随 SaveItemNode 自动存档）
    /// - 仿照原版金属锭 IngotPurityHelper 为遗物挂载品质 ItemFeature 与标签，确保界面与鉴定系统可见
    /// - unitValue = Round(BaseValue * 品质倍率)
    /// - lateUnitValue = AgingNights * AgingValuePerNight（加在市场倍率之后，不乘品质与零售加价）
    /// </summary>
    public static class RelicStateHelper
    {
        public static bool IsRelic(GameItem item)
        {
            return item != null && item.IsTag(RelicItemIds.TagRelic);
        }

        public static bool IsSealedBlock(GameItem item)
        {
            return item != null && item.IsTag(RelicItemIds.TagSealedBlock);
        }

        public static RelicQuality GetQuality(GameItem item)
        {
            if (item == null)
            {
                return RelicQuality.Normal;
            }
            int raw = item.ReadTagInt(RelicItemIds.TagQuality);
            if (Enum.IsDefined(typeof(RelicQuality), raw))
            {
                return (RelicQuality)raw;
            }
            return RelicQuality.Normal;
        }

        public static int GetAgingNights(GameItem item)
        {
            return item != null ? Math.Max(0, item.ReadTagInt(RelicItemIds.TagAgingNights)) : 0;
        }

        public static bool IsAuthentic(GameItem item)
        {
            return GetQuality(item) != RelicQuality.Counterfeit;
        }

        /// <summary>
        /// 初始化或更新遗物的品质、标签、品质特性词条与做旧晚数，并同步更新 unitValue 与 lateUnitValue。
        /// </summary>
        public static void ApplyState(GameItem item, RelicDefinition def, RelicQuality quality, int agingNights)
        {
            if (item == null || def == null)
            {
                return;
            }

            item.SetGameItemType(RelicItemIds.TypeRelic);
            item.EnableTag(RelicItemIds.TagRelic);
            item.EnableTag(def.Category == RelicCategory.TechIce
                ? RelicItemIds.TagIceCategory
                : RelicItemIds.TagEarthCategory);

            int clampedNights = Math.Max(0, agingNights);
            item.ModifyTag(RelicItemIds.TagQuality, t => t.Enable().SetInt((int)quality), skipValidate: true);
            item.ModifyTag(RelicItemIds.TagAgingNights, t => t.Enable().SetInt(clampedNights), skipValidate: true);
            item.ModifyTag(RelicItemIds.TagCategory, t => t.Enable().SetInt((int)def.Category), skipValidate: true);
            item.ModifyTag(RelicItemIds.TagTier, t => t.Enable().SetInt((int)def.Tier), skipValidate: true);

            long multPct = RelicBalance.GetQualityMultiplierPercent(quality);
            item.unitValue = (long)Math.Round(def.BaseValue * (multPct / 100.0), MidpointRounding.AwayFromZero);
            item.lateUnitValue = (long)clampedNights * RelicBalance.AgingValuePerNight;

            SyncQualityFeature(item, quality);
            item.SyncModifiedState();
        }

        private static void SyncQualityFeature(GameItem item, RelicQuality quality)
        {
            string qualityText = GetQualityDisplay(quality);
            ItemCondition cond = GetQualityCondition(quality);
            int valueModPct = RelicBalance.GetQualityMultiplierPercent(quality) - 100;

            ItemFeature feature = item.FindItemFeatureByID(RelicItemIds.TagQuality);
            if (feature == null)
            {
                feature = new ItemFeature(RelicItemIds.TagQuality);
                feature.identifier = RelicItemIds.TagQuality;
                feature.category = "CATEGORY_RELIC_QUALITY";
                item.AddItemFeature(feature);
            }

            feature.SetPublicDisplay(qualityText);
            feature.SetActualDisplay(qualityText);
            feature.SetFeatureDiscovered(true);
            feature.isFeatureMatch = true;
            feature.useCondition = true;
            feature.fakeCondition = cond;
            feature.realCondition = cond;
            feature.SetPreExposedValueMod(valueModPct);
            feature.SetValueModifier(valueModPct);
        }

        private static string GetQualityDisplay(RelicQuality quality)
        {
            switch (quality)
            {
                case RelicQuality.Damaged: return LocUtil.Get("tt_relic_quality_damaged", "品质: 残缺");
                case RelicQuality.Counterfeit: return LocUtil.Get("tt_relic_quality_counterfeit", "品质: 仿制");
                case RelicQuality.Normal: return LocUtil.Get("tt_relic_quality_normal", "品质: 普通");
                default: return LocUtil.Get("tt_relic_quality_perfect", "品质: 完美");
            }
        }

        private static ItemCondition GetQualityCondition(RelicQuality quality)
        {
            switch (quality)
            {
                case RelicQuality.Perfect: return ItemConditionList.CreatePerfectQualityIngot();
                case RelicQuality.Normal: return ItemConditionList.CreateFairQualityIngot();
                case RelicQuality.Damaged: return ItemConditionList.CreateLowQualityIngot();
                default: return ItemConditionList.CreateVeryLowQualityIngot();
            }
        }

        public static void SetQuality(GameItem item, RelicQuality quality)
        {
            if (item == null || !RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition def))
            {
                return;
            }
            ApplyState(item, def, quality, GetAgingNights(item));
        }

        public static void AddAgingNight(GameItem item, int nights = 1)
        {
            if (item == null || nights <= 0 || !RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition def))
            {
                return;
            }
            ApplyState(item, def, GetQuality(item), GetAgingNights(item) + nights);
        }
    }
}
