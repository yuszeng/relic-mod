using System;
using RelicArchive.Domain;

namespace RelicArchive.Core
{
    /// <summary>
    /// 全模组集中经济参数入口：
    /// 所有价格、倍率、概率、工作量均集中在此处，不散落在业务代码中。
    /// </summary>
    public static class RelicBalance
    {
        // ---- 供应价格 ----
        private const int ScavPrice1 = 25;
        private const int ScavPrice2 = 50;
        private const int ScavPrice3 = 130;
        private const int ScavPrice4 = 250;

        private const int ExcavatorPrice1 = 30;
        private const int ExcavatorPrice2 = 60;
        private const int ExcavatorPrice3 = 156;
        private const int ExcavatorPrice4 = 300;

        // ---- 品质与做旧 ----
        private const int MultDamagedPct = 60;
        private const int MultCounterfeitPct = 80;
        private const int MultNormalPct = 100;
        private const int MultPerfectPct = 175;

        public static void Define(ModManifest manifest)
        {
        }

        public static int GetScavengerPrice(SealedGrade grade)
        {
            switch (grade)
            {
                case SealedGrade.Grade1: return ScavPrice1;
                case SealedGrade.Grade2: return ScavPrice2;
                case SealedGrade.Grade3: return ScavPrice3;
                default: return ScavPrice4;
            }
        }

        public static int GetExcavatorPrice(SealedGrade grade)
        {
            switch (grade)
            {
                case SealedGrade.Grade1: return ExcavatorPrice1;
                case SealedGrade.Grade2: return ExcavatorPrice2;
                case SealedGrade.Grade3: return ExcavatorPrice3;
                default: return ExcavatorPrice4;
            }
        }

        public static int MinerUnlockCost => 450;
        public static int MinerHireCost => 180;
        public static int MinerUpgrade1Cost => 500;
        public static int MinerUpgrade2Cost => 1500;
        public static int MinerHeavyHireCost => 320;
        public static int MinerAbyssHireCost => 480;

        public static int GetQualityMultiplierPercent(RelicQuality quality)
        {
            switch (quality)
            {
                case RelicQuality.Damaged: return MultDamagedPct;
                case RelicQuality.Counterfeit: return MultCounterfeitPct;
                case RelicQuality.Normal: return MultNormalPct;
                case RelicQuality.Perfect: return MultPerfectPct;
                default: return 100;
            }
        }

        public static int AgingValuePerNight => 10;
        public static int CutterWorkNormal => 12;
        public static int CutterWorkGrade4 => 24;
        public static int RefurbishWork => 12;
        public static int PrinterPowerPer24Work => 8;
        public static int RestorationUnlockCost => 1200;
        public static int FabricatorUnlockCost => 500;
        public static int CommissionRewardPercent => 125;
        public static int NormalBuyerBudget => 300;
        public static int ResearcherBudget => 1700;
        public static int CollectorBudget => 2200;
        public static int TopCollectorBudget => 4000;
    }
}

