using System;
using System.Collections.Generic;
using RelicArchive.Items;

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

        public static int GetDamageChancePercent(int machineLevel)
        {
            switch (machineLevel)
            {
                case 0: return 25;
                case 1: return 15;
                case 2: return 5;
                default: return 0;
            }
        }

        public static bool IsEmptyBlock(SealedGrade grade, int machineLevel = 0, bool leylineResonant = false, bool quantumScan = false)
        {
            if (leylineResonant || quantumScan || machineLevel >= 3)
            {
                return false;
            }

            int emptyPct;
            switch (grade)
            {
                case SealedGrade.Grade1: emptyPct = 60; break;
                case SealedGrade.Grade2: emptyPct = 45; break;
                case SealedGrade.Grade3: emptyPct = 25; break;
                default: emptyPct = 10; break;
            }
            return Rng.Next(100) < emptyPct;
        }

        public static RelicTier RollTier(SealedGrade grade, bool leylineResonant = false)
        {
            int roll = Rng.Next(1000);
            if (leylineResonant)
            {
                switch (grade)
                {
                    case SealedGrade.Grade1:
                        if (roll < 500) return RelicTier.Low;
                        if (roll < 900) return RelicTier.Mid;
                        return RelicTier.High;

                    case SealedGrade.Grade2:
                        if (roll < 250) return RelicTier.Low;
                        if (roll < 700) return RelicTier.Mid;
                        if (roll < 950) return RelicTier.High;
                        return RelicTier.Top;

                    case SealedGrade.Grade3:
                        if (roll < 50) return RelicTier.Low;
                        if (roll < 350) return RelicTier.Mid;
                        if (roll < 850) return RelicTier.High;
                        return RelicTier.Top;

                    default:
                        if (roll < 50) return RelicTier.Mid;
                        if (roll < 700) return RelicTier.High;
                        return RelicTier.Top;
                }
            }

            switch (grade)
            {
                case SealedGrade.Grade1:
                    return RelicTier.Low;

                case SealedGrade.Grade2:
                    return roll < 700 ? RelicTier.Low : RelicTier.Mid;

                case SealedGrade.Grade3:
                    if (roll < 200) return RelicTier.Low;
                    if (roll < 750) return RelicTier.Mid;
                    if (roll < 975) return RelicTier.High;
                    return RelicTier.Top;

                default:
                    if (roll < 200) return RelicTier.Mid;
                    if (roll < 920) return RelicTier.High;
                    return RelicTier.Top;
            }
        }

        public static RelicDefinition RollRelicDefinition(RelicCategory category, RelicTier tier)
        {
            List<RelicDefinition> pool = new List<RelicDefinition>();
            foreach (RelicDefinition def in RelicCatalog.Relics)
            {
                if (def.Category != category || def.Tier != tier)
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

            return pool[Rng.Next(pool.Count)];
        }

        public static RelicQuality RollNormalQuality(bool quantumScan = false)
        {
            int roll = Rng.Next(100);
            int damagedCap = quantumScan ? 40 : 50;
            if (roll < damagedCap) return RelicQuality.Damaged;
            if (roll < 90) return RelicQuality.Normal;
            return RelicQuality.Perfect;
        }

        public static bool ResolveCut(
            SealedBlockDefinition blockDef,
            int machineLevel,
            out RelicDefinition relicDef,
            out RelicQuality finalQuality,
            out bool wasDamaged,
            bool leylineResonant = false,
            bool quantumScan = false)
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
