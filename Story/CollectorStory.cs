using System;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;
using RelicArchive.Trade;

namespace RelicArchive.Story
{
    /// <summary>
    /// 上层区收藏家（伊芙琳）剧情与三阶段土块真品委托。
    /// 完成全部 3 阶段委托后转为常驻土块遗物买家，日常台词按天轮换。
    /// </summary>
    internal static class CollectorStory
    {
        private const string AlchemyHintSeenKey = "relic_collector_alchemy_hint_seen";

        public static StoreClient CreateCollectorBuyer()
        {
            string name = LocUtil.Get(RelicTextKeys.NpcCollectorName, "伊芙琳");
            int stage = RelicQuestState.GetCollectorStage();
            int assignedStage = RelicQuestState.GetCollectorAssignedStage();
            bool isFirstAssignment = stage < 3 && assignedStage != stage;
            bool isVeryFirstMeeting = stage == 0 && isFirstAssignment;
            string normalSprite = isVeryFirstMeeting
                ? RelicPortraitRegistry.Collector
                : RelicPortraitRegistry.CollectorNormal;
            string tsundereSprite = isVeryFirstMeeting
                ? RelicPortraitRegistry.Collector
                : RelicPortraitRegistry.CollectorTsundere;

            bool hasAppraiser = UnityEngine.Random.Range(0, 100) < 75;
            int budget = GetScaledCollectorBudget(stage);
            StoreClient client = RelicBuyerFactory.CreateRelicBuyerShell(
                RelicBuyerFactory.CollectorBuyerId,
                name,
                "FACTION_UPPER_LEVEL",
                isUpper: true,
                budget: budget,
                hasAppraiser: hasAppraiser,
                item => RelicStateHelper.IsRelic(item) && item.IsTag(RelicItemIds.TagEarthCategory),
                acceptRetailMarkup: true,
                spriteOverride: RelicPortraitRegistry.Resolve(
                    normalSprite,
                    SpriteDict.GetRandomUpperFemaleSpriteName()));

            // 全部三阶段委托已完成：日常台词按天轮换，不再索要委托
            if (stage >= 3)
            {
                client.dismissable = true;
                // 委托结束后按天轮换日常台词，避免每次进店复读同一组开场。
                string[] dailyKeys =
                {
                    "collector_done_daily_a",
                    "collector_done_daily_b",
                    "collector_done_daily_c"
                };
                string[] dailyFallbacks =
                {
                    "哼，本小姐又来淘货啦。今天柜台上有什么稀罕的地脉老货，快拿出来掌掌眼。",
                    "上层区那帮人的藏品越看越无聊，还是你这小店能淘到有意思的东西。",
                    "正好路过下层区，顺便过来转一圈——别告诉我今天柜台上空空如也哦？"
                };
                int dayIdx = Math.Abs((StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0) % dailyKeys.Length);
                if (dayIdx == 0)
                {
                    client.spriteName = RelicPortraitRegistry.Resolve(tsundereSprite, client.spriteName);
                }
                Dialogue doneTail = SetPortrait(
                    client.mainDialogue.SetText(name, LocUtil.Get(dailyKeys[dayIdx], dailyFallbacks[dayIdx])),
                    client,
                    dayIdx == 0 ? tsundereSprite : normalSprite);
                if (!RelicSaveData.GetBool(AlchemyHintSeenKey, false))
                {
                    RelicSaveData.SetBool(AlchemyHintSeenKey, true);
                    doneTail = SetPortrait(doneTail.NextDialogue().SetText(
                        name,
                        LocUtil.Get(
                            "collector_alchemy_route_hint",
                            "对了，我前两天翻了家族书房的古董藏谱，里面记着一件挺有意思的秘闻：市面上挖到的古代地脉罗盘和幻光魔膏用完灵力就废了，但地脉文明鼎盛时其实有一种用「永恒之火」驱动的古代调谐炼成仪——只要添入魔法粉尘或古代金属，就能为高阶罗盘和地脉法器反复补充次数。可惜记载结构的地脉炼成手札、古代调谐刻盘这类核心遗物目前还没在市面上现世……以后要是听说哪儿冒出风声，本小姐第一时间来找你收集哦。")),
                        client,
                        normalSprite);
                }
                if (hasAppraiser)
                {
                    doneTail = SetPortrait(
                        doneTail.NextDialogue().SetText(name, LocUtil.Get("collector_appraiser_warn", "对了，本小姐今天可是随身带了鉴定机的，可别想拿仿制品糊弄我。")),
                        client,
                        normalSprite);
                }

                if (!RelicQuestState.IsLeylineInfuserUnlocked())
                {
                    doneTail = SetPortrait(doneTail.NextDialogue().SetText(
                        name,
                        LocUtil.Get(
                            "collector_infuser_ask",
                            "顺便一提，本小姐最近在家族藏谱里找到了「古代地脉重铸仪」的复原法门——只要你凑齐真品「重铸台核心」和真品「古代聚灵晶露」交给我，我就帮你把这台宝贝做出来！")),
                        client,
                        normalSprite);

                    string infuserSubmitLabel = LocUtil.Get("collector_infuser_choice_submit", "我凑齐了「重铸台核心」和「古代聚灵晶露」（解锁重铸仪）");
                    RelicDialogueHelper.AddBranch(doneTail, "$", infuserSubmitLabel, infuserSubmitLabel, submitNode =>
                    {
                        GameItem conduit = RelicQuestState.FindAuthenticOwnedRelic(RelicItemIds.EarthInfusionConduit);
                        GameItem dew = RelicQuestState.FindAuthenticOwnedRelic(RelicItemIds.EarthSpiritDew);
                        if (conduit == null || dew == null)
                        {
                            Dialogue miss = SetPortrait(submitNode.NextDialogue().SetText(
                                name,
                                LocUtil.Get("collector_infuser_missing", "哼，少骗本小姐了，明明还缺其中一件真品嘛！先看看你柜台上别的地脉遗物吧。")),
                                client,
                                tsundereSprite);
                            EndWithNormalShop(miss, client, normalSprite);
                            return;
                        }

                        RelicQuality submittedCoreQuality = RelicStateHelper.GetQuality(conduit);
                        conduit.parentInventory?.Expel(conduit);
                        conduit.Destroy();
                        dew.parentInventory?.Expel(dew);
                        dew.Destroy();

                        RelicQuestState.UnlockLeylineInfuser();
                        RelicCollectionTracker.MarkUnlocked(RelicItemIds.LeylineInfuserMachine);
                        GameItem reforger = ItemSpawner.Spawn(RelicItemIds.LeylineInfuserMachine);
                        if (reforger != null)
                        {
                            GeneralHelper.SetItemOwned(reforger, true);
                            Machines.LeylineInfuserMachine.PreinstallCore(reforger, submittedCoreQuality);
                            RelicDialogueHelper.GiveItemOnTableOrEmporium(reforger, RelicItemIds.LeylineInfuserMachine);
                        }

                        Dialogue unlocked = ChainLinesWithPortraits(
                            submitNode.NextDialogue(),
                            name,
                            client,
                            (LocUtil.Get("collector_infuser_done_1", "哼，算你本事！这台「古代地脉重铸仪」已经照着藏谱替你调校好了，你提交的那颗「重铸台核心」也已经预装在槽里啦！"), tsundereSprite),
                            (LocUtil.Get("collector_infuser_done_2", "免接电网！放入真品「古代聚灵晶露」和 3 件多余真品遗物，点击「地脉重铸」就能 3 合 1 炼成全新真品遗物（丢失可在博士处复购）！"), normalSprite));
                        EndWithNormalShop(unlocked, client, normalSprite);
                    });

                    string infuserBrowseLabel = LocUtil.Get("collector_infuser_choice_later", "还没凑齐，你先在店里逛逛");
                    RelicDialogueHelper.AddBranch(doneTail, null, infuserBrowseLabel, infuserBrowseLabel, browseNode =>
                    {
                        Dialogue later = SetPortrait(browseNode.NextDialogue().SetText(
                            name,
                            LocUtil.Get("collector_infuser_later", "切，那你可得加把劲，我先挑挑别的地脉老货。")),
                            client,
                            tsundereSprite);
                        EndWithNormalShop(later, client, normalSprite);
                    });
                }
                else
                {
                    EndWithNormalShop(doneTail, client, normalSprite);
                }
                client.AddBasicDialog();
                RelicDialogueHelper.SetCustomTradeDialogues(
                    client,
                    name,
                    new[] { LocUtil.Get("collector_trade_accept", "哼，这件成色还算入得了本小姐的眼，就勉强收下摆客厅里吧。") },
                    new[] { LocUtil.Get("collector_trade_done", "今天就先挑到这儿吧——别以为这就完了，下次要是没新货我可不依你！") },
                    LocUtil.Get("collector_trade_wrong", "本小姐对那些冷冰冰的铁疙瘩可没兴趣，只收地脉遗迹出土的旧时代藏品！"));
                SetPortrait(client.acceptDealDialogue, client, tsundereSprite);
                SetPortrait(client.allDoneDialogue, client, normalSprite);
                SetPortrait(client.placedWrongItemWhenSellingToDialogue, client, normalSprite);
                client.CompleteClientCreation(false);
                return client;
            }

            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            client.dismissable = false;

            string targetId = RelicQuestState.GetOrRollCollectorTarget();
            string targetName = LocUtil.Get($"item_{targetId}_name", targetId);

            if (isFirstAssignment)
            {
                client.mainDialogue.startAction = (Action)Delegate.Combine(
                    client.mainDialogue.startAction,
                    (Action)(() => RelicQuestState.MarkCollectorAssigned(stage, day)));

                Dialogue assignTail;
                if (stage == 0)
                {
                    assignTail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get(RelicTextKeys.CollectorStage0Greet, "哼，要不是听说你这间破旧小店居然能淘到像样的古董，本小姐才懒得踩着高跟鞋下来下层区吹风呢。"),
                        LocUtil.Get("collector_stage0_line2", "先说好，我对那些冰冷的铁疙瘩没兴趣，只收藏从地脉遗迹出土的旧时代遗物，越有年代感越合本小姐胃口。"),
                        LocUtil.Format("collector_stage0_ask", "听好了，最近本小姐正好在找一件货真价实的「{0}」。给你一周时间慢慢收，要是下周拿不出来……哼，我可就不光顾你这小店了！先看看你柜台上还有什么别的地脉遗迹藏品吧。", targetName));
                }
                else if (stage == 1)
                {
                    client.spriteName = RelicPortraitRegistry.Resolve(tsundereSprite, client.spriteName);
                    assignTail = ChainLinesWithPortraits(
                        client.mainDialogue,
                        name,
                        client,
                        (LocUtil.Get(RelicTextKeys.CollectorStage1Greet, "哼，又见面了，小店主。先说好，本小姐可不是特意来看你的——只是上层区那帮土老帽的藏品实在俗气透顶罢了！"), tsundereSprite),
                        (LocUtil.Get("collector_stage1_line2", "上次从你这儿带回去的那件摆在客厅里意外地耐看，连我闺蜜都偷偷打听呢……才不是在夸你哦。"), tsundereSprite),
                        (LocUtil.Format("collector_stage1_ask", "咳、对了，这几天我还想收一件「{0}」，必须是地脉遗迹的正经老货。别误会，我只是顺便把机会留给你罢了，下周我再来验收！先看看你柜台上别的地脉遗物。", targetName), normalSprite));
                }
                else
                {
                    client.spriteName = RelicPortraitRegistry.Resolve(tsundereSprite, client.spriteName);
                    assignTail = ChainLinesWithPortraits(
                        client.mainDialogue,
                        name,
                        client,
                        (LocUtil.Get(RelicTextKeys.CollectorStage2Greet, "啧，总往你这小店跑，搞得像是在约会一样……喂！不许偷笑，笨蛋！我只是来挑藏品的！"), tsundereSprite),
                        (LocUtil.Get("collector_stage2_line2", "不过说真的，只有你的地脉遗迹藏品还保留着老时代的韵味，跟上层区那些冷冰冰的仿制品完全不一样。"), normalSprite),
                        (LocUtil.Format("collector_stage2_ask", "我那面展柜就差最后一件正经老货「{0}」了——要是你办妥了，本小姐勉为其难夸你两句也不是不行！下周我再来取，今天先逛逛别的地脉遗物。", targetName), tsundereSprite));
                }
                if (hasAppraiser)
                {
                    assignTail = SetPortrait(
                        assignTail.NextDialogue().SetText(name, LocUtil.Get("collector_appraiser_warn_2", "顺带一提，本小姐今天可是随身带了鉴定机的，可别想拿仿制品糊弄我。")),
                        client,
                        normalSprite);
                }

                EndWithNormalShop(assignTail, client, normalSprite);
                client.AddBasicDialog();
                RelicDialogueHelper.SetCustomTradeDialogues(
                    client,
                    name,
                    new[] { LocUtil.Get("collector_trade_accept", "哼，这件成色还算入得了本小姐的眼，就勉强收下摆客厅里吧。") },
                    new[] { LocUtil.Get("collector_trade_done", "今天就先挑到这儿吧——别以为这就完了，下次要是没新货我可不依你！") },
                    LocUtil.Get("collector_trade_wrong", "本小姐对那些冷冰冰的铁疙瘩可没兴趣，只收地脉遗迹出土的旧时代藏品！"));
                SetPortrait(client.acceptDealDialogue, client, tsundereSprite);
                SetPortrait(client.allDoneDialogue, client, normalSprite);
                SetPortrait(client.placedWrongItemWhenSellingToDialogue, client, normalSprite);
                client.CompleteClientCreation(false);
                return client;
            }

            Dialogue tail;
            if (stage == 0)
            {
                client.spriteName = RelicPortraitRegistry.Resolve(tsundereSprite, client.spriteName);
                tail = ChainLinesWithPortraits(
                    client.mainDialogue,
                    name,
                    client,
                    (LocUtil.Get("collector_revisit_0_greet", "哼，别摆出一副很熟的样子。"), tsundereSprite),
                    (LocUtil.Format("collector_revisit_0_ask", "上次本小姐托你留意的地脉遗迹真品「{0}」，没偷懒吧？", targetName), normalSprite));
            }
            else if (stage == 1)
            {
                tail = ChainLinesWithPortraits(
                    client.mainDialogue,
                    name,
                    client,
                    (LocUtil.Get("collector_revisit_1_greet", "本小姐可是很守时的，可别让我白跑一趟。"), normalSprite),
                    (LocUtil.Format("collector_revisit_1_ask", "上次点名要的那件正经老货「{0}」，这周应该替我寻到了吧？", targetName), normalSprite));
            }
            else
            {
                client.spriteName = RelicPortraitRegistry.Resolve(tsundereSprite, client.spriteName);
                tail = ChainLinesWithPortraits(
                    client.mainDialogue,
                    name,
                    client,
                    (LocUtil.Get("collector_revisit_2_greet", "喂，笨蛋店主，我准时来验收啦——才不是因为等不及见你呢！"), tsundereSprite),
                    (LocUtil.Format("collector_revisit_2_ask", "我那面展柜就差最后一件「{0}」了，快说，拿到了没有？", targetName), normalSprite));
            }
            if (hasAppraiser)
            {
                tail = SetPortrait(
                    tail.NextDialogue().SetText(name, LocUtil.Get("collector_appraiser_warn_2", "顺带一提，本小姐今天可是随身带了鉴定机的，可别想拿仿制品糊弄我。")),
                    client,
                    normalSprite);
            }

            string submitLabel = LocUtil.Format("collector_choice_submit_have", "你要的那件「{0}」，我帮你留着呢", targetName);
            RelicDialogueHelper.AddBranch(tail, "$", submitLabel, submitLabel, submitNode =>
            {
                GameItem relic = RelicQuestState.FindAuthenticOwnedRelic(targetId);
                if (relic == null)
                {
                    Dialogue missingTail = ChainLinesWithPortraits(
                        submitNode.NextDialogue(),
                        name,
                        client,
                        (LocUtil.Format(RelicTextKeys.CollectorMissing, "噗，柜台后面空空如也嘛。我要的可是货真价实的「{0}」，仿制品可糊弄不了我的眼睛。", targetName), normalSprite),
                        (LocUtil.Get("collector_missing_2", "算了，我先在店里逛逛，看看有没有别的地脉遗迹真货。"), normalSprite));
                    EndWithNormalShop(missingTail, client, normalSprite);
                    return;
                }

                long reward = RelicQuestState.ComputeCommissionReward(relic);
                relic.Destroy();
                RelicDialogueHelper.GrantCash((int)Math.Min(int.MaxValue, reward));

                int nextStage = stage + 1;
                RelicQuestState.SetCollectorStage(nextStage);

                if (nextStage >= 3)
                {
                    Dialogue finishTail = ChainLinesWithPortraits(
                        submitNode.NextDialogue(),
                        name,
                        client,
                        (LocUtil.Format("collector_finish_3_a", "……算了，本小姐承认，确实没看错你！这件「{0}」拿在手里都舍不得放下了……喂，别盯着我看啊！", targetName), tsundereSprite),
                        (LocUtil.Get("collector_finish_3_b", "我那面展柜总算凑齐了。回去我得把它们和家族书房里的地脉老藏谱仔细比对一遍——咳，以后就算没委托，本小姐也会常过来逛逛的，你可别关门大吉了！先看看柜台上还有什么好东西吧。"), normalSprite));
                    EndWithNormalShop(finishTail, client, normalSprite);
                    return;
                }

                string nextId = RelicQuestState.RollNewCollectorTarget();
                string nextName = LocUtil.Get($"item_{nextId}_name", nextId);
                RelicQuestState.MarkCollectorAssigned(nextStage, day);

                (string text, string sprite)[] successLines = stage == 0
                    ? new[]
                    {
                        (LocUtil.Format("collector_success_0_a", "哼、算你还有点眼力嘛！成色这么干净的原装「{0}」，本小姐就勉强收下了。", targetName), tsundereSprite),
                        (LocUtil.Format("collector_success_0_b", "别太得意了！下一件我要地脉遗迹的正经老货「{0}」，下周我再来验收，先逛逛你的货架。", nextName), normalSprite)
                    }
                    : new[]
                    {
                        (LocUtil.Format("collector_success_1_a", "嗯……质感意外地不错嘛。才、才不是夸你懂本小姐的喜好，只是你运气好罢了！"), tsundereSprite),
                        (LocUtil.Format("collector_success_1_b", "最后还差一件货真价实的「{0}」，可不许掉链子！下周我再来取，先去柜台前挑挑别的地脉遗物。", nextName), normalSprite)
                    };

                EndWithNormalShop(
                    ChainLinesWithPortraits(submitNode.NextDialogue(), name, client, successLines),
                    client,
                    normalSprite);
            });

            string notYetText = LocUtil.Get("collector_choice_not_yet", "暂时还没收到，你先在店里逛逛");
            RelicDialogueHelper.AddBranch(tail, null, notYetText, notYetText, browseNode =>
            {
                Dialogue declineTail = ChainLinesWithPortraits(
                    browseNode.NextDialogue(),
                    name,
                    client,
                    (LocUtil.Format("collector_not_yet_reply", "切，真没用，本小姐还以为你早就拿到了呢……"), tsundereSprite),
                    (LocUtil.Format("collector_not_yet_reply_2", "行吧行吧，货真价实的「{0}」本来就急不来，这次就先放你一马！我先看看你店里有没有别的地脉遗迹藏品。", targetName), normalSprite));
                EndWithNormalShop(declineTail, client, normalSprite);
            });

            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("collector_trade_accept_2", "嗯，这件成色真不错！摆在客厅里肯定很显眼。") },
                new[] { LocUtil.Get("collector_trade_done_2", "今天就先挑到这儿吧，回头再来看看你有没有新收的地脉遗迹藏品。") },
                LocUtil.Get("collector_trade_wrong_2", "我对那些冷冰冰的铁疙瘩可没兴趣，只收地脉遗迹出土的旧时代藏品。"));
            SetPortrait(client.acceptDealDialogue, client, normalSprite);
            SetPortrait(client.allDoneDialogue, client, normalSprite);
            SetPortrait(client.placedWrongItemWhenSellingToDialogue, client, normalSprite);
            client.CompleteClientCreation(false);
            return client;
        }

        private static Dialogue SetPortrait(Dialogue node, StoreClient client, string spriteKey)
        {
            if (node == null || client == null || string.IsNullOrEmpty(spriteKey))
            {
                return node;
            }
            node.startAction = (Action)Delegate.Combine(
                node.startAction,
                (Action)(() => RelicPortraitRegistry.SwitchLiveClientSprite(client, spriteKey, client.spriteName)));
            return node;
        }

        private static Dialogue ChainLinesWithPortraits(
            Dialogue start,
            string speaker,
            StoreClient client,
            params (string text, string sprite)[] lines)
        {
            if (start == null || lines == null || lines.Length == 0)
            {
                return start;
            }
            Dialogue current = start;
            for (int i = 0; i < lines.Length; i++)
            {
                if (i == 0)
                {
                    current.SetText(speaker, lines[i].text);
                }
                else
                {
                    current = current.NextDialogue().SetText(speaker, lines[i].text);
                }
                SetPortrait(current, client, lines[i].sprite);
            }
            return current;
        }

        private static void EndWithNormalShop(Dialogue node, StoreClient client, string normalSprite)
        {
            RelicDialogueHelper.EndWithShop(
                node,
                client,
                () => RelicPortraitRegistry.SwitchLiveClientSprite(client, normalSprite, client.spriteName));
        }

        private static int GetScaledCollectorBudget(int stage)
        {
            double ratio;
            if (stage <= 0)
            {
                ratio = 0.35;
            }
            else if (stage == 1)
            {
                ratio = 0.55;
            }
            else if (stage == 2)
            {
                ratio = 0.75;
            }
            else
            {
                ratio = 1.00;
            }

            int day = StoreStation.Instance != null ? Math.Max(0, StoreStation.Instance.dayCounter) : 0;
            return Math.Max(200, (int)Math.Round(RelicBalance.CollectorBudget * ratio, MidpointRounding.AwayFromZero) + day * 3);
        }
    }
}
