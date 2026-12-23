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
            string stageLabel = stage == 0
                ? LocUtil.Get("researcher_stage_label_0", "初步研究")
                : (stage == 1 ? LocUtil.Get("researcher_stage_label_1", "深入研究") : LocUtil.Get("researcher_stage_label_2", "古代技术"));

            string researcherSprite = stage == 0
                ? RelicPortraitRegistry.Resolve(RelicPortraitRegistry.ResearcherGlasses, SpriteDict.GetRandomSciFemaleSpriteName())
                : RelicPortraitRegistry.Resolve(RelicPortraitRegistry.ResearcherRelaxed, SpriteDict.GetRandomSciFemaleSpriteName());

            StoreClient client = RelicBuyerFactory.CreateRelicBuyerShell(
                RelicBuyerFactory.ResearcherBuyerId,
                name,
                "FACTION_UPPER_LEVEL",
                isUpper: true,
                budget: RelicBalance.ResearcherBudget,
                hasAppraiser: true,
                item => RelicStateHelper.IsRelic(item) && item.IsTag(RelicItemIds.TagIceCategory),
                acceptRetailMarkup: true,
                spriteOverride: researcherSprite);

            if (stage == 0)
            {
                client.mainDialogue
                    .SetText(name, LocUtil.Get("researcher_stage0_greet", "（她推了推鼻梁上的黑框眼镜，神情紧绷地打量着四周。）\n抱歉，我是周三例行过来采集旧时代科技样本的研究员。我随身带着高精度鉴定机，店里如果有冰块里切出来的科技遗物，只要是真品我都会按研究预算收下。"))
                    .NextDialogue()
                    .SetText(name, LocUtil.Format(RelicTextKeys.ResearcherStage0, "研究所那边的老设备太缺乏有效对照组了，只有封存在极寒冰层里的旧时代零件才足够完整。\n【{0}任务】目前急需真品「{1}」作为对照样本，拜托你帮我留意一下。", stageLabel, targetName));
            }
            else if (stage == 1)
            {
                client.mainDialogue
                    .SetText(name, LocUtil.Get("researcher_stage1_greet", "（她今天似乎没那么拘谨了，摘下厚重的护目镜收进随身包里，露出的眉眼比上次柔和好看得多。）\n周三好，店主。上次你提供的样本数据比研究所预期的还要干净，让我少熬了好几个通宵呢。"))
                    .NextDialogue()
                    .SetText(name, LocUtil.Format(RelicTextKeys.ResearcherStage1, "说起来，每次来你这儿挑样本，总比在研究所里被一帮老学究盯着写报告自在多了。\n【{0}任务】这周我需要真品「{1}」，要是柜台上有其他冰块科技遗物我也会一并看看。", stageLabel, targetName));
            }
            else
            {
                client.mainDialogue
                    .SetText(name, LocUtil.Get("researcher_stage2_greet", "（她轻笑着走进店里，早已没了初见时那种生人勿近的学者架子，神态舒展又动人。）\n又是周三了，老实说，每周来你这里挑样本是我整周最轻松的时候——连实验室的咖啡喝起来都没你店里的空气顺口。"))
                    .NextDialogue()
                    .SetText(name, LocUtil.Format(RelicTextKeys.ResearcherStage2, "我的集水与过滤课题已经到了最后临门一脚，多亏了这段时间你一直帮我搜集完好的冰块遗物。\n【{0}任务】只要再拿到真品「{1}」，这项技术就能彻底突破瓶颈了。", stageLabel, targetName));
            }

            int samStage = RelicSaveData.GetInt(SamGaoStory.SamStoryStageKey, 0);
            if (SamRouteState.GetStatus() == SamRouteStatus.Undecided && samStage >= 3)
            {
                client.mainDialogue.NextDialogue()
                    .SetText(name, LocUtil.Get("researcher_sam_concern", "对了……听说以前在研究所共事过的那位老同事最近好像出事了，稽查队都在四处找他。店主，你最近有见过他吗？"));
            }

            RelicDialogueHelper.AddBranch(
                client.mainDialogue,
                "$",
                LocUtil.Format("researcher_choice_submit_btn", "提交「{0}」（真品）", targetName),
                LocUtil.Format(RelicTextKeys.ResearcherChoiceSubmit, "提交研究样本「{0}」（真品）", targetName),
                submitNode =>
                {
                    GameItem relic = RelicQuestState.FindAuthenticOwnedRelic(targetId);
                    if (relic == null)
                    {
                        RelicDialogueHelper.EndWithShop(
                            submitNode.NextDialogue().SetText(name, LocUtil.Format(RelicTextKeys.ResearcherMissing, "唔……我在店里没找到真品「{0}」，仿制品的结构参数没法用来做实验对照。没关系，我先看看你柜台上别的冰块科技遗物。", targetName)),
                            client);
                        return;
                    }

                    long reward = RelicQuestState.ComputeCommissionReward(relic);
                    relic.Destroy();
                    RelicDialogueHelper.GrantCash((int)Math.Min(int.MaxValue, reward));

                    string unlockMsg = string.Empty;
                    if (stage >= 2)
                    {
                        RelicQuestState.UnlockMoistureLimit();
                        RelicQuestState.UnlockHydroreedChip();
                        unlockMsg = LocUtil.Get("researcher_tech_unlock_msg", "\n【技术解锁】已解除多台集水器共享空气限制，并开放古代九头蛇过滤器 3D 打印芯片购买！");
                    }
                    else
                    {
                        RelicQuestState.SetResearcherStage(stage + 1);
                    }

                    string nextId = RelicQuestState.RollNewResearcherTarget();
                    string nextName = LocUtil.Get($"item_{nextId}_name", nextId);

                    string successKey = stage == 0 ? RelicTextKeys.ResearcherComplete0 : (stage == 1 ? RelicTextKeys.ResearcherComplete1 : RelicTextKeys.ResearcherComplete2);
                    string successFallback = stage == 0
                        ? "数据核验完全吻合！这是 {0} 信用点研究拨款。{1}\n下周三我希望能看到「{2}」，我先去看看柜台上的其他冰块遗物。"
                        : (stage == 1
                            ? "太棒了，这组样本成色比我预想的还要好。{0} 信用点已入账。{1}\n下周三拜托你帮我留意「{2}」啦，我先逛逛店里。"
                            : "终于完成了……谢谢你这段时间一直帮我，这些 {0} 信用点研究拨款请收下。{1}\n下周三如果有「{2}」也请留给我，现在先看看你的货架吧。");

                    RelicDialogueHelper.EndWithShop(
                        submitNode.NextDialogue().SetText(name, LocUtil.Format(successKey, successFallback, reward, unlockMsg, nextName)),
                        client);
                });

            string refreshLabel = LocUtil.Get("researcher_choice_refresh", "更换研究样本");
            RelicDialogueHelper.AddBranch(client.mainDialogue, "postit", refreshLabel, refreshLabel, refreshNode =>
            {
                string nextId = RelicQuestState.RollNewResearcherTarget();
                string nextName = LocUtil.Get($"item_{nextId}_name", nextId);
                RelicDialogueHelper.EndWithShop(
                    refreshNode.NextDialogue().SetText(name, LocUtil.Format("researcher_refresh_reply", "好的，我重新调整下实验清单，那就改找真品「{0}」吧。我先看看你店里的其他冰块科技遗物。", nextName)),
                    client);
            });

            if (SamRouteState.GetStatus() == SamRouteStatus.Betrayed && !RelicQuestState.HasResearcherSoldTopChipsOnce())
            {
                AttachSamWillTopChipsBranch(client, name);
            }

            if (SamRouteState.GetStatus() == SamRouteStatus.Betrayed &&
                PlayerStore.Instance != null &&
                !PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.FabricatorMachine))
            {
                AttachBetrayedFabricatorBranch(client, name);
            }

            string browseText = LocUtil.Get(RelicTextKeys.CollectorChoiceBrowse, "先看看店里的货吧");
            RelicDialogueHelper.AddBranch(client.mainDialogue, null, browseText, browseText, browseNode =>
            {
                RelicDialogueHelper.EndWithShop(browseNode, client);
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static void AttachSamWillTopChipsBranch(StoreClient client, string name)
        {
            long bundlePrice = ComputeTopChipsBundlePrice();
            Dialogue samWillNode = new Dialogue().SetText(
                name,
                LocUtil.Format("researcher_sam_will_intro", "……我听说山姆·高在拾荒场被带走了。不管他以前在研究所多混账，那些研究资料不该就这么断掉。\n我会继承山姆·高的意志——其实最近我自己也在破解那 4 种「顶级旧时代遗物」的加密芯片。这批芯片我只在这里出售这一次，一共 {0} 信用点，你要接手吗？", bundlePrice));

            RelicDialogueHelper.AddBranch(
                samWillNode,
                "$",
                LocUtil.Format("researcher_buy_top_btn", "买下全部顶级芯片（{0}）", bundlePrice),
                LocUtil.Format(RelicTextKeys.ResearcherChoiceBuyTopChips, "买下 4 种顶级加密芯片（{0} 信用点，仅此一次）", bundlePrice),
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
                RelicDialogueHelper.EndWithShop(skipTopNode, client);
            });

            client.mainDialogue.AddChoice(DirectoryMaster.Item("postit"), LocUtil.Get("researcher_ask_sam_top", "询问山姆·高与顶级芯片"), string.Empty, samWillNode);
        }

        private static void AttachBetrayedFabricatorBranch(StoreClient client, string name)
        {
            bool alreadyUnlocked = RelicQuestState.IsFabricatorUnlocked();
            int fabPrice = alreadyUnlocked ? FabricatorMachine.Price : RelicBalance.FabricatorUnlockCost;
            string choiceTitle = alreadyUnlocked
                ? LocUtil.Format(RelicTextKeys.ResearcherRebuyBtn, "补购遗物制作机（{0} 信用点）", fabPrice)
                : LocUtil.Format("researcher_unlock_fab_btn", "解锁并购买遗物制作机（{0} 信用点）", fabPrice);

            RelicDialogueHelper.AddBranch(client.mainDialogue, "$", choiceTitle, choiceTitle, buyFabNode =>
            {
                if (!RelicDialogueHelper.HasCash(fabPrice))
                {
                    RelicDialogueHelper.EndWithShop(
                        buyFabNode.NextDialogue().SetText(name, LocUtil.Format(RelicTextKeys.ResearcherRebuyNoCash, "你手头现金不足 {0} 信用点，等凑够了周三再找我拿制作机吧。我先看看柜台上的冰块遗物。", fabPrice)),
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
