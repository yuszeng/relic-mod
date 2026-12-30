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
            string name = LocUtil.Get(RelicTextKeys.NpcResearcherName);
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

            string wrongText = LocUtil.Get("researcher_trade_wrong");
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
                        LocUtil.Get("researcher_packer_deliver_1"),
                        LocUtil.Get("researcher_packer_deliver_2"),
                        LocUtil.Get("researcher_packer_deliver_3"));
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
                    int dayIdx = Math.Abs((StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0) % dailyKeys.Length);
                    doneTail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get(dailyKeys[dayIdx]));
                }

                doneTail = AppendEncyclopediaGiftIfFirstVisit(doneTail, name);
                doneTail = AppendSimpleFoldingBoxGiftIfReady(doneTail, name);
                if (hasAppraiser)
                {
                    doneTail = doneTail.NextDialogue().SetText(name, LocUtil.Get("researcher_appraiser_note"));
                }
                doneTail = AppendSamInheritanceIfBetrayed(doneTail, name);
                RelicDialogueHelper.EndWithShop(doneTail, client, stockElenaSamGoods);

                client.AddBasicDialog();
                RelicDialogueHelper.SetCustomTradeDialogues(
                    client,
                    name,
                    new[] { LocUtil.Get("researcher_trade_accept") },
                    new[] { LocUtil.Get("researcher_trade_done") },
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
                        LocUtil.Get("researcher_stage0_action"),
                        LocUtil.Get("researcher_stage0_intro"),
                        LocUtil.Format("researcher_stage0_ask", null, targetName),
                        LocUtil.Get("researcher_stage0_ask_2"));
                }
                else if (stage == 1)
                {
                    assignTail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get("researcher_stage1_action"),
                        LocUtil.Get("researcher_stage1_intro"),
                        LocUtil.Format("researcher_stage1_ask", null, targetName),
                        LocUtil.Get("researcher_stage1_ask_2"));
                }
                else
                {
                    assignTail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get("researcher_stage2_action"),
                        LocUtil.Get("researcher_stage2_intro"),
                        LocUtil.Format("researcher_stage2_ask", null, targetName),
                        LocUtil.Get("researcher_stage2_ask_2"));
                }

                int assignSamStage = RelicSaveData.GetInt(SamGaoStory.SamStoryStageKey, 0);
                if (SamRouteState.GetStatus() == SamRouteStatus.Undecided && assignSamStage >= 3)
                {
                    assignTail = assignTail.NextDialogue()
                        .SetText(name, LocUtil.Get("researcher_sam_concern"));
                }
                if (hasAppraiser)
                {
                    assignTail = assignTail.NextDialogue().SetText(name, LocUtil.Get("researcher_appraiser_note"));
                }
                assignTail = AppendEncyclopediaGiftIfFirstVisit(assignTail, name);
                assignTail = AppendSimpleFoldingBoxGiftIfReady(assignTail, name);
                assignTail = AppendSamInheritanceIfBetrayed(assignTail, name);
                RelicDialogueHelper.EndWithShop(assignTail, client, stockElenaSamGoods);

                client.AddBasicDialog();
                RelicDialogueHelper.SetCustomTradeDialogues(
                    client,
                    name,
                    new[] { LocUtil.Get("researcher_trade_accept") },
                    new[] { LocUtil.Get("researcher_trade_done") },
                    LocUtil.Get("researcher_trade_wrong"));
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
                    LocUtil.Get("researcher_revisit_0_action"),
                    LocUtil.Format("researcher_revisit_0_ask", null, targetName));
            }
            else if (stage == 1)
            {
                tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("researcher_revisit_1_action"),
                    LocUtil.Format("researcher_revisit_1_ask", null, targetName));
            }
            else
            {
                tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("researcher_revisit_2_action"),
                    LocUtil.Format("researcher_revisit_2_ask", null, targetName));
            }

            int samStage = RelicSaveData.GetInt(SamGaoStory.SamStoryStageKey, 0);
            if (SamRouteState.GetStatus() == SamRouteStatus.Undecided && samStage >= 3)
            {
                tail = tail.NextDialogue()
                    .SetText(name, LocUtil.Get("researcher_sam_concern"));
            }
            tail = AppendEncyclopediaGiftIfFirstVisit(tail, name);
            tail = AppendSimpleFoldingBoxGiftIfReady(tail, name);

            RelicDialogueHelper.AddBranch(
                tail,
                "$",
                LocUtil.Format("researcher_choice_submit_btn", null, targetName),
                LocUtil.Format(RelicTextKeys.ResearcherChoiceSubmit, null, targetName),
                submitNode =>
                {
                    GameItem relic = RelicQuestState.FindAuthenticOwnedRelic(targetId);
                    if (relic == null)
                    {
                        Dialogue missingTail = submitNode.NextDialogue().SetText(name, LocUtil.Format(RelicTextKeys.ResearcherMissing, null, targetName));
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
                            LocUtil.Format("researcher_complete_2_a", null, extraResearchGrant),
                            LocUtil.Get("researcher_complete_2_b"),
                            LocUtil.Get("researcher_complete_2_c"),
                            LocUtil.Get("researcher_complete_2_d"));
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
                            LocUtil.Format("researcher_complete_0_a", null, reward),
                            LocUtil.Format("researcher_complete_0_b", null, nextName),
                            LocUtil.Get("researcher_complete_0_c"))
                        : RelicDialogueHelper.ChainLines(
                            submitNode.NextDialogue(),
                            name,
                            LocUtil.Format("researcher_complete_1_a", null, reward),
                            LocUtil.Format("researcher_complete_1_b", null, nextName),
                            LocUtil.Get("researcher_complete_1_c"));

                    completeTail = AppendAppraiserAndSamAfterChoice(completeTail, name, hasAppraiser);
                    RelicDialogueHelper.EndWithShop(completeTail, client, stockElenaSamGoods);
                });

            string browseText = LocUtil.Get("researcher_choice_not_yet");
            RelicDialogueHelper.AddBranch(tail, null, browseText, browseText, browseNode =>
            {
                Dialogue declineTail = RelicDialogueHelper.ChainLines(
                    browseNode.NextDialogue(),
                    name,
                    LocUtil.Get("researcher_decline_1"),
                    LocUtil.Get("researcher_decline_2"));
                declineTail = AppendAppraiserAndSamAfterChoice(declineTail, name, hasAppraiser);
                RelicDialogueHelper.EndWithShop(declineTail, client, stockElenaSamGoods);
            });

            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("researcher_trade_accept") },
                new[] { LocUtil.Get("researcher_trade_done") },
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
                        || !RelicStateHelper.IsAuthentic(soldItem)
                        || !RelicConsumableTargetHelper.IsFullChargesIfConsumable(soldItem))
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
                        StoreUIManager.Instance?.Notify(LocUtil.Get("msg_researcher_packer_collected_all"));
                        RelicDialogueHelper.SetCustomTradeDialogues(
                            client,
                            name,
                            new[] { LocUtil.Get("researcher_packer_collected_accept") },
                            new[] { LocUtil.Get("researcher_packer_collected_done") },
                            wrongText);
                        client.acceptDealDialoguePlayed = false;
                    }
                    else
                    {
                        string soldItemName = LocUtil.Get($"item_{soldId}_name", soldId);
                        string missingId = hasBp ? RelicItemIds.IceBatteryJuice : RelicItemIds.IceBatteryBlueprint;
                        string missingName = LocUtil.Get($"item_{missingId}_name", missingId);
                        StoreUIManager.Instance?.Notify(LocUtil.Format("msg_researcher_packer_collected_one", null,
                            soldItemName,
                            missingName));
                        RelicDialogueHelper.SetCustomTradeDialogues(
                            client,
                            name,
                            new[] { LocUtil.Format("researcher_packer_one_accept", null, soldItemName, missingName) },
                            new[] { LocUtil.Format("researcher_packer_one_done", null, soldItemName, missingName) },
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
                tail = tail.NextDialogue().SetText(name, LocUtil.Get("researcher_appraiser_note"));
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
                    LocUtil.Get("researcher_sam_stock_again"));
            }

            return RelicDialogueHelper.ChainLines(
                tail.NextDialogue(),
                name,
                LocUtil.Get("researcher_sam_will_pre"),
                LocUtil.Get("researcher_sam_will_pre_2"),
                LocUtil.Get("researcher_sam_will_direct"),
                LocUtil.Get("researcher_sam_will_direct_2"));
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
                LocUtil.Get("researcher_encyclopedia_gift"))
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
                LocUtil.Get("elena_folding_box_gift_1"),
                LocUtil.Get("elena_folding_box_gift_2"));
        }
    }
}
