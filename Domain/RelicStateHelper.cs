using System;
using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Items;

namespace RelicArchive.Domain
{
    /// <summary>
    /// 遗物实例状态与价格计算单一入口：
    /// - 品质、做旧晚数通过 TagSystem 写入 GameItem.state（随 SaveItemNode 自动存档）
    /// - 仿照原版金属锭 IngotPurityHelper 为遗物挂载品质 ItemFeature 与标签，确保界面与鉴定系统可见
    /// - unitValue = Round(BaseValue * 品质倍率)
    /// - lateUnitValue = 各晚做旧收益累计（加在市场倍率之后，不乘品质与零售加价）
    /// </summary>
    public static class RelicStateHelper
    {
        public const string QualityFeatureCategory = "CATEGORY_RELIC_QUALITY";
        public const string AuthFeatureCategory = "CATEGORY_RELIC_AUTHENTICITY";
        public const string TagAgingValue = "RELIC_AGING_VALUE_INT";
        public const int DefaultAgingNights = 10;
        public const int MaxAgingNights = 10;

        public static List<ItemCondition> BuildQualityConditions()
        {
            return new List<ItemCondition>
            {
                GetQualityCondition(RelicQuality.Damaged),
                GetQualityCondition(RelicQuality.Counterfeit),
                GetQualityCondition(RelicQuality.Normal),
                GetQualityCondition(RelicQuality.Perfect),
            };
        }

        public static void RegisterLabelerConditions()
        {
            try
            {
                if (ItemConditionList.conditionLookup != null)
                {
                    ItemConditionList.conditionLookup[QualityFeatureCategory] = BuildQualityConditions();
                }
                if (ItemFeatureList.CategoryNames != null)
                {
                    ItemFeatureList.CategoryNames[QualityFeatureCategory] =
                        LocUtil.Get("labeler_category_relic_quality");
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RegisterLabelerConditions failed: " + ex);
            }
        }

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
            if (item == null || !item.IsTag(RelicItemIds.TagQuality))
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

        public static RelicQuality GetDisplayedQuality(GameItem item)
        {
            if (item == null)
            {
                return RelicQuality.Normal;
            }
            ItemFeature feature = item.FindItemFeatureByID(RelicItemIds.TagQuality);
            if (feature != null && !feature.IsExposed() && feature.fakeCondition != null && !string.IsNullOrEmpty(feature.fakeCondition.identifier))
            {
                switch (feature.fakeCondition.identifier)
                {
                    case "relic_quality_damaged": return RelicQuality.Damaged;
                    case "relic_quality_counterfeit": return RelicQuality.Counterfeit;
                    case "relic_quality_normal": return RelicQuality.Normal;
                    case "relic_quality_perfect": return RelicQuality.Perfect;
                }
            }
            return GetQuality(item);
        }

        public static int GetAgingNights(GameItem item)
        {
            return item != null ? Math.Max(0, item.ReadTagInt(RelicItemIds.TagAgingNights)) : 0;
        }

        public static bool IsAuthentic(GameItem item)
        {
            return GetQuality(item) != RelicQuality.Counterfeit;
        }

        public static long GetAgingValuePerNight(RelicDefinition def, int ratePct = 3, long minPerNight = 5L)
        {
            if (def == null)
            {
                return minPerNight;
            }
            return Math.Max(minPerNight, (long)Math.Round(def.BaseValue * (ratePct / 100.0), MidpointRounding.AwayFromZero));
        }

        public static bool IsTopTier(RelicDefinition def)
        {
            return def != null && def.Tier == RelicTier.Top;
        }

        /// <summary>
        /// 初始化或更新遗物的品质、标签、品质特性词条与做旧晚数，并同步更新 unitValue 与 lateUnitValue。
        /// 顶级遗物取消品质分级：真品固定为 Normal（无品质倍率），仅区分真品与仿制。
        /// </summary>
        public static void ApplyState(GameItem item, RelicDefinition def, RelicQuality quality, int agingNights)
        {
            if (item == null || def == null)
            {
                return;
            }

            RelicQuality effectiveQuality = IsTopTier(def) && quality != RelicQuality.Counterfeit
                ? RelicQuality.Normal
                : quality;

            item.SetGameItemType(RelicItemIds.TypeRelic);
            item.EnableTag(RelicItemIds.TagRelic);
            item.EnableTag(def.Category == RelicCategory.TechIce
                ? RelicItemIds.TagIceCategory
                : RelicItemIds.TagEarthCategory);

            int clampedNights = Math.Max(0, agingNights);
            item.ModifyTag(RelicItemIds.TagQuality, t => t.Enable().SetInt((int)effectiveQuality), skipValidate: true);
            item.ModifyTag(RelicItemIds.TagAgingNights, t => t.Enable().SetInt(clampedNights), skipValidate: true);
            item.ModifyTag(RelicItemIds.TagCategory, t => t.Enable().SetInt((int)def.Category), skipValidate: true);
            item.ModifyTag(RelicItemIds.TagTier, t => t.Enable().SetInt((int)def.Tier), skipValidate: true);

            // unitValue 固定为基础价值，品质倍率完全交由 ItemFeature / ItemCondition.modValue 计算，
            // 这样真品不会二次叠乘，且使用标签机伪造标签时可正确按 fakeCondition.modValue 浮夸预估价。
            item.unitValue = def.BaseValue;
            if (item.IsTag(RelicItemIds.TagUseCharges))
            {
                int maxCharges = RelicConsumableTargetHelper.GetMaxChargesForQuality(item, effectiveQuality);
                int remaining = Math.Max(0, Math.Min(maxCharges, item.ReadTagInt(RelicItemIds.TagUseCharges)));
                item.unitValue = RelicConsumableTargetHelper.ComputeValueForCharges(def, remaining, maxCharges);
            }
            long baseAgingVal = (long)clampedNights * GetAgingValuePerNight(def);
            long savedAgingVal = clampedNights > 0 && item.IsTag(TagAgingValue) ? Math.Max(0L, item.ReadTagInt(TagAgingValue)) : 0L;
            item.lateUnitValue = Math.Max(baseAgingVal, savedAgingVal);

            SyncQualityFeature(item, def, effectiveQuality);
            SyncAuthenticityFeature(item, effectiveQuality);
            SyncContrabandVisibility(item, effectiveQuality);
            if (def.Id == RelicItemIds.IceBioFilter)
            {
                RelicBioFilterHelper.SyncDurabilityForQuality(item, effectiveQuality, resetToMax: false);
            }
            item.SyncModifiedState();
        }

        /// <summary>
        /// 为上门出售的遗物贴上以次充好的假品质标签（供黑市/不诚实贩子使用）。
        /// 柜台未揭穿期间暂时隐藏违禁品红标，避免在鉴定前直接剧透仿制品。
        /// </summary>
        public static void ApplyDeceptiveLabel(GameItem item, RelicQuality fakeDisplayQuality)
        {
            if (item == null || !RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition def))
            {
                return;
            }

            RelicQuality realQuality = GetQuality(item);
            if (IsTopTier(def) && realQuality != RelicQuality.Counterfeit)
            {
                return;
            }

            ItemCondition realCond = GetQualityCondition(realQuality);
            ItemCondition fakeCond = GetQualityCondition(fakeDisplayQuality);

            ItemFeature feature = item.FindItemFeatureByID(RelicItemIds.TagQuality);
            if (feature == null)
            {
                feature = new ItemFeature(RelicItemIds.TagQuality);
                feature.identifier = RelicItemIds.TagQuality;
                feature.category = QualityFeatureCategory;
                item.AddItemFeature(feature);
            }

            feature.isDisabled = false;
            feature.SetPublicDisplay(GetQualityDisplay(fakeDisplayQuality));
            feature.SetActualDisplay(GetQualityDisplay(realQuality));
            // 柜台未鉴定前不可标记为已发现，否则原版 LabelerHelper.HandleLine 会把 [标签] 染红直接剧透假货
            feature.SetFeatureDiscovered(realQuality == fakeDisplayQuality);
            feature.useCondition = true;
            feature.fakeCondition = fakeCond;
            feature.realCondition = realCond;
            feature.isFeatureMatch = realQuality == fakeDisplayQuality;
            feature.SetExposed(false);
            feature.SetPreExposedValueMod(fakeCond.modValue);
            feature.SetValueModifier(realCond.modValue);

            SyncContrabandVisibility(item, realQuality);
            item.SyncModifiedState();
        }

        /// <summary>
        /// 判断该遗物当前是否存在未揭穿的伪造品质标签。
        /// </summary>
        public static bool IsUnexposedDeceptiveLabel(GameItem item)
        {
            if (item == null || !IsRelic(item))
            {
                return false;
            }
            ItemFeature feature = item.FindItemFeatureByID(RelicItemIds.TagQuality);
            if (feature == null || feature.isDisabled)
            {
                return false;
            }
            return !feature.IsExposed() && !feature.IsFeatureMatch();
        }

        /// <summary>
        /// 校准玩家已拥有遗物的品质标签，使其与真实品质一致。
        /// </summary>
        public static void MatchQualityLabelToReal(GameItem item)
        {
            if (item == null || !RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition def))
            {
                return;
            }

            RelicQuality realQuality = GetQuality(item);
            ItemFeature feature = item.FindItemFeatureByID(RelicItemIds.TagQuality);
            if (feature != null)
            {
                ItemCondition realCond = GetQualityCondition(realQuality);
                string realText = GetQualityDisplay(realQuality);
                feature.fakeCondition = realCond;
                feature.realCondition = realCond;
                feature.SetPublicDisplay(realText);
                feature.SetActualDisplay(realText);
                feature.isFeatureMatch = true;
                feature.SetPreExposedValueMod(realCond.modValue);
                feature.SetValueModifier(realCond.modValue);
                feature.ExposeFeature(lowkey: true);
            }

            SyncContrabandTag(item, realQuality);
            item.SyncModifiedState();
        }

        public static void SyncContrabandVisibility(GameItem item, RelicQuality quality)
        {
            if (item == null)
            {
                return;
            }
            if (!GeneralHelper.IsItemOwned(item) && IsUnexposedDeceptiveLabel(item))
            {
                ContrabandHelper.RemoveContrabandStatus(item);
                return;
            }
            SyncContrabandTag(item, quality);
        }

        private static void SyncQualityFeature(GameItem item, RelicDefinition def, RelicQuality quality)
        {
            ItemFeature feature = item.FindItemFeatureByID(RelicItemIds.TagQuality);
            if (IsTopTier(def) && quality != RelicQuality.Counterfeit)
            {
                if (feature != null)
                {
                    feature.isDisabled = true;
                }
                return;
            }

            string qualityText = GetQualityDisplay(quality);
            ItemCondition cond = GetQualityCondition(quality);

            if (feature == null)
            {
                feature = new ItemFeature(RelicItemIds.TagQuality);
                feature.identifier = RelicItemIds.TagQuality;
                feature.category = "CATEGORY_RELIC_QUALITY";
                item.AddItemFeature(feature);
            }

            feature.isDisabled = false;
            feature.SetPublicDisplay(qualityText);
            feature.SetActualDisplay(qualityText);
            feature.SetFeatureDiscovered(true);
            feature.isFeatureMatch = true;
            feature.useCondition = true;
            feature.fakeCondition = cond;
            feature.realCondition = cond;
            feature.SetPreExposedValueMod(cond.modValue);
            feature.SetValueModifier(cond.modValue);
        }

        private static void SyncAuthenticityFeature(GameItem item, RelicQuality quality)
        {
            const string AuthFeatureId = "relic_authenticity";

            ItemFeature auth = item.FindItemFeatureByID(AuthFeatureId);
            if (auth != null)
            {
                auth.isDisabled = true;
            }
        }

        public static string GetQualityDisplay(RelicQuality quality)
        {
            switch (quality)
            {
                case RelicQuality.Damaged: return LocUtil.Get("tt_relic_quality_damaged");
                case RelicQuality.Counterfeit: return LocUtil.Get("tt_relic_quality_counterfeit");
                case RelicQuality.Normal: return LocUtil.Get("tt_relic_quality_normal");
                default: return LocUtil.Get("tt_relic_quality_perfect");
            }
        }

        private static string GetQualityConditionDisplay(RelicQuality quality)
        {
            switch (quality)
            {
                case RelicQuality.Damaged: return LocUtil.Get("labeler_relic_quality_damaged");
                case RelicQuality.Counterfeit: return LocUtil.Get("labeler_relic_quality_counterfeit");
                case RelicQuality.Normal: return LocUtil.Get("labeler_relic_quality_normal");
                default: return LocUtil.Get("labeler_relic_quality_perfect");
            }
        }

        private static ItemCondition GetQualityCondition(RelicQuality quality)
        {
            int modVal = RelicBalance.GetQualityMultiplierPercent(quality) - 100;
            string id;
            switch (quality)
            {
                case RelicQuality.Damaged:
                    id = "relic_quality_damaged";
                    break;
                case RelicQuality.Counterfeit:
                    id = "relic_quality_counterfeit";
                    break;
                case RelicQuality.Normal:
                    id = "relic_quality_normal";
                    break;
                default:
                    id = "relic_quality_perfect";
                    break;
            }

            return new ItemCondition
            {
                category = QualityFeatureCategory,
                identifier = id,
                display = GetQualityConditionDisplay(quality),
                modValue = modVal,
            };
        }

        public static void SetQuality(GameItem item, RelicQuality quality)
        {
            if (item == null || !RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition def))
            {
                return;
            }
            ApplyState(item, def, quality, GetAgingNights(item));
        }

        public static bool CanAgeFurther(GameItem item, int maxNights = MaxAgingNights)
        {
            if (item == null || !IsRelic(item) || item.IsTag(RelicItemIds.TagUseCharges))
            {
                return false;
            }
            if (maxNights <= 0)
            {
                return true;
            }
            return GetAgingNights(item) < maxNights;
        }

        public static void AddAgingNight(GameItem item, int nights = 1, int ratePct = 3, long minPerNight = 5L, int maxNights = MaxAgingNights)
        {
            if (item == null || nights <= 0 || item.IsTag(RelicItemIds.TagUseCharges) || !RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition def))
            {
                return;
            }
            int currentNights = GetAgingNights(item);
            int nextNights = maxNights <= 0 ? currentNights + nights : Math.Min(maxNights, currentNights + nights);
            int addedNights = nextNights - currentNights;
            if (addedNights <= 0)
            {
                return;
            }
            long currentVal = Math.Max((long)currentNights * GetAgingValuePerNight(def), item.lateUnitValue);
            long addedVal = (long)addedNights * GetAgingValuePerNight(def, ratePct, minPerNight);
            long totalVal = currentVal + addedVal;
            item.ModifyTag(TagAgingValue, t => t.Enable().SetInt((int)Math.Min(int.MaxValue, totalVal)), skipValidate: true);
            ApplyState(item, def, GetQuality(item), nextNights);
        }

        /// <summary>
        /// 读档后同步旧存档遗物的基础价值与品质词条（保留玩家已贴的伪造标签）。
        /// </summary>
        public static void NormalizeSavedRelic(GameItem item)
        {
            if (item == null || !RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition def))
            {
                return;
            }

            RelicQuality quality = GetQuality(item);
            RelicQuality effectiveQuality = IsTopTier(def) && quality != RelicQuality.Counterfeit
                ? RelicQuality.Normal
                : quality;

            item.EnableTag(RelicItemIds.TagRelic);
            item.EnableTag(def.Category == RelicCategory.TechIce
                ? RelicItemIds.TagIceCategory
                : RelicItemIds.TagEarthCategory);

            item.unitValue = def.BaseValue;
            if (item.IsTag(RelicItemIds.TagUseCharges))
            {
                int maxCharges = RelicConsumableTargetHelper.GetMaxChargesForQuality(item, effectiveQuality);
                int remaining = Math.Max(0, Math.Min(maxCharges, item.ReadTagInt(RelicItemIds.TagUseCharges)));
                if (effectiveQuality == RelicQuality.Damaged && remaining >= maxCharges && maxCharges > 1)
                {
                    remaining = Math.Max(1, maxCharges - 1);
                    item.ModifyTag(RelicItemIds.TagUseCharges, t => t.Enable().SetInt(remaining), skipValidate: true);
                }
                item.unitValue = RelicConsumableTargetHelper.ComputeValueForCharges(def, remaining, maxCharges);
            }
            int clampedNights = item.IsTag(RelicItemIds.TagUseCharges)
                ? 0
                : Math.Max(0, GetAgingNights(item));
            item.ModifyTag(RelicItemIds.TagAgingNights, t => t.Enable().SetInt(clampedNights), skipValidate: true);
            long baseAgingVal = (long)clampedNights * GetAgingValuePerNight(def);
            long savedAgingVal = clampedNights > 0 && item.IsTag(TagAgingValue) ? Math.Max(0L, item.ReadTagInt(TagAgingValue)) : 0L;
            item.lateUnitValue = Math.Max(baseAgingVal, savedAgingVal);

            ItemFeature feature = item.FindItemFeatureByID(RelicItemIds.TagQuality);
            if (feature != null && !(IsTopTier(def) && quality != RelicQuality.Counterfeit))
            {
                ItemCondition realCond = GetQualityCondition(effectiveQuality);
                feature.realCondition = realCond;
                if (feature.fakeCondition == null || feature.fakeCondition.identifier == realCond.identifier)
                {
                    feature.fakeCondition = realCond;
                }
                else
                {
                    feature.fakeCondition.modValue = GetModValueFromIdentifier(feature.fakeCondition.identifier);
                }
                feature.SetPreExposedValueMod(feature.fakeCondition.modValue);
                feature.SetValueModifier(realCond.modValue);
            }

            SyncAuthenticityFeature(item, effectiveQuality);
            SyncContrabandVisibility(item, effectiveQuality);
            item.SyncModifiedState();
        }

        private static void SyncContrabandTag(GameItem item, RelicQuality quality)
        {
            ContrabandHelper.RemoveContrabandStatus(item);
        }

        private static int GetModValueFromIdentifier(string id)
        {
            switch (id)
            {
                case "relic_quality_damaged": return RelicBalance.GetQualityMultiplierPercent(RelicQuality.Damaged) - 100;
                case "relic_quality_counterfeit": return RelicBalance.GetQualityMultiplierPercent(RelicQuality.Counterfeit) - 100;
                case "relic_quality_perfect": return RelicBalance.GetQualityMultiplierPercent(RelicQuality.Perfect) - 100;
                default: return 0;
            }
        }
    }
}
