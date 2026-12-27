using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Story
{
    /// <summary>
    /// 超古代互换骰子五阶段支线（希尔薇 × 露比）：
    /// - Stage 0（Day >= 8 且拥有切开机，未持有骰子前）：希尔薇与露比各自作为常规客人来访 1~2 次混脸熟。
    /// - Stage 1（持有超古代互换骰子后）：希尔薇上门出 1500 信用点买走骰子。
    /// - Stage 2（买走后 2~3 天）：辣妹身体·希尔薇魂（RubySylvieSoul），惊慌拘谨只买食物（80~150）。
    /// - Stage 3（Stage 2 后 1~2 天）：大小姐身体·露比魂（SylvieRubySoul），痞气得意收违禁品与烟酒（2600~3000）。
    /// - Stage 4（Stage 3 后 2 天）：Part1 希尔薇魂再次来买食物倾诉；次日 Part2 露比魂带骰子摊牌三选一：
    ///   - A 线（帮希尔薇换回）：永久吸引力 +80；希尔薇定期收遗物（2600，0% 鉴定仪）。
    ///   - B 线（与露比共犯销毁）：永久吸引力 +100；露比（大小姐身）定期收遗物与违禁品（3200，0% 鉴定仪），次日额外来 1 名上层豪客。
    ///   - C 线（周末互换协议，保留骰子）：+0 吸引力；归还骰子并解锁「命运置换」（每 3 天冷却，同文明同档次真品随机互换且保留品质）；两人轮流常驻（35% 概率反差彩蛋）。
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
        private const string EndingBExtraDayKey = "swap_dice_ending_b_extra_day";
        private const string EndingCTurnKey = "swap_dice_ending_c_turn";
        private const string DiceSwapCooldownDayKey = "swap_dice_swap_cooldown_day";
        private const int DiceBuyPrice = 1500;
        private const int DiceSwapCooldownDays = 3;

        private static bool patchesInstalled;

        public static int GetStage() => RelicSaveData.GetInt(StageKey, 0);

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

            // Stage 1 -> 买走骰子后 2~3 天，辣妹身·希尔薇魂来访
            if (stage == 1 && day >= stageDay + 2)
            {
                if (RelicSaveData.GetInt(RubyVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(RubyVisitDayKey, day);
                    manager.TryAddClient(CreateRubyClient(), noDuplicate: true);
                }
                return;
            }

            // Stage 2 -> Stage 2 后 1~2 天，大小姐身·露比魂来访
            if (stage == 2 && day >= stageDay + 1)
            {
                if (RelicSaveData.GetInt(SylvieVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(SylvieVisitDayKey, day);
                    manager.TryAddClient(CreateSylvieClient(), noDuplicate: true);
                }
                return;
            }

            // Stage 3 -> Stage 3 后 2 天，希尔薇魂再次来访倾诉心声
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

            // Ending A (stage == 5): 希尔薇定期微服私访收遗物
            if (stage == 5)
            {
                if (day % 4 == 1 && RelicSaveData.GetInt(SylvieVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(SylvieVisitDayKey, day);
                    manager.TryAddClient(CreateSylvieClient(), noDuplicate: true);
                }
                return;
            }

            // Ending B (stage == 6): 露比（大小姐身）定期豪爽扫货，且次日额外触发 1 名上层区豪客
            if (stage == 6)
            {
                int extraDay = RelicSaveData.GetInt(EndingBExtraDayKey, -1);
                if (extraDay == day)
                {
                    RelicSaveData.SetInt(EndingBExtraDayKey, -1);
                    manager.TryAddClient(CreateUpperRichGuest(), noDuplicate: false);
                }
                if (day % 4 == 2 && RelicSaveData.GetInt(SylvieVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(SylvieVisitDayKey, day);
                    RelicSaveData.SetInt(EndingBExtraDayKey, day + 1);
                    manager.TryAddClient(CreateSylvieClient(), noDuplicate: true);
                }
                return;
            }

            // Ending C (stage == 7): 希尔薇与露比轮流常驻来访
            if (stage == 7 && day % 3 == 0)
            {
                bool sylvieTurn = RelicSaveData.GetInt(EndingCTurnKey, 0) == 0;
                if (sylvieTurn && RelicSaveData.GetInt(SylvieVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(SylvieVisitDayKey, day);
                    RelicSaveData.SetInt(EndingCTurnKey, 1);
                    manager.TryAddClient(CreateSylvieClient(), noDuplicate: true);
                }
                else if (!sylvieTurn && RelicSaveData.GetInt(RubyVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(RubyVisitDayKey, day);
                    RelicSaveData.SetInt(EndingCTurnKey, 0);
                    manager.TryAddClient(CreateRubyClient(), noDuplicate: true);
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
                return BuildEndingASylvie();
            }
            if (stage == 6)
            {
                return BuildEndingBRubyInSylvie();
            }
            if (stage == 7)
            {
                return BuildEndingCSylvieBody();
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
            if (stage == 7)
            {
                return BuildEndingCRubyBody();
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
            client.SetBudget(budget);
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

        private static bool IsContrabandOrVice(GameItem item)
        {
            return item != null && (ContrabandHelper.IsContraband(item)
                || item.IsGameItemType("ALCOHOL")
                || item.IsGameItemType("SMOKE")
                || item.IsTag("ALCOHOL_TAG")
                || item.IsTag("SMOKE_TAG"));
        }

        private static StoreClient BuildStage0Sylvie()
        {
            string name = LocUtil.Get("npc_swap_sylvie_name", "希尔薇");
            string sprite = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.SylvieNormal, SpriteDict.GetRandomUpperFemaleSpriteName());
            int budget = UnityEngine.Random.Range(900, 1301);
            StoreClient client = CreateShell(SylvieClientId, name, sprite, isUpper: true, budget: budget, RelicStateHelper.IsRelic);

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("swap_s0_sylvie_1", "（她轻轻理了理丝绸披肩，声音清冷而优雅。）"),
                LocUtil.Get("swap_s0_sylvie_2", "听说下层区这家小店偶尔能淘到些有意思的旧时代物件，我路过进来看看。"));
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
            int budget = UnityEngine.Random.Range(220, 421);
            StoreClient client = CreateShell(RubyClientId, name, sprite, isUpper: false, budget: budget, ContrabandHelper.IsContraband, acceptMarkup: false);

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("swap_s0_ruby_1", "（她嚼着口香糖，元气满满地趴在柜台边东张西望。）"),
                LocUtil.Get("swap_s0_ruby_2", "哟老板！我手头紧，有没有什么便宜带劲的违禁品小玩意儿？"));
            RelicDialogueHelper.EndWithShop(tail, client);
            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("swap_s0_ruby_accept", "哈哈，这东西够味儿！谢啦老板！") },
                new[] { LocUtil.Get("swap_s0_ruby_done", "兜里没几个子儿了，先溜啦！") },
                LocUtil.Get("swap_s0_ruby_wrong", "太正经的东西我可玩不来，我要找违禁品。"));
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
                LocUtil.Get("swap_s1_1", "（希尔薇的视线一下子落在你柜台后的「超古代互换骰子」上，罕见地露出一丝好奇。）"),
                LocUtil.Format("swap_s1_2", "店主，这枚石制骰子纹路很特别，我很喜欢——我出 {0} 信用点买下它，如何？", DiceBuyPrice));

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
                LocUtil.Get("swap_s2_1", "（顶着下层辣妹外貌的少女神情惊慌又拘谨，双手紧紧攥着衣角，压低声音靠近柜台。）"),
                LocUtil.Get("swap_s2_2", "店、店主！是我，希尔薇……前天我在街角和那个叫露比的女孩撞在一起，手里那枚骰子突然闪了一下，结果我们就互换身体了！"),
                LocUtil.Get("swap_s2_3", "她这副身体饿得快晕过去了，我身上又没带多少零钱……能先卖我点吃的吗？求你帮忙留意一下怎么换回来！"));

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
            StoreClient client = CreateShell(SylvieClientId, name, sprite, isUpper: true, budget: budget, IsContrabandOrVice);
            client.dismissable = false;

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("swap_s3_1", "（这位优雅的“名媛”大摇大摆地晃进店里，把名牌手包往柜台上一甩，露出痞气的笑容。）"),
                LocUtil.Get("swap_s3_2", "嘿嘿，老板，认出来没？我是露比！那天撞了一下直接住进大别墅了，衣柜里全是高定，黑卡随便刷，简直爽翻了！"),
                LocUtil.Get("swap_s3_3", "不过那大小姐估计哭鼻子找你告状了吧？别急着站队啊老板——今天我来照顾你生意，违禁品和好烟好酒有多少我收多少！"));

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
                new[] { LocUtil.Get("swap_s3_accept", "爽快！有钱花的感觉真他妈棒！") },
                new[] { LocUtil.Get("swap_s3_done", "过两天再来看你态度咯，老板～") },
                LocUtil.Get("swap_s3_wrong", "本大爷现在只收违禁品和烟酒，正经东西滚一边去！"));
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
                LocUtil.Get("swap_s4p1_1", "（希尔薇再次匆匆跑进店里，眼圈微红却强撑着礼貌。）"),
                LocUtil.Get("swap_s4p1_2", "店主……我这两天虽然狼狈，却第一次不用被家族礼仪和日程表喘不过气地逼着走；不过，我还是想回到自己的生活里。"),
                LocUtil.Get("swap_s4p1_3", "我听说露比明天会带着那枚骰子来找你摊牌……无论你做什么决定，我都会记住你的恩情。先卖我一点食物吧。"));

            RelicDialogueHelper.EndWithShop(tail, client, () =>
            {
                if (GetStage() == 3)
                {
                    SetStage(4, day);
                }
            });
            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildStage4Choice(int day)
        {
            string name = LocUtil.Get("npc_swap_ruby_in_sylvie_name", "“希尔薇”（露比）");
            string sprite = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.SylvieRubySoul, SpriteDict.GetRandomUpperFemaleSpriteName());
            StoreClient client = CreateShell(SylvieClientId, name, sprite, isUpper: true, budget: 2800, RelicStateHelper.IsRelic);
            client.dismissable = false;

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("swap_s4p2_1", "（露比晃着手里的「超古代互换骰子」，斜靠在柜台前挑眉看你。）"),
                LocUtil.Get("swap_s4p2_2", "老板，那大小姐昨天来哭诉过了吧？骰子在我这儿，你拿个主意：是帮她换回去、跟我一起砸了这骰子各过各的，还是……你有更好的点子？"));

            string choiceA = LocUtil.Get("swap_choice_a", "A：帮希尔薇换回身体（归还双方身体）");
            RelicDialogueHelper.AddBranch(tail, "$", choiceA, choiceA, node =>
            {
                SetStage(5, day);
                Dialogue after = RelicDialogueHelper.ChainLines(
                    node.NextDialogue(),
                    name,
                    LocUtil.Get("swap_ending_a_1", "切，真是个老好人啊……行吧，既然你都这么说了，我就按规则把身体还给她。"),
                    LocUtil.Get("swap_ending_a_2", "（骰子发出一阵柔和的微光，随后化作尘埃消散。希尔薇很快恢复了清冷优雅的姿态，向你深深鞠了一躬。）"),
                    LocUtil.Get("swap_ending_a_3", "谢谢你，店主。我会用上层区的人脉替你的小店美言几句——以后我也会常来微服私访。（永久店铺吸引力 +80）"));
                RelicDialogueHelper.EndWithShop(after, client);
            });

            string choiceB = LocUtil.Get("swap_choice_b", "B：与露比共犯，彻底销毁骰子");
            RelicDialogueHelper.AddBranch(tail, null, choiceB, choiceB, node =>
            {
                SetStage(6, day);
                RelicDialogueHelper.SetCustomTradeDialogues(client, name,
                    new[] { LocUtil.Get("swap_ending_b_accept", "哈哈哈，够痛快！") },
                    new[] { LocUtil.Get("swap_ending_b_done", "明天我还叫几个上层大款朋友过来捧场！") });
                client.willAcceptItem = item => RelicStateHelper.IsRelic(item) || ContrabandHelper.IsContraband(item);
                Dialogue after = RelicDialogueHelper.ChainLines(
                    node.NextDialogue(),
                    name,
                    LocUtil.Get("swap_ending_b_1", "哈哈！就知道老板你是明白人！这破骰子留着也是祸害，砸了干脆！"),
                    LocUtil.Get("swap_ending_b_2", "（她一脚将骰子碾得粉碎。）以后我就是真正的“希尔薇”了——你放心，你的铺子我罩着，明儿就叫上层区那帮阔佬来照顾你！（永久店铺吸引力 +100）"));
                RelicDialogueHelper.EndWithShop(after, client);
            });

            string choiceC = LocUtil.Get("swap_choice_c", "C：提议「周末互换协议」，保留骰子");
            RelicDialogueHelper.AddBranch(tail, null, choiceC, choiceC, node =>
            {
                SetStage(7, day);
                RelicDialogueHelper.GiveItemOnTableOrEmporium(RelicItemIds.AncientSoulDice);
                Dialogue after = RelicDialogueHelper.ChainLines(
                    node.NextDialogue(),
                    name,
                    LocUtil.Get("swap_ending_c_1", "……哈？平时各自归位，周末用骰子轮流体验彼此的人生？你这店主脑子转得真够鬼的！"),
                    LocUtil.Get("swap_ending_c_2", "行，这协议我替大小姐应下了！这枚「超古代互换骰子」就交给你保管（解锁「命运置换」：每 3 天可拖至任意常规真品遗物，随机互换为同文明同档次另一件遗物）。"));
                RelicDialogueHelper.EndWithShop(after, client);
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildEndingASylvie()
        {
            string name = LocUtil.Get("npc_swap_sylvie_name", "希尔薇");
            string sprite = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.SylvieNormal, SpriteDict.GetRandomUpperFemaleSpriteName());
            StoreClient client = CreateShell(SylvieClientId, name, sprite, isUpper: true, budget: 2600, RelicStateHelper.IsRelic);
            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("swap_end_a_visit", "（希尔薇摘下墨镜朝你微微一笑。）今天又抽空溜下来逛逛，看看你新收的旧时代遗物。"));
            RelicDialogueHelper.EndWithShop(tail, client);
            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildEndingBRubyInSylvie()
        {
            string name = LocUtil.Get("npc_swap_ruby_in_sylvie_name", "“希尔薇”（露比）");
            string sprite = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.SylvieRubySoul, SpriteDict.GetRandomUpperFemaleSpriteName());
            StoreClient client = CreateShell(
                SylvieClientId,
                name,
                sprite,
                isUpper: true,
                budget: 3200,
                item => RelicStateHelper.IsRelic(item) || ContrabandHelper.IsContraband(item));
            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("swap_end_b_visit", "老板！本大小姐又来扫货啦——遗物和违禁品全都要，明儿还给你带大金主来！"));
            RelicDialogueHelper.EndWithShop(tail, client);
            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildEndingCSylvieBody()
        {
            bool swapped = RNG.Roll(35);
            if (swapped)
            {
                string name = LocUtil.Get("npc_swap_ruby_in_sylvie_name", "“希尔薇”（露比）");
                string sprite = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.SylvieRubySoul, SpriteDict.GetRandomUpperFemaleSpriteName());
                StoreClient client = CreateShell(SylvieClientId, name, sprite, isUpper: true, budget: 2600, IsContrabandOrVice);
                Dialogue tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("swap_end_c_sylvie_swapped", "嘘——今天周末协议生效中！我是露比，趁着顶这张脸赶紧来扫点违禁品和烟酒！"));
                RelicDialogueHelper.EndWithShop(tail, client);
                client.AddBasicDialog();
                client.CompleteClientCreation(false);
                return client;
            }
            else
            {
                string name = LocUtil.Get("npc_swap_sylvie_name", "希尔薇");
                string sprite = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.SylvieNormal, SpriteDict.GetRandomUpperFemaleSpriteName());
                int budget = UnityEngine.Random.Range(1100, 1451);
                StoreClient client = CreateShell(SylvieClientId, name, sprite, isUpper: true, budget: budget, RelicStateHelper.IsRelic);
                Dialogue tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("swap_end_c_sylvie_normal", "今天一切如常，过来看看你柜台上的旧时代遗物。"));
                RelicDialogueHelper.EndWithShop(tail, client);
                client.AddBasicDialog();
                client.CompleteClientCreation(false);
                return client;
            }
        }

        private static StoreClient BuildEndingCRubyBody()
        {
            bool swapped = RNG.Roll(35);
            if (swapped)
            {
                string name = LocUtil.Get("npc_swap_sylvie_in_ruby_name", "“露比”（希尔薇）");
                string sprite = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.RubySylvieSoul, SpriteDict.GetRandomLowerLevelSpriteName());
                int budget = UnityEngine.Random.Range(240, 421);
                StoreClient client = CreateShell(RubyClientId, name, sprite, isUpper: false, budget: budget, item => IsFoodItem(item) || RelicStateHelper.IsRelic(item));
                Dialogue tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("swap_end_c_ruby_swapped", "（她略带羞赧地压低帽檐）今天正好轮到我换到这边体验一天……顺便买点吃的和小遗物。"));
                RelicDialogueHelper.EndWithShop(tail, client);
                client.AddBasicDialog();
                client.CompleteClientCreation(false);
                return client;
            }
            else
            {
                string name = LocUtil.Get("npc_swap_ruby_name", "露比");
                string sprite = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.RubyNormal, SpriteDict.GetRandomLowerLevelSpriteName());
                int budget = UnityEngine.Random.Range(300, 501);
                StoreClient client = CreateShell(RubyClientId, name, sprite, isUpper: false, budget: budget, ContrabandHelper.IsContraband, acceptMarkup: false);
                Dialogue tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("swap_end_c_ruby_normal", "哟老板！今天我本尊来逛街啦，有没有新鲜违禁品？"));
                RelicDialogueHelper.EndWithShop(tail, client);
                client.AddBasicDialog();
                client.CompleteClientCreation(false);
                return client;
            }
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
                budget: 2600,
                item => RelicStateHelper.IsRelic(item) || item.unitValue >= 100);
            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("swap_rich_guest_greet", "听说希尔薇小姐常来这家小店捧场，我也特意下来挑几件体面的藏品！"));
            RelicDialogueHelper.EndWithShop(tail, client);
            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        // ---- C 线「命运置换」骰子拖拽功能 ----
        private static bool IsSwapDice(GameItem item)
        {
            return item != null && item.identifier == RelicItemIds.AncientSoulDice;
        }

        private static bool CanDestinySwap(GameItem dice, GameItem target)
        {
            return GetStage() == 7
                && IsSwapDice(dice)
                && GeneralHelper.IsItemOwned(dice)
                && target != null
                && target != dice
                && GeneralHelper.IsItemOwned(target)
                && RelicStateHelper.IsRelic(target)
                && RelicStateHelper.IsAuthentic(target)
                && RelicCatalog.TryGetRelic(target.identifier, out _);
        }

        private static void MayTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (__result || GetStage() != 7 || !IsSwapDice(__instance) || targetItem == null)
            {
                return;
            }
            if (RelicStateHelper.IsRelic(targetItem) && RelicCatalog.TryGetRelic(targetItem.identifier, out _))
            {
                __result = true;
            }
        }

        private static void CanTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (GetStage() == 7 && IsSwapDice(__instance) && targetItem != null && RelicStateHelper.IsRelic(targetItem))
            {
                __result = CanDestinySwap(__instance, targetItem);
            }
        }

        private static bool OnTargetPrefix(GameItem __instance, GameItem targetItem)
        {
            if (GetStage() != 7 || !IsSwapDice(__instance) || targetItem == null || !RelicStateHelper.IsRelic(targetItem))
            {
                return true;
            }

            if (!CanDestinySwap(__instance, targetItem))
            {
                return false;
            }

            int today = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            int lastDay = RelicSaveData.GetInt(DiceSwapCooldownDayKey, -99);
            int daysSince = today - lastDay;
            if (daysSince < DiceSwapCooldownDays)
            {
                int left = DiceSwapCooldownDays - daysSince;
                StoreUIManager.Instance?.Notify(LocUtil.Format(
                    "msg_swap_dice_cooldown",
                    "「命运置换」冷却中，还需等待 {0} 天。",
                    left));
                return false;
            }

            if (!RelicCatalog.TryGetRelic(targetItem.identifier, out RelicDefinition def))
            {
                return false;
            }

            var pool = new List<RelicDefinition>();
            foreach (RelicDefinition candidate in RelicCatalog.Relics)
            {
                if (candidate.Category == def.Category && candidate.Tier == def.Tier && candidate.Id != def.Id)
                {
                    pool.Add(candidate);
                }
            }
            if (pool.Count == 0)
            {
                return false;
            }

            RelicDefinition picked = pool[UnityEngine.Random.Range(0, pool.Count)];
            RelicQuality originalQuality = RelicStateHelper.GetQuality(targetItem);
            GameInventory inv = targetItem.parentInventory;
            inv?.Expel(targetItem);
            targetItem.Destroy();

            GameItem swapped = ItemSpawner.Spawn(picked.Id);
            if (swapped != null)
            {
                GeneralHelper.SetItemOwned(swapped, true);
                RelicStateHelper.ApplyState(swapped, picked, originalQuality, 0);
                RelicCollectionTracker.MarkUnlocked(picked.Id);
                if (inv == null || GraphUtils.TryAcceptAll(inv, swapped) <= 0)
                {
                    GraphUtils.EmporiumTryAdd(swapped);
                }
            }

            RelicSaveData.SetInt(DiceSwapCooldownDayKey, today);
            AudioManager.Instance?.Play3("scanner_activate");
            StoreUIManager.Instance?.Notify(LocUtil.Format(
                "msg_swap_dice_success",
                "命运骰子转动！「{0}」已置换为「{1}」（保留原品质）。",
                LocUtil.Get($"item_{def.Id}_name", def.Id),
                LocUtil.Get($"item_{picked.Id}_name", picked.Id)));
            return false;
        }
    }
}
