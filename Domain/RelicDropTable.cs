using System;
using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Items;
using RelicArchive.Story;

namespace RelicArchive.Domain
{
    /// <summary>
    /// 封存物品开封概率与切开机结算引擎（严格对应 MOD_PLAN 第五、六、七章）：
    /// 1. 先判定是否为空块；
    /// 2. 非空块按档次概率抽取低/中/高/顶级；
    /// 3. 在对应类别+档次的遗物池中均匀抽取 1 种遗物；
    /// 4. 先抽取正常品质（50% 残缺 / 40% 普通 / 10% 完美），再按切开机等级判定损坏，损坏后强制为残缺。
    /// </summary>
    public static class RelicDropTable
    {
        private static readonly Random Rng = new Random();
        private static readonly Dictionary<string, Func<IEnumerable<string>>> QuestNeedProviders =
            new Dictionary<string, Func<IEnumerable<string>>>(StringComparer.Ordinal);

        public static void RegisterQuestNeedProvider(string key, Func<IEnumerable<string>> provider)
        {
            if (string.IsNullOrEmpty(key) || provider == null)
            {
                return;
            }
            QuestNeedProviders[key] = provider;
        }

        public static void UnregisterQuestNeedProvider(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }
            QuestNeedProviders.Remove(key);
        }

        private static HashSet<string> CollectActiveQuestNeeds()
        {
            var needed = new HashSet<string>(StringComparer.Ordinal);
            foreach (Func<IEnumerable<string>> provider in QuestNeedProviders.Values)
            {
                IEnumerable<string> ids = provider?.Invoke();
                if (ids == null)
                {
                    continue;
                }
                foreach (string id in ids)
                {
                    if (!string.IsNullOrEmpty(id) && RelicQuestState.FindAuthenticOwnedRelic(id) == null)
                    {
                        needed.Add(id);
                    }
                }
            }
            return needed;
        }

        public static int GetDamageChancePercent(int machineLevel)
        {
            int pct;
            switch (machineLevel)
            {
                case 0: pct = 15; break;
                case 1: pct = 8; break;
                case 2: pct = 3; break;
                default: pct = 0; break;
            }

            if (RelicScenarioModule.HasSteadyHandsPerk())
            {
                pct -= 5;
            }
            if (RelicScenarioModule.HasClumsyCutterPerk())
            {
                pct += 10;
            }

            return Math.Max(0, Math.Min(100, pct));
        }

        public static int GetEmptyChancePercent(SealedGrade grade, int machineLevel = 0, bool leylineResonant = false, bool quantumScan = false)
        {
            if (leylineResonant || quantumScan)
            {
                return 0;
            }

            int emptyPct;
            if (machineLevel >= 3)
            {
                switch (grade)
                {
                    case SealedGrade.Grade1: emptyPct = 7; break;
                    case SealedGrade.Grade2: emptyPct = 5; break;
                    case SealedGrade.Grade3: emptyPct = 2; break;
                    default: emptyPct = 0; break;
                }
            }
            else
            {
                switch (grade)
                {
                    case SealedGrade.Grade1: emptyPct = 15; break;
                    case SealedGrade.Grade2: emptyPct = 10; break;
                    case SealedGrade.Grade3: emptyPct = 5; break;
                    default: emptyPct = 0; break;
                }
            }

            if (emptyPct > 0 && RelicScenarioModule.HasAncientFavoredPerk())
            {
                emptyPct /= 2;
            }

            return emptyPct;
        }

        public static bool IsEmptyBlock(SealedGrade grade, int machineLevel = 0, bool leylineResonant = false, bool quantumScan = false)
        {
            int emptyPct = GetEmptyChancePercent(grade, machineLevel, leylineResonant, quantumScan);
            return emptyPct > 0 && Rng.Next(100) < emptyPct;
        }

        public static void GetTierProbabilities(
            SealedGrade grade,
            bool leylineResonant,
            out int lowPct,
            out int midPct,
            out int highPct,
            out int topPct)
        {
            lowPct = 0;
            midPct = 0;
            highPct = 0;
            topPct = 0;

            if (leylineResonant)
            {
                switch (grade)
                {
                    case SealedGrade.Grade1:
                        lowPct = 60; midPct = 40; break;
                    case SealedGrade.Grade2:
                        lowPct = 30; midPct = 50; highPct = 20; break;
                    case SealedGrade.Grade3:
                        lowPct = 10; midPct = 35; highPct = 47; topPct = 8; break;
                    default:
                        midPct = 5; highPct = 60; topPct = 35; break;
                }
            }
            else
            {
                switch (grade)
                {
                    case SealedGrade.Grade1:
                        lowPct = 85; midPct = 15; break;
                    case SealedGrade.Grade2:
                        lowPct = 58; midPct = 37; highPct = 5; break;
                    case SealedGrade.Grade3:
                        lowPct = 15; midPct = 55; highPct = 26; topPct = 4; break;
                    default:
                        midPct = 10; highPct = 80; topPct = 10; break;
                }
            }

            // 「古代眷顾者」特性：小幅抬高高一档遗物产出概率（与实际 RollTier 同源）
            if (RelicScenarioModule.HasAncientFavoredPerk())
            {
                switch (grade)
                {
                    case SealedGrade.Grade1:
                        lowPct -= 10; midPct += 10; break;
                    case SealedGrade.Grade2:
                        lowPct -= 10; midPct += 5; highPct += 5; break;
                    case SealedGrade.Grade3:
                        lowPct -= 5; highPct += 3; topPct += 2; break;
                    default:
                        midPct -= 5; topPct += 5; break;
                }
            }
        }

        public static RelicTier RollTier(SealedGrade grade, bool leylineResonant = false)
        {
            GetTierProbabilities(grade, leylineResonant, out int lowPct, out int midPct, out int highPct, out _);
            int roll = Rng.Next(100);
            if (roll < lowPct) return RelicTier.Low;
            if (roll < lowPct + midPct) return RelicTier.Mid;
            if (roll < lowPct + midPct + highPct) return RelicTier.High;
            return RelicTier.Top;
        }

        public static RelicDefinition RollRelicDefinition(RelicCategory category, RelicTier tier)
        {
            List<RelicDefinition> pool = new List<RelicDefinition>();
            foreach (RelicDefinition def in RelicCatalog.Relics)
            {
                if (def.BrokerExclusive || def.Category != category || def.Tier != tier)
                {
                    continue;
                }
                if (tier == RelicTier.Top && RelicArchive.Core.RelicAuraManager.HasExistingTopRelic(def.Id))
                {
                    continue;
                }
                pool.Add(def);
            }

            if (pool.Count == 0 && tier == RelicTier.Top)
            {
                return RollRelicDefinition(category, RelicTier.High);
            }

            if (pool.Count == 0)
            {
                return null;
            }

            HashSet<string> questNeeds = CollectActiveQuestNeeds();
            if (questNeeds.Count > 0)
            {
                var questPool = new List<RelicDefinition>();
                var normalPool = new List<RelicDefinition>();
                double questWeightSum = 0;
                double normalWeightSum = 0;

                for (int i = 0; i < pool.Count; i++)
                {
                    RelicDefinition def = pool[i];
                    int w = Math.Max(1, def.DropWeight);
                    if (questNeeds.Contains(def.Id))
                    {
                        questPool.Add(def);
                        questWeightSum += w;
                    }
                    else
                    {
                        normalPool.Add(def);
                        normalWeightSum += w;
                    }
                }

                if (questPool.Count > 0 && normalPool.Count > 0)
                {
                    GetQuestBoostParams(questPool, out double boostMult, out double capShare);
                    double boostedShare = (questWeightSum * boostMult) / (questWeightSum * boostMult + normalWeightSum);
                    double nativeShare = questWeightSum / (questWeightSum + normalWeightSum);
                    double finalQuestShare = Math.Min(Math.Max(capShare, nativeShare), boostedShare);
                    return Rng.NextDouble() < finalQuestShare
                        ? PickWeighted(questPool)
                        : PickWeighted(normalPool);
                }
            }

            return PickWeighted(pool);
        }

        private static void GetQuestBoostParams(List<RelicDefinition> questPool, out double boostMult, out double capShare)
        {
            int maxWaitDays = GetMaxActiveQuestWaitDays(questPool);
            if (maxWaitDays >= 14)
            {
                boostMult = 5.0;
                capShare = 0.65;
            }
            else if (maxWaitDays >= 7)
            {
                boostMult = 3.0;
                capShare = 0.50;
            }
            else
            {
                boostMult = 1.8;
                capShare = 0.30;
            }
        }

        private static int GetMaxActiveQuestWaitDays(List<RelicDefinition> questPool)
        {
            if (questPool == null || questPool.Count == 0 || StoreStation.Instance == null)
            {
                return 0;
            }

            int day = StoreStation.Instance.dayCounter;
            int maxWait = 0;

            int rDay = RelicQuestState.GetResearcherAssignedDay();
            if (rDay >= 0 && RelicQuestState.GetResearcherStage() < 3)
            {
                string rId = RelicQuestState.GetOrRollResearcherTarget();
                for (int i = 0; i < questPool.Count; i++)
                {
                    if (questPool[i].Id == rId)
                    {
                        maxWait = Math.Max(maxWait, Math.Max(0, day - rDay));
                        break;
                    }
                }
            }

            int cDay = RelicQuestState.GetCollectorAssignedDay();
            if (cDay >= 0 && RelicQuestState.GetCollectorStage() < 3)
            {
                string cId = RelicQuestState.GetOrRollCollectorTarget();
                for (int i = 0; i < questPool.Count; i++)
                {
                    if (questPool[i].Id == cId)
                    {
                        maxWait = Math.Max(maxWait, Math.Max(0, day - cDay));
                        break;
                    }
                }
            }

            return maxWait;
        }

        private static RelicDefinition PickWeighted(List<RelicDefinition> candidates)
        {
            if (candidates == null || candidates.Count == 0)
            {
                return null;
            }

            int totalWeight = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                totalWeight += Math.Max(1, candidates[i].DropWeight);
            }

            int roll = Rng.Next(totalWeight);
            int acc = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                acc += Math.Max(1, candidates[i].DropWeight);
                if (roll < acc)
                {
                    return candidates[i];
                }
            }

            return candidates[candidates.Count - 1];
        }

        public static void GetQualityProbabilities(bool quantumScan, out int damagedPct, out int normalPct, out int perfectPct, int qualityTier = 0)
        {
            damagedPct = quantumScan ? 20 : 30;
            normalPct = 50;
            perfectPct = quantumScan ? 30 : 20;

            if (qualityTier <= 0)
            {
                return;
            }

            RelicBalance.GetCutterQualityBoost(qualityTier, out int rescuePct, out int upgradePct);
            double d = damagedPct;
            double n = normalPct;
            double p = perfectPct;

            double rescued = d * rescuePct / 100.0;
            d -= rescued;
            n += rescued;

            double upgraded = n * upgradePct / 100.0;
            n -= upgraded;
            p += upgraded;

            damagedPct = (int)Math.Round(d, MidpointRounding.AwayFromZero);
            perfectPct = (int)Math.Round(p, MidpointRounding.AwayFromZero);
            normalPct = Math.Max(0, 100 - damagedPct - perfectPct);
        }

        public static RelicQuality RollNormalQuality(bool quantumScan = false)
        {
            GetQualityProbabilities(quantumScan, out int damagedPct, out int normalPct, out _);
            int roll = Rng.Next(100);
            if (roll < damagedPct) return RelicQuality.Damaged;
            if (roll < damagedPct + normalPct) return RelicQuality.Normal;
            return RelicQuality.Perfect;
        }

        public static bool ResolveCut(
            SealedBlockDefinition blockDef,
            int machineLevel,
            out RelicDefinition relicDef,
            out RelicQuality finalQuality,
            out bool wasDamaged,
            bool leylineResonant = false,
            bool quantumScan = false,
            int qualityTier = 0)
        {
            relicDef = null;
            finalQuality = RelicQuality.Normal;
            wasDamaged = false;

            if (blockDef == null || IsEmptyBlock(blockDef.Grade, machineLevel, leylineResonant, quantumScan))
            {
                return false;
            }

            RelicTier tier = RollTier(blockDef.Grade, leylineResonant);
            relicDef = RollRelicDefinition(blockDef.Category, tier);
            if (relicDef == null)
            {
                return false;
            }

            // 顶级遗物取消品质分级：常规切出直接为无品质后缀真品，机器损坏也不会使其变为残缺
            if (relicDef.Tier == RelicTier.Top)
            {
                finalQuality = RelicQuality.Normal;
                wasDamaged = false;
                return true;
            }

            finalQuality = RollNormalQuality(quantumScan);
            RelicBalance.GetCutterQualityBoost(qualityTier, out int rescuePct, out int upgradePct);
            if (leylineResonant)
            {
                if (finalQuality == RelicQuality.Damaged)
                {
                    finalQuality = RelicQuality.Normal;
                }
                if (finalQuality == RelicQuality.Normal && upgradePct > 0 && Rng.Next(100) < upgradePct)
                {
                    finalQuality = RelicQuality.Perfect;
                }
                wasDamaged = false;
                return true;
            }

            if (qualityTier > 0)
            {
                if (finalQuality == RelicQuality.Damaged && rescuePct > 0 && Rng.Next(100) < rescuePct)
                {
                    finalQuality = RelicQuality.Normal;
                }
                if (finalQuality == RelicQuality.Normal && upgradePct > 0 && Rng.Next(100) < upgradePct)
                {
                    finalQuality = RelicQuality.Perfect;
                }
            }

            int damagePct = GetDamageChancePercent(machineLevel);
            if (damagePct > 0 && Rng.Next(100) < damagePct)
            {
                wasDamaged = true;
                finalQuality = RelicQuality.Damaged;
            }

            return true;
        }
    }
}
