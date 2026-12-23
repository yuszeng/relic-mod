using System;
using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;
using RelicArchive.Showcase;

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
        private const string ResearcherStageKey = "researcher_stage";
        private const string ResearcherTargetKey = "researcher_target_id";
        private const string MoistureUnlockedKey = "tech_moisture_unlocked";
        private const string HydroreedUnlockedKey = "tech_hydroreed_unlocked";
        private const string ResearcherSoldTopChipsKey = "researcher_sold_top_chips_once";
        private const string FabricatorUnlockedKey = "fabricator_unlocked";

        public static int GetCollectorStage() => Math.Clamp(RelicSaveData.GetInt(CollectorStageKey, 0), 0, 2);
        public static void SetCollectorStage(int stage) => RelicSaveData.SetInt(CollectorStageKey, Math.Clamp(stage, 0, 2));

        public static int GetResearcherStage() => Math.Clamp(RelicSaveData.GetInt(ResearcherStageKey, 0), 0, 2);
        public static void SetResearcherStage(int stage) => RelicSaveData.SetInt(ResearcherStageKey, Math.Clamp(stage, 0, 2));

        public static bool IsMoistureLimitUnlocked() => RelicSaveData.GetBool(MoistureUnlockedKey, false);
        public static void UnlockMoistureLimit() => RelicSaveData.SetBool(MoistureUnlockedKey, true);

        public static bool IsHydroreedChipUnlocked() => RelicSaveData.GetBool(HydroreedUnlockedKey, false);
        public static void UnlockHydroreedChip() => RelicSaveData.SetBool(HydroreedUnlockedKey, true);

        public static bool HasResearcherSoldTopChipsOnce() => RelicSaveData.GetBool(ResearcherSoldTopChipsKey, false);
        public static void MarkResearcherSoldTopChipsOnce() => RelicSaveData.SetBool(ResearcherSoldTopChipsKey, true);

        public static bool IsRestorationUnlocked()
        {
            return PlayerStore.Instance != null && ModHelper.IsNetworkUpgradeUnlocked(RestorationUnlockUpgradeId);
        }

        public static bool IsFabricatorUnlocked() => RelicSaveData.GetBool(FabricatorUnlockedKey, false);
        public static void UnlockFabricator() => RelicSaveData.SetBool(FabricatorUnlockedKey, true);

        public static string GetOrRollCollectorTarget()
        {
            string current = RelicSaveData.GetString(CollectorTargetKey, string.Empty);
            if (!string.IsNullOrEmpty(current) &&
                RelicCatalog.TryGetRelic(current, out RelicDefinition def) &&
                def.Category != RelicCategory.TechIce)
            {
                return current;
            }
            return RollNewCollectorTarget();
        }

        public static string RollNewCollectorTarget()
        {
            int stage = GetCollectorStage();
            var pool = new List<RelicDefinition>();
            foreach (RelicDefinition def in RelicCatalog.Relics)
            {
                if (def.Category == RelicCategory.TechIce)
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
            if (!string.IsNullOrEmpty(current) && RelicCatalog.TryGetRelic(current, out _))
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
                if (def.Category != RelicCategory.TechIce)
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

            var inventories = new[]
            {
                EmporiumEntry.Instance.backInvinvElement,
                EmporiumEntry.Instance.frontInvinvElement,
                EmporiumEntry.Instance.backInvinvElementCounter,
                EmporiumEntry.Instance.showcaseElement,
            };

            foreach (var inv in inventories)
            {
                if (inv?.childItems == null)
                {
                    continue;
                }
                foreach (GameItem item in inv.childItems)
                {
                    if (item == null)
                    {
                        continue;
                    }
                    if (item.identifier == targetId && RelicStateHelper.IsAuthentic(item))
                    {
                        return item;
                    }

                    GameGridInventory showcaseInner = RelicShowcaseItem.GetInnerGrid(item);
                    if (showcaseInner?.childItems != null)
                    {
                        foreach (GameItem inner in showcaseInner.childItems)
                        {
                            if (inner != null && inner.identifier == targetId && RelicStateHelper.IsAuthentic(inner))
                            {
                                return inner;
                            }
                        }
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
