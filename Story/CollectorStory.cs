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
            string name = LocUtil.Get(RelicTextKeys.NpcCollectorName);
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
                int dayIdx = Math.Abs((StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0) % dailyKeys.Length);
                if (dayIdx == 0)
                {
                    client.spriteName = RelicPortraitRegistry.Resolve(tsundereSprite, client.spriteName);
                }
                Dialogue doneTail = SetPortrait(
                    client.mainDialogue.SetText(name, LocUtil.Get(dailyKeys[dayIdx])),
                    client,
                    dayIdx == 0 ? tsundereSprite : normalSprite);
                if (!RelicSaveData.GetBool(AlchemyHintSeenKey, false))
                {
                    RelicSaveData.SetBool(AlchemyHintSeenKey, true);
                    doneTail = ChainLinesWithPortraits(
                        doneTail.NextDialogue(),
                        name,
                        client,
                        (LocUtil.Get("collector_alchemy_route_hint"), normalSprite),
                        (LocUtil.Get("collector_alchemy_route_hint_2"), normalSprite),
                        (LocUtil.Get("collector_alchemy_route_hint_3"), normalSprite),
                        (LocUtil.Get("collector_alchemy_route_hint_4"), normalSprite));
                }
                if (RelicQuestState.GetAstroRecipeNoteStage() < 3)
                {
                    doneTail = SetPortrait(
                        doneTail.NextDialogue().SetText(name, LocUtil.Get("collector_astro_retro_grant"))
                            .SetStartAction(() => RelicQuestState.GrantAstroRecipeNote(3)),
                        client,
                        normalSprite);
                }
                if (!RelicQuestState.HasGiftedAstroSeed())
                {
                    doneTail = SetPortrait(
                        doneTail.NextDialogue().SetText(name, LocUtil.Get("collector_astro_seed_gift"))
                            .SetStartAction(() => RelicQuestState.GrantAstroSeedIfNeeded()),
                        client,
                        tsundereSprite);
                }
                if (hasAppraiser)
                {
                    doneTail = SetPortrait(
                        doneTail.NextDialogue().SetText(name, LocUtil.Get("collector_appraiser_warn")),
                        client,
                        normalSprite);
                }

                if (!RelicQuestState.IsLeylineInfuserUnlocked())
                {
                    doneTail = SetPortrait(doneTail.NextDialogue().SetText(
                        name,
                        LocUtil.Get("collector_infuser_ask")),
                        client,
                        normalSprite);

                    string infuserSubmitLabel = LocUtil.Get("collector_infuser_choice_submit");
                    RelicDialogueHelper.AddBranch(doneTail, "$", infuserSubmitLabel, infuserSubmitLabel, submitNode =>
                    {
                        GameItem conduit = RelicQuestState.FindAuthenticOwnedRelic(RelicItemIds.EarthInfusionConduit);
                        GameItem dew = RelicQuestState.FindAuthenticOwnedRelic(RelicItemIds.EarthSpiritDew);
                        if (conduit == null || dew == null)
                        {
                            Dialogue miss = SetPortrait(submitNode.NextDialogue().SetText(
                                name,
                                LocUtil.Get("collector_infuser_missing")),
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
                            (LocUtil.Get("collector_infuser_done_1"), tsundereSprite),
                            (LocUtil.Get("collector_infuser_done_2"), normalSprite));
                        EndWithNormalShop(unlocked, client, normalSprite);
                    });

                    string infuserBrowseLabel = LocUtil.Get("collector_infuser_choice_later");
                    RelicDialogueHelper.AddBranch(doneTail, null, infuserBrowseLabel, infuserBrowseLabel, browseNode =>
                    {
                        Dialogue later = SetPortrait(browseNode.NextDialogue().SetText(
                            name,
                            LocUtil.Get("collector_infuser_later")),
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
                    new[] { LocUtil.Get("collector_trade_accept") },
                    new[] { LocUtil.Get("collector_trade_done") },
                    LocUtil.Get("collector_trade_wrong"));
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
                        LocUtil.Get(RelicTextKeys.CollectorStage0Greet),
                        LocUtil.Get("collector_stage0_line2"),
                        LocUtil.Format("collector_stage0_ask", null, targetName));
                }
                else if (stage == 1)
                {
                    client.spriteName = RelicPortraitRegistry.Resolve(tsundereSprite, client.spriteName);
                    assignTail = ChainLinesWithPortraits(
                        client.mainDialogue,
                        name,
                        client,
                        (LocUtil.Get(RelicTextKeys.CollectorStage1Greet), tsundereSprite),
                        (LocUtil.Get("collector_stage1_line2"), tsundereSprite),
                        (LocUtil.Format("collector_stage1_ask", null, targetName), normalSprite));
                }
                else
                {
                    client.spriteName = RelicPortraitRegistry.Resolve(tsundereSprite, client.spriteName);
                    assignTail = ChainLinesWithPortraits(
                        client.mainDialogue,
                        name,
                        client,
                        (LocUtil.Get(RelicTextKeys.CollectorStage2Greet), tsundereSprite),
                        (LocUtil.Get("collector_stage2_line2"), normalSprite),
                        (LocUtil.Format("collector_stage2_ask", null, targetName), tsundereSprite));
                }
                if (hasAppraiser)
                {
                    assignTail = SetPortrait(
                        assignTail.NextDialogue().SetText(name, LocUtil.Get("collector_appraiser_warn_2")),
                        client,
                        normalSprite);
                }

                EndWithNormalShop(assignTail, client, normalSprite);
                client.AddBasicDialog();
                RelicDialogueHelper.SetCustomTradeDialogues(
                    client,
                    name,
                    new[] { LocUtil.Get("collector_trade_accept") },
                    new[] { LocUtil.Get("collector_trade_done") },
                    LocUtil.Get("collector_trade_wrong"));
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
                    (LocUtil.Get("collector_revisit_0_greet"), tsundereSprite),
                    (LocUtil.Format("collector_revisit_0_ask", null, targetName), normalSprite));
            }
            else if (stage == 1)
            {
                tail = ChainLinesWithPortraits(
                    client.mainDialogue,
                    name,
                    client,
                    (LocUtil.Get("collector_revisit_1_greet"), normalSprite),
                    (LocUtil.Format("collector_revisit_1_ask", null, targetName), normalSprite));
            }
            else
            {
                client.spriteName = RelicPortraitRegistry.Resolve(tsundereSprite, client.spriteName);
                tail = ChainLinesWithPortraits(
                    client.mainDialogue,
                    name,
                    client,
                    (LocUtil.Get("collector_revisit_2_greet"), tsundereSprite),
                    (LocUtil.Format("collector_revisit_2_ask", null, targetName), normalSprite));
            }
            if (hasAppraiser)
            {
                tail = SetPortrait(
                    tail.NextDialogue().SetText(name, LocUtil.Get("collector_appraiser_warn_2")),
                    client,
                    normalSprite);
            }

            string submitLabel = LocUtil.Format("collector_choice_submit_have", null, targetName);
            RelicDialogueHelper.AddBranch(tail, "$", submitLabel, submitLabel, submitNode =>
            {
                GameItem relic = RelicQuestState.FindAuthenticOwnedRelic(targetId);
                if (relic == null)
                {
                    Dialogue missingTail = ChainLinesWithPortraits(
                        submitNode.NextDialogue(),
                        name,
                        client,
                        (LocUtil.Format(RelicTextKeys.CollectorMissing, null, targetName), normalSprite),
                        (LocUtil.Get("collector_missing_2"), normalSprite));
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
                    RelicQuestState.GrantAstroRecipeNote(3, grantSamples: true);
                    RelicQuestState.GrantAstroSeedIfNeeded();
                    Dialogue finishTail = ChainLinesWithPortraits(
                        submitNode.NextDialogue(),
                        name,
                        client,
                        (LocUtil.Format("collector_finish_3_a", null, targetName), tsundereSprite),
                        (LocUtil.Get("collector_finish_3_b"), normalSprite),
                        (LocUtil.Get("collector_astro_reveal_3_a"), normalSprite),
                        (LocUtil.Get("collector_astro_reveal_3_c"), tsundereSprite),
                        (LocUtil.Get("collector_astro_seed_gift"), normalSprite));
                    EndWithNormalShop(finishTail, client, normalSprite);
                    return;
                }

                string nextId = RelicQuestState.RollNewCollectorTarget();
                string nextName = LocUtil.Get($"item_{nextId}_name", nextId);
                RelicQuestState.MarkCollectorAssigned(nextStage, day);
                RelicQuestState.GrantAstroRecipeNote(nextStage);

                (string text, string sprite)[] successLines = stage == 0
                    ? new[]
                    {
                        (LocUtil.Format("collector_success_0_a", null, targetName), tsundereSprite),
                        (LocUtil.Format("collector_success_0_b", null, nextName), normalSprite),
                        (LocUtil.Get("collector_astro_reveal_1_a"), normalSprite),
                        (LocUtil.Get("collector_astro_reveal_1_c"), tsundereSprite)
                    }
                    : new[]
                    {
                        (LocUtil.Get("collector_success_1_a"), tsundereSprite),
                        (LocUtil.Format("collector_success_1_b", null, nextName), normalSprite),
                        (LocUtil.Get("collector_astro_reveal_2_a"), normalSprite),
                        (LocUtil.Get("collector_astro_reveal_2_b"), tsundereSprite)
                    };

                EndWithNormalShop(
                    ChainLinesWithPortraits(submitNode.NextDialogue(), name, client, successLines),
                    client,
                    normalSprite);
            });

            string notYetText = LocUtil.Get("collector_choice_not_yet");
            RelicDialogueHelper.AddBranch(tail, null, notYetText, notYetText, browseNode =>
            {
                Dialogue declineTail = ChainLinesWithPortraits(
                    browseNode.NextDialogue(),
                    name,
                    client,
                    (LocUtil.Get("collector_not_yet_reply"), tsundereSprite),
                    (LocUtil.Format("collector_not_yet_reply_2", null, targetName), normalSprite));
                EndWithNormalShop(declineTail, client, normalSprite);
            });

            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("collector_trade_accept_2") },
                new[] { LocUtil.Get("collector_trade_done_2") },
                LocUtil.Get("collector_trade_wrong_2"));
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
