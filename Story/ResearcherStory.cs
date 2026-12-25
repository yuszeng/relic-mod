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
            StoreClient client = RelicBuyerFactory.CreateRelicBuyerShell(
                RelicBuyerFactory.ResearcherBuyerId,
                name,
                "FACTION_UPPER_LEVEL",
                isUpper: true,
                budget: RelicBalance.ResearcherBudget,
                hasAppraiser: hasAppraiser,
                item => RelicStateHelper.IsRelic(item) && item.IsTag(RelicItemIds.TagIceCategory),
                acceptRetailMarkup: true,
                spriteOverride: researcherSprite);

            if (stage >= 3)
            {
                bool hasPendingEvents =
                    !RelicQuestState.HasResearcherGiftedEncyclopedia() ||
                    (FoldingBoxStory.GetStage() == 2 && !FoldingBoxStory.HasElenaGiftedSimpleBox()) ||
                    (SamRouteState.GetStatus() == SamRouteStatus.Betrayed && !RelicQuestState.HasResearcherSoldTopChipsOnce());
                client.dismissable = !hasPendingEvents;
                Dialogue doneTail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    "（她今天神色格外轻松，手里端着一杯热咖啡朝你微笑。）",
                    "多亏你之前提供的最后那批关键样本，集水与过滤课题已经彻底结题了。",
                    "现在我不用再赶实验进度啦，今天只是顺路来看看你店里有没有新到的寒星遗迹遗物。");
                doneTail = AppendEncyclopediaGiftIfFirstVisit(doneTail, name);
                doneTail = AppendSimpleFoldingBoxGiftIfReady(doneTail, name);
                if (hasAppraiser)
                {
                    doneTail = doneTail.NextDialogue().SetText(name, "另外，我今天随身带了便携鉴定仪，方便直接核验遗物真伪。");
                }

                if (SamRouteState.GetStatus() == SamRouteStatus.Betrayed && !RelicQuestState.HasResearcherSoldTopChipsOnce())
                {
                    AttachSamWillTopChipsBranch(doneTail, client, name);
                }

                if (SamRouteState.GetStatus() == SamRouteStatus.Betrayed &&
                    PlayerStore.Instance != null &&
                    !PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.FabricatorMachine))
                {
                    AttachBetrayedFabricatorBranch(doneTail, client, name);
                }

                if (doneTail.choices.Count > 0)
                {
                    string browseDone = LocUtil.Get("researcher_choice_browse_done", "先看看店里的货吧");
                    RelicDialogueHelper.AddBranch(doneTail, null, browseDone, browseDone, n =>
                        RelicDialogueHelper.EndWithShop(
                            n.NextDialogue().SetText(name, LocUtil.Get("researcher_browse_reply", "好的，那我先看看你柜台上有什么好东西。")),
                            client));
                }
                else
                {
                    RelicDialogueHelper.EndWithShop(doneTail, client);
                }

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
                        "（她推了推鼻梁上的黑框眼镜，有些拘谨地打量着柜台。）",
                        "你好，我是附近研究所的，平时都在找寒星遗迹封存的旧时代科技零件。",
                        LocUtil.Format("researcher_stage0_ask", "最近实验刚好卡在对照组上，店里要是有原装正品的「{0}」，给你时间慢慢收集，下周我再来取。既然来了，我也顺便看看你柜台上有没其他寒星遗迹零件。", targetName));
                }
                else if (stage == 1)
                {
                    assignTail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        "（她今天似乎没那么拘谨了，摘下厚重的护目镜收进随身包里，眉眼柔和了许多。）",
                        "你好呀，店主。上次从你这儿带回去的样本数据特别干净，让我少熬了好几个通宵。",
                        LocUtil.Format("researcher_stage1_ask", "接下来我需要一件货真价实的「{0}」做深入对照，不急着今天交，下周我再过来取，先看看你店里别的寒星遗迹科技件。", targetName));
                }
                else
                {
                    assignTail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        "（她轻笑着走进店里，早已没了初见时那种生人勿近的架子，神态舒展又自然。）",
                        "忙完实验就顺路过来歇口气——说实话，实验室的咖啡喝起来都没你店里的空气顺口。",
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
                    assignTail = assignTail.NextDialogue().SetText(name, "另外，我今天随身带了便携鉴定仪，方便直接核验遗物真伪。");
                }
                assignTail = AppendEncyclopediaGiftIfFirstVisit(assignTail, name);
                assignTail = AppendSimpleFoldingBoxGiftIfReady(assignTail, name);
                assignTail = assignTail.NextDialogue().SetText(
                    name,
                    LocUtil.Get("researcher_assign_browse", "对了，你店里现在还有别的寒星遗迹遗物吗？我也可以顺便收购一点。"));

                if (SamRouteState.GetStatus() == SamRouteStatus.Betrayed && !RelicQuestState.HasResearcherSoldTopChipsOnce())
                {
                    AttachSamWillTopChipsBranch(assignTail, client, name);
                }

                if (SamRouteState.GetStatus() == SamRouteStatus.Betrayed &&
                    PlayerStore.Instance != null &&
                    !PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.FabricatorMachine))
                {
                    AttachBetrayedFabricatorBranch(assignTail, client, name);
                }

                if (assignTail.choices.Count > 0)
                {
                    string browseDone = LocUtil.Get("researcher_choice_browse_done", "先看看店里的货吧");
                    RelicDialogueHelper.AddBranch(assignTail, null, browseDone, browseDone, n =>
                        RelicDialogueHelper.EndWithShop(
                            n.NextDialogue().SetText(name, LocUtil.Get("researcher_browse_reply", "好的，那我先看看你柜台上有什么好东西。")),
                            client));
                }
                else
                {
                    RelicDialogueHelper.EndWithShop(assignTail, client);
                }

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

            Dialogue tail;
            client.dismissable = false;
            if (stage == 0)
            {
                tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    "（她推了推眼镜，礼貌地朝你点头致意。）",
                    LocUtil.Format("researcher_revisit_0_ask", "你好，店主。上次拜托你留意的寒星遗迹原装样本「{0}」，这次有找到吗？", targetName));
            }
            else if (stage == 1)
            {
                tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    "（她摘下护目镜，朝你露出一抹轻松的微笑。）",
                    LocUtil.Format("researcher_revisit_1_ask", "又见面啦，店主。上次说的那件「{0}」，这周实验室能拿到原装样品吗？", targetName));
            }
            else
            {
                tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    "（她轻笑着走进店里，神态舒展又自然。）",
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
                tail = tail.NextDialogue().SetText(name, "另外，我今天随身带了便携鉴定仪，方便直接核验遗物真伪。");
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
                        RelicDialogueHelper.EndWithShop(
                            submitNode.NextDialogue().SetText(name, LocUtil.Format(RelicTextKeys.ResearcherMissing, "唔……我在店里没找到原装的「{0}」，仿制品的结构参数没法用来做实验对照。没关系，我先看看你柜台上别的寒星遗迹遗物。", targetName)),
                            client);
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
                        unlockMsg = LocUtil.Format("researcher_tech_unlock_msg", "作为课题圆满结题的特别津贴，我额外向研究所为你申请了 {0} 信用点研究奖金。", extraResearchGrant);

                        Dialogue finalDoneTail = RelicDialogueHelper.ChainLines(
                            submitNode.NextDialogue(),
                            name,
                            LocUtil.Format("researcher_complete_2_a", "终于完成了……这是 {0} 信用点研究拨款，请收下。", reward),
                            unlockMsg,
                            LocUtil.Get("researcher_complete_2_b", "以后我不用再为实验样本奔波了，先看看你柜台上还有什么寒星遗迹遗物吧。"));
                        RelicDialogueHelper.EndWithShop(finalDoneTail, client);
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

                    RelicDialogueHelper.EndWithShop(completeTail, client);
                });

            if (SamRouteState.GetStatus() == SamRouteStatus.Betrayed && !RelicQuestState.HasResearcherSoldTopChipsOnce())
            {
                AttachSamWillTopChipsBranch(tail, client, name);
            }

            if (SamRouteState.GetStatus() == SamRouteStatus.Betrayed &&
                PlayerStore.Instance != null &&
                !PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.FabricatorMachine))
            {
                AttachBetrayedFabricatorBranch(tail, client, name);
            }

            string browseText = LocUtil.Get("researcher_choice_not_yet", "暂时还没收到，你先在店里逛逛");
            RelicDialogueHelper.AddBranch(tail, null, browseText, browseText, browseNode =>
            {
                Dialogue declineTail = RelicDialogueHelper.ChainLines(
                    browseNode.NextDialogue(),
                    name,
                    "没关系，这种旧时代零件本来就不好找。",
                    "我先看看你柜台上还有没有别的寒星遗迹科技件吧。");
                RelicDialogueHelper.EndWithShop(declineTail, client);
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

        private static void AttachSamWillTopChipsBranch(Dialogue parent, StoreClient client, string name)
        {
            long bundlePrice = ComputeTopChipsBundlePrice();
            string askText = LocUtil.Get("researcher_ask_sam_top", "询问山姆·高与顶级芯片");
            Dialogue askPlayerNode = RelicDialogueHelper.CreatePlayerNode(askText);
            Dialogue samWillNode = RelicDialogueHelper.ChainLines(
                askPlayerNode.NextDialogue(),
                name,
                "……我听说山姆·高在拾荒场被带走了。不管他以前在研究所多混账，那些研究资料不该就这么断掉。",
                "我会继承山姆·高的意志——其实最近我自己也在破解那 4 种「顶级旧时代遗物」的加密芯片。",
                LocUtil.Format("researcher_sam_will_intro", "这批芯片我只在这里出售这一次，一共 {0} 信用点，你要接手吗？", bundlePrice));

            RelicDialogueHelper.AddBranch(
                samWillNode,
                "$",
                LocUtil.Format("researcher_buy_top_btn", "把那批顶级芯片全收了，{0} 信用点", bundlePrice),
                LocUtil.Format(RelicTextKeys.ResearcherChoiceBuyTopChips, "这 4 种顶级加密芯片我全要了，{0} 信用点", bundlePrice),
                buyTopNode =>
                {
                    if (!RelicDialogueHelper.HasCash((int)Math.Min(int.MaxValue, bundlePrice)))
                    {
                        RelicDialogueHelper.EndWithShop(
                            buyTopNode.NextDialogue().SetText(name, LocUtil.Format("researcher_buy_top_no_cash", "你手头现金不够 {0} 信用点。没关系，我先看看你店里的货。", bundlePrice)),
                            client);
                        return;
                    }

                    RelicDialogueHelper.SpendCash((int)Math.Min(int.MaxValue, bundlePrice));
                    foreach (RelicDefinition def in RelicCatalog.Relics)
                    {
                        if (def.Tier == RelicTier.Top)
                        {
                            RelicDialogueHelper.GiveDirectItemOrEmporium(def.ChipId);
                        }
                    }
                    RelicQuestState.MarkResearcherSoldTopChipsOnce();
                    RelicDialogueHelper.EndWithShop(
                        buyTopNode.NextDialogue().SetText(name, LocUtil.Get(RelicTextKeys.ResearcherBuyTopChipsReply, "4 种顶级加密芯片已经放进你的仓库了。这是我唯一一次出手这批芯片，替我们好好保存它们吧。")),
                        client);
                });

            string skipTopText = LocUtil.Get("researcher_buy_top_skip", "暂时先不买");
            RelicDialogueHelper.AddBranch(samWillNode, null, skipTopText, skipTopText, skipTopNode =>
            {
                Dialogue skipTail = RelicDialogueHelper.ChainLines(
                    skipTopNode.NextDialogue(),
                    name,
                    "好，这批芯片我会替你先留着。",
                    "等你手头宽裕或者有需要的时候再告诉我。");
                RelicDialogueHelper.EndWithShop(skipTail, client);
            });

            parent.AddChoice(DirectoryMaster.Item("postit"), askText, string.Empty, askPlayerNode);
        }

        private static void AttachBetrayedFabricatorBranch(Dialogue parent, StoreClient client, string name)
        {
            bool alreadyUnlocked = RelicQuestState.IsFabricatorUnlocked();
            int fabPrice = alreadyUnlocked ? FabricatorMachine.Price : RelicBalance.FabricatorUnlockCost;
            string choiceTitle = alreadyUnlocked
                ? LocUtil.Format(RelicTextKeys.ResearcherRebuyBtn, "再买一台遗物制作机，{0} 信用点", fabPrice)
                : LocUtil.Format("researcher_unlock_fab_btn", "解锁并买下遗物制作机，{0} 信用点", fabPrice);

            RelicDialogueHelper.AddBranch(parent, "$", choiceTitle, choiceTitle, buyFabNode =>
            {
                if (!RelicDialogueHelper.HasCash(fabPrice))
                {
                    RelicDialogueHelper.EndWithShop(
                        buyFabNode.NextDialogue().SetText(name, LocUtil.Format(RelicTextKeys.ResearcherRebuyNoCash, "你手头现金不足 {0} 信用点，等凑够了下次再找我拿制作机吧。我先看看柜台上的寒星遗物。", fabPrice)),
                        client);
                    return;
                }

                RelicDialogueHelper.SpendCash(fabPrice);
                RelicQuestState.UnlockFabricator();
                RelicDialogueHelper.GiveDirectItemOrEmporium(RelicItemIds.FabricatorMachine);
                RelicDialogueHelper.EndWithShop(
                    buyFabNode.NextDialogue().SetText(name, LocUtil.Get(RelicTextKeys.ResearcherRebuySuccess, "我把山姆·高留下的那台遗物制作机整理好放到你仓库里了。虽然是仿制设备，但请妥善保管，别再弄丢了。")),
                    client);
            });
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
                LocUtil.Get("elena_folding_box_gift_2", "我照着它的空间折叠原理做了一台低配民用版——这只「简易空间折叠匣」就送给你啦！无需密码就能直接打开，自带 4×4 保鲜空间，食物放进去不会变质哦。"));
        }

        private static long ComputeTopChipsBundlePrice()
        {
            long total = 0;
            foreach (RelicDefinition def in RelicCatalog.Relics)
            {
                if (def.Tier == RelicTier.Top)
                {
                    GameItem sample = DirectoryMaster.Item(def.ChipId);
                    total += sample != null ? Math.Max(100L, sample.unitValue) : 1000L;
                }
            }
            return total;
        }
    }
}
