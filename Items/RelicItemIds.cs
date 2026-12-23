namespace RelicArchive.Items
{
    /// <summary>
    /// 模组物品 ID、Tag 与商品类型常量集中表。
    /// 全部使用 "relic_" / "RELIC_" 前缀，避免与原版及其他模组冲突。
    /// </summary>
    public static class RelicItemIds
    {
        // ---- 商品类型 ----
        public const string TypeRelic = "RELIC";

        // ---- 通用 Tag ----
        public const string TagRelic = "RELIC_ITEM_TAG";
        public const string TagSealedBlock = "RELIC_SEALED_BLOCK_TAG";
        public const string TagRelicChip = "RELIC_CHIP_TAG";
        public const string TagChipTargetRelic = "RELIC_CHIP_TARGET_ID_STRING";
        public const string TagIceCategory = "RELIC_CAT_ICE_TAG";
        public const string TagEarthCategory = "RELIC_CAT_EARTH_TAG";
        public const string TagQuality = "RELIC_QUALITY_INT";
        public const string TagAgingNights = "RELIC_AGING_NIGHTS_INT";
        public const string TagCategory = "RELIC_CATEGORY_INT";
        public const string TagTier = "RELIC_TIER_INT";
        public const string TagSealedGrade = "RELIC_SEALED_GRADE_INT";

        // ---- 8 种封存物品 ----
        public const string IceBlock1 = "relic_ice_block_1";
        public const string IceBlock2 = "relic_ice_block_2";
        public const string IceBlock3 = "relic_ice_block_3";
        public const string IceBlock4 = "relic_ice_block_4";
        public const string EarthBlock1 = "relic_earth_block_1";
        public const string EarthBlock2 = "relic_earth_block_2";
        public const string EarthBlock3 = "relic_earth_block_3";
        public const string EarthBlock4 = "relic_earth_block_4";

        // ---- 机器（4 台） ----
        public const string CutterMachine = "relic_cutter_machine";
        public const string RefurbishMachine = "relic_refurbish_machine";
        public const string FabricatorMachine = "relic_fabricator_machine";
        public const string AgingMachine = "relic_aging_machine";

        // ---- 展示柜与灯牌 ----
        public const string RelicShowcase = "relic_showcase";
        public const string RelicSign = "relic_sign";
        public const string RelicGuide = "relic_guide";
        public const string StoryPager = "relic_story_pager";

        // ---- 研究解锁配方芯片 ----
        public const string HydroreedFilterChip = "relic_chip_hydroreed_filter";

        // ---- 特殊任务遗物 ----
        public const string AncientDreamDust = "relic_ancient_dream_dust";
        public const string AncientSoulDice = "relic_ancient_soul_dice";
        public const string AncientEternalStrain = "relic_ancient_eternal_strain";
        public const string AncientArkReactor = "relic_ancient_ark_reactor";

        // ---- 10 种冰块科技遗物 ----
        public const string IceElecComp = "relic_ice_elec_comp";
        public const string IceEnergyCell = "relic_ice_energy_cell";
        public const string IceDataDisk = "relic_ice_data_disk";
        public const string IceMetalPart = "relic_ice_metal_part";
        public const string IceCommChip = "relic_ice_comm_chip";
        public const string IceTechCore = "relic_ice_tech_core";
        public const string IceHighEnergyCore = "relic_ice_high_energy_core";
        public const string IceQuantumDataCore = "relic_ice_quantum_data_core";
        public const string IceCentralCore = "relic_ice_central_core";
        public const string IceQuantumStarmap = "relic_ice_quantum_starmap";

        // ---- 10 种土块历史收藏品 ----
        public const string EarthCoin = "relic_earth_coin";
        public const string EarthGlassOrnament = "relic_earth_glass_ornament";
        public const string EarthSupplyVoucher = "relic_earth_supply_voucher";
        public const string EarthHistDoc = "relic_earth_hist_doc";
        public const string EarthMusicDisc = "relic_earth_music_disc";
        public const string EarthRoyalGoldCoin = "relic_earth_royal_gold_coin";
        public const string EarthBronzeVessel = "relic_earth_bronze_vessel";
        public const string EarthGoldStatue = "relic_earth_gold_statue";
        public const string EarthImperialSeal = "relic_earth_imperial_seal";
        public const string EarthLostCrown = "relic_earth_lost_crown";
    }
}
