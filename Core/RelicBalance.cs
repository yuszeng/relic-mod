using System;
using RelicArchive.Domain;
using RelicArchive.Items;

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

        private static ConfigEntry<bool> autoGrantGuideEntry;
        public static bool AutoGrantGuideOnLoad => autoGrantGuideEntry != null && autoGrantGuideEntry.Value;

        private static ConfigEntry<bool> agingUnlimitedEntry;
        public static bool AgingUnlimitedNights => agingUnlimitedEntry != null && agingUnlimitedEntry.Value;

        private static ConfigEntry<bool> npcInformantEntry;
        private static ConfigEntry<bool> npcResearcherEntry;
        private static ConfigEntry<bool> npcCollectorEntry;
        private static ConfigEntry<bool> npcSamEntry;
        private static ConfigEntry<bool> npcStubbornNobleEntry;
        private static ConfigEntry<bool> npcConsignEntry;
        private static ConfigEntry<bool> npcScapegoatDollEntry;
        private static ConfigEntry<bool> npcFoldingBoxEntry;
        private static ConfigEntry<bool> npcSwapDiceEntry;
        private static ConfigEntry<bool> npcDealerEntry;
        private static ConfigEntry<bool> npcExcavatorEntry;
        private static ConfigEntry<bool> npcBuyersEntry;
        private static ConfigEntry<bool> npcFraudConfrontEntry;
        private static ConfigEntry<bool> npcWorkshopMakiEntry;

        public static bool EnableNpcInformant => npcInformantEntry == null || npcInformantEntry.Value;
        public static bool EnableNpcResearcher => npcResearcherEntry == null || npcResearcherEntry.Value;
        public static bool EnableNpcCollector => npcCollectorEntry == null || npcCollectorEntry.Value;
        public static bool EnableNpcSam => npcSamEntry == null || npcSamEntry.Value;
        public static bool EnableNpcStubbornNoble => npcStubbornNobleEntry == null || npcStubbornNobleEntry.Value;
        public static bool EnableNpcConsign => npcConsignEntry == null || npcConsignEntry.Value;
        public static bool EnableNpcScapegoatDoll => npcScapegoatDollEntry == null || npcScapegoatDollEntry.Value;
        public static bool EnableNpcFoldingBox => npcFoldingBoxEntry == null || npcFoldingBoxEntry.Value;
        public static bool EnableNpcSwapDice => npcSwapDiceEntry == null || npcSwapDiceEntry.Value;
        public static bool EnableNpcDealer => npcDealerEntry == null || npcDealerEntry.Value;
        public static bool EnableNpcExcavator => npcExcavatorEntry == null || npcExcavatorEntry.Value;
        public static bool EnableNpcBuyers => npcBuyersEntry == null || npcBuyersEntry.Value;
        public static bool EnableNpcFraudConfront => npcFraudConfrontEntry == null || npcFraudConfrontEntry.Value;
        public static bool EnableNpcWorkshopMaki => npcWorkshopMakiEntry == null || npcWorkshopMakiEntry.Value;

        public static void Define(ModManifest manifest)
        {
            if (manifest == null || string.IsNullOrEmpty(manifest.ID))
            {
                return;
            }
            ModConfig cfg = ModConfig.For(manifest.ID);
            autoGrantGuideEntry = cfg.Define(
                "auto_grant_guide_on_load",
                false,
                "Utility",
                () => LocUtil.Get("cfg_auto_grant_guide_label"),
                () => LocUtil.Get("cfg_auto_grant_guide_tip"));

            agingUnlimitedEntry = cfg.Define(
                "aging_unlimited_nights",
                false,
                "Utility",
                () => LocUtil.Get("cfg_aging_unlimited_label"),
                () => LocUtil.Get("cfg_aging_unlimited_tip"));

            npcInformantEntry = DefineNpcToggle(cfg, "npc_enable_informant", "cfg_npc_informant");
            npcResearcherEntry = DefineNpcToggle(cfg, "npc_enable_researcher", "cfg_npc_researcher");
            npcCollectorEntry = DefineNpcToggle(cfg, "npc_enable_collector", "cfg_npc_collector");
            npcSamEntry = DefineNpcToggle(cfg, "npc_enable_sam", "cfg_npc_sam");
            npcStubbornNobleEntry = DefineNpcToggle(cfg, "npc_enable_stubborn_noble", "cfg_npc_stubborn_noble");
            npcConsignEntry = DefineNpcToggle(cfg, "npc_enable_consign", "cfg_npc_consign");
            npcScapegoatDollEntry = DefineNpcToggle(cfg, "npc_enable_scapegoat_doll", "cfg_npc_scapegoat_doll");
            npcFoldingBoxEntry = DefineNpcToggle(cfg, "npc_enable_folding_box", "cfg_npc_folding_box");
            npcSwapDiceEntry = DefineNpcToggle(cfg, "npc_enable_swap_dice", "cfg_npc_swap_dice");
            npcDealerEntry = DefineNpcToggle(cfg, "npc_enable_dealer", "cfg_npc_dealer");
            npcExcavatorEntry = DefineNpcToggle(cfg, "npc_enable_excavator", "cfg_npc_excavator");
            npcBuyersEntry = DefineNpcToggle(cfg, "npc_enable_buyers", "cfg_npc_buyers");
            npcFraudConfrontEntry = DefineNpcToggle(cfg, "npc_enable_fraud_confront", "cfg_npc_fraud_confront");
            npcWorkshopMakiEntry = DefineNpcToggle(cfg, "npc_enable_workshop_maki", "cfg_npc_workshop_maki");
        }

        private static ConfigEntry<bool> DefineNpcToggle(ModConfig cfg, string key, string locPrefix)
        {
            return cfg.Define(
                key,
                true,
                "NPCs",
                () => LocUtil.Get(locPrefix + "_label"),
                () => LocUtil.Get(locPrefix + "_tip"));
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

        // ---- 地下切石掮客（每周白天赌石局） ----
        public static int StoneBrokerUnlockCost => 600;
        public static int StoneBrokerVipUnlockCost => 2000;
        public static int StoneBrokerCooldownDays => 7;

        public static int[] StoneBrokerNormalPrices => new[] { 250, 450, 700 };
        public static int[] StoneBrokerVipPrices => new[] { 750, 1200, 1800 };

        // 第一刀（开窗）概率（%）与现金回购倍率（纯盲吃回购期望 0.84x，适配 7 天冷却防印钞；配合 ±10% 现场浮动报价放大两刀博弈）
        public static int StoneBrokerWindowBustChance => 38;
        public static int StoneBrokerWindowFlatChance => 42;
        public static int StoneBrokerWindowSurgeChance => 20;
        public static double StoneBrokerBuybackBustMult => 0.38;
        public static double StoneBrokerBuybackFlatMult => 0.96;
        public static double StoneBrokerBuybackSurgeMult => 1.45;
        public static int StoneBrokerBuybackJitterPct => 10;

        // 第二刀（全开）高波动分支概率（%）：强化「一刀穷、一刀富」与垮相止损/翻盘两难博弈
        public static int StoneBrokerSurgeJackpotChance => 35;
        public static int StoneBrokerSurgeSolidChance => 18;
        public static int StoneBrokerFlatUpgradeChance => 18;
        public static int StoneBrokerFlatSolidChance => 36;
        public static int StoneBrokerBustMiracleChance => 12;

        // 皮壳线索准确率（%）：60% 准确倾向 + 40% 烟雾弹
        public static int StoneBrokerClueAccuracyPercent => 60;

        // 切垮/彻底血亏时的空块概率（%）：贵石切垮同样无保底，一刀穷到底
        public static int StoneBrokerNormalBustEmptyChance => 65;
        public static int StoneBrokerVipBustEmptyChance => 70;

        // ---- 幸运接入（开石 & 赌石）：0~50 满效率，50~100 折半衰减（eff ∈ [-30, 75]） ----
        public const int LuckClampMin = -30;
        public const int LuckClampMax = 100;
        public const int LuckSoftCap = 50;

        // 开石在 eff = 50 时的基准偏移
        public const double CutterLuckEmptyDivisor = 125.0; // eff=50 -> 空块率 ×0.60；eff=75 -> ×0.40
        public const int CutterLuckQualityShiftAt50 = 6;    // eff=50 -> 残-6% / 完+6%（上限 +9%，不追平量子核心 +10%）
        public const int CutterLuckG1MidAt50 = 8;
        public const int CutterLuckG2MidAt50 = 7;
        public const int CutterLuckG2HighAt50 = 3;
        public const int CutterLuckG3HighAt50 = 8;
        public const int CutterLuckG3TopAt50 = 2;
        public const int CutterLuckG4TopAt50 = 5;

        // 赌石在 eff = 50 时的基准偏移（满 100 幸运时第一刀盲吃回购期望约 0.96x < 1.0x）
        public const int BrokerLuckWindowBustDeltaAt50 = -8;
        public const int BrokerLuckWindowSurgeDeltaAt50 = 7;
        public const int BrokerLuckSurgeJackpotDeltaAt50 = 11;
        public const int BrokerLuckFlatUpgradeDeltaAt50 = 8;
        public const int BrokerLuckBustMiracleDeltaAt50 = 7;
        public const int BrokerLuckBustEmptyDeltaAt50 = -15;
        public const int BrokerLuckClueAccuracyDeltaAt50 = 6;

        public static int GetRawLuck()
        {
            try
            {
                return HealthData.GetLuck();
            }
            catch
            {
                return 0;
            }
        }

        public static double GetEffectiveLuck()
        {
            return ComputeEffectiveLuck(GetRawLuck());
        }

        public static double ComputeEffectiveLuck(int rawLuck)
        {
            int clamped = Math.Max(LuckClampMin, Math.Min(LuckClampMax, rawLuck));
            if (clamped <= LuckSoftCap)
            {
                return clamped;
            }
            return LuckSoftCap + (clamped - LuckSoftCap) * 0.5;
        }

        public static int ScaleByEffectiveLuck(int deltaAt50, double effectiveLuck)
        {
            if (deltaAt50 == 0 || Math.Abs(effectiveLuck) < 0.0001)
            {
                return 0;
            }
            return (int)Math.Round(deltaAt50 * (effectiveLuck / 50.0), MidpointRounding.AwayFromZero);
        }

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

        public static int CutterWorkNormal => 12;
        public static int CutterWorkGrade4 => 24;
        public static int CutterQualityTier1Threshold => 25;
        public static int CutterQualityTier2Threshold => 50;
        public static int CutterQualityTier3Threshold => 100;

        public static int GetCutterQualityTier(int qualityBonus)
        {
            if (qualityBonus >= CutterQualityTier3Threshold) return 3;
            if (qualityBonus >= CutterQualityTier2Threshold) return 2;
            if (qualityBonus >= CutterQualityTier1Threshold) return 1;
            return 0;
        }

        public static void GetCutterQualityBoost(int tier, out int rescuePct, out int upgradePct)
        {
            switch (tier)
            {
                case 1: rescuePct = 20; upgradePct = 15; return;
                case 2: rescuePct = 40; upgradePct = 25; return;
                case 3: rescuePct = 65; upgradePct = 45; return;
                default: rescuePct = 0; upgradePct = 0; return;
            }
        }
        // ---- 消耗品空壳估值折算（%） ----
        public const int ConsumableDepletedValuePct = 12;

        // ---- 异构复能机与涅槃雷火核（双文明拼接系统） ----
        public const int HeteroDropChanceGrade2Pct = 3;
        public const int HeteroDropChanceGrade3Pct = 8;
        public const int HeteroDropChanceGrade4Pct = 18;
        public const int HeteroPityThreshold = 15;
        public const int HeteroGrade4PityWeight = 2;

        public const int HeteroNightPowerDraw = 50;
        public const int HeteroCoreMaxEnergy = 3;
        public const int HeteroCoreRegenPerNight = 1;
        public const int HeteroEnergyCostLow = 1;
        public const int HeteroEnergyCostMid = 2;
        public const int HeteroEnergyCostHigh = 3;
        public const int HeteroEnergyCostTop = 3;

        public static int GetHeteroDropChancePercent(SealedGrade grade)
        {
            switch (grade)
            {
                case SealedGrade.Grade2: return HeteroDropChanceGrade2Pct;
                case SealedGrade.Grade3: return HeteroDropChanceGrade3Pct;
                case SealedGrade.Grade4: return HeteroDropChanceGrade4Pct;
                default: return 0;
            }
        }

        public static int GetHeteroEnergyCost(RelicDefinition def)
        {
            if (def == null)
            {
                return HeteroEnergyCostMid;
            }
            if (def.Id == RelicItemIds.EarthSpiritDew)
            {
                return HeteroEnergyCostHigh;
            }
            switch (def.Tier)
            {
                case RelicTier.Low: return HeteroEnergyCostLow;
                case RelicTier.Mid: return HeteroEnergyCostMid;
                case RelicTier.High: return HeteroEnergyCostHigh;
                case RelicTier.Top: return HeteroEnergyCostTop;
                default: return HeteroEnergyCostMid;
            }
        }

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
