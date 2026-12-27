using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Story
{
    /// <summary>
    /// 超古代互换骰子双结局支线（希尔薇 × 露比）：
    /// - Stage 0（Day >= 8，未持有骰子前）：希尔薇与露比各自最多来访 2 次混脸熟；露比走原版 0 预算食物捐赠流程。
    /// - Stage 1（持有超古代互换骰子后）：希尔薇上门出 1500 信用点买走骰子。
    /// - Stage 2（买走后 2 天）：辣妹身体·希尔薇魂，预算 80-150，只买食物。
    /// - Stage 3（Stage 2 后 1 天）：大小姐身体·露比魂，预算 2600-3000，收购食物与遗物（拒收违禁品/烟/酒）。
    /// - Stage 4 Part 1（Stage 3 后 2 天）：希尔薇魂再次来买食物（90-160），告知明天摊牌。
    /// - Stage 4 Part 2（次日二选一）：
    ///   - 劝露比换回身体（stage = 5）：露比妥协离店，次日（或测试器呼叫希尔薇）由希尔薇本尊归还骰子并解锁真假双向转换。
    ///   - 支持露比销毁骰子（stage = 6）：露比魂（大小姐身）每 4 天（day % 4 == 2）来访，并同步召唤 1 名上层区豪客。
    /// </summary>
    internal static class SwapDiceStory
    {
        public const string SylvieClientId = "relic_swap_sylvie";
        public const string RubyClientId = "relic_swap_ruby";
        public const string RichGuestClientId = "relic_swap_rich_guest";

        private const string StageKey = "swap_dice_stage";
        private const string StageDayKey = "swap_dice_stage_day";
        private const string SylvieVisitDayKey = "swap_dice_sylvie_visit_day";
        private const string RubyVisitDayKey = "swap_dice_ruby_visit_day";
        private const string SylvieIntroCountKey = "swap_dice_sylvie_intro_cnt";
        private const string RubyIntroCountKey = "swap_dice_ruby_intro_cnt";
        private const string SylvieStage0MetKey = "swap_dice_sylvie_s0_met";
        private const string RubyStage0MetKey = "swap_dice_ruby_s0_met";
        private const string RubyStage0DonatedKey = "swap_dice_ruby_s0_donated";
        private const string SwapDiceReturnedKey = "swap_dice_returned";
        private const string EndingATurnKey = "swap_dice_ending_a_turn";
        private const string EndingASylvieFirstKey = "swap_dice_ending_a_sylvie_first";
        private const string EndingARubyFirstKey = "swap_dice_ending_a_ruby_first";
        private const string EndingBRubyFirstKey = "swap_dice_ending_b_ruby_first";
        private const string DiceSwapCooldownDayKey = "swap_dice_swap_cooldown_day";
        private const int DiceBuyPrice = 1500;
        public const int DiceSwapCooldownDays = 4;

        private static bool patchesInstalled;

        public static int GetStage() => RelicSaveData.GetInt(StageKey, 0);

        public static bool IsDiceReturned() => RelicSaveData.GetBool(SwapDiceReturnedKey, false);

        public static int GetDiceCooldownRemainingDays()
        {
            int today = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            int lastDay = RelicSaveData.GetInt(DiceSwapCooldownDayKey, -99);
            return Math.Max(0, DiceSwapCooldownDays - (today - lastDay));
        }

        public static void SetStage(int stage, int day = -1)
        {
            RelicSaveData.SetInt(StageKey, stage);
            if (day >= 0)
            {
                RelicSaveData.SetInt(StageDayKey, day);
            }
        }

        public static void InstallPatches(Harmony harmony)
        {
            if (harmony == null || patchesInstalled)
            {
                return;
            }
            try
            {
                var mayMethod = AccessTools.Method(typeof(GameItem), nameof(GameItem.MayTarget), new[] { typeof(GameItem) });
                var canMethod = AccessTools.Method(typeof(GameItem), nameof(GameItem.CanTarget), new[] { typeof(GameItem) });
                var targetMethod = AccessTools.Method(typeof(GameItem), nameof(GameItem.Target), new[] { typeof(GameItem) });

                if (mayMethod != null)
                {
                    harmony.Patch(mayMethod, postfix: new HarmonyMethod(typeof(SwapDiceStory), nameof(MayTargetPostfix)));
                }
                if (canMethod != null)
                {
                    harmony.Patch(canMethod, postfix: new HarmonyMethod(typeof(SwapDiceStory), nameof(CanTargetPostfix)));
                }
                if (targetMethod != null)
                {
                    harmony.Patch(targetMethod, prefix: new HarmonyMethod(typeof(SwapDiceStory), nameof(OnTargetPrefix)));
                }
                patchesInstalled = true;
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("SwapDiceStory InstallPatches failed: " + ex);
            }
        }

        public static void RegisterClientFactories()
        {
            if (StoreClientListDict.storeClientDict == null)
            {
                return;
            }
            if (!StoreClientListDict.storeClientDict.ContainsKey(SylvieClientId))
            {
                StoreClientListDict.storeClientDict[SylvieClientId] = CreateSylvieClient;
            }
            if (!StoreClientListDict.storeClientDict.ContainsKey(RubyClientId))
            {
                StoreClientListDict.storeClientDict[RubyClientId] = CreateRubyClient;
            }
            if (!StoreClientListDict.storeClientDict.ContainsKey(RichGuestClientId))
            {
                StoreClientListDict.storeClientDict[RichGuestClientId] = CreateUpperRichGuest;
            }
        }

        public static void TrySpawnVisitors(StoreClientManager manager, int day)
        {
            if (manager == null || StoreStation.Instance == null || PlayerStore.Instance == null)
            {
                return;
            }

            int stage = GetStage();
            int stageDay = RelicSaveData.GetInt(StageDayKey, day);

            // Stage 0 -> 若已持有超古代互换骰子，直接触发 Stage 1（希尔薇上门收购）
            if (stage == 0)
            {
                if (FindOwnedDice() != null)
                {
                    if (RelicSaveData.GetInt(SylvieVisitDayKey, -1) != day)
                    {
                        RelicSaveData.SetInt(SylvieVisitDayKey, day);
                        manager.TryAddClient(CreateSylvieClient(), noDuplicate: true);
                    }
                    return;
                }

                if (day < 8)
                {
                    return;
                }

                int sylvieCnt = RelicSaveData.GetInt(SylvieIntroCountKey, 0);
                int rubyCnt = RelicSaveData.GetInt(RubyIntroCountKey, 0);
                if (sylvieCnt < 2 && day % 4 == 1 && RelicSaveData.GetInt(SylvieVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(SylvieVisitDayKey, day);
                    RelicSaveData.SetInt(SylvieIntroCountKey, sylvieCnt + 1);
                    manager.TryAddClient(CreateSylvieClient(), noDuplicate: true);
                }
                else if (rubyCnt < 2 && day % 4 == 3 && RelicSaveData.GetInt(RubyVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(RubyVisitDayKey, day);
                    RelicSaveData.SetInt(RubyIntroCountKey, rubyCnt + 1);
                    manager.TryAddClient(CreateRubyClient(), noDuplicate: true);
                }
                return;
            }

            // Stage 1 -> 买走骰子后 2 天，辣妹身·希尔薇魂来访
            if (stage == 1 && day >= stageDay + 2)
            {
                if (RelicSaveData.GetInt(RubyVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(RubyVisitDayKey, day);
                    manager.TryAddClient(CreateRubyClient(), noDuplicate: true);
                }
                return;
            }

            // Stage 2 -> Stage 2 后 1 天，大小姐身·露比魂来访
            if (stage == 2 && day >= stageDay + 1)
            {
                if (RelicSaveData.GetInt(SylvieVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(SylvieVisitDayKey, day);
                    manager.TryAddClient(CreateSylvieClient(), noDuplicate: true);
                }
                return;
            }

            // Stage 3 -> Stage 3 后 2 天，希尔薇魂再次来访
            if (stage == 3 && day >= stageDay + 2)
            {
                if (RelicSaveData.GetInt(RubyVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(RubyVisitDayKey, day);
                    manager.TryAddClient(CreateRubyClient(), noDuplicate: true);
                }
                return;
            }

            // Stage 4 -> 次日露比魂带着骰子摊牌抉择
            if (stage == 4 && day >= stageDay + 1)
            {
                if (RelicSaveData.GetInt(SylvieVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(SylvieVisitDayKey, day);
                    manager.TryAddClient(CreateSylvieClient(), noDuplicate: true);
                }
                return;
            }

            // Ending A (stage == 5): 若尚未归还骰子，次日由希尔薇本尊上门归还
            if (stage == 5 && !IsDiceReturned())
            {
                if (day >= stageDay + 1 && RelicSaveData.GetInt(SylvieVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(SylvieVisitDayKey, day);
                    manager.TryAddClient(CreateSylvieClient(), noDuplicate: true);
                }
                return;
            }

            // Ending A (stage == 5, 已归还骰子): 希尔薇与露比每 3 天轮流来访 1 次
            if (stage == 5 && day % 3 == 0)
            {
                bool sylvieTurn = RelicSaveData.GetInt(EndingATurnKey, 0) == 0;
                if (sylvieTurn && RelicSaveData.GetInt(SylvieVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(SylvieVisitDayKey, day);
                    RelicSaveData.SetInt(EndingATurnKey, 1);
                    manager.TryAddClient(CreateSylvieClient(), noDuplicate: true);
                }
                else if (!sylvieTurn && RelicSaveData.GetInt(RubyVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(RubyVisitDayKey, day);
                    RelicSaveData.SetInt(EndingATurnKey, 0);
                    manager.TryAddClient(CreateRubyClient(), noDuplicate: true);
                }
                return;
            }

            // Ending B (stage == 6): 露比魂（大小姐身）定期扫货，并当天同步触发 1 名上层区豪客
            if (stage == 6)
            {
                if (day % 4 == 2 && RelicSaveData.GetInt(SylvieVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(SylvieVisitDayKey, day);
                    manager.TryAddClient(CreateSylvieClient(), noDuplicate: true);
                    manager.TryAddClient(CreateUpperRichGuest(), noDuplicate: false);
                }
            }
        }

        public static StoreClient CreateSylvieClient()
        {
            int stage = GetStage();
            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;

            if (stage == 0 && FindOwnedDice() != null)
            {
                return BuildStage1BuyDice(day);
            }
            if (stage == 2)
            {
                return BuildStage3RubyInSylvieBody(day);
            }
            if (stage == 4)
            {
                return BuildStage4Choice(day);
            }
            if (stage == 5)
            {
                return IsDiceReturned() ? BuildEndingASylvie() : BuildEndingASylvieReturnDice(day);
            }
            if (stage == 6)
            {
                return BuildEndingBRubyInSylvie();
            }

            return BuildStage0Sylvie();
        }

        public static StoreClient CreateRubyClient()
        {
            int stage = GetStage();
            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;

            if (stage == 1)
            {
                return BuildStage2SylvieInRubyBody(day);
            }
            if (stage == 3)
            {
                return BuildStage4Part1SylvieInRubyBody(day);
            }
            if (stage == 5)
            {
                return BuildEndingARuby();
            }

            return BuildStage0Ruby();
        }

        private static GameItem FindOwnedDice()
        {
            return RelicQuestState.FindAuthenticOwnedRelic(RelicItemIds.AncientSoulDice)
                ?? FindAnyOwnedDice();
        }

        private static GameItem FindAnyOwnedDice()
        {
            if (EmporiumEntry.Instance == null)
            {
                return null;
            }
            var all = EmporiumEntry.Instance.GetAllOwnedItems();
            if (all == null)
            {
                return null;
            }
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && all[i].identifier == RelicItemIds.AncientSoulDice)
                {
                    return all[i];
                }
            }
            return null;
        }

        private static StoreClient CreateShell(
            string id,
            string displayName,
            string spriteName,
            bool isUpper,
            int budget,
            Func<GameItem, bool> acceptRule,
            bool acceptMarkup = true)
        {
            StoreClient client = new StoreClient();
            client.identifier = id;
            client.displayName = displayName;
            client.spriteName = spriteName;
            client.clientFaction = isUpper ? "FACTION_UPPER_LEVEL" : "FACTION_LOWER_LEVEL";
            if (isUpper)
            {
                StoreClientFactionSetup.InitUpperLevelCitizen(client);
            }
            else
            {
                StoreClientFactionSetup.InitLowerLevelCitizen(client);
            }

            client.clientIntent = StoreClient.ClientIntent.BUY;
            client.dismissable = true;
            client.isOfferWholesale = false;
            client.isBargainAvailable = false;
            client.acceptRetailMarkup = acceptMarkup;
            client.tradeReputationMultiplier = 0.0;
            if (budget > 0)
            {
                client.SetBudget(budget);
            }
            client.clientBuyingTagList.Clear();

            if (acceptRule != null)
            {
                client.willAcceptItem = (Func<GameItem, bool>)Delegate.Combine(
                    client.willAcceptItem,
                    acceptRule);
            }

            return client;
        }

        private static bool IsFoodItem(GameItem item)
        {
            return item != null && (item.IsGameItemType("FOOD") || item.IsTag("FOOD_TAG"));
        }

        private static bool IsFoodOrRelicNonContraband(GameItem item)
        {
            if (item == null || ContrabandHelper.IsContraband(item))
            {
                return false;
            }
            return IsFoodItem(item) || RelicStateHelper.IsRelic(item);
        }

        private static StoreClient BuildStage0Sylvie()
        {
            string name = LocUtil.Get("npc_swap_sylvie_name", "希尔薇");
            string sprite = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.SylvieNormal, SpriteDict.GetRandomUpperFemaleSpriteName());
            int budget = UnityEngine.Random.Range(900, 1301);
            StoreClient client = CreateShell(SylvieClientId, name, sprite, isUpper: true, budget: budget, RelicStateHelper.IsRelic);

            bool hasMet = RelicSaveData.GetBool(SylvieStage0MetKey, false);
            string line = !hasMet
                ? LocUtil.Get("swap_s0_sylvie_first", "听说下层区有家小店偶尔能淘到些有意思的旧时代物件，我路过进来看看。")
                : LocUtil.Get("swap_s0_sylvie_repeat", "又见面了，店主。上次带回去的那件旧物摆在琴房里很合适，今天有新货吗？");

            client.mainDialogue.startAction = (Action)Delegate.Combine(
                client.mainDialogue.startAction,
                (Action)(() => RelicSaveData.SetBool(SylvieStage0MetKey, true)));

            Dialogue tail = RelicDialogueHelper.ChainLines(client.mainDialogue, name, line);
            RelicDialogueHelper.EndWithShop(tail, client);
            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("swap_s0_sylvie_accept", "做工还算精致，就收下摆在琴房吧。") },
                new[] { LocUtil.Get("swap_s0_sylvie_done", "今天就先这样，下次有新鲜玩意儿我再来。") },
                LocUtil.Get("swap_s0_sylvie_wrong", "我对这些没兴趣，我只看旧时代遗物。"));
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildStage0Ruby()
        {
            string name = LocUtil.Get("npc_swap_ruby_name", "露比");
            string sprite = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.RubyNormal, SpriteDict.GetRandomLowerLevelSpriteName());
            StoreClient client = CreateShell(RubyClientId, name, sprite, isUpper: false, budget: 0, IsFoodItem, acceptMarkup: false);
            client.clientIntent = StoreClient.ClientIntent.BUY;
            client.useClientBudget = false;
            if (client.clientItemFeatureBuying == null)
            {
                client.clientItemFeatureBuying = new List<string>();
            }
            if (!client.clientItemFeatureBuying.Contains("bribeDonation"))
            {
                client.clientItemFeatureBuying.Add("bribeDonation");
            }
            client.isBargainAvailable = false;
            client.dismissable = true;

            bool hasMet = RelicSaveData.GetBool(RubyStage0MetKey, false);
            bool hasDonated = RelicSaveData.GetBool(RubyStage0DonatedKey, false);

            string[] lines;
            if (!hasMet)
            {
                lines = new[]
                {
                    LocUtil.Get("swap_s0_ruby_first_1", "老板，打扰一下……我叫露比。"),
                    LocUtil.Get("swap_s0_ruby_first_2", "这两天实在手头紧得揭不开锅了，你店里有没有多余的吃的能接济一点？"),
                    LocUtil.Get("swap_s0_ruby_first_3", "以后我有钱了一定回来报答你！")
                };
            }
            else if (!hasDonated)
            {
                lines = new[]
                {
                    LocUtil.Get("swap_s0_ruby_retry_1", "老板，不好意思又厚着脸皮来碰碰运气了。"),
                    LocUtil.Get("swap_s0_ruby_retry_2", "今天店里有多余的吃的吗？实在不行也没关系。")
                };
            }
            else
            {
                lines = new[]
                {
                    LocUtil.Get("swap_s0_ruby_repeat_1", "老板，真不好意思又来了……上次那口吃的救了我大命。"),
                    LocUtil.Get("swap_s0_ruby_repeat_2", "整条街只有你愿意搭理我，今天还有多余的吃的吗？")
                };
            }

            client.mainDialogue.startAction = (Action)Delegate.Combine(
                client.mainDialogue.startAction,
                (Action)(() => RelicSaveData.SetBool(RubyStage0MetKey, true)));

            client.onDealAccepted = (Action)Delegate.Combine(
                client.onDealAccepted,
                (Action)(() => RelicSaveData.SetBool(RubyStage0DonatedKey, true)));
            client.onItemBought = (Action<GameItem, int>)Delegate.Combine(
                client.onItemBought,
                (Action<GameItem, int>)((item, _) =>
                {
                    item?.RemoveItemFeatureByID("bribeDonation");
                    RelicSaveData.SetBool(RubyStage0DonatedKey, true);
                }));

            Dialogue tail = RelicDialogueHelper.ChainLines(client.mainDialogue, name, lines);
            RelicDialogueHelper.EndWithShop(tail, client);
            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("swap_s0_ruby_donate_thanks", "太谢谢你了老板！这份人情我露比记心里了，以后发达了一定回来照顾你生意！") },
                new[] { LocUtil.Get("swap_s0_ruby_donate_done", "太感激了老板，我这就先走啦！") },
                LocUtil.Get("swap_s0_ruby_wrong", "我现在只想要点吃的垫垫肚子，别的东西我不敢收。"));
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildStage1BuyDice(int day)
        {
            string name = LocUtil.Get("npc_swap_sylvie_name", "希尔薇");
            string sprite = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.SylvieNormal, SpriteDict.GetRandomUpperFemaleSpriteName());
            int budget = UnityEngine.Random.Range(900, 1301);
            StoreClient client = CreateShell(SylvieClientId, name, sprite, isUpper: true, budget: budget, RelicStateHelper.IsRelic);
            client.dismissable = false;

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Format("swap_s1_1", "店主，柜台里那枚刻着奇异纹路的石骰子很特别，我挺喜欢的。"),
                LocUtil.Format("swap_s1_2", "我出 {0} 信用点买下它，如何？", DiceBuyPrice));

            string sellChoice = LocUtil.Format("swap_s1_choice_sell", "成交，{0} 信用点归你了", DiceBuyPrice);
            RelicDialogueHelper.AddBranch(tail, "$", sellChoice, sellChoice, node =>
            {
                GameItem dice = FindOwnedDice();
                if (dice != null)
                {
                    dice.parentInventory?.Expel(dice);
                    dice.Destroy();
                    RelicDialogueHelper.GrantCash(DiceBuyPrice);
                    SetStage(1, day);
                }

                Dialogue after = RelicDialogueHelper.ChainLines(
                    node.NextDialogue(),
                    name,
                    LocUtil.Get("swap_s1_sold", "谢谢，我会好好收着它的。顺便看看你店里还有什么别的遗物吧。"));
                RelicDialogueHelper.EndWithShop(after, client);
            });

            string keepChoice = LocUtil.Get("swap_s1_choice_keep", "这枚骰子暂时不卖，你先看看别的");
            RelicDialogueHelper.AddBranch(tail, null, keepChoice, keepChoice, node =>
            {
                RelicDialogueHelper.EndWithShop(
                    node.NextDialogue().SetText(name, LocUtil.Get("swap_s1_keep", "真可惜……那我先挑点别的遗物好了。")),
                    client);
            });

            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("swap_s0_sylvie_accept", "做工还算精致，就收下摆在琴房吧。") },
                new[] { LocUtil.Get("swap_s0_sylvie_done", "今天就先这样，下次有新鲜玩意儿我再来。") },
                LocUtil.Get("swap_s0_sylvie_wrong", "我对这些没兴趣，我只看旧时代遗物。"));
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildStage2SylvieInRubyBody(int day)
        {
            string name = LocUtil.Get("npc_swap_sylvie_in_ruby_name", "“露比”（希尔薇）");
            string sprite = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.RubySylvieSoul, SpriteDict.GetRandomLowerLevelSpriteName());
            int budget = UnityEngine.Random.Range(80, 151);
            StoreClient client = CreateShell(RubyClientId, name, sprite, isUpper: false, budget: budget, IsFoodItem, acceptMarkup: false);
            client.dismissable = false;

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("swap_s2_1", "店、店主！是我，希尔薇……前天我在街角撞到了露比，结果骰子一亮我们就换了身体！"),
                LocUtil.Get("swap_s2_2", "她这副身体饿得快站不住了，我身上也没带多少零钱……"),
                LocUtil.Get("swap_s2_3", "这骰子是从你店里买走的，能先卖我点吃的，再帮我想想办法吗？"));

            RelicDialogueHelper.EndWithShop(tail, client, () =>
            {
                if (GetStage() == 1)
                {
                    SetStage(2, day);
                }
            });
            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("swap_s2_accept", "太谢谢你了……我先垫垫肚子。") },
                new[] { LocUtil.Get("swap_s2_done", "拜托你了店主，我过两天再来找你……") },
                LocUtil.Get("swap_s2_wrong", "我现在只想买点食物填饱肚子，别的东西真的吃不下……"));
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildStage3RubyInSylvieBody(int day)
        {
            string name = LocUtil.Get("npc_swap_ruby_in_sylvie_name", "“希尔薇”（露比）");
            string sprite = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.SylvieRubySoul, SpriteDict.GetRandomUpperFemaleSpriteName());
            int budget = UnityEngine.Random.Range(2600, 3001);
            StoreClient client = CreateShell(SylvieClientId, name, sprite, isUpper: true, budget: budget, IsFoodOrRelicNonContraband);
            client.dismissable = false;

            // 只有 Stage 0 真正送过食物，才提“接济”；否则改成暴富后回来扫货。
            bool hasDonated = RelicSaveData.GetBool(RubyStage0DonatedKey, false);
            string stage3Line3 = hasDonated
                ? LocUtil.Get("swap_s3_3", "以前穷得揭不开锅时只有你肯接济我，今天好吃的和遗物我都想挑几件！")
                : LocUtil.Get("swap_s3_3_no_donate", "以前路过你这小店连口袋都不敢掏，今天总算有钱了，好吃的和遗物我都想挑几件！");

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("swap_s3_1", "嘿嘿，老板，听出我声音没？是我，露比！"),
                LocUtil.Get("swap_s3_2", "那天撞了一下，我直接住进了上层大别墅，卡里钱怎么花都花不完。"),
                stage3Line3);

            RelicDialogueHelper.EndWithShop(tail, client, () =>
            {
                if (GetStage() == 2)
                {
                    SetStage(3, day);
                }
            });
            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("swap_s3_accept", "爽快！谢啦老板！") },
                new[] { LocUtil.Get("swap_s3_done", "过两天再来看你，老板！") },
                LocUtil.Get("swap_s3_wrong", "我现在只买好吃的和正经旧时代遗物，违禁品可不要。"));
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildStage4Part1SylvieInRubyBody(int day)
        {
            string name = LocUtil.Get("npc_swap_sylvie_in_ruby_name", "“露比”（希尔薇）");
            string sprite = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.RubySylvieSoul, SpriteDict.GetRandomLowerLevelSpriteName());
            int budget = UnityEngine.Random.Range(90, 161);
            StoreClient client = CreateShell(RubyClientId, name, sprite, isUpper: false, budget: budget, IsFoodItem, acceptMarkup: false);
            client.dismissable = false;

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("swap_s4p1_1", "店主，又来打扰了……这两天虽然狼狈，却是我第一次不用被家族礼仪逼着走。"),
                LocUtil.Get("swap_s4p1_2", "可这毕竟不是我的人生，我还是想回到原来的生活。"),
                LocUtil.Get("swap_s4p1_3", "露比说明天会带骰子来听你的意思，谢谢你这几天的照应，先卖我点吃的吧。"));

            RelicDialogueHelper.EndWithShop(tail, client, () =>
            {
                if (GetStage() == 3)
                {
                    SetStage(4, day);
                }
            });
            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("swap_s2_accept", "太谢谢你了……我先垫垫肚子。") },
                new[] { LocUtil.Get("swap_s2_done", "明天就麻烦店主帮我们做个主了……") },
                LocUtil.Get("swap_s2_wrong", "我现在只想买点食物填饱肚子，别的东西真的吃不下……"));
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildStage4Choice(int day)
        {
            string rubySpeaker = LocUtil.Get("npc_swap_ruby_in_sylvie_name", "“希尔薇”（露比）");
            string sprite = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.SylvieRubySoul, SpriteDict.GetRandomUpperFemaleSpriteName());
            StoreClient client = CreateShell(SylvieClientId, rubySpeaker, sprite, isUpper: true, budget: 2000, IsFoodOrRelicNonContraband);
            client.dismissable = false;

            // 未接济过时不谈报答，改以来找原货主、懂旧时代物件为由摊牌。
            bool hasDonated = RelicSaveData.GetBool(RubyStage0DonatedKey, false);
            string stage4Line2 = hasDonated
                ? LocUtil.Get("swap_s4p2_2", "这枚骰子出自你店里，以前我最落魄的时候也只有你帮过我。")
                : LocUtil.Get("swap_s4p2_2_no_donate", "这枚骰子本来就是从你店里买走的，整条街也就你最懂这些旧时代物件。");

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                rubySpeaker,
                LocUtil.Get("swap_s4p2_1", "老板，今天我不是来乱花钱的。"),
                stage4Line2,
                LocUtil.Get("swap_s4p2_3", "说实话我挺纠结的，既怕这古董反噬，占着别人的身子也睡不踏实。"),
                LocUtil.Get("swap_s4p2_4", "你是原货主，我尊重你的意见——是按规矩换回去，还是干脆当场砸了它？"));

            string choiceA = LocUtil.Get("swap_choice_a", "劝露比换回身体");
            RelicDialogueHelper.AddBranch(tail, "$", choiceA, choiceA, node =>
            {
                SetStage(5, day);
                Dialogue after = RelicDialogueHelper.ChainLines(
                    node.NextDialogue(),
                    rubySpeaker,
                    LocUtil.Get("swap_ending_a_1", "……唉，我就知道老板你心软。"),
                    LocUtil.Get("swap_ending_a_2", "其实我也早觉得偷来的人生睡不踏实。行吧，听你的，我这就回去把身体还给大小姐。"));
                RelicDialogueHelper.EndWithLeave(after);
            });

            string choiceB = LocUtil.Get("swap_choice_b", "支持露比销毁骰子");
            RelicDialogueHelper.AddBranch(tail, null, choiceB, choiceB, node =>
            {
                SetStage(6, day);
                RelicDialogueHelper.SetCustomTradeDialogues(
                    client,
                    rubySpeaker,
                    new[] { LocUtil.Get("swap_ending_b_accept", "爽快！谢啦老板！") },
                    new[] { LocUtil.Get("swap_ending_b_done", "过两天我还叫上层区的朋友一起来捧场！") },
                    LocUtil.Get("swap_s3_wrong", "我现在只买好吃的和正经旧时代遗物，违禁品可不要。"));

                Dialogue after = RelicDialogueHelper.ChainLines(
                    node.NextDialogue(),
                    rubySpeaker,
                    LocUtil.Get("swap_ending_b_1", "呼……听你这么说我就踏实了，那今天就当着你的面彻底砸个粉碎！"),
                    LocUtil.Get("swap_ending_b_2", "放心吧老板，真希尔薇那边我会悄悄托人塞一笔安顿费。"),
                    LocUtil.Get("swap_ending_b_3", "以后我常带预算来买吃的和遗物，再拉上层区的朋友一起捧场！"));
                RelicDialogueHelper.EndWithShop(after, client);
            });

            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                rubySpeaker,
                new[] { LocUtil.Get("swap_s3_accept", "爽快！谢啦老板！") },
                new[] { LocUtil.Get("swap_s3_done", "下次再来看你，老板！") },
                LocUtil.Get("swap_s3_wrong", "我现在只买好吃的和正经旧时代遗物，违禁品可不要。"));
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildEndingASylvieReturnDice(int day)
        {
            string name = LocUtil.Get("npc_swap_sylvie_name", "希尔薇");
            string sprite = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.SylvieNormal, SpriteDict.GetRandomUpperFemaleSpriteName());
            int budget = UnityEngine.Random.Range(1400, 1801);
            StoreClient client = CreateShell(SylvieClientId, name, sprite, isUpper: true, budget: budget, RelicStateHelper.IsRelic);
            client.dismissable = false;

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("swap_return_sylvie_1", "店主，我回来了。"),
                LocUtil.Get("swap_return_sylvie_2", "换回来之前，我跟露比说好了，会帮她在商行安排一份体面的工作。"),
                LocUtil.Get("swap_return_sylvie_3", "至于这枚「超古代互换骰子」，放在外面实在太危险了。"),
                LocUtil.Get("swap_return_sylvie_4", "我们俩都信得过你，还是交回给店主妥善保管吧。以后我和露比都会常来照顾你生意的。"));

            RelicDialogueHelper.EndWithShop(tail, client, () =>
            {
                if (!IsDiceReturned())
                {
                    RelicSaveData.SetBool(SwapDiceReturnedKey, true);
                    RelicSaveData.SetInt(EndingASylvieFirstKey, 1);
                    RelicDialogueHelper.GiveItemOnTableOrEmporium(RelicItemIds.AncientSoulDice);
                    StoreUIManager.Instance?.Notify(LocUtil.Get(
                        "msg_swap_dice_unlocked_a",
                        "已取回「超古代互换骰子」：每 4 天可拖至任意非传世遗物，进行真品与仿制品的双向转换（假转真为残缺真品）。"));
                }
            });

            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("swap_s0_sylvie_accept", "做工还算精致，就收下摆在琴房吧。") },
                new[] { LocUtil.Get("swap_s0_sylvie_done", "今天就先这样，下次有新鲜玩意儿我再来。") },
                LocUtil.Get("swap_s0_sylvie_wrong", "我对这些没兴趣，我只看旧时代遗物。"));
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildEndingASylvie()
        {
            string name = LocUtil.Get("npc_swap_sylvie_name", "希尔薇");
            string sprite = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.SylvieNormal, SpriteDict.GetRandomUpperFemaleSpriteName());
            int budget = UnityEngine.Random.Range(1400, 1801);
            StoreClient client = CreateShell(SylvieClientId, name, sprite, isUpper: true, budget: budget, RelicStateHelper.IsRelic);

            string line;
            if (!RelicSaveData.GetBool(EndingASylvieFirstKey, false))
            {
                RelicSaveData.SetBool(EndingASylvieFirstKey, true);
                line = LocUtil.Get("swap_end_a_sylvie_first", "已经安顿好露比的工作了，顺便自己也抽空溜下来透透气。今天柜台上有新收的旧时代遗物吗？");
            }
            else if (UnityEngine.Random.Range(0, 2) == 0)
            {
                line = LocUtil.Get("swap_end_a_sylvie_daily_1", "又抽空下来逛逛，看看你最近收了什么好东西。");
            }
            else
            {
                line = LocUtil.Get("swap_end_a_sylvie_daily_2", "上层区的拍卖行太沉闷了，还是来你这儿淘旧物轻松些。");
            }

            Dialogue tail = RelicDialogueHelper.ChainLines(client.mainDialogue, name, line);
            RelicDialogueHelper.EndWithShop(tail, client);
            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("swap_s0_sylvie_accept", "做工还算精致，就收下摆在琴房吧。") },
                new[] { LocUtil.Get("swap_s0_sylvie_done", "今天就先这样，下次有新鲜玩意儿我再来。") },
                LocUtil.Get("swap_s0_sylvie_wrong", "我对这些没兴趣，我只看旧时代遗物。"));
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildEndingARuby()
        {
            string name = LocUtil.Get("npc_swap_ruby_name", "露比");
            string sprite = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.RubyNormal, SpriteDict.GetRandomLowerLevelSpriteName());
            int budget = UnityEngine.Random.Range(450, 701);
            StoreClient client = CreateShell(
                RubyClientId,
                name,
                sprite,
                isUpper: false,
                budget: budget,
                item => item != null && !ContrabandHelper.IsContraband(item)
                    && (IsFoodItem(item) || item.unitValue <= 150 || RelicStateHelper.IsRelic(item)),
                acceptMarkup: false);

            string line;
            if (!RelicSaveData.GetBool(EndingARubyFirstKey, false))
            {
                RelicSaveData.SetBool(EndingARubyFirstKey, true);
                line = LocUtil.Get("swap_end_a_ruby_first", "老板！希尔薇真给我介绍了份好工作，今天发第一笔薪水，特意来你这儿买点吃的和小玩意儿庆祝一下！");
            }
            else if (UnityEngine.Random.Range(0, 2) == 0)
            {
                line = LocUtil.Get("swap_end_a_ruby_daily_1", "老板我又来啦！今天手头宽裕，快把好吃的和实惠小物件摆出来！");
            }
            else
            {
                line = LocUtil.Get("swap_end_a_ruby_daily_2", "刚和希尔薇喝完下午茶，顺路来你这儿转转，有新鲜货没？");
            }

            Dialogue tail = RelicDialogueHelper.ChainLines(client.mainDialogue, name, line);
            RelicDialogueHelper.EndWithShop(tail, client);
            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("swap_end_a_ruby_accept", "嘿嘿，这个真不错！谢啦老板！") },
                new[] { LocUtil.Get("swap_end_a_ruby_done", "下次发薪水再来看你，老板！") },
                LocUtil.Get("swap_end_a_ruby_wrong", "太贵或者违禁的东西我可不碰，我只挑吃的和平价小玩意儿、遗物。"));
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildEndingBRubyInSylvie()
        {
            string name = LocUtil.Get("npc_swap_ruby_in_sylvie_name", "“希尔薇”（露比）");
            string sprite = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.SylvieRubySoul, SpriteDict.GetRandomUpperFemaleSpriteName());
            int budget = UnityEngine.Random.Range(1000, 2001);
            StoreClient client = CreateShell(
                SylvieClientId,
                name,
                sprite,
                isUpper: true,
                budget: budget,
                IsFoodOrRelicNonContraband);

            string line;
            if (!RelicSaveData.GetBool(EndingBRubyFirstKey, false))
            {
                RelicSaveData.SetBool(EndingBRubyFirstKey, true);
                line = LocUtil.Get("swap_end_b_ruby_first", "老板，安顿费我已经托人悄悄送过去了。今天我带着预算来兑现承诺——好吃的和旧时代遗物通通摆出来，后面还有位上层区的朋友跟着来逛呢！");
            }
            else if (UnityEngine.Random.Range(0, 2) == 0)
            {
                line = LocUtil.Get("swap_end_b_ruby_daily_1", "老板！我又揣着预算来扫货了，好吃的和压箱底的遗物都拿出来吧！");
            }
            else
            {
                line = LocUtil.Get("swap_end_b_ruby_daily_2", "上层宴会上的点心华而不实，还是你这儿的食物和老物件合我胃口，今天顺路也叫了位阔佬朋友来捧场！");
            }

            Dialogue tail = RelicDialogueHelper.ChainLines(client.mainDialogue, name, line);
            RelicDialogueHelper.EndWithShop(tail, client);
            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("swap_ending_b_accept", "爽快！谢啦老板！") },
                new[] { LocUtil.Get("swap_ending_b_done", "过两天我还叫上层区的朋友一起来捧场！") },
                LocUtil.Get("swap_s3_wrong", "我现在只买好吃的和正经旧时代遗物，违禁品可不要。"));
            client.CompleteClientCreation(false);
            return client;
        }

        public static StoreClient CreateUpperRichGuest()
        {
            string name = LocUtil.Get("npc_swap_rich_guest_name", "上层区阔佬");
            string sprite = SpriteDict.GetRandomUpperSpriteName();
            StoreClient client = CreateShell(
                RichGuestClientId,
                name,
                sprite,
                isUpper: true,
                budget: 0, // 沿用 InitUpperLevelCitizen 原版默认预算
                item => item != null
                    && !ContrabandHelper.IsContraband(item)
                    && (item.IsGameItemType("LUXURY_ITEM") || item.unitValue >= 150 || RelicStateHelper.IsRelic(item)));
            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("swap_rich_guest_greet", "听说希尔薇小姐常来这家小店捧场，我也特意下来挑几件体面的藏品！"));
            RelicDialogueHelper.EndWithShop(tail, client);
            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("swap_rich_guest_accept", "成色不错，就按这个价收下了。") },
                new[] { LocUtil.Get("swap_rich_guest_done", "今天收获颇丰，下次有机会再来。") },
                LocUtil.Get("swap_rich_guest_wrong", "我只看体面的奢侈品和高价藏品。"));
            client.CompleteClientCreation(false);
            return client;
        }

        // ---- A 线「超古代互换骰子」真假双向转换（stage == 5 且已归还，4 天冷却） ----
        private static bool IsSwapDice(GameItem item)
        {
            return item != null && item.identifier == RelicItemIds.AncientSoulDice;
        }

        private static bool CanSwapAuthenticity(GameItem dice, GameItem target)
        {
            if (GetStage() != 5
                || !IsDiceReturned()
                || !IsSwapDice(dice)
                || !GeneralHelper.IsItemOwned(dice)
                || target == null
                || target == dice
                || !GeneralHelper.IsItemOwned(target)
                || !RelicStateHelper.IsRelic(target))
            {
                return false;
            }
            if (!RelicCatalog.TryGetRelic(target.identifier, out RelicDefinition def))
            {
                return false;
            }
            return def.Tier != RelicTier.Top;
        }

        private static void MayTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (__result || GetStage() != 5 || !IsDiceReturned() || !IsSwapDice(__instance) || targetItem == null)
            {
                return;
            }
            if (RelicStateHelper.IsRelic(targetItem)
                && RelicCatalog.TryGetRelic(targetItem.identifier, out RelicDefinition def)
                && def.Tier != RelicTier.Top)
            {
                __result = true;
            }
        }

        private static void CanTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (GetStage() == 5 && IsDiceReturned() && IsSwapDice(__instance) && targetItem != null && RelicStateHelper.IsRelic(targetItem))
            {
                __result = CanSwapAuthenticity(__instance, targetItem);
            }
        }

        private static bool OnTargetPrefix(GameItem __instance, GameItem targetItem)
        {
            if (GetStage() != 5 || !IsDiceReturned() || !IsSwapDice(__instance) || targetItem == null || !RelicStateHelper.IsRelic(targetItem))
            {
                return true;
            }

            if (!CanSwapAuthenticity(__instance, targetItem))
            {
                return false;
            }

            int left = GetDiceCooldownRemainingDays();
            if (left > 0)
            {
                StoreUIManager.Instance?.Notify(LocUtil.Format(
                    "msg_swap_dice_cooldown",
                    "「超古代互换骰子」冷却中，还需等待 {0} 天。",
                    left));
                return false;
            }

            if (!RelicCatalog.TryGetRelic(targetItem.identifier, out RelicDefinition def))
            {
                return false;
            }

            bool wasAuthentic = RelicStateHelper.IsAuthentic(targetItem);
            int agingNights = RelicStateHelper.GetAgingNights(targetItem);
            RelicQuality nextQuality = wasAuthentic ? RelicQuality.Counterfeit : RelicQuality.Damaged;

            if (!wasAuthentic && targetItem.IsTag(RelicItemIds.TagUseCharges))
            {
                int maxCharges = RelicConsumableTargetHelper.GetMaxChargesForQuality(targetItem, RelicQuality.Damaged);
                RelicConsumableTargetHelper.InitCharges(targetItem, maxCharges);
            }

            RelicStateHelper.ApplyState(targetItem, def, nextQuality, agingNights);
            targetItem.SyncModifiedState();

            int today = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            RelicSaveData.SetInt(DiceSwapCooldownDayKey, today);
            AudioManager.Instance?.Play3("scanner_activate");
            string itemName = LocUtil.Get($"item_{def.Id}_name", def.Id);
            if (wasAuthentic)
            {
                StoreUIManager.Instance?.Notify(LocUtil.Format(
                    "msg_swap_dice_to_fake",
                    "命运骰子转动！「{0}」已转化为仿制品！",
                    itemName));
            }
            else
            {
                StoreUIManager.Instance?.Notify(LocUtil.Format(
                    "msg_swap_dice_to_real",
                    "命运骰子转动！「{0}」已转化为残缺真品！",
                    itemName));
            }
            return false;
        }
    }
}
