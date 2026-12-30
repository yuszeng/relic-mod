using System;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;
using RelicArchive.Supply;

namespace RelicArchive.Story
{
    /// <summary>
    /// 山姆·高剧情线：每周五到店售卖封存块与制作机/芯片解锁，并在危机后触发警官盘查（保护/出卖分支）。
    /// </summary>
    internal static class SamGaoStory
    {
        public const string SamClientId = "relic_sam_gao";
        public const string OfficerClientId = "relic_sam_officer";

        internal const string SamStoryStageKey = "sam_story_stage";
        private const string SamMetBeforeKey = "sam_met_before";
        private const string SamVisitDayKey = "sam_last_visit_day";
        private const string SamCrisisDayKey = "sam_crisis_day";
        private const string SamFreeNoteGivenKey = "sam_free_note_given";
        private const string OfficerVisitDayKey = "sam_officer_visit_day";

        public static void RegisterClients()
        {
            if (StoreClientListDict.storeClientDict == null)
            {
                return;
            }
            if (!StoreClientListDict.storeClientDict.ContainsKey(SamClientId))
            {
                StoreClientListDict.storeClientDict[SamClientId] = CreateSamClient;
            }
            if (!StoreClientListDict.storeClientDict.ContainsKey(OfficerClientId))
            {
                StoreClientListDict.storeClientDict[OfficerClientId] = CreateOfficerClient;
            }
        }

        public static void TrySpawnVisitors(StoreClientManager manager, int day, int dow)
        {
            SamRouteStatus samStatus = SamRouteState.GetStatus();
            int samStage = RelicSaveData.GetInt(SamStoryStageKey, 0);

            if (dow == 5 &&
                day >= 12 &&
                samStatus != SamRouteStatus.Betrayed &&
                !(samStage == 3 && samStatus == SamRouteStatus.Undecided) &&
                RelicSaveData.GetInt(SamVisitDayKey, -1) != day)
            {
                RelicSaveData.SetInt(SamVisitDayKey, day);
                manager.TryAddClient(CreateSamClient(), noDuplicate: true);
            }

            if (samStage == 3 &&
                samStatus == SamRouteStatus.Undecided &&
                day > RelicSaveData.GetInt(SamCrisisDayKey, -1) &&
                RelicSaveData.GetInt(OfficerVisitDayKey, -1) != day)
            {
                RelicSaveData.SetInt(OfficerVisitDayKey, day);
                manager.TryAddClient(CreateOfficerClient(), noDuplicate: true);
            }
        }

        public static StoreClient CreateSamClient()
        {
            string name = LocUtil.Get(RelicTextKeys.NpcSamName);
            SamRouteStatus route = SamRouteState.GetStatus();

            StoreClient client = new StoreClient();
            client.identifier = SamClientId;
            client.displayName = name;
            client.spriteName = RelicPortraitRegistry.Resolve(
                RelicPortraitRegistry.SamGao,
                SpriteDict.GetRandomLowerLevelSpriteName());
            client.clientFaction = "FACTION_LOWER_LEVEL";
            StoreClientFactionSetup.InitLowerLevelCitizen(client);
            client.clientIntent = StoreClient.ClientIntent.SELL;
            client.isOfferWholesale = false;
            client.isBargainAvailable = false;
            client.isRegularSellDisable = false;
            client.acceptRetailMarkup = false;
            client.tradeReputationMultiplier = 0.0;
            bool isRepeatableVendor = route == SamRouteStatus.Protected &&
                RelicSaveData.GetBool("sam_protected_explained", false) &&
                RelicQuestState.IsFabricatorUnlocked();
            client.dismissable = isRepeatableVendor;

            if (route == SamRouteStatus.Protected)
            {
                const string SamEscapedExplainedKey = "sam_protected_explained";
                bool hasGoods = HasAnySamGoodsToSell();
                Dialogue tail;
                if (!RelicSaveData.GetBool(SamEscapedExplainedKey, false))
                {
                    RelicSaveData.SetBool(SamEscapedExplainedKey, true);
                    tail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get("sam_escaped_1"),
                        LocUtil.Get("sam_escaped_2"),
                        LocUtil.Get("sam_escaped_3"),
                        hasGoods
                            ? LocUtil.Get("sam_escaped_4_goods")
                            : LocUtil.Get("sam_escaped_4_empty"));
                }
                else if (hasGoods)
                {
                    string[] gossipKeys = { RelicTextKeys.SamGossip1, RelicTextKeys.SamGossip2, RelicTextKeys.SamGossip3 };
                    int dayIdx = Math.Abs((StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0) % gossipKeys.Length);
                    tail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get(gossipKeys[dayIdx]).Split('\n'));
                }
                else
                {
                    string[] idleKeys = { "sam_idle_gossip_1", "sam_idle_gossip_2", "sam_idle_gossip_3" };
                    int dayIdx = Math.Abs((StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0) % idleKeys.Length);
                    tail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get(idleKeys[dayIdx]).Split('\n'));
                }
                AttachSamPostDialogue(client, tail, name, () =>
                {
                    if (!RelicSaveData.GetBool(SamFreeNoteGivenKey, false))
                    {
                        RelicSaveData.SetBool(SamFreeNoteGivenKey, true);
                        RelicQuestState.GiveNoteToPlayer(
                            LocUtil.Get("note_normal_fab_title"),
                            LocUtil.Get("note_normal_fab_body"));
                    }
                    StockSamGoods();
                });
            }
            else if (route == SamRouteStatus.Betrayed)
            {
                client.dismissable = true;
                RelicDialogueHelper.EndWithLeave(
                    client.mainDialogue.SetText(name, LocUtil.Get(RelicTextKeys.SamBetrayedLine)));
            }
            else
            {
                int samStage = RelicSaveData.GetInt(SamStoryStageKey, 0);
                if (samStage == 0)
                {
                    BuildSamStage0Intro(client, name);
                }
                else if (samStage == 1)
                {
                    BuildSamStage1Coop(client, name);
                }
                else
                {
                    BuildSamStage2Crisis(client, name);
                }
            }

            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("sam_trade_accept") },
                new[] { LocUtil.Get("sam_trade_done") });
            client.CompleteClientCreation(false);
            return client;
        }

        private static void BuildSamStage0Intro(StoreClient client, string name)
        {
            bool metBefore = RelicSaveData.GetBool(SamMetBeforeKey, false);
            client.mainDialogue.SetStartAction(delegate
            {
                RelicSaveData.SetBool(SamMetBeforeKey, true);
            });
            Dialogue tail = metBefore
                ? RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("sam_stage0_revisit_1"),
                    LocUtil.Get("sam_stage0_revisit_2"))
                : RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get(RelicTextKeys.SamStage0Line1),
                    LocUtil.Get("sam_stage0_line2"),
                    LocUtil.Get("sam_stage0_line3"),
                    LocUtil.Get("sam_stage0_line4"));
            AttachSamPostDialogue(client, tail, name, () =>
            {
                RelicSaveData.SetInt(SamStoryStageKey, 1);
                StockSamGoods();
            });
        }

        private static void BuildSamStage1Coop(StoreClient client, string name)
        {
            bool hasGoods = HasAnySamGoodsToSell();
            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                hasGoods
                    ? LocUtil.Get("sam_stage1_open_goods")
                    : LocUtil.Get("sam_stage1_open_empty"),
                LocUtil.Get("sam_stage1_line2"),
                LocUtil.Get("sam_stage1_line3"),
                LocUtil.Get("sam_stage1_line4"));
            AttachSamPostDialogue(client, tail, name, () =>
            {
                RelicSaveData.SetInt(SamStoryStageKey, 2);
                StockSamGoods();
            });
        }

        private static void BuildSamStage2Crisis(StoreClient client, string name)
        {
            bool hasGoods = HasAnySamGoodsToSell();
            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get(RelicTextKeys.SamStage2Line1),
                hasGoods
                    ? LocUtil.Get(RelicTextKeys.SamStage2Line2)
                    : LocUtil.Get("sam_stage2_line2_empty"),
                LocUtil.Get("sam_stage2_line3"));
            AttachSamPostDialogue(client, tail, name, () =>
            {
                int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
                RelicSaveData.SetInt(SamStoryStageKey, 3);
                RelicSaveData.SetInt(SamCrisisDayKey, day);
                StockSamGoods();
            });
        }

        private static void AttachSamPostDialogue(StoreClient client, Dialogue tail, string name, Action onEnterShop)
        {
            if (RelicQuestState.IsFabricatorUnlocked())
            {
                if (HasAnySamGoodsToSell())
                {
                    RelicDialogueHelper.EndWithShop(tail, client, onEnterShop);
                }
                else
                {
                    tail.SetEndAction(delegate
                    {
                        onEnterShop?.Invoke();
                        DialogUIManager.Instance?.CurrentClientLeave(0f);
                    });
                }
                return;
            }

            int unlockCost = RelicBalance.FabricatorUnlockCost;
            RelicDialogueHelper.AddBranch(
                tail,
                "$",
                LocUtil.Format(RelicTextKeys.SamChoiceUnlockBtn, null, unlockCost),
                LocUtil.Format(RelicTextKeys.SamChoiceUnlockPlayer, null, unlockCost),
                unlockNode =>
                {
                    if (!RelicDialogueHelper.HasCash(unlockCost))
                    {
                        Dialogue noCashNode = unlockNode.NextDialogue().SetText(
                            name,
                            LocUtil.Format(RelicTextKeys.SamUnlockNoCash, null, unlockCost));
                        noCashNode.SetEndAction(delegate
                        {
                            DialogUIManager.Instance?.CurrentClientLeave(0f);
                        });
                        return;
                    }

                    if (RelicQuestState.IsFabricatorUnlocked())
                    {
                        RelicDialogueHelper.EndWithShop(
                            RelicDialogueHelper.ChainLines(
                                unlockNode.NextDialogue(),
                                name,
                                LocUtil.Get(RelicTextKeys.SamUnlockSuccess),
                                LocUtil.Get("sam_unlock_success_2")),
                            client,
                            onEnterShop);
                        return;
                    }

                    bool alreadyOwns = false;
                    try
                    {
                        alreadyOwns = PlayerStore.Instance != null
                            && PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.FabricatorMachine);
                    }
                    catch (Exception ex)
                    {
                        ModContext.Log?.Error("SamGaoStory IsPlayerOwnThisItem check failed: " + ex);
                    }

                    try
                    {
                        if (!alreadyOwns)
                        {
                            RelicDialogueHelper.GiveItemOnTableOrEmporium(RelicItemIds.FabricatorMachine);
                        }
                        RelicQuestState.UnlockFabricator();
                        RelicDialogueHelper.SpendCash(unlockCost);
                    }
                    catch (Exception ex)
                    {
                        ModContext.Log?.Error("SamGaoStory unlock fabricator failed: " + ex);
                        StoreUIManager.Instance?.Notify(LocUtil.Get("sam_unlock_success"));
                    }

                    RelicDialogueHelper.EndWithShop(
                        RelicDialogueHelper.ChainLines(
                            unlockNode.NextDialogue(),
                            name,
                            LocUtil.Get(RelicTextKeys.SamUnlockSuccess),
                            LocUtil.Get("sam_unlock_success_2")),
                        client,
                        onEnterShop);
                });

            string skipText = LocUtil.Get(RelicTextKeys.SamChoiceSkip);
            RelicDialogueHelper.AddBranch(tail, "postit", skipText, skipText, skipNode =>
            {
                Dialogue skipTail = RelicDialogueHelper.ChainLines(
                    skipNode.NextDialogue(),
                    name,
                    LocUtil.Get("sam_skip_reply_1"),
                    LocUtil.Get(RelicTextKeys.SamSkipReply));
                skipTail.SetEndAction(delegate
                {
                    DialogUIManager.Instance?.CurrentClientLeave(0f);
                });
            });
        }

        public static StoreClient CreateOfficerClient()
        {
            string name = LocUtil.Get(RelicTextKeys.NpcOfficerName);
            StoreClient client = new StoreClient();
            client.identifier = OfficerClientId;
            client.displayName = name;
            client.spriteName = SpriteDict.GetRandomSecSpriteName();
            StoreClientFactionSetup.InitSecurity(client);
            client.clientIntent = StoreClient.ClientIntent.BUY;
            client.dismissable = false;
            client.SetBudget(0);
            client.clientBuyingTagList.Clear();

            Dialogue officerTail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("officer_greet_1"),
                LocUtil.Get("officer_greet_2"));

            RelicDialogueHelper.AddBranch(
                officerTail,
                "$",
                LocUtil.Get(RelicTextKeys.OfficerChoiceSeenBtn),
                LocUtil.Get(RelicTextKeys.OfficerChoiceSeenPlayer),
                seenNode =>
                {
                    SamRouteState.SetStatus(SamRouteStatus.Betrayed);
                    RelicSaveData.SetInt(SamStoryStageKey, 4);
                    RelicDialogueHelper.GrantCash(500);
                    RelicDialogueHelper.EndWithLeave(
                        seenNode.NextDialogue().SetText(name, LocUtil.Get(RelicTextKeys.OfficerSeenReply)));
                });

            RelicDialogueHelper.AddBranch(
                officerTail,
                null,
                LocUtil.Get(RelicTextKeys.OfficerChoiceUnseenBtn),
                LocUtil.Get(RelicTextKeys.OfficerChoiceUnseenPlayer),
                unseenNode =>
                {
                    SamRouteState.SetStatus(SamRouteStatus.Protected);
                    RelicSaveData.SetInt(SamStoryStageKey, 4);
                    RelicDialogueHelper.EndWithLeave(
                        unseenNode.NextDialogue().SetText(name, LocUtil.Get(RelicTextKeys.OfficerUnseenReply)));
                });

            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("sam_trade_accept") },
                new[] { LocUtil.Get("sam_trade_done") });
            client.CompleteClientCreation(false);
            return client;
        }

        private static bool HasAnySamGoodsToSell()
        {
            return PlayerStore.Instance != null && RelicQuestState.IsFabricatorUnlocked();
        }

        private static void StockSamGoods()
        {
            if (PlayerStore.Instance == null || !RelicQuestState.IsFabricatorUnlocked())
            {
                return;
            }

            if (!PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.FabricatorMachine))
            {
                PlayerStore.Instance.AddDirectSellingItemToTable(RelicItemIds.FabricatorMachine);
            }
            if (!PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.ProgrammableRelicChip)
                || UnityEngine.Random.Range(0, 100) < 20)
            {
                PlayerStore.Instance.AddDirectSellingItemToTable(RelicItemIds.ProgrammableRelicChip);
            }
            foreach (RelicDefinition relic in RelicCatalog.Relics)
            {
                if (!relic.AllowFabrication || relic.BrokerExclusive || !SamRouteState.CanPurchaseChip(relic.Tier))
                {
                    continue;
                }
                if (!RelicProgrammableChipHelper.HasOwnedOrMemorizedChip(relic.ChipId))
                {
                    PlayerStore.Instance.AddDirectSellingItemToTable(relic.ChipId);
                }
            }
        }
    }
}
