namespace RelicArchive.Core
{
    /// <summary>
    /// 全模组本地化文本键常量表：集中管理文案 Key，配合 Localization/zh.csv 与 en.csv 实现文案变量化。
    /// </summary>
    public static class RelicTextKeys
    {
        // ===== 通用分类与品质 =====
        public const string CatTechIce = "cat_tech_ice";
        public const string CatHistoryEarth = "cat_history_earth";
        public const string TierLow = "tier_low";
        public const string TierMid = "tier_mid";
        public const string TierHigh = "tier_high";
        public const string TierTop = "tier_top";
        public const string QualityDamaged = "quality_damaged";
        public const string QualityCounterfeit = "quality_counterfeit";
        public const string QualityNormal = "quality_normal";
        public const string QualityPerfect = "quality_perfect";

        // ===== 机器状态文案 =====
        public const string MachineCutterLevel = "machine_cutter_level";
        public const string MachineCutterSpeed = "machine_cutter_speed";
        public const string MachineCutterCutting = "machine_cutter_cutting";
        public const string MachineCutterNoPowerProg = "machine_cutter_nopower_prog";
        public const string MachineCutterReady = "machine_cutter_ready";
        public const string MachineCutterNoPowerWork = "machine_cutter_nopower_work";
        public const string MachineCutterIdle = "machine_cutter_idle";

        public const string MachineAgingHeader = "machine_aging_header";
        public const string MachineAgingIdle = "machine_aging_idle";
        public const string MachineAgingRunning = "machine_aging_running";
        public const string MachineAgingNoPower = "machine_aging_nopower";

        public const string MachineRefurbRecipePerfect = "machine_refurb_recipe_perfect";
        public const string MachineRefurbRecipeNormal = "machine_refurb_recipe_normal";
        public const string MachineRefurbReady = "machine_refurb_ready";
        public const string MachineRefurbNoPower = "machine_refurb_nopower";
        public const string MachineRefurbIdle = "machine_refurb_idle";
        public const string MachineRefurbErrCounterfeit = "machine_refurb_err_counterfeit";
        public const string MachineRefurbErrPerfect = "machine_refurb_err_perfect";
        public const string MachineRefurbErrAlreadyNormal = "machine_refurb_err_already_normal";
        public const string MachineRefurbMissing3 = "machine_refurb_missing_3";
        public const string MachineRefurbMissing2 = "machine_refurb_missing_2";

        public const string MachineFabRunning = "machine_fab_running";
        public const string MachineFabIdle = "machine_fab_idle";
        public const string MachineFabTopBlocked = "machine_fab_top_blocked";
        public const string MachineFabNoPower = "machine_fab_nopower";
        public const string MachineFabMissingMat = "machine_fab_missing_mat";
        public const string MachineFabReady = "machine_fab_ready";

        // ===== 山姆·高与警官 =====
        public const string NpcSamName = "npc_relic_sam_name";
        public const string NpcOfficerName = "npc_relic_officer_name";
        public const string SamGossip1 = "sam_gossip_1";
        public const string SamGossip2 = "sam_gossip_2";
        public const string SamGossip3 = "sam_gossip_3";
        public const string SamBetrayedLine = "sam_betrayed_line";
        public const string SamStage0Line1 = "sam_stage0_line1";
        public const string SamStage0Line2 = "sam_stage0_line2";
        public const string SamStage1Line1 = "sam_stage1_line1";
        public const string SamStage1Line2 = "sam_stage1_line2";
        public const string SamStage1Line3 = "sam_stage1_line3";
        public const string SamStage2Line1 = "sam_stage2_line1";
        public const string SamStage2Line2 = "sam_stage2_line2";
        public const string SamChoiceUnlockPlayer = "sam_choice_unlock_player";
        public const string SamChoiceUnlockBtn = "sam_choice_unlock_btn";
        public const string SamChoiceSkip = "sam_choice_skip";
        public const string SamUnlockNoCash = "sam_unlock_no_cash";
        public const string SamUnlockSuccess = "sam_unlock_success";
        public const string SamSkipReply = "sam_skip_reply";
        public const string OfficerGreet = "officer_greet";
        public const string OfficerChoiceSeenPlayer = "officer_choice_seen_player";
        public const string OfficerChoiceSeenBtn = "officer_choice_seen_btn";
        public const string OfficerChoiceUnseenPlayer = "officer_choice_unseen_player";
        public const string OfficerChoiceUnseenBtn = "officer_choice_unseen_btn";
        public const string OfficerSeenReply = "officer_seen_reply";
        public const string OfficerUnseenReply = "officer_unseen_reply";

        // ===== 上层区收藏家 =====
        public const string NpcCollectorName = "npc_relic_collector_name";
        public const string CollectorStage0Greet = "collector_stage0_greet";
        public const string CollectorStage0Task = "collector_stage0_task";
        public const string CollectorStage1Greet = "collector_stage1_greet";
        public const string CollectorStage1Task = "collector_stage1_task";
        public const string CollectorStage2Greet = "collector_stage2_greet";
        public const string CollectorStage2Task = "collector_stage2_task";
        public const string CollectorChoiceSubmit = "collector_choice_submit";
        public const string CollectorChoiceRefresh = "collector_choice_refresh";
        public const string CollectorChoiceBrowse = "collector_choice_browse";
        public const string CollectorMissing = "collector_missing";
        public const string CollectorSubmitReply = "collector_submit_reply";
        public const string CollectorRefreshReply = "collector_refresh_reply";
        public const string CollectorBrowseReply = "collector_browse_reply";

        // ===== 旧时代研究家 =====
        public const string NpcResearcherName = "npc_relic_researcher_name";
        public const string ResearcherNeedUnlock = "researcher_need_unlock";
        public const string ResearcherAllDone = "researcher_all_done";
        public const string ResearcherStage0 = "researcher_stage0";
        public const string ResearcherStage1 = "researcher_stage1";
        public const string ResearcherStage2 = "researcher_stage2";
        public const string ResearcherChoiceSubmit = "researcher_choice_submit";
        public const string ResearcherChoiceSkip = "researcher_choice_skip";
        public const string ResearcherMissing = "researcher_missing";
        public const string ResearcherComplete0 = "researcher_complete_0";
        public const string ResearcherComplete1 = "researcher_complete_1";
        public const string ResearcherComplete2 = "researcher_complete_2";
        public const string ResearcherSkipReply = "researcher_skip_reply";
        public const string ResearcherChoiceRebuy = "researcher_choice_rebuy";
        public const string ResearcherRebuyIntro = "researcher_rebuy_intro";
        public const string ResearcherRebuyEmpty = "researcher_rebuy_empty";
        public const string ResearcherRebuyAllOwned = "researcher_rebuy_all_owned";
        public const string ResearcherRebuyBtn = "researcher_rebuy_btn";
        public const string ResearcherRebuyNoCash = "researcher_rebuy_no_cash";
        public const string ResearcherRebuySuccess = "researcher_rebuy_success";
        public const string ResearcherRebuyCancel = "researcher_rebuy_cancel";
        public const string ResearcherChoiceBuyTopChips = "researcher_choice_buy_top_chips";
        public const string ResearcherBuyTopChipsReply = "researcher_buy_top_chips_reply";

        // ===== 顽固贵族 / 罗兰奇遇 =====
        public const string NpcNobleMaleName = "npc_relic_noble_male_name";
        public const string NpcNobleGirlName = "npc_relic_noble_girl_name";
        public const string NobleStage0Line1 = "noble_stage0_line1";
        public const string NobleStage0Line2 = "noble_stage0_line2";
        public const string NobleStage1Greet = "noble_stage1_greet";
        public const string NobleStage1ChoiceSubmit = "noble_stage1_choice_submit";
        public const string NobleStage1ChoiceWait = "noble_stage1_choice_wait";
        public const string NobleStage1Missing = "noble_stage1_missing";
        public const string NobleStage1Success = "noble_stage1_success";
        public const string NobleStage1WaitBtn = "noble_stage1_wait_btn";
        public const string NobleStage1WaitReply = "noble_stage1_wait_reply";
        public const string NobleStage2Greet = "noble_stage2_greet";
        public const string NobleStage2ChoiceFood = "noble_stage2_choice_food";
        public const string NobleStage2ChoicePass = "noble_stage2_choice_pass";
        public const string NobleStage2ChoiceFoodBtn = "noble_stage2_choice_food_btn";
        public const string NobleStage2NoFood = "noble_stage2_no_food";
        public const string NobleStage2FoodSuccess = "noble_stage2_food_success";
        public const string NobleStage2PassBtn = "noble_stage2_pass_btn";
        public const string NobleStage2PassReply = "noble_stage2_pass_reply";
        public const string NobleStage3Greet = "noble_stage3_greet";
        public const string NobleStage4Greet = "noble_stage4_greet";
        public const string NobleStage4ChoiceA = "noble_stage4_choice_a";
        public const string NobleStage4ChoiceB = "noble_stage4_choice_b";
        public const string NobleStage4ReplyA = "noble_stage4_reply_a";
        public const string NobleStage4ReplyB = "noble_stage4_reply_b";
        public const string NobleStage5Greet = "noble_stage5_greet";
        public const string NobleStage5ChoicePay = "noble_stage5_choice_pay";
        public const string NobleStage5ChoicePlay = "noble_stage5_choice_play";
        public const string NobleStage5ChoiceLater = "noble_stage5_choice_later";
        public const string NobleStage5NoCash = "noble_stage5_no_cash";
        public const string NobleStage5PaySuccess = "noble_stage5_pay_success";
        public const string NobleStage5PlayBtn = "noble_stage5_play_btn";
        public const string NobleStage5PlayReply = "noble_stage5_play_reply";
        public const string NobleStage5LaterReply = "noble_stage5_later_reply";
        public const string NobleStage6Greet = "noble_stage6_greet";
        public const string NobleStage6ChoiceBuy = "noble_stage6_choice_buy";
        public const string NobleStage6ChoiceSkip = "noble_stage6_choice_skip";
        public const string NobleStage6NoCash = "noble_stage6_no_cash";
        public const string NobleStage6BuySuccess = "noble_stage6_buy_success";
        public const string NobleStage6SkipReply = "noble_stage6_skip_reply";

        // ===== 遗物买家 =====
        public const string NpcBuyerNormalName = "npc_relic_buyer_normal_name";
        public const string NpcBuyerUpperName = "npc_relic_buyer_upper_name";
        public const string NpcBuyerWealthyName = "npc_relic_buyer_wealthy_name";
        public const string BuyerNormalGreet = "buyer_normal_greet";
        public const string BuyerUpperGreet = "buyer_upper_greet";
    }
}
