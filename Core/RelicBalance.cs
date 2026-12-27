using System;
using HarmonyLib;
using RelicArchive.Domain;

namespace RelicArchive.Core
{
    /// <summary>
    /// 全模组集中经济参数与可调配置入口：
    /// 所有价格、倍率、概率、工作量均集中在此处，不散落在业务代码中。
    /// </summary>
    public static class RelicBalance
    {
        private const string SectionSupply = "cfg_section_supply";
        private const string SectionQuality = "cfg_section_quality";
        private const string SectionMachine = "cfg_section_machine";
        private const string SectionTrade = "cfg_section_trade";

        private static string modId;

        // ---- 供应价格 ----
        private static ConfigEntry<int> scavPrice1;
        private static ConfigEntry<int> scavPrice2;
        private static ConfigEntry<int> scavPrice3;
        private static ConfigEntry<int> scavPrice4;
        private static ConfigEntry<int> excavatorPrice1;
        private static ConfigEntry<int> excavatorPrice2;
        private static ConfigEntry<int> excavatorPrice3;
        private static ConfigEntry<int> excavatorPrice4;
        private static ConfigEntry<int> minerUnlockCost;
        private static ConfigEntry<int> minerHireCost;

        // ---- 品质与做旧 ----
        private static ConfigEntry<int> multDamagedPct;
        private static ConfigEntry<int> multCounterfeitPct;
        private static ConfigEntry<int> multNormalPct;
        private static ConfigEntry<int> multPerfectPct;
        private static ConfigEntry<int> agingValuePerNight;

        // ---- 机器 ----
        private static ConfigEntry<int> cutterWorkNormal;
        private static ConfigEntry<int> cutterWorkGrade4;
        private static ConfigEntry<int> refurbishWork;
        private static ConfigEntry<int> printerPowerPer24Work;
        private static ConfigEntry<int> restorationUnlockCost;
        private static ConfigEntry<int> fabricatorUnlockCost;

        // ---- 交易与委托 ----
        private static ConfigEntry<int> commissionRewardPct;
        private static ConfigEntry<int> normalBuyerBudget;
        private static ConfigEntry<int> researcherBudget;
        private static ConfigEntry<int> collectorBudget;
        private static ConfigEntry<int> topCollectorBudget;

        public static void Define(ModManifest manifest)
        {
            modId = manifest.ID;
            ModConfig config = ModHelper.GetConfig(modId);

            scavPrice1 = DefineInt(config, "supply.scav_price_1", 25, 1, 2000, SectionSupply, requiresRestart: true);
            scavPrice2 = DefineInt(config, "supply.scav_price_2", 50, 1, 2000, SectionSupply, requiresRestart: true);
            scavPrice3 = DefineInt(config, "supply.scav_price_3", 130, 1, 2000, SectionSupply, requiresRestart: true);
            scavPrice4 = DefineInt(config, "supply.scav_price_4", 250, 1, 5000, SectionSupply, requiresRestart: true);

            excavatorPrice1 = DefineInt(config, "supply.excavator_price_1", 30, 1, 2000, SectionSupply);
            excavatorPrice2 = DefineInt(config, "supply.excavator_price_2", 60, 1, 2000, SectionSupply);
            excavatorPrice3 = DefineInt(config, "supply.excavator_price_3", 156, 1, 2000, SectionSupply);
            excavatorPrice4 = DefineInt(config, "supply.excavator_price_4", 300, 1, 5000, SectionSupply);

            minerUnlockCost = DefineInt(config, "supply.miner_unlock_cost", 450, 0, 10000, SectionSupply);
            minerHireCost = DefineInt(config, "supply.miner_hire_cost", 180, 0, 5000, SectionSupply);

            multDamagedPct = DefineInt(config, "quality.mult_damaged_pct", 60, 10, 200, SectionQuality);
            multCounterfeitPct = DefineInt(config, "quality.mult_counterfeit_pct", 80, 10, 200, SectionQuality);
            multNormalPct = DefineInt(config, "quality.mult_normal_pct", 100, 10, 300, SectionQuality);
            multPerfectPct = DefineInt(config, "quality.mult_perfect_pct", 150, 50, 500, SectionQuality);
            agingValuePerNight = DefineInt(config, "quality.aging_per_night", 10, 1, 100, SectionQuality);

            cutterWorkNormal = DefineInt(config, "machine.cutter_work_normal", 12, 1, 200, SectionMachine);
            cutterWorkGrade4 = DefineInt(config, "machine.cutter_work_grade4", 24, 1, 200, SectionMachine);
            refurbishWork = DefineInt(config, "machine.refurbish_work", 12, 1, 200, SectionMachine);
            printerPowerPer24Work = DefineInt(config, "machine.printer_power_per_24", 8, 1, 100, SectionMachine);
            restorationUnlockCost = DefineInt(config, "machine.restoration_unlock_cost", 1300, 0, 20000, SectionMachine);
            fabricatorUnlockCost = DefineInt(config, "machine.fabricator_unlock_cost", 500, 0, 20000, SectionMachine);

            commissionRewardPct = DefineInt(config, "trade.commission_reward_pct", 125, 100, 300, SectionTrade);
            normalBuyerBudget = DefineInt(config, "trade.normal_buyer_budget", 300, 50, 5000, SectionTrade);
            researcherBudget = DefineInt(config, "trade.researcher_budget", 1700, 100, 10000, SectionTrade);
            collectorBudget = DefineInt(config, "trade.collector_budget", 2200, 200, 20000, SectionTrade);
            topCollectorBudget = DefineInt(config, "trade.top_collector_budget", 4000, 500, 50000, SectionTrade);
        }

        public static int GetScavengerPrice(SealedGrade grade)
        {
            switch (grade)
            {
                case SealedGrade.Grade1: return scavPrice1.Value;
                case SealedGrade.Grade2: return scavPrice2.Value;
                case SealedGrade.Grade3: return scavPrice3.Value;
                default: return scavPrice4.Value;
            }
        }

        public static int GetExcavatorPrice(SealedGrade grade)
        {
            switch (grade)
            {
                case SealedGrade.Grade1: return excavatorPrice1.Value;
                case SealedGrade.Grade2: return excavatorPrice2.Value;
                case SealedGrade.Grade3: return excavatorPrice3.Value;
                default: return excavatorPrice4.Value;
            }
        }

        public static int MinerUnlockCost => minerUnlockCost.Value;
        public static int MinerHireCost => minerHireCost.Value;

        public static int GetQualityMultiplierPercent(RelicQuality quality)
        {
            switch (quality)
            {
                case RelicQuality.Damaged: return multDamagedPct.Value;
                case RelicQuality.Counterfeit: return multCounterfeitPct.Value;
                case RelicQuality.Normal: return multNormalPct.Value;
                case RelicQuality.Perfect: return multPerfectPct.Value;
                default: return 100;
            }
        }

        public static int AgingValuePerNight => agingValuePerNight.Value;
        public static int CutterWorkNormal => cutterWorkNormal.Value;
        public static int CutterWorkGrade4 => cutterWorkGrade4.Value;
        public static int RefurbishWork => refurbishWork.Value;
        public static int PrinterPowerPer24Work => printerPowerPer24Work.Value;
        public static int RestorationUnlockCost => restorationUnlockCost.Value;
        public static int FabricatorUnlockCost => fabricatorUnlockCost.Value;
        public static int CommissionRewardPercent => commissionRewardPct.Value;
        public static int NormalBuyerBudget => normalBuyerBudget.Value;
        public static int ResearcherBudget => researcherBudget.Value;
        public static int CollectorBudget => collectorBudget.Value;
        public static int TopCollectorBudget => topCollectorBudget.Value;

        private static Func<string> BuildLabel(string key)
        {
            string localizationKey = "cfg_" + key.Replace('.', '_');
            return () => LocUtil.Get(localizationKey, key);
        }

        private static ConfigEntry<int> DefineInt(
            ModConfig config,
            string key,
            int defaultValue,
            int min,
            int max,
            string section,
            bool requiresRestart = false)
        {
            return config.Define(
                key,
                defaultValue,
                section,
                BuildLabel(key),
                min: min,
                max: max,
                requiresRestart: requiresRestart);
        }

        [HarmonyPatch(typeof(ModConfigWindow), nameof(ModConfigWindow.Open))]
        private static class ModConfigWindowOpenPatch
        {
            private static void Postfix(LoadedMod mod, CustomUIWindow __result)
            {
                if (mod?.Manifest?.ID != ModContext.ModId || __result == null)
                {
                    return;
                }

                ModConfig config = ModConfig.Find(ModContext.ModId);
                if (config == null)
                {
                    return;
                }

                foreach (string section in config.Sections)
                {
                    string fallback = GetSectionFallback(section);
                    __result.Get("section_" + section)?.SetText(LocUtil.Get(section, fallback));
                }
            }
        }

        private static string GetSectionFallback(string section)
        {
            switch (section)
            {
                case SectionSupply: return "封存物供应";
                case SectionQuality: return "品质与做旧";
                case SectionMachine: return "机器参数";
                case SectionTrade: return "交易与委托";
                default: return section;
            }
        }
    }
}
