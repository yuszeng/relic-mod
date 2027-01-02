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
        public const string TagProgrammableRelicChip = "RELIC_PROGRAMMABLE_CHIP_TAG";
        public const string TagProgrammableChipMemory = "RELIC_PROGRAMMABLE_CHIP_MEMORY_STRING";
        public const string TagProgrammableChipActive = "RELIC_PROGRAMMABLE_CHIP_ACTIVE_STRING";
        public const string TagProgrammableChipCopiedTags = "RELIC_PROGRAMMABLE_CHIP_COPIED_TAGS_STRING";
        public const string TagIceCategory = "RELIC_CAT_ICE_TAG";
        public const string TagEarthCategory = "RELIC_CAT_EARTH_TAG";
        public const string TagQuality = "RELIC_QUALITY_INT";
        public const string TagAgingNights = "RELIC_AGING_NIGHTS_INT";
        public const string TagCategory = "RELIC_CATEGORY_INT";
        public const string TagTier = "RELIC_TIER_INT";
        public const string TagSealedGrade = "RELIC_SEALED_GRADE_INT";
        public const string TagLeylineResonant = "RELIC_LEYLINE_RESONANT_TAG";
        public const string TagIllusionCoating = "RELIC_ILLUSION_COATING_TAG";
        public const string TagIllusionBonusPct = "RELIC_ILLUSION_BONUS_PCT_INT";
        public const string TagUseCharges = "RELIC_USE_CHARGES_INT";
        public const string TagFoldingBoxLocked = "RELIC_FOLDING_BOX_LOCKED_TAG";
        public const string TagLeylineChargedAmmo = "RELIC_LEYLINE_CHARGED_AMMO_TAG";
        public const string TagMutantGood = "RELIC_MUTANT_GOOD";
        public const string TagMutantBad = "RELIC_MUTANT_BAD";
        public const string TagMutantGrowth = "RELIC_MUTANT_GROWTH_INT";
        public const string TagMutantSpoiledDead = "RELIC_MUTANT_SPOILED_DEAD";
        public const string TagCompactedRelicPack = "RELIC_COMPACTED_PACK_TAG";
        public const string TagCompactedRelicCount = "RELIC_COMPACTED_PACK_COUNT_INT";
        public const string TagCompactedRelicTargetId = "RELIC_COMPACTED_PACK_TARGET_STRING";
        public const string TagRelicScanned = "RELIC_SCANNED_TAG";
        public const string TagFakeCraftQuality = "RELIC_FAKE_CRAFT_QUALITY";
        public const string TagNirvanaEnergy = "RELIC_NIRVANA_ENERGY_INT";
        // 以下 3 个旧 Tag 仅用于旧存档（1bad6cd）迁移读取
        public const string TagNirvanaDepleted = "RELIC_NIRVANA_DEPLETED_TAG";
        public const string TagNirvanaChargeDays = "RELIC_NIRVANA_CHARGE_DAYS_INT";
        public const string TagNirvanaTargetDays = "RELIC_NIRVANA_TARGET_DAYS_INT";
        public const string TagAncientSeedQuality = "RELIC_ANCIENT_SEED_QUALITY_INT";

        // ---- 遗物压缩耗材包 ----
        public const string CompactedElecComp = "relic_compacted_elec_comp";
        public const string CompactedMetalPart = "relic_compacted_metal_part";

        // ---- 8 种封存物品 ----
        public const string IceBlock1 = "relic_ice_block_1";
        public const string IceBlock2 = "relic_ice_block_2";
        public const string IceBlock3 = "relic_ice_block_3";
        public const string IceBlock4 = "relic_ice_block_4";
        public const string EarthBlock1 = "relic_earth_block_1";
        public const string EarthBlock2 = "relic_earth_block_2";
        public const string EarthBlock3 = "relic_earth_block_3";
        public const string EarthBlock4 = "relic_earth_block_4";

        // ---- 机器（8 台） ----
        public const string CutterMachine = "relic_cutter_machine";
        public const string RefurbishMachine = "relic_refurbish_machine";
        public const string FabricatorMachine = "relic_fabricator_machine";
        public const string AgingMachine = "relic_aging_machine";
        public const string ChargerMachine = "relic_charger_machine";
        public const string FurnaceMachine = "relic_furnace_machine";
        public const string BatteryPackerMachine = "relic_battery_packer_machine";
        public const string LeylineInfuserMachine = "relic_leyline_infuser_machine";
        public const string HeteroRechargerMachine = "relic_hetero_recharger_machine";
        public const string HydroponicMachine = "relic_hydroponic_machine";

        // ---- 双文明拼接部件与核心 ----
        public const string IceCouplerHalf = "relic_ice_coupler_half";
        public const string EarthDynastyPedestal = "relic_earth_dynasty_pedestal";
        public const string IceOverloadTeslaTube = "relic_ice_overload_tesla_tube";
        public const string EarthWeakPhoenixFlame = "relic_earth_weak_phoenix_flame";
        public const string NirvanaThunderCore = "relic_nirvana_thunder_core";

        // ---- 灯牌、鉴定仪、书籍与剧情道具 ----
        public const string RelicSign = "relic_sign";
        public const string RelicBuySign = "relic_buy_sign";
        public const string RelicScanner = "relic_scanner";
        public const string RelicGuide = "relic_guide";
        public const string RelicEncyclopedia = "relic_encyclopedia";
        public const string StoryPager = "relic_story_pager";
        public const string MinerCard = "relic_card_miner";
        public const string StoneBrokerCard = "relic_card_stone_broker";

        // ---- 研究解锁配方芯片与集成芯片 ----
        public const string HydroreedFilterChip = "relic_chip_hydroreed_filter";
        public const string ProgrammableRelicChip = "relic_programmable_chip";

        // ---- 修复后的可用旧时代设备 ----
        public const string RepairedEnergyCell = "relic_repaired_energy_cell";
        public const string RepairedNeuralModule = "relic_repaired_neural_module";

        // ---- 特殊任务遗物与配套物品 ----
        public const string AncientDreamDust = "relic_ancient_dream_dust";
        public const string AncientSoulDice = "relic_ancient_soul_dice";
        public const string AncientFoldingBox = "relic_ancient_folding_box";
        public const string SimpleFoldingBox = "relic_simple_folding_box";
        public const string AncientScapegoatDoll = "relic_ancient_scapegoat_doll";
        public const string MutantMeat = "relic_mutant_meat";

        // ---- 衍生非图鉴物品 ----
        public const string AncientNutrifruitSeed = "relic_ancient_nutrifruit_seed";
        public const string AncientNutrifruit = "relic_ancient_nutrifruit";

        // ---- 星象魔晶化工线 ----
        public const string AstroPowder = "relic_astro_powder";
        public const string AstroHerbSeed = "relic_astro_herb_seed";
        public const string AstroHerb = "relic_astro_herb";
        public const string AncientStardust = "relic_ancient_stardust";
        public const string AncientSalve = "relic_ancient_salve";
        public const string FailedSludge = "relic_chem_failed_sludge";
        public const string TagAstroPowderUl = "RELIC_ASTRO_POWDER_UL";
        public const string TagAstroExtractUl = "RELIC_ASTRO_EXTRACT_UL";

        // ---- 24 种冰块科技遗物（5 凡 / 8 精 / 8 珍 / 3 传） ----
        public const string IceElecComp = "relic_ice_elec_comp";
        public const string IceEnergyCell = "relic_ice_energy_cell";
        public const string IceMetalPart = "relic_ice_metal_part";
        public const string IceAlloyIngot = "relic_ice_alloy_ingot";
        public const string IceSeedCapsule = "relic_ice_seed_capsule";
        public const string IceMechHand = "relic_ice_mech_hand";
        public const string IceBionicEye = "relic_ice_bionic_eye";
        public const string IceMemoryChip = "relic_ice_memory_chip";
        public const string IceMechHeart = "relic_ice_mech_heart";
        public const string IceGrowthSyringe = "relic_ice_growth_syringe";
        public const string IceSeedReviver = "relic_ice_seed_reviver";
        public const string IceBioFilter = "relic_ice_bio_filter";
        public const string IceBatteryJuice = "relic_ice_battery_juice";
        public const string IceStarProjector = "relic_ice_star_projector";
        public const string IceDreamRecorder = "relic_ice_dream_recorder";
        public const string IceFrozenFruit = "relic_ice_frozen_fruit";
        public const string IceNeuralLink = "relic_ice_neural_link";
        public const string IceNeuralOverclockPowder = "relic_ice_neural_overclock_powder";
        public const string IceHighEnergyCore = "relic_ice_high_energy_core";
        public const string IceCryoCatalyst = "relic_ice_cryo_catalyst";
        public const string IceBatteryBlueprint = "relic_ice_battery_blueprint";
        public const string IceWeatherBlackbox = "relic_ice_weather_blackbox";
        public const string IceUploadCirclet = "relic_ice_upload_circlet";
        public const string IceZeroGenePlant = "relic_ice_zero_gene_plant";
        public const string IceQuantumDataCore = "relic_ice_quantum_data_core";
        public const string IceCyberSkull = "relic_ice_cyber_skull";

        // ---- 24 种土块历史收藏品（5 凡 / 8 精 / 8 珍 / 3 传） ----
        public const string EarthCoin = "relic_earth_coin";
        public const string EarthSupplyVoucher = "relic_earth_supply_voucher";
        public const string EarthHistDoc = "relic_earth_hist_doc";
        public const string EarthOreLantern = "relic_earth_ore_lantern";
        public const string EarthMinerGoggles = "relic_earth_miner_goggles";
        public const string EarthPocketWatch = "relic_earth_pocket_watch";
        public const string EarthAstroCrystal = "relic_earth_astro_crystal";
        public const string EarthMinePact = "relic_earth_mine_pact";
        public const string EarthLeylineGunpowder = "relic_earth_leyline_gunpowder";
        public const string EarthLeylineCenser = "relic_earth_leyline_censer";
        public const string EarthAgingSand = "relic_earth_aging_sand";
        public const string EarthSpiritDew = "relic_earth_spirit_dew";
        public const string EarthCrystalGoblet = "relic_earth_crystal_goblet";
        public const string EarthLeylineCompass = "relic_earth_leyline_compass";
        public const string EarthRoyalGoldCoin = "relic_earth_royal_gold_coin";
        public const string EarthBronzeVessel = "relic_earth_bronze_vessel";
        public const string EarthIllusionOintment = "relic_earth_illusion_ointment";
        public const string EarthGoldStatue = "relic_earth_gold_statue";
        public const string EarthEternalFire = "relic_earth_eternal_fire";
        public const string EarthInfusionConduit = "relic_earth_infusion_conduit";
        // 沿用原 ID 以保证老存档与芯片兼容，物品已调整为「古代秘银天平」
        public const string EarthImperialSeal = "relic_earth_imperial_seal";
        public const string EarthLostCrown = "relic_earth_lost_crown";
        public const string EarthMiningHorn = "relic_earth_mining_horn";
        public const string EarthRuneRings = "relic_earth_rune_rings";

        // ---- 2 种地下赌石局专属暗标孤品（仅切石掮客 VIP 暗标场产出，不可仿制） ----
        public const string BrokerIceStarDiamond = "relic_broker_ice_star_diamond";
        public const string BrokerEarthMagmaCrystal = "relic_broker_earth_magma_crystal";
    }
}
