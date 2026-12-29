using System;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;
using RelicArchive.Machines;
using RelicArchive.Trade;

namespace RelicArchive.Story
{
    /// <summary>
    /// 旧时代研究家（艾琳娜）剧情、三阶段研究委托、以及山姆·高被出卖后的顶级芯片与制作机补购线。
    /// </summary>
    internal static class ResearcherStory
    {
        public static StoreClient CreateResearcherBuyer()
        {
            string name = LocUtil.Get(RelicTextKeys.NpcResearcherName, "艾琳娜");
            int stage = RelicQuestState.GetResearcherStage();
            string targetId = RelicQuestState.GetOrRollResearcherTarget();
            string targetName = LocUtil.Get($"item_{targetId}_name", targetId);

            string researcherSprite = stage == 0
                ? RelicPortraitRegistry.Resolve(RelicPortraitRegistry.ResearcherGlasses, SpriteDict.GetRandomSciFemaleSpriteName())
                : RelicPortraitRegistry.Resolve(RelicPortraitRegistry.ResearcherRelaxed, SpriteDict.GetRandomSciFemaleSpriteName());

            bool hasAppraiser = UnityEngine.Random.Range(0, 100) < 75;
            int budget = GetScaledResearcherBudget(stage);
            StoreClient client = RelicBuyerFactory.CreateRelicBuyerShell(
                RelicBuyerFactory.ResearcherBuyerId,
                name,
                "FACTION_UPPER_LEVEL",
                isUpper: true,
                budget: budget,
                hasAppraiser: hasAppraiser,
                item => (RelicStateHelper.IsRelic(item) && item.IsTag(RelicItemIds.TagIceCategory))
                    || RelicCompactorHelper.IsCompactedPack(item),
                acceptRetailMarkup: true,
                spriteOverride: researcherSprite);

            bool samBetrayed = SamRouteState.GetStatus() == SamRouteStatus.Betrayed;
            Action stockElenaSamGoods = samBetrayed ? (Action)StockElenaSamGoods : null;
            if (samBetrayed)
            {
                client.clientIntent = StoreClient.ClientIntent.SELLNBUY;
            }

            string wrongText = LocUtil.Get("researcher_trade_wrong", "抱歉，我对地脉遗迹出土的古董不太懂，平时只研究寒星遗迹封存的科技造物。");
            AttachPackerMaterialListener(client, name, wrongText);

            if (stage >= 3)
            {
                bool packerUnlocked = RelicQuestState.IsBatteryPackerUnlocked();
                bool packerReady = RelicQuestState.IsResearcherPackerReady();
                bool isDeliveringPacker = !packerUnlocked && packerReady;

                bool hasPendingEvents =
                    isDeliveringPacker ||
                    !RelicQuestState.HasResearcherGiftedEncyclopedia() ||
                    (FoldingBoxStory.GetStage() == 2 && !FoldingBoxStory.HasElenaGiftedSimpleBox()) ||
                    (samBetrayed && !RelicQuestState.HasResearcherSoldTopChipsOnce());
                client.dismissable = !hasPendingEvents;

                Dialogue doneTail;
                if (isDeliveringPacker)
                {
                    client.mainDialogue.SetStartAction(delegate
                    {
                        if (RelicQuestState.IsBatteryPackerUnlocked())
                        {
                            return;
                        }
                        RelicQuestState.UnlockBatteryPacker();
                        RelicCollectionTracker.MarkUnlocked(RelicItemIds.BatteryPackerMachine);
                        RelicDialogueHelper.GiveItemOnTableOrEmporium(RelicItemIds.BatteryPackerMachine);
                    });
                    doneTail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get("researcher_packer_deliver_1", "久等了，店主！我终于把「古代电池封装机」复原出来了。"),
                        LocUtil.Get("researcher_packer_deliver_2", "机器已经放你店里了，接上电源放入破损电池（仿品也行）和冷核注能液，就能封装出满电的古代能量电池。"),
                        LocUtil.Get("researcher_packer_deliver_3", "要是以后不小心弄丢了，也能去博士那儿补购。今天顺便看看你店里的寒星遗物吧。"));
                }
                else
                {
                    // 结题后按天轮换日常台词，避免反复提起样本与结题。
                    string[] dailyKeys =
                    {
                        "researcher_done_daily_a",
                        "researcher_done_daily_b",
                        "researcher_done_daily_c"
                    };
                    string[] dailyFallbacks =
                    {
                        "又到歇口气的时候了，店主。今天柜台上有新收的寒星遗迹物件吗？",
                        "研究所里的咖啡还是那么难喝，顺路来你这儿转转，看看有没有顺眼的旧时代零件。",
                        "忙完手头的报告就溜出来了，让我瞧瞧你最近又开出什么好东西了。"
                    };
                    int dayIdx = Math.Abs((StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0) % dailyKeys.Length);
                    doneTail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get(dailyKeys[dayIdx], dailyFallbacks[dayIdx]));
                }

                doneTail = AppendEncyclopediaGiftIfFirstVisit(doneTail, name);
                doneTail = AppendSimpleFoldingBoxGiftIfReady(doneTail, name);
                if (hasAppraiser)
                {
                    doneTail = doneTail.NextDialogue().SetText(name, LocUtil.Get("researcher_appraiser_note", "另外，我今天随身带了便携鉴定仪，方便直接核验遗物真伪。"));
                }
                doneTail = AppendSamInheritanceIfBetrayed(doneTail, name);
                RelicDialogueHelper.EndWithShop(doneTail, client, stockElenaSamGoods);

                client.AddBasicDialog();
                RelicDialogueHelper.SetCustomTradeDialogues(
                    client,
                    name,
                    new[] { LocUtil.Get("researcher_trade_accept", "这组结构数据很完整，正好能拿回去当参考。") },
                    new[] { LocUtil.Get("researcher_trade_done", "今天就先收这些吧，谢谢你，店主。") },
                    wrongText);
                client.CompleteClientCreation(false);
                return client;
            }

            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            int assignedStage = RelicQuestState.GetResearcherAssignedStage();
            bool isFirstAssignment = assignedStage != stage;

            if (isFirstAssignment)
            {
                client.dismissable = false;
                client.mainDialogue.startAction = (Action)Delegate.Combine(
                    client.mainDialogue.startAction,
                    (Action)(() => RelicQuestState.MarkResearcherAssigned(stage, day)));

                Dialogue assignTail;
                if (stage == 0)
                {
                    assignTail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get("researcher_stage0_action", "（她推了推鼻梁上的黑框眼镜，有些拘谨地打量着柜台。）"),
                        LocUtil.Get("researcher_stage0_intro", "你好，我是附近研究所的，平时都在找寒星遗迹封存的旧时代科技零件。"),
                        LocUtil.Format("researcher_stage0_ask", "最近实验刚好卡在对照组上，店里要是有原装正品的「{0}」，就先帮我留着吧。", targetName),
                        LocUtil.Get("researcher_stage0_ask_2", "不急着今天交，下周我再来取。既然来了，我也顺便看看你柜台上的其他寒星遗迹零件。"));
                }
                else if (stage == 1)
                {
                    assignTail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get("researcher_stage1_action", "（她今天似乎没那么拘谨了，合上随身的实验记录本收进包里，眉眼柔和了许多。）"),
                        LocUtil.Get("researcher_stage1_intro", "你好呀，店主。上次从你这儿带回去的样本数据特别干净，让我少熬了好几个通宵。"),
                        LocUtil.Format("researcher_stage1_ask", "接下来我需要一件货真价实的「{0}」做深入对照。", targetName),
                        LocUtil.Get("researcher_stage1_ask_2", "不急着今天交，下周我再来取，现在先看看你店里别的寒星遗迹科技件。"));
                }
                else
                {
                    assignTail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get("researcher_stage2_action", "（她轻笑着走进店里，早已没了初见时那种生人勿近的架子，神态舒展又自然。）"),
                        LocUtil.Get("researcher_stage2_intro", "忙完实验就顺路过来歇口气——说实话，实验室的咖啡喝起来都没你店里的空气顺口。"),
                        LocUtil.Format("researcher_stage2_ask", "手头的课题就差最后一点了，要是能凑到原装的「{0}」就能彻底跑通。", targetName),
                        LocUtil.Get("researcher_stage2_ask_2", "你先帮忙留意着，下周我再来取。现在先看看你柜台上别的寒星遗物吧。"));
                }

                int assignSamStage = RelicSaveData.GetInt(SamGaoStory.SamStoryStageKey, 0);
                if (SamRouteState.GetStatus() == SamRouteStatus.Undecided && assignSamStage >= 3)
                {
                    assignTail = assignTail.NextDialogue()
                        .SetText(name, LocUtil.Get("researcher_sam_concern", "对了……听说以前在研究所共事过的那位老同事最近好像出事了，稽查队都在四处找他。店主，你最近有见过他吗？"));
                }
                if (hasAppraiser)
                {
                    assignTail = assignTail.NextDialogue().SetText(name, LocUtil.Get("researcher_appraiser_note", "另外，我今天随身带了便携鉴定仪，方便直接核验遗物真伪。"));
                }
                assignTail = AppendEncyclopediaGiftIfFirstVisit(assignTail, name);
                assignTail = AppendSimpleFoldingBoxGiftIfReady(assignTail, name);
                assignTail = AppendSamInheritanceIfBetrayed(assignTail, name);
                RelicDialogueHelper.EndWithShop(assignTail, client, stockElenaSamGoods);

                client.AddBasicDialog();
                RelicDialogueHelper.SetCustomTradeDialogues(
                    client,
                    name,
                    new[] { LocUtil.Get("researcher_trade_accept", "这组结构数据很完整，正好能拿回去当参考。") },
                    new[] { LocUtil.Get("researcher_trade_done", "今天就先收这些吧，谢谢你，店主。") },
                    LocUtil.Get("researcher_trade_wrong", "抱歉，我对地脉遗迹出土的古董不太懂，平时只研究寒星遗迹封存的科技造物。"));
                client.CompleteClientCreation(false);
                return client;
            }

            Dialogue tail;
            client.dismissable = false;
            if (stage == 0)
            {
                tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("researcher_revisit_0_action", "（她推了推眼镜，礼貌地朝你点头致意。）"),
                    LocUtil.Format("researcher_revisit_0_ask", "你好，店主。上次拜托你留意的寒星遗迹原装样本「{0}」，这次有找到吗？", targetName));
            }
            else if (stage == 1)
            {
                tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("researcher_revisit_1_action", "（她收起随身的实验记录本，朝你露出一抹轻松的微笑。）"),
                    LocUtil.Format("researcher_revisit_1_ask", "又见面啦，店主。上次说的那件「{0}」，这周实验室能拿到原装样品吗？", targetName));
            }
            else
            {
                tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("researcher_revisit_2_action", "（她轻笑着走进店里，神态舒展又自然。）"),
                    LocUtil.Format("researcher_revisit_2_ask", "课题就差最后这件「{0}」就能彻底跑通了，这周有收到原装的吗？", targetName));
            }

            int samStage = RelicSaveData.GetInt(SamGaoStory.SamStoryStageKey, 0);
            if (SamRouteState.GetStatus() == SamRouteStatus.Undecided && samStage >= 3)
            {
                tail = tail.NextDialogue()
                    .SetText(name, LocUtil.Get("researcher_sam_concern", "对了……听说以前在研究所共事过的那位老同事最近好像出事了，稽查队都在四处找他。店主，你最近有见过他吗？"));
            }
            tail = AppendEncyclopediaGiftIfFirstVisit(tail, name);
            tail = AppendSimpleFoldingBoxGiftIfReady(tail, name);

            RelicDialogueHelper.AddBranch(
                tail,
                "$",
                LocUtil.Format("researcher_choice_submit_btn", "我这儿有原装的「{0}」", targetName),
                LocUtil.Format(RelicTextKeys.ResearcherChoiceSubmit, "你要的那件「{0}」我帮你留着呢，货真价实的老物件", targetName),
                submitNode =>
                {
                    GameItem relic = RelicQuestState.FindAuthenticOwnedRelic(targetId);
                    if (relic == null)
                    {
                        Dialogue missingTail = submitNode.NextDialogue().SetText(name, LocUtil.Format(RelicTextKeys.ResearcherMissing, "唔……我在店里没找到原装的「{0}」，仿制品的结构参数没法用来做实验对照。没关系，我先看看你柜台上别的寒星遗迹遗物。", targetName));
                        missingTail = AppendAppraiserAndSamAfterChoice(missingTail, name, hasAppraiser);
                        RelicDialogueHelper.EndWithShop(missingTail, client, stockElenaSamGoods);
                        return;
                    }

                    long reward = RelicQuestState.ComputeCommissionReward(relic);
                    relic.Destroy();
                    RelicDialogueHelper.GrantCash((int)Math.Min(int.MaxValue, reward));

                    if (stage >= 2)
                    {
                        const int extraResearchGrant = 1500;
                        RelicDialogueHelper.GrantCash(extraResearchGrant);
                        RelicQuestState.SetResearcherStage(3);

                        Dialogue finalDoneTail = RelicDialogueHelper.ChainLines(
                            submitNode.NextDialogue(),
                            name,
                            LocUtil.Format("researcher_complete_2_a", "终于完成了……这是 {0} 信用点研究拨款，请收下。", extraResearchGrant),
                            LocUtil.Get("researcher_complete_2_b", "对了，整理寒星档案时，我发现了一套「古代电池封装机」的残缺资料。"),
                            LocUtil.Get("researcher_complete_2_c", "以后你若开出真品「古代电池原型图」和「古代冷核注能液」，直接卖给我就行。"),
                            LocUtil.Get("researcher_complete_2_d", "凑齐这两样，我就能在研究所把机器复原出来。今天先看看柜台上的寒星遗物吧。"));
                        finalDoneTail = AppendAppraiserAndSamAfterChoice(finalDoneTail, name, hasAppraiser);
                        RelicDialogueHelper.EndWithShop(finalDoneTail, client, stockElenaSamGoods);
                        return;
                    }

                    int nextStage = stage + 1;
                    RelicQuestState.SetResearcherStage(nextStage);
                    string nextId = RelicQuestState.RollNewResearcherTarget();
                    string nextName = LocUtil.Get($"item_{nextId}_name", nextId);
                    RelicQuestState.MarkResearcherAssigned(nextStage, day);

                    Dialogue completeTail = stage == 0
                        ? RelicDialogueHelper.ChainLines(
                            submitNode.NextDialogue(),
                            name,
                            LocUtil.Format("researcher_complete_0_a", "数据核验完全吻合！这是 {0} 信用点研究拨款。", reward),
                            LocUtil.Format("researcher_complete_0_b", "接下来我需要原装的「{0}」做深入对照，给你时间慢慢收集，下周我再来取。", nextName),
                            LocUtil.Get("researcher_complete_0_c", "今天先看看柜台上的其他寒星遗物吧。"))
                        : RelicDialogueHelper.ChainLines(
                            submitNode.NextDialogue(),
                            name,
                            LocUtil.Format("researcher_complete_1_a", "太棒了，这组样本成色比我预想的还要好，{0} 信用点已入账。", reward),
                            LocUtil.Format("researcher_complete_1_b", "最后阶段还需拜托你留意货真价实的「{0}」，下周我再来取。", nextName),
                            LocUtil.Get("researcher_complete_1_c", "我先在店里逛逛，看看有没有别的寒星遗物。"));

                    completeTail = AppendAppraiserAndSamAfterChoice(completeTail, name, hasAppraiser);
                    RelicDialogueHelper.EndWithShop(completeTail, client, stockElenaSamGoods);
                });

            string browseText = LocUtil.Get("researcher_choice_not_yet", "暂时还没收到，你先在店里逛逛");
            RelicDialogueHelper.AddBranch(tail, null, browseText, browseText, browseNode =>
            {
                Dialogue declineTail = RelicDialogueHelper.ChainLines(
                    browseNode.NextDialogue(),
                    name,
                    LocUtil.Get("researcher_decline_1", "没关系，这种旧时代零件本来就不好找。"),
                    LocUtil.Get("researcher_decline_2", "我先看看你柜台上还有没有别的寒星遗迹科技件吧。"));
                declineTail = AppendAppraiserAndSamAfterChoice(declineTail, name, hasAppraiser);
                RelicDialogueHelper.EndWithShop(declineTail, client, stockElenaSamGoods);
            });

            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("researcher_trade_accept", "这组结构数据很完整，正好能拿回去当参考。") },
                new[] { LocUtil.Get("researcher_trade_done", "今天就先收这些吧，谢谢你，店主。") },
                wrongText);
            client.CompleteClientCreation(false);
            return client;
        }

        private static void AttachPackerMaterialListener(StoreClient client, string name, string wrongText)
        {
            if (client == null || RelicQuestState.IsBatteryPackerUnlocked() || RelicQuestState.IsResearcherPackerReady())
            {
                return;
            }

            client.onItemBought = (Action<GameItem, int>)Delegate.Combine(
                client.onItemBought,
                (Action<GameItem, int>)((soldItem, _) =>
                {
                    if (soldItem == null
                        || RelicQuestState.GetResearcherStage() < 3
                        || RelicQuestState.IsBatteryPackerUnlocked()
                        || RelicQuestState.IsResearcherPackerReady()
                        || !RelicStateHelper.IsAuthentic(soldItem))
                    {
                        return;
                    }

                    bool newlySold = false;
                    string soldId = soldItem.identifier;
                    if (soldId == RelicItemIds.IceBatteryBlueprint && !RelicQuestState.HasResearcherSoldBlueprint())
                    {
                        RelicQuestState.MarkResearcherSoldBlueprint();
                        newlySold = true;
                    }
                    else if (soldId == RelicItemIds.IceBatteryJuice && !RelicQuestState.HasResearcherSoldBatteryJuice())
                    {
                        RelicQuestState.MarkResearcherSoldBatteryJuice();
                        newlySold = true;
                    }

                    if (!newlySold)
                    {
                        return;
                    }

                    bool hasBp = RelicQuestState.HasResearcherSoldBlueprint();
                    bool hasJuice = RelicQuestState.HasResearcherSoldBatteryJuice();
                    if (hasBp && hasJuice)
                    {
                        RelicQuestState.MarkResearcherPackerReady();
                        StoreUIManager.Instance?.Notify(LocUtil.Get(
                            "msg_researcher_packer_collected_all",
                            "艾琳娜已集齐「古代电池原型图」与「古代冷核注能液」，下次来访时将交付「古代电池封装机」！"));
                        RelicDialogueHelper.SetCustomTradeDialogues(
                            client,
                            name,
                            new[] { LocUtil.Get("researcher_packer_collected_accept", "太好了！蓝图和冷核注能液这下彻底集齐了，我这就回研究所复原「古代电池封装机」！") },
                            new[] { LocUtil.Get("researcher_packer_collected_done", "两样关键材料都集齐了，我得赶紧回去调试，下次来就把「古代电池封装机」给你带过来！") },
                            wrongText);
                        client.acceptDealDialoguePlayed = false;
                    }
                    else
                    {
                        string soldItemName = LocUtil.Get($"item_{soldId}_name", soldId);
                        string missingId = hasBp ? RelicItemIds.IceBatteryJuice : RelicItemIds.IceBatteryBlueprint;
                        string missingName = LocUtil.Get($"item_{missingId}_name", missingId);
                        StoreUIManager.Instance?.Notify(LocUtil.Format(
                            "msg_researcher_packer_collected_one",
                            "艾琳娜已收下真品「{0}」（封装机材料 1/2），还差真品「{1}」。",
                            soldItemName,
                            missingName));
                        RelicDialogueHelper.SetCustomTradeDialogues(
                            client,
                            name,
                            new[] { LocUtil.Format("researcher_packer_one_accept", "太好了，这就是我要的真品「{0}」！还差一件真品「{1}」就集齐了，凑齐后我就能着手复原封装机。", soldItemName, missingName) },
                            new[] { LocUtil.Format("researcher_packer_one_done", "今天先收到这件「{0}」，要是开出真品「{1}」记得留给我哦！", soldItemName, missingName) },
                            wrongText);
                        client.acceptDealDialoguePlayed = false;
                    }
                }));
        }

        private static int GetScaledResearcherBudget(int stage)
        {
            double ratio;
            if (stage <= 0)
            {
                ratio = 0.30;
            }
            else if (stage == 1)
            {
                ratio = 0.50;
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
            return Math.Max(200, (int)Math.Round(RelicBalance.ResearcherBudget * ratio, MidpointRounding.AwayFromZero) + day * 2);
        }

        private static Dialogue AppendAppraiserAndSamAfterChoice(Dialogue tail, string name, bool hasAppraiser)
        {
            if (hasAppraiser)
            {
                tail = tail.NextDialogue().SetText(name, LocUtil.Get("researcher_appraiser_note", "另外，我今天随身带了便携鉴定仪，方便直接核验遗物真伪。"));
            }
            return AppendSamInheritanceIfBetrayed(tail, name);
        }

        private static Dialogue AppendSamInheritanceIfBetrayed(Dialogue tail, string name)
        {
            if (SamRouteState.GetStatus() != SamRouteStatus.Betrayed)
            {
                return tail;
            }

            if (RelicQuestState.HasResearcherSoldTopChipsOnce())
            {
                return tail.NextDialogue().SetText(
                    name,
                    LocUtil.Get("researcher_sam_stock_again", "对了，我把补齐的遗物制作机和芯片也摆到柜台上了，需要的话自己挑。"));
            }

            return RelicDialogueHelper.ChainLines(
                tail.NextDialogue(),
                name,
                LocUtil.Get("researcher_sam_will_pre", "……我听说山姆·高在拾荒场被带走了。"),
                LocUtil.Get("researcher_sam_will_pre_2", "不管他以前在研究所多混账，那些研究资料不该就这么断掉。"),
                LocUtil.Get("researcher_sam_will_direct", "我会继承山姆·高的意志——遗物制作机和全套芯片都摆到你柜台上了。"),
                LocUtil.Get("researcher_sam_will_direct_2", "顺便也看看你店里还有什么寒星遗迹遗物吧。"));
        }

        private static void StockElenaSamGoods()
        {
            if (PlayerStore.Instance == null || SamRouteState.GetStatus() != SamRouteStatus.Betrayed)
            {
                return;
            }

            RelicQuestState.UnlockFabricator();
            RelicQuestState.MarkResearcherSoldTopChipsOnce();

            PlayerStore.Instance.AddDirectSellingItemToTable(RelicItemIds.FabricatorMachine);
            if (!PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.ProgrammableRelicChip)
                || UnityEngine.Random.Range(0, 100) < 20)
            {
                PlayerStore.Instance.AddDirectSellingItemToTable(RelicItemIds.ProgrammableRelicChip);
            }
            foreach (RelicDefinition relic in RelicCatalog.Relics)
            {
                if (!relic.AllowFabrication || relic.BrokerExclusive)
                {
                    continue;
                }
                if (!RelicProgrammableChipHelper.HasOwnedOrMemorizedChip(relic.ChipId))
                {
                    PlayerStore.Instance.AddDirectSellingItemToTable(relic.ChipId);
                }
            }
        }

        private static Dialogue AppendEncyclopediaGiftIfFirstVisit(Dialogue tail, string name)
        {
            if (RelicQuestState.HasResearcherGiftedEncyclopedia())
            {
                return tail;
            }

            return tail.NextDialogue().SetText(
                name,
                LocUtil.Get(
                    "researcher_encyclopedia_gift",
                    "对了，初次见面，这本研究所整理的「遗物收藏图鉴」送给你——以后你用切开机开出新遗物时，里面会自动点亮对应记录。"))
                .SetStartAction(delegate
                {
                    if (RelicQuestState.HasResearcherGiftedEncyclopedia())
                    {
                        return;
                    }
                    RelicQuestState.MarkResearcherGiftedEncyclopedia();
                    RelicDialogueHelper.GiveItemOnTableOrEmporium(RelicItemIds.RelicEncyclopedia);
                });
        }

        private static Dialogue AppendSimpleFoldingBoxGiftIfReady(Dialogue tail, string name)
        {
            if (FoldingBoxStory.GetStage() != 2 || FoldingBoxStory.HasElenaGiftedSimpleBox())
            {
                return tail;
            }

            Dialogue firstLine = tail.NextDialogue();
            firstLine.SetStartAction(delegate
            {
                if (FoldingBoxStory.HasElenaGiftedSimpleBox())
                {
                    return;
                }
                FoldingBoxStory.MarkElenaGiftedSimpleBox();
                RelicDialogueHelper.GiveItemOnTableOrEmporium(RelicItemIds.SimpleFoldingBox);
            });
            return RelicDialogueHelper.ChainLines(
                firstLine,
                name,
                LocUtil.Get("elena_folding_box_gift_1", "对了！前几天那位脾气很冲的上层区贵族，居然把你归还的「古代空间折叠匣」无偿借给我研究了！"),
                LocUtil.Get("elena_folding_box_gift_2", "我照着它的空间折叠原理做了一台低配民用版——这只「简易空间折叠匣」就送给你啦！"),
                LocUtil.Get("elena_folding_box_gift_3", "无需密码就能直接打开，自带 6×6 保鲜空间，食物放进去不会变质哦。"));
        }
    }
}
