using System;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Supply
{
    internal enum SupplyChannel
    {
        Scavenger = 0,
        Excavator = 1,
        WildeMiner = 2,
        WildeMinerHeavy = 3,
        WildeMinerAbyss = 4,
    }

    /// <summary>
    /// 封存物供应共享抽取与生成工具：
    /// 统一处理冰块/土块 50/50 抽取、分渠道 1~4 号档次权重及矿工产量分布。
    /// </summary>
    internal static class RelicLootPicker
    {
        private static readonly Random Rng = new Random();

        public static RelicCategory PickCategory()
        {
            return Rng.Next(2) == 0 ? RelicCategory.TechIce : RelicCategory.HistoryEarth;
        }

        public static SealedGrade PickGrade(SupplyChannel channel = SupplyChannel.Scavenger)
        {
            int roll = Rng.Next(100);
            switch (channel)
            {
                case SupplyChannel.WildeMinerAbyss:
                    // 深渊特遣编队：0% / 5% / 30% / 65%（绝对 4 阶顶配渠道）
                    if (roll < 5) return SealedGrade.Grade2;
                    if (roll < 35) return SealedGrade.Grade3;
                    return SealedGrade.Grade4;

                case SupplyChannel.WildeMinerHeavy:
                    // 重装运载编队：10% / 30% / 38% / 22%（保留 1 阶便于刷低中阶材料与补图鉴）
                    if (roll < 10) return SealedGrade.Grade1;
                    if (roll < 40) return SealedGrade.Grade2;
                    if (roll < 78) return SealedGrade.Grade3;
                    return SealedGrade.Grade4;

                case SupplyChannel.WildeMiner:
                    // 普通遗迹勘探队（8842）：15% / 30% / 33% / 22%
                    if (roll < 15) return SealedGrade.Grade1;
                    if (roll < 45) return SealedGrade.Grade2;
                    if (roll < 78) return SealedGrade.Grade3;
                    return SealedGrade.Grade4;

                case SupplyChannel.Excavator:
                {
                    // 遗物挖掘师（灯牌）：定位在拾荒客与 8842 普通小队之间，避免后期挤占 8842 雇佣价值
                    int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
                    if (day >= 50)
                    {
                        // 25% / 35% / 28% / 12%
                        if (roll < 25) return SealedGrade.Grade1;
                        if (roll < 60) return SealedGrade.Grade2;
                        if (roll < 88) return SealedGrade.Grade3;
                        return SealedGrade.Grade4;
                    }
                    if (day >= 20)
                    {
                        // 35% / 35% / 23% / 7%
                        if (roll < 35) return SealedGrade.Grade1;
                        if (roll < 70) return SealedGrade.Grade2;
                        if (roll < 93) return SealedGrade.Grade3;
                        return SealedGrade.Grade4;
                    }
                    // 前期：45% / 37% / 15% / 3%
                    if (roll < 45) return SealedGrade.Grade1;
                    if (roll < 82) return SealedGrade.Grade2;
                    if (roll < 97) return SealedGrade.Grade3;
                    return SealedGrade.Grade4;
                }

                default:
                    // 拾荒客：52% / 35% / 11% / 2%
                    if (roll < 52) return SealedGrade.Grade1;
                    if (roll < 87) return SealedGrade.Grade2;
                    if (roll < 98) return SealedGrade.Grade3;
                    return SealedGrade.Grade4;
            }
        }

        /// <summary>
        /// 按勘探队档位抽取单趟产量：普通 4~5 块，重装运载 7~9 块，深渊特遣 6~8 块。
        /// </summary>
        public static int PickMinerYieldCount(int tier)
        {
            int roll = Rng.Next(100);
            if (tier == 1)
            {
                if (roll < 35) return 7;
                if (roll < 80) return 8;
                return 9;
            }
            if (tier == 2)
            {
                if (roll < 25) return 6;
                if (roll < 75) return 7;
                return 8;
            }
            return roll < 60 ? 4 : 5;
        }

        public static bool RollPercent(int percent)
        {
            if (percent <= 0) return false;
            if (percent >= 100) return true;
            return Rng.Next(100) < percent;
        }

        public static string GetSealedBlockId(RelicCategory category, SealedGrade grade)
        {
            if (category == RelicCategory.TechIce)
            {
                switch (grade)
                {
                    case SealedGrade.Grade1: return RelicItemIds.IceBlock1;
                    case SealedGrade.Grade2: return RelicItemIds.IceBlock2;
                    case SealedGrade.Grade3: return RelicItemIds.IceBlock3;
                    default: return RelicItemIds.IceBlock4;
                }
            }

            switch (grade)
            {
                case SealedGrade.Grade1: return RelicItemIds.EarthBlock1;
                case SealedGrade.Grade2: return RelicItemIds.EarthBlock2;
                case SealedGrade.Grade3: return RelicItemIds.EarthBlock3;
                default: return RelicItemIds.EarthBlock4;
            }
        }

        public static GameItem SpawnRandomSealedBlock(int? overrideUnitValue = null)
        {
            return SpawnSealedBlock(PickCategory(), PickGrade(), overrideUnitValue);
        }

        public static GameItem SpawnSealedBlock(RelicCategory category, SealedGrade grade, int? overrideUnitValue = null)
        {
            string itemId = GetSealedBlockId(category, grade);
            GameItem item = ItemSpawner.Spawn(itemId);
            if (item != null && overrideUnitValue.HasValue)
            {
                item.unitValue = overrideUnitValue.Value;
            }
            return item;
        }
    }
}
