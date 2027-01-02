using System;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;
using RelicArchive.Story;
using RelicArchive.Supply;

namespace RelicArchive.Core
{
    /// <summary>
    /// 注册开局职业「遗物切石师」与 4 个遗物向开局特性（古代眷顾者、古物执念、轻手巧匠、冒失切工）。
    /// 注意：OnEnable 中仅注册延迟求值的 Func&lt;string&gt; 文本委托与 Harmony 补丁，不提前触发本地化或存档静态初始化。
    /// </summary>
    public sealed class RelicScenarioModule : IRelicModule
    {
        public const string ScenarioId = "relic_restorer";

        public const string PerkAncientFavored = "relic_perk_ancient_favored";
        public const string PerkRelicObsession = "relic_perk_relic_obsession";
        public const string PerkSteadyHands = "relic_perk_steady_hands";
        public const string PerkClumsyCutter = "relic_perk_clumsy_cutter";

        private const string ObsessionFeatureId = "relicObsessionSellPenalty";
        private const string StarterUnlockedKey = "relic_starter_unlocked";
        private const int StartingCashPenalty = 200;

        private Harmony harmony;

        public string ModuleName => "Scenario";

        public static bool HasAncientFavoredPerk()
        {
            return PlayerStore.Instance != null
                && PlayerStore.Instance.startingPerks != null
                && ModHelper.IsStartingPerkActive(PerkAncientFavored);
        }

        public static bool HasRelicObsessionPerk()
        {
            return PlayerStore.Instance != null
                && PlayerStore.Instance.startingPerks != null
                && ModHelper.IsStartingPerkActive(PerkRelicObsession);
        }

        public static bool HasSteadyHandsPerk()
        {
            return PlayerStore.Instance != null
                && PlayerStore.Instance.startingPerks != null
                && ModHelper.IsStartingPerkActive(PerkSteadyHands);
        }

        public static bool HasClumsyCutterPerk()
        {
            return PlayerStore.Instance != null
                && PlayerStore.Instance.startingPerks != null
                && ModHelper.IsStartingPerkActive(PerkClumsyCutter);
        }

        public void RegisterItems(ModItemDirectory directory)
        {
        }

        public void OnEnable()
        {
            harmony = new Harmony("com.relicarchive.scenario");
            InstallPatches(harmony);
            RegisterScenarioAndPerks();
        }

        public void OnDisable()
        {
            string modId = ModContext.ModId;
            if (!string.IsNullOrEmpty(modId))
            {
                ModHelper.RemoveStartingScenarios(modId);
                ModHelper.RemoveStartingPerks(modId);
            }
            harmony?.UnpatchAll(harmony.Id);
            harmony = null;
        }

        public void OnGameReady()
        {
        }

        private static void RegisterScenarioAndPerks()
        {
            string modId = ModContext.ModId;
            if (string.IsNullOrEmpty(modId))
            {
                return;
            }

            string scenarioIconKey = modId + ":relic_scenario_restorer";

            ModHelper.AddStartingScenario(
                modId,
                ScenarioId,
                () => LocUtil.Get("scenario_relic_restorer_title", "遗物切石师"),
                () => LocUtil.Get("scenario_relic_restorer_desc", "在导师找到你之前，你曾在旧时代遗迹边缘打过几年下手，靠切开封存块和倒腾残片勉强糊口。如今接手店铺，你仍保留着那台便携切开机、备用电池和几块浅层封存块。"),
                new Func<string>[]
                {
                    () => LocUtil.Get("scenario_relic_restorer_gear_1", "《旧时代遗物指南》"),
                    () => LocUtil.Get("scenario_relic_restorer_gear_2", "额外设备（遗物切开机、电池、封块灯牌）"),
                    () => LocUtil.Get("scenario_relic_restorer_gear_3", "初始拥有一批一阶段封存块"),
                    () => LocUtil.Get("scenario_relic_restorer_gear_4", "初始资金更少")
                },
                OnScenarioStart,
                iconKey: scenarioIconKey,
                tag: () => LocUtil.Get("scenario_relic_restorer_tag", "进阶开局"),
                tagTone: StartingScenario.TagTone.Warning,
                skipIntro: true);

            ModHelper.AddStartingPerk(
                modId,
                PerkAncientFavored,
                cost: 2,
                type: StartingPerk.StartingPerkType.POSITIVE,
                name: () => LocUtil.Get("perk_relic_ancient_favored_name", "古代眷顾者"),
                description: () => LocUtil.Get("perk_relic_ancient_favored_desc", "切开封存块时，空块概率减半，且高一档遗物的产出概率提升。"),
                iconKey: modId + ":" + PerkAncientFavored);

            ModHelper.AddStartingPerk(
                modId,
                PerkRelicObsession,
                cost: -2,
                type: StartingPerk.StartingPerkType.NEGATIVE,
                name: () => LocUtil.Get("perk_relic_obsession_name", "古物执念"),
                description: () => LocUtil.Get("perk_relic_obsession_desc", "你不舍得轻易割爱——出售遗物时的成交价降低 10%。"),
                iconKey: modId + ":" + PerkRelicObsession);

            ModHelper.AddStartingPerk(
                modId,
                PerkSteadyHands,
                cost: 1,
                type: StartingPerk.StartingPerkType.POSITIVE,
                name: () => LocUtil.Get("perk_relic_steady_hands_name", "轻手巧匠"),
                description: () => LocUtil.Get("perk_relic_steady_hands_desc", "切开封存块时的切损率降低 5%（最低 0%）。"),
                iconKey: modId + ":" + PerkSteadyHands,
                incompatiblePerks: new[] { PerkClumsyCutter });

            ModHelper.AddStartingPerk(
                modId,
                PerkClumsyCutter,
                cost: -2,
                type: StartingPerk.StartingPerkType.NEGATIVE,
                name: () => LocUtil.Get("perk_relic_clumsy_cutter_name", "冒失切工"),
                description: () => LocUtil.Get("perk_relic_clumsy_cutter_desc", "切开封存块时的切损率提高 10%。"),
                iconKey: modId + ":" + PerkClumsyCutter,
                incompatiblePerks: new[] { PerkSteadyHands });
        }

        private static int GetStartingBlockCountForDifficulty()
        {
            string diffId = Difficulty.Current != null ? Difficulty.Current.id : "normal";
            if (string.Equals(diffId, "cozy", StringComparison.OrdinalIgnoreCase))
            {
                return 6;
            }
            if (string.Equals(diffId, "hard", StringComparison.OrdinalIgnoreCase)
                || string.Equals(diffId, "challenge", StringComparison.OrdinalIgnoreCase))
            {
                return 2;
            }
            return 4;
        }

        private static void OnScenarioStart()
        {
            if (PlayerStore.Instance == null || EmporiumEntry.Instance == null || EmporiumEntry.Instance.invElement == null)
            {
                return;
            }

            GameInventory inv = EmporiumEntry.Instance.invElement;

            // 资金与原版水商/拾荒者一致（-200，租金不变）
            PlayerStore.Instance.playerCash -= StartingCashPenalty;

            // 发放切开机、标准电池（对标水产农夫 50 kJ，优先塞入切开机内）与遗物指南
            GameItem cutter = TrySpawnItem(RelicItemIds.CutterMachine);
            try
            {
                GameItem battery = PreBuiltItemHelper.EnergyCredit(50);
                if (battery != null)
                {
                    bool inserted = cutter != null && GraphUtils.TryAcceptAll(cutter, battery) > 0;
                    if (!inserted)
                    {
                        GraphUtils.EmporiumTryAdd(inv, battery);
                    }
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicScenarioModule spawn battery failed: " + ex);
            }
            if (cutter != null)
            {
                GraphUtils.EmporiumTryAdd(inv, cutter);
            }
            TrySpawnToInv(inv, RelicItemIds.RelicSign);
            TrySpawnToInv(inv, RelicItemIds.RelicGuide);
            TrySpawnToInv(inv, RelicItemIds.RelicEncyclopedia);
            RelicQuestState.MarkResearcherGiftedEncyclopedia();
            RelicEncyclopediaService.RefreshEntryData();

            // 按难度发放一阶段封存块（寒星 / 地脉各半）
            int totalBlocks = GetStartingBlockCountForDifficulty();
            int iceCount = totalBlocks / 2;
            int earthCount = totalBlocks - iceCount;
            for (int i = 0; i < iceCount; i++)
            {
                TrySpawnToInv(inv, RelicItemIds.IceBlock1);
            }
            for (int i = 0; i < earthCount; i++)
            {
                TrySpawnToInv(inv, RelicItemIds.EarthBlock1);
            }

            // 标记王尔德起步套组已解锁，防止重复购买并同步解锁遗物工坊
            RelicSaveData.SetBool(StarterUnlockedKey, true);
            try
            {
                if (!ModHelper.IsNetworkUpgradeUnlocked(WildeMinerService.StarterPackUpgradeId))
                {
                    NetworkUpgrade.MarkUnlockedSilently(WildeMinerService.StarterPackUpgradeId);
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Log("RelicScenarioModule MarkUnlockedSilently skipped: " + ex.Message);
            }

            ModContext.Log?.Log($"Started '{ScenarioId}': cash -{StartingCashPenalty}, blocks={totalBlocks} (ice={iceCount}, earth={earthCount}).");
        }

        private static GameItem TrySpawnItem(string itemId)
        {
            try
            {
                return ItemSpawner.Spawn(itemId);
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error($"RelicScenarioModule spawn '{itemId}' failed: {ex}");
                return null;
            }
        }

        private static void TrySpawnToInv(GameInventory inv, string itemId)
        {
            GameItem item = TrySpawnItem(itemId);
            if (item != null)
            {
                try
                {
                    GraphUtils.EmporiumTryAdd(inv, item);
                }
                catch (Exception ex)
                {
                    ModContext.Log?.Error($"RelicScenarioModule add '{itemId}' to inv failed: {ex}");
                }
            }
        }

        private static void InstallPatches(Harmony h)
        {
            try
            {
                var method = AccessTools.Method(typeof(GameItem), nameof(GameItem.OnAddedToWeightedArea), new[] { typeof(bool) });
                if (method != null)
                {
                    h.Patch(method, postfix: new HarmonyMethod(typeof(RelicScenarioModule), nameof(OnAddedToWeightedAreaPostfix)));
                }

                var mentorMethod = AccessTools.Method(typeof(StoreClientDialogList), nameof(StoreClientDialogList.MentorIntroDialog));
                if (mentorMethod != null)
                {
                    h.Patch(mentorMethod, postfix: new HarmonyMethod(typeof(RelicScenarioModule), nameof(MentorIntroDialogPostfix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicScenarioModule InstallPatches failed: " + ex);
            }
        }

        private static void MentorIntroDialogPostfix(ref Dialogue __result)
        {
            try
            {
                if (!ModHelper.IsStartingScenario(ScenarioId))
                {
                    return;
                }

                string mentorName = LocHelper.GetLocalizedClientName("name_mentor");
                Dialogue d = new Dialogue();
                d.SetText(mentorName, LocUtil.Get("dlg_mentor_relic_1", "你把以前在遗迹边缘干活的那套切石家伙也带来啦？挺好，至少省了一笔置办机器的钱。"))
                    .NextDialogue()
                    .SetText(mentorName, LocUtil.Get("dlg_mentor_relic_2", "电池我已经帮你塞进切开机里了，手头那几块浅层封存块刚好够你开张试手。"))
                    .NextDialogue()
                    .SetText(mentorName, LocUtil.Get("dlg_mentor_relic_3", "不过别光顾着埋头切石头——店里的日常买卖和收货门道，还是得先记住。这两份笔记你收好。"))
                    .SetEndAction(delegate
                    {
                        PlayerStore.Instance.AddDirectSellingItemToTable(IntelHelper.CreateMentorNoteBasicTrading(), isOwend: true);
                        PlayerStore.Instance.AddDirectSellingItemToTable(IntelHelper.CreateMentorNoteFood(), isOwend: true);
                        TutorialUIManager.Instance.OnMentorDone();
                    })
                    .NextDialogue()
                    .SetText(mentorName, LocUtil.Get("dlg_mentor_relic_4", "切出来的遗物别急着贱卖，摆橱窗里多吸引点识货的买家。祝你好运，孩子。"))
                    .NextDialogue()
                    .SetText("PLAYER", LocUtil.Get("dlg_mentor_relic_player", "谢了，师傅。我会照顾好这家店的。"))
                    .SetEndAction(delegate
                    {
                        PlayerStore.Instance.DismissCurrentClient(callNextWhenPossible: false);
                        DialogSettingUIManager.Instance.OpenUI();
                    });
                __result = d;
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicScenarioModule MentorIntroDialogPostfix failed: " + ex);
            }
        }

        private static void OnAddedToWeightedAreaPostfix(GameItem __instance)
        {
            try
            {
                if (__instance == null
                    || PlayerStore.Instance == null
                    || PlayerStore.Instance.currentClientInstance == null
                    || !HasRelicObsessionPerk()
                    || !GeneralHelper.IsItemOwned(__instance)
                    || !RelicStateHelper.IsRelic(__instance))
                {
                    return;
                }

                StoreClient client = PlayerStore.Instance.currentClientInstance.GetClientBlueprint();
                if (client == null
                    || (client.clientIntent != StoreClient.ClientIntent.BUY
                        && client.clientIntent != StoreClient.ClientIntent.SELLNBUY))
                {
                    return;
                }

                if (__instance.FindItemFeatureByID(ObsessionFeatureId) != null)
                {
                    return;
                }

                ItemFeature feature = new ItemFeature(ItemFeature.FeatureType.TemporarySelling);
                feature.identifier = ObsessionFeatureId;
                feature.category = ObsessionFeatureId;
                feature.valueStage = ItemFeature.ValueStage.Market;
                string label = LocUtil.Get("feat_relic_obsession_penalty", "古物执念");
                feature.SetPublicDisplay(label);
                feature.SetActualDisplay(label);
                feature.isFeatureMatch = true;
                feature.SetPreExposedValueMod(-10);
                __instance.AddItemFeature(feature);
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicScenarioModule OnAddedToWeightedAreaPostfix failed: " + ex);
            }
        }
    }
}
