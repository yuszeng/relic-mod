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
        private const string BatteryHintSeenKey = "relic_researcher_battery_hint_seen";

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

            if (stage >= 3)
            {
                bool hasPendingEvents =
                    !RelicQuestState.HasResearcherGiftedEncyclopedia() ||
                    (FoldingBoxStory.GetStage() == 2 && !FoldingBoxStory.HasElenaGiftedSimpleBox()) ||
                    (samBetrayed && !RelicQuestState.HasResearcherSoldTopChipsOnce());
                client.dismissable = !hasPendingEvents;
                Dialogue doneTail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("researcher_done_greet", "（她今天神色格外轻松，手里端着一杯热咖啡朝你微笑。）"),
                    LocUtil.Get("researcher_stage3_done_1", "多亏你之前提供的最后那批关键样本，这阶段的寒星遗迹对照课题已经顺利收尾了。"),
                    LocUtil.Get("researcher_stage3_done_2", "我听说古代文明除了留下「古代能量电池」，原本还掌握着电池的量产工艺，只是相关核心遗物一直还没被发现；今天先顺路来看看你店里有没有新到的寒星遗物。"));
                doneTail = AppendEncyclopediaGiftIfFirstVisit(doneTail, name);
                doneTail = AppendSimpleFoldingBoxGiftIfReady(doneTail, name);
                if (!RelicSaveData.GetBool(BatteryHintSeenKey, false))
                {
                    RelicSaveData.SetBool(BatteryHintSeenKey, true);
                    // 预留伏笔：后续版本推出技术笔记/芯片/硬盘等新遗物后，新增来访请求收集并解锁「电池生产机器」
                    doneTail = doneTail.NextDialogue().SetText(
                        name,
                        LocUtil.Get(
                            "researcher_battery_route_hint",
                            "听说要想复现那种电池量产工艺，还得找到当年留下的技术笔记、技术芯片或旧硬盘之类的遗物……如果以后市面上冒出这类东西，我肯定第一时间来拜托你帮忙收集。"));
                }
                if (hasAppraiser)
                {
                    doneTail = doneTail.NextDialogue().SetText(name, LocUtil.Get("researcher_appraiser_note", "另外，我今天随身带了便携鉴定仪，方便直接核验遗物真伪。"));
                }
                doneTail = AppendSamInheritanceIfBetrayed(doneTail, name);
                if (!RelicQuestState.IsBatteryPackerUnlocked())
                {
                    doneTail = doneTail.NextDialogue().SetText(
                        name,
                        LocUtil.Get(
                            "researcher_packer_ask",
                            "对了，如果店里集齐了货真价实的「古代电池原型图」与「古代冷核注能液」，随时交给我——我就能帮你把「古代电池封装机」复原出来！"));

                    string submitLabel = LocUtil.Get("researcher_packer_choice_submit", "我集齐了「古代电池原型图」和「古代冷核注能液」（解锁封装机）");
                    RelicDialogueHelper.AddBranch(doneTail, "$", submitLabel, submitLabel, submitNode =>
                    {
                        GameItem bp = RelicQuestState.FindAuthenticOwnedRelic(RelicItemIds.IceBatteryBlueprint);
                        GameItem juice = RelicQuestState.FindAuthenticOwnedRelic(RelicItemIds.IceBatteryJuice);
                        if (bp == null || juice == null)
                        {
                            Dialogue miss = submitNode.NextDialogue().SetText(
                                name,
                                LocUtil.Get("researcher_packer_missing", "唔……好像还差其中一件真品，这两样都必须是货真价实的才行。没关系，我先看看你柜台上的寒星遗物。"));
                            RelicDialogueHelper.EndWithShop(miss, client, stockElenaSamGoods);
                            return;
                        }

                        bp.parentInventory?.Expel(bp);
                        bp.Destroy();
                        juice.parentInventory?.Expel(juice);
                        juice.Destroy();

                        RelicQuestState.UnlockBatteryPacker();
                        RelicCollectionTracker.MarkUnlocked(RelicItemIds.BatteryPackerMachine);
                        RelicDialogueHelper.GiveItemOnTableOrEmporium(RelicItemIds.BatteryPackerMachine);

                        Dialogue unlocked = RelicDialogueHelper.ChainLines(
                            submitNode.NextDialogue(),
                            name,
                            LocUtil.Get("researcher_packer_done_1", "太好了！蓝图参数和冷核注能液完全匹配，我已经按图纸帮你组装好了一台「古代电池封装机」，就放在你店里了！"),
                            LocUtil.Get("researcher_packer_done_2", "以后只要接上电源，把损坏的古代能源电池（伪造品也可以）和「古代冷核注能液」放进去，就能修复出普通的「古代能量电池」；丢失了也能在博士那儿重新买回。"));
                        RelicDialogueHelper.EndWithShop(unlocked, client, stockElenaSamGoods);
                    });

                    string browseLabel = LocUtil.Get("researcher_packer_choice_later", "还在收集中，你先看看店里别的遗物");
                    RelicDialogueHelper.AddBranch(doneTail, null, browseLabel, browseLabel, browseNode =>
                    {
                        Dialogue later = browseNode.NextDialogue().SetText(
                            name,
                            LocUtil.Get("researcher_packer_later", "好，不急，我先逛逛你柜台上的寒星遗物。"));
                        RelicDialogueHelper.EndWithShop(later, client, stockElenaSamGoods);
                    });
                }
                else
                {
                    RelicDialogueHelper.EndWithShop(doneTail, client, stockElenaSamGoods);
                }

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

            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            int assignedStage = RelicQuestState.GetResearcherAssignedStage();
            int assignedDay = RelicQuestState.GetResearcherAssignedDay();
            bool isFirstAssignment = assignedStage != stage || day <= assignedDay;

            if (isFirstAssignment)
            {
                client.dismissable = false;
                if (assignedStage != stage)
                {
                    RelicQuestState.MarkResearcherAssigned(stage, day);
                }

                Dialogue assignTail;
                if (stage == 0)
                {
                    assignTail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get("researcher_stage0_action", "（她推了推鼻梁上的黑框眼镜，有些拘谨地打量着柜台。）"),
                        LocUtil.Get("researcher_stage0_intro", "你好，我是附近研究所的，平时都在找寒星遗迹封存的旧时代科技零件。"),
                        LocUtil.Format("researcher_stage0_ask", "最近实验刚好卡在对照组上，店里要是有原装正品的「{0}」，给你时间慢慢收集，下周我再来取。既然来了，我也顺便看看你柜台上有没其他寒星遗迹零件。", targetName));
                }
                else if (stage == 1)
                {
                    assignTail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get("researcher_stage1_action", "（她今天似乎没那么拘谨了，摘下厚重的护目镜收进随身包里，眉眼柔和了许多。）"),
                        LocUtil.Get("researcher_stage1_intro", "你好呀，店主。上次从你这儿带回去的样本数据特别干净，让我少熬了好几个通宵。"),
                        LocUtil.Format("researcher_stage1_ask", "接下来我需要一件货真价实的「{0}」做深入对照，不急着今天交，下周我再过来取，先看看你店里别的寒星遗迹科技件。", targetName));
                }
                else
                {
                    assignTail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get("researcher_stage2_action", "（她轻笑着走进店里，早已没了初见时那种生人勿近的架子，神态舒展又自然。）"),
                        LocUtil.Get("researcher_stage2_intro", "忙完实验就顺路过来歇口气——说实话，实验室的咖啡喝起来都没你店里的空气顺口。"),
                        LocUtil.Format("researcher_stage2_ask", "手头的课题就差最后一点了，要是能凑到原装的「{0}」就能彻底跑通。你先帮忙留意着，下周我再来取，现在先看看你柜台上别的寒星遗物吧。", targetName));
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
                    LocUtil.Get("researcher_revisit_1_action", "（她摘下护目镜，朝你露出一抹轻松的微笑。）"),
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
            if (hasAppraiser)
            {
                tail = tail.NextDialogue().SetText(name, LocUtil.Get("researcher_appraiser_note", "另外，我今天随身带了便携鉴定仪，方便直接核验遗物真伪。"));
            }
            tail = AppendEncyclopediaGiftIfFirstVisit(tail, name);
            tail = AppendSimpleFoldingBoxGiftIfReady(tail, name);
            tail = AppendSamInheritanceIfBetrayed(tail, name);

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
                        RelicDialogueHelper.EndWithShop(
                            submitNode.NextDialogue().SetText(name, LocUtil.Format(RelicTextKeys.ResearcherMissing, "唔……我在店里没找到原装的「{0}」，仿制品的结构参数没法用来做实验对照。没关系，我先看看你柜台上别的寒星遗迹遗物。", targetName)),
                            client,
                            stockElenaSamGoods);
                        return;
                    }

                    long reward = RelicQuestState.ComputeCommissionReward(relic);
                    relic.Destroy();
                    RelicDialogueHelper.GrantCash((int)Math.Min(int.MaxValue, reward));

                    string unlockMsg = string.Empty;
                    if (stage >= 2)
                    {
                        const int extraResearchGrant = 1500;
                        RelicDialogueHelper.GrantCash(extraResearchGrant);
                        RelicQuestState.SetResearcherStage(3);
                        unlockMsg = LocUtil.Format("researcher_tech_unlock_msg", "我听说那个古代文明不仅造出了「古代能量电池」，还掌握着一套电池量产工艺——只要能找到当年留下的技术笔记、芯片或硬盘之类的遗物就能复现。不过现在还没发现这类遗物，我还得继续查证，就先给你发 {0} 信用点作为研究奖励吧。", extraResearchGrant);

                        Dialogue finalDoneTail = RelicDialogueHelper.ChainLines(
                            submitNode.NextDialogue(),
                            name,
                            LocUtil.Format("researcher_complete_2_a", "终于完成了……这是 {0} 信用点委托收购款，请收下。", reward),
                            unlockMsg,
                            LocUtil.Get("researcher_complete_2_b", "要是以后市面上新出现了能复现电池工艺的遗物，我再来找你帮忙收集！现在先看看你柜台上还有什么寒星遗迹遗物吧。"));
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
                            LocUtil.Format("researcher_complete_0_b", "接下来我需要原装的「{0}」做深入对照，给你时间慢慢收集，下周我再来取，先看看柜台上的其他寒星遗物。", nextName))
                        : RelicDialogueHelper.ChainLines(
                            submitNode.NextDialogue(),
                            name,
                            LocUtil.Format("researcher_complete_1_a", "太棒了，这组样本成色比我预想的还要好，{0} 信用点已入账。", reward),
                            LocUtil.Format("researcher_complete_1_b", "最后阶段还需拜托你留意货真价实的「{0}」，下周我再来取，先逛逛店里。", nextName));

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
                RelicDialogueHelper.EndWithShop(declineTail, client, stockElenaSamGoods);
            });

            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { "这组结构数据很完整，正好能拿回去当参考。" },
                new[] { "今天就先收这些吧，谢谢你，店主。" },
                "抱歉，我对地脉遗迹出土的古董不太懂，平时只研究寒星遗迹封存的科技造物。");
            client.CompleteClientCreation(false);
            return client;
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

            return Math.Max(200, (int)Math.Round(RelicBalance.ResearcherBudget * ratio, MidpointRounding.AwayFromZero));
        }

        private static Dialogue AppendSamInheritanceIfBetrayed(Dialogue tail, string name)
        {
            if (SamRouteState.GetStatus() != SamRouteStatus.Betrayed || RelicQuestState.HasResearcherSoldTopChipsOnce())
            {
                return tail;
            }

            return RelicDialogueHelper.ChainLines(
                tail.NextDialogue(),
                name,
                LocUtil.Get("researcher_sam_will_pre", "……我听说山姆·高在拾荒场被带走了。不管他以前在研究所多混账，那些研究资料不该就这么断掉。"),
                LocUtil.Get("researcher_sam_will_direct", "我会继承山姆·高的意志——我把遗物制作机和全套芯片都摆到你柜台上了，顺便也看看你店里还有什么寒星遗迹遗物。"));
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
                LocUtil.Get("elena_folding_box_gift_2", "我照着它的空间折叠原理做了一台低配民用版——这只「简易空间折叠匣」就送给你啦！无需密码就能直接打开，自带 6×6 保鲜空间，食物放进去不会变质哦。"));
        }
    }
}
