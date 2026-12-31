using System;
using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Story
{
    /// <summary>
    /// 阶段 8 持久化状态：收藏家委托进度、研究家任务进度、集水器与九头蛇过滤器解锁状态。
    /// </summary>
    internal static class RelicQuestState
    {
        public const string RestorationUnlockUpgradeId = "relic_unlock_restoration";

        private const string CollectorStageKey = "collector_stage";
        private const string CollectorTargetKey = "collector_target_id";
        private const string CollectorAssignedStageKey = "collector_assigned_stage";
        private const string CollectorAssignedDayKey = "collector_assigned_day";
        private const string ResearcherStageKey = "researcher_stage";
        private const string ResearcherTargetKey = "researcher_target_id";
        private const string ResearcherAssignedStageKey = "researcher_assigned_stage";
        private const string ResearcherAssignedDayKey = "researcher_assigned_day";
        private const string MoistureUnlockedKey = "tech_moisture_unlocked";
        private const string HydroreedUnlockedKey = "tech_hydroreed_unlocked";
        private const string ResearcherSoldTopChipsKey = "researcher_sold_top_chips_once";
        private const string ResearcherGiftedEncyclopediaKey = "researcher_gifted_encyclopedia";
        private const string FabricatorUnlockedKey = "fabricator_unlocked";
        private const string BatteryPackerUnlockedKey = "battery_packer_unlocked";
        private const string ResearcherSoldBlueprintKey = "researcher_sold_blueprint";
        private const string ResearcherSoldBatteryJuiceKey = "researcher_sold_battery_juice";
        private const string ResearcherPackerReadyKey = "researcher_packer_ready";
        private const string LeylineInfuserUnlockedKey = "leyline_infuser_unlocked";

        public static int GetCollectorStage() => Math.Clamp(RelicSaveData.GetInt(CollectorStageKey, 0), 0, 3);
        public static void SetCollectorStage(int stage) => RelicSaveData.SetInt(CollectorStageKey, Math.Clamp(stage, 0, 3));
        public static int GetCollectorAssignedStage() => RelicSaveData.GetInt(CollectorAssignedStageKey, -1);
        public static int GetCollectorAssignedDay() => RelicSaveData.GetInt(CollectorAssignedDayKey, -1);
        public static void MarkCollectorAssigned(int stage, int day)
        {
            RelicSaveData.SetInt(CollectorAssignedStageKey, Math.Clamp(stage, 0, 3));
            RelicSaveData.SetInt(CollectorAssignedDayKey, day);
        }

        public static int GetResearcherStage() => Math.Clamp(RelicSaveData.GetInt(ResearcherStageKey, 0), 0, 3);
        public static void SetResearcherStage(int stage) => RelicSaveData.SetInt(ResearcherStageKey, Math.Clamp(stage, 0, 3));
        public static int GetResearcherAssignedStage() => RelicSaveData.GetInt(ResearcherAssignedStageKey, -1);
        public static int GetResearcherAssignedDay() => RelicSaveData.GetInt(ResearcherAssignedDayKey, -1);
        public static void MarkResearcherAssigned(int stage, int day)
        {
            RelicSaveData.SetInt(ResearcherAssignedStageKey, Math.Clamp(stage, 0, 3));
            RelicSaveData.SetInt(ResearcherAssignedDayKey, day);
        }

        public static bool IsMoistureLimitUnlocked() => RelicSaveData.GetBool(MoistureUnlockedKey, false);
        public static void UnlockMoistureLimit() => RelicSaveData.SetBool(MoistureUnlockedKey, true);

        public static bool IsHydroreedChipUnlocked() => RelicSaveData.GetBool(HydroreedUnlockedKey, false);
        public static void UnlockHydroreedChip() => RelicSaveData.SetBool(HydroreedUnlockedKey, true);

        public static bool HasResearcherSoldTopChipsOnce() => RelicSaveData.GetBool(ResearcherSoldTopChipsKey, false);
        public static void MarkResearcherSoldTopChipsOnce() => RelicSaveData.SetBool(ResearcherSoldTopChipsKey, true);

        public static bool HasResearcherGiftedEncyclopedia() => RelicSaveData.GetBool(ResearcherGiftedEncyclopediaKey, false);
        public static void MarkResearcherGiftedEncyclopedia() => RelicSaveData.SetBool(ResearcherGiftedEncyclopediaKey, true);

        public static bool IsRestorationUnlocked()
        {
            return PlayerStore.Instance != null && ModHelper.IsNetworkUpgradeUnlocked(RestorationUnlockUpgradeId);
        }

        public static bool IsFabricatorUnlocked() => RelicSaveData.GetBool(FabricatorUnlockedKey, false);
        public static void UnlockFabricator() => RelicSaveData.SetBool(FabricatorUnlockedKey, true);

        public static bool IsBatteryPackerUnlocked() => RelicSaveData.GetBool(BatteryPackerUnlockedKey, false);
        public static void UnlockBatteryPacker() => RelicSaveData.SetBool(BatteryPackerUnlockedKey, true);

        public static bool HasResearcherSoldBlueprint() => RelicSaveData.GetBool(ResearcherSoldBlueprintKey, false);
        public static void MarkResearcherSoldBlueprint() => RelicSaveData.SetBool(ResearcherSoldBlueprintKey, true);

        public static bool HasResearcherSoldBatteryJuice() => RelicSaveData.GetBool(ResearcherSoldBatteryJuiceKey, false);
        public static void MarkResearcherSoldBatteryJuice() => RelicSaveData.SetBool(ResearcherSoldBatteryJuiceKey, true);

        public static bool IsResearcherPackerReady() => RelicSaveData.GetBool(ResearcherPackerReadyKey, false);
        public static void MarkResearcherPackerReady() => RelicSaveData.SetBool(ResearcherPackerReadyKey, true);

        public static bool IsLeylineInfuserUnlocked() => RelicSaveData.GetBool(LeylineInfuserUnlockedKey, false);
        public static void UnlockLeylineInfuser() => RelicSaveData.SetBool(LeylineInfuserUnlockedKey, true);

        public static string GetOrRollCollectorTarget()
        {
            string current = RelicSaveData.GetString(CollectorTargetKey, string.Empty);
            if (!string.IsNullOrEmpty(current) &&
                RelicCatalog.TryGetRelic(current, out RelicDefinition def) &&
                !def.BrokerExclusive &&
                def.Category != RelicCategory.TechIce)
            {
                return current;
            }
            return RollNewCollectorTarget();
        }

        public static bool IsEligibleCommissionTarget(RelicDefinition def)
        {
            if (def == null || def.BrokerExclusive)
            {
                return false;
            }
            if (def.Role == RelicRole.Consumable)
            {
                return false;
            }
            if (!def.AllowFabrication)
            {
                return false;
            }
            if (def.Id == RelicItemIds.IceBatteryBlueprint
                || def.Id == RelicItemIds.EarthInfusionConduit
                || def.Id == RelicItemIds.IceHighEnergyCore
                || def.Id == RelicItemIds.EarthEternalFire)
            {
                return false;
            }
            return true;
        }

        public static string RollNewCollectorTarget()
        {
            int stage = GetCollectorStage();
            var pool = new List<RelicDefinition>();
            foreach (RelicDefinition def in RelicCatalog.Relics)
            {
                if (!IsEligibleCommissionTarget(def) || def.Category == RelicCategory.TechIce)
                {
                    continue;
                }
                if (stage == 0 && def.Tier == RelicTier.Low)
                {
                    pool.Add(def);
                }
                else if (stage == 1 && (def.Tier == RelicTier.Mid || def.Tier == RelicTier.High))
                {
                    pool.Add(def);
                }
                else if (stage >= 2 && def.Tier == RelicTier.Top)
                {
                    pool.Add(def);
                }
            }

            RelicDefinition picked = pool.Count > 0
                ? pool[UnityEngine.Random.Range(0, pool.Count)]
                : RelicCatalog.Relics[0];
            RelicSaveData.SetString(CollectorTargetKey, picked.Id);
            return picked.Id;
        }

        public static string GetOrRollResearcherTarget()
        {
            string current = RelicSaveData.GetString(ResearcherTargetKey, string.Empty);
            if (!string.IsNullOrEmpty(current) &&
                RelicCatalog.TryGetRelic(current, out RelicDefinition def) &&
                !def.BrokerExclusive &&
                def.Category == RelicCategory.TechIce)
            {
                return current;
            }
            return RollNewResearcherTarget();
        }

        public static string RollNewResearcherTarget()
        {
            int stage = GetResearcherStage();
            var pool = new List<RelicDefinition>();
            foreach (RelicDefinition def in RelicCatalog.Relics)
            {
                if (!IsEligibleCommissionTarget(def) || def.Category != RelicCategory.TechIce)
                {
                    continue;
                }
                if (stage == 0 && def.Tier == RelicTier.Low)
                {
                    pool.Add(def);
                }
                else if (stage == 1 && (def.Tier == RelicTier.Mid || def.Tier == RelicTier.High))
                {
                    pool.Add(def);
                }
                else if (stage >= 2 && (def.Tier == RelicTier.High || def.Tier == RelicTier.Top))
                {
                    pool.Add(def);
                }
            }

            RelicDefinition picked = pool.Count > 0
                ? pool[UnityEngine.Random.Range(0, pool.Count)]
                : RelicCatalog.Relics[0];
            RelicSaveData.SetString(ResearcherTargetKey, picked.Id);
            return picked.Id;
        }

        public static GameItem FindAuthenticOwnedRelic(string targetId)
        {
            if (string.IsNullOrEmpty(targetId) || EmporiumEntry.Instance == null)
            {
                return null;
            }

            var allItems = EmporiumEntry.Instance.GetAllOwnedItems();
            if (allItems != null)
            {
                foreach (GameItem item in allItems)
                {
                    if (item != null && item.identifier == targetId && RelicStateHelper.IsAuthentic(item) && RelicConsumableTargetHelper.IsFullChargesIfConsumable(item))
                    {
                        return item;
                    }
                }
            }

            return null;
        }

        public static long ComputeCommissionReward(GameItem relic)
        {
            if (relic == null)
            {
                return 0;
            }

            // 按真实品质与真实做旧计算委托奖金，防止对残缺真品贴假标签套利
            if (RelicCatalog.TryGetRelic(relic.identifier, out RelicDefinition def))
            {
                RelicQuality trueQuality = RelicStateHelper.GetQuality(relic);
                int mult = RelicStateHelper.IsTopTier(def) && trueQuality != RelicQuality.Counterfeit
                    ? 100
                    : RelicBalance.GetQualityMultiplierPercent(trueQuality);
                long baseVal = relic.unitValue > 0 ? relic.unitValue : def.BaseValue;
                long trueValue = (long)Math.Round(baseVal * (mult / 100.0), MidpointRounding.AwayFromZero) + relic.lateUnitValue;
                return (long)Math.Round(trueValue * (RelicBalance.CommissionRewardPercent / 100.0), MidpointRounding.AwayFromZero);
            }

            long normalValue = relic.GetCurrentValue(
                useRetailMarkup: false,
                withChild: true,
                includeEvents: true,
                forceMarkup: false,
                0L);
            return (long)Math.Round(normalValue * (RelicBalance.CommissionRewardPercent / 100.0), MidpointRounding.AwayFromZero);
        }

        public static void GiveNoteToPlayer(string title, string body)
        {
            GameItem note = DirectoryMaster.Item("postit");
            if (note == null)
            {
                return;
            }
            note.name = title;
            note.flavorText = body;
            note.SetGameItemType("DOCUMENT");
            note.EnableTag("IMPORTANT_TAG");
            note.unitValue = 0;
            GraphUtils.EmporiumTryAdd(note);
        }
    }
}
