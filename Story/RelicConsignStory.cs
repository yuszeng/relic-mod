using System;
using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;
using RelicArchive.Trade;

namespace RelicArchive.Story
{
    /// <summary>
    /// 柜台「开窗赌石 / 代切掉包」剧情线：
    /// - 委托人通过封存块裂缝辨认出目标遗物与原本品质，拜托店主用切开机代切，约定 2 天后取货。
    /// - 取货时：玩家可老实交付真品（收手工费）、用伪装过标签的低品质真品/仿品掉包（收手工费，后续概率触发索赔/扣声望）、或坦白切坏按 80% 赔偿。
    /// </summary>
    internal static class RelicConsignStory
    {
        public const string OfferClientId = "relic_consign_offer";
        public const string ReturnClientId = "relic_consign_return";
        public const string FollowupClientId = "relic_consign_followup";

        private const string StatusKey = "consign_status"; // 0=空闲, 1=待交付, 2=欺骗后待回访
        private const string TargetIdKey = "consign_target_id";
        private const string ExpectedQualityKey = "consign_expected_quality";
        private const string DueDayKey = "consign_due_day";
        private const string CheatDueDayKey = "consign_cheat_due_day";
        private const string CooldownDayKey = "consign_cooldown_day";
        private const string VisitDayKey = "consign_visit_day";
        private const string IsUpperKey = "consign_is_upper";
        private const string SpriteNameKey = "consign_sprite_name";

        public static void RegisterClientFactories()
        {
            if (StoreClientListDict.storeClientDict == null)
            {
                return;
            }
            StoreClientListDict.storeClientDict[OfferClientId] = CreateOfferClient;
            StoreClientListDict.storeClientDict[ReturnClientId] = CreateReturnClient;
            StoreClientListDict.storeClientDict[FollowupClientId] = CreateFollowupClient;
        }

        public static void TrySpawnVisitor(StoreClientManager manager, int day)
        {
            if (manager == null || RelicSaveData.GetInt(VisitDayKey, -1) == day)
            {
                return;
            }

            int status = RelicSaveData.GetInt(StatusKey, 0);
            if (status == 1)
            {
                int dueDay = RelicSaveData.GetInt(DueDayKey, day + 2);
                if (day >= dueDay)
                {
                    RelicSaveData.SetInt(VisitDayKey, day);
                    manager.TryAddClient(CreateReturnClient(), noDuplicate: true);
                }
                return;
            }

            if (status == 2)
            {
                int cheatDueDay = RelicSaveData.GetInt(CheatDueDayKey, day + 2);
                if (day >= cheatDueDay)
                {
                    bool isUpper = RelicSaveData.GetBool(IsUpperKey, false);
                    int catchChance = isUpper ? 40 : 30;
                    if (UnityEngine.Random.Range(0, 100) < catchChance)
                    {
                        RelicSaveData.SetInt(VisitDayKey, day);
                        manager.TryAddClient(CreateFollowupClient(), noDuplicate: true);
                    }
                    else
                    {
                        RelicSaveData.SetInt(StatusKey, 0);
                        RelicSaveData.SetInt(CooldownDayKey, day + 2);
                    }
                }
                return;
            }

            int cooldownDay = RelicSaveData.GetInt(CooldownDayKey, 4);
            if (day < cooldownDay)
            {
                return;
            }

            if (PlayerStore.Instance == null || !PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.CutterMachine))
            {
                return;
            }

            if (UnityEngine.Random.Range(0, 100) < 35)
            {
                RelicSaveData.SetInt(VisitDayKey, day);
                manager.TryAddClient(CreateOfferClient(), noDuplicate: true);
            }
        }

        public static StoreClient CreateDebugClient()
        {
            int status = RelicSaveData.GetInt(StatusKey, 0);
            if (status == 1)
            {
                return CreateReturnClient();
            }
            if (status == 2)
            {
                return CreateFollowupClient();
            }
            return CreateOfferClient();
        }

        public static StoreClient CreateOfferClient()
        {
            string name = LocUtil.Get("npc_relic_consign_name");
            bool isUpper = UnityEngine.Random.Range(0, 100) < 50;
            string spriteName = isUpper
                ? SpriteDict.GetRandomUpperSpriteName()
                : SpriteDict.GetRandomLowerLevelSpriteName();
            RelicSaveData.SetBool(IsUpperKey, isUpper);
            RelicSaveData.SetString(SpriteNameKey, spriteName);
            StoreClient client = CreateShell(OfferClientId, name, isUpper, spriteName);
            client.dismissable = true;

            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            RelicDefinition targetDef = RollConsignTarget(day);
            int perfectChance = day >= 50 ? 65 : (day >= 20 ? 50 : 35);
            RelicQuality expectedQuality = UnityEngine.Random.Range(0, 100) < perfectChance
                ? RelicQuality.Perfect
                : RelicQuality.Normal;

            string targetName = LocUtil.Get($"item_{targetDef.Id}_name", targetDef.Id);
            string qualityLabel = RelicStateHelper.GetQualityDisplay(expectedQuality);
            int expectedValue = ComputeExpectedValue(targetDef, expectedQuality);
            int fee = Math.Max(120, (int)Math.Round(expectedValue * 0.35, MidpointRounding.AwayFromZero));

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("consign_offer_1"),
                LocUtil.Format("consign_offer_2", null, targetName, qualityLabel),
                LocUtil.Format("consign_offer_3", null, fee));

            string acceptText = LocUtil.Format("consign_choice_accept", null, fee);
            RelicDialogueHelper.AddBranch(tail, "$", acceptText, acceptText, acceptNode =>
            {
                bool isMid = targetDef.Tier == RelicTier.Mid;
                string blockId = targetDef.Category == RelicCategory.TechIce
                    ? (isMid ? RelicItemIds.IceBlock2 : RelicItemIds.IceBlock3)
                    : (isMid ? RelicItemIds.EarthBlock2 : RelicItemIds.EarthBlock3);
                GameItem block = ItemSpawner.Spawn(blockId);
                if (block != null)
                {
                    block.ModifyTag("TAG_CONSIGN_TARGET_ID", t => t.Enable().SetString(targetDef.Id), skipValidate: true);
                    block.ModifyTag("TAG_CONSIGN_TARGET_QUALITY", t => t.Enable().SetInt((int)expectedQuality), skipValidate: true);
                    block.unitValue = 0;
                    RelicDialogueHelper.GiveItemOnTableOrEmporium(block);
                }

                int dueDay = day + 2;
                GameItem slip = CreateConsignSlip(targetName, qualityLabel, dueDay, fee);
                if (slip != null)
                {
                    RelicDialogueHelper.GiveItemOnTableOrEmporium(slip);
                }

                RelicSaveData.SetBool(IsUpperKey, isUpper);
                RelicSaveData.SetString(SpriteNameKey, spriteName);
                RelicSaveData.SetInt(StatusKey, 1);
                RelicSaveData.SetString(TargetIdKey, targetDef.Id);
                RelicSaveData.SetInt(ExpectedQualityKey, (int)expectedQuality);
                RelicSaveData.SetInt(DueDayKey, dueDay);

                RelicDialogueHelper.EndWithLeave(
                    acceptNode.NextDialogue().SetText(
                        name,
                        LocUtil.Get("consign_accept_reply")));
            });

            string declineText = LocUtil.Get("consign_choice_decline");
            RelicDialogueHelper.AddBranch(tail, null, declineText, declineText, declineNode =>
            {
                RelicSaveData.SetInt(CooldownDayKey, day + 2);
                RelicDialogueHelper.EndWithLeave(
                    declineNode.NextDialogue().SetText(
                        name,
                        LocUtil.Get("consign_decline_reply")));
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        public static StoreClient CreateReturnClient()
        {
            string name = LocUtil.Get("npc_relic_consign_name");
            bool isUpper = RelicSaveData.GetBool(IsUpperKey, false);
            string spriteName = RelicSaveData.GetString(SpriteNameKey, string.Empty);
            StoreClient client = CreateShell(ReturnClientId, name, isUpper, spriteName);

            string targetId = RelicSaveData.GetString(TargetIdKey, string.Empty);
            RelicQuality expectedQuality = RelicSaveData.GetInt(ExpectedQualityKey, (int)RelicQuality.Normal) == (int)RelicQuality.Perfect
                ? RelicQuality.Perfect
                : RelicQuality.Normal;

            if (!RelicCatalog.TryGetRelic(targetId, out RelicDefinition targetDef))
            {
                RelicSaveData.SetInt(StatusKey, 0);
                RelicDialogueHelper.EndWithLeave(
                    client.mainDialogue.SetText(name, LocUtil.Get("consign_invalid_target_leave")));
                client.AddBasicDialog();
                client.CompleteClientCreation(false);
                return client;
            }

            string targetName = LocUtil.Get($"item_{targetDef.Id}_name", targetDef.Id);
            string qualityLabel = RelicStateHelper.GetQualityDisplay(expectedQuality);
            int expectedValue = ComputeExpectedValue(targetDef, expectedQuality);
            int fee = Math.Max(120, (int)Math.Round(expectedValue * 0.35, MidpointRounding.AwayFromZero));
            int damagedCompensation = Math.Max(60, (int)Math.Round(expectedValue * 0.50, MidpointRounding.AwayFromZero));
            int lostCompensation = Math.Max(150, (int)Math.Round(expectedValue * 1.50, MidpointRounding.AwayFromZero));
            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Format("consign_return_1", null, targetName, qualityLabel));

            string deliverBtn = LocUtil.Format("consign_choice_deliver", null, targetName, fee);
            RelicDialogueHelper.AddBranch(
                tail,
                "$",
                deliverBtn,
                deliverBtn,
                node =>
                {
                    // 每次点击都新建独立回复节点，避免复用上次打趣节点残留的 SetNextDialogue(tail)
                    Dialogue reply = new Dialogue();
                    node.SetNextDialogue(reply);

                    GameItem honestItem = FindHonestMatchOnCounter(targetId, expectedQuality);
                    if (honestItem != null)
                    {
                        honestItem.Destroy();
                        DestroyConsignSlips();
                        RelicDialogueHelper.GrantCash(fee);
                        RelicSaveData.SetInt(StatusKey, 0);
                        RelicSaveData.SetInt(CooldownDayKey, day + 3);
                        RelicDialogueHelper.EndWithLeave(
                            reply.SetText(
                                name,
                                LocUtil.Format("consign_honest_reply", null, fee)));
                        return;
                    }

                    GameItem cheatItem = FindCheatMatchOnCounter(targetId, expectedQuality);
                    if (cheatItem != null)
                    {
                        cheatItem.Destroy();
                        DestroyConsignSlips();
                        RelicDialogueHelper.GrantCash(fee);
                        RelicSaveData.SetInt(StatusKey, 2);
                        RelicSaveData.SetInt(CheatDueDayKey, day + 1);
                        RelicDialogueHelper.EndWithLeave(
                            reply.SetText(
                                name,
                                LocUtil.Format("consign_cheat_reply", null, qualityLabel, fee)));
                        return;
                    }

                    string banterText = HasAnyItemOnCounter()
                        ? LocUtil.Format("consign_wrong_item_banter", null, targetName, qualityLabel)
                        : LocUtil.Format("consign_missing_banter", null, targetName, qualityLabel);
                    reply.SetText(name, banterText).SetNextDialogue(tail);
                });

            string brokenBtn = LocUtil.Format("consign_choice_broken", null, damagedCompensation);
            RelicDialogueHelper.AddBranch(tail, null, brokenBtn, brokenBtn, node =>
            {
                Dialogue reply = new Dialogue();
                node.SetNextDialogue(reply);

                GameItem damagedItem = FindDamagedMatchOnCounter(targetId);
                if (damagedItem == null)
                {
                    reply.SetText(
                        name,
                        LocUtil.Format("consign_broken_missing_item", null, targetName))
                        .SetNextDialogue(tail);
                    return;
                }

                if (!RelicDialogueHelper.HasCash(damagedCompensation))
                {
                    RelicSaveData.SetInt(DueDayKey, day + 1);
                    RelicDialogueHelper.EndWithLeave(
                        reply.SetText(
                            name,
                            LocUtil.Format("consign_broken_no_cash", null, damagedCompensation)));
                    return;
                }

                damagedItem.Destroy();
                DestroyConsignSlips();
                RelicDialogueHelper.SpendCash(damagedCompensation);
                RelicSaveData.SetInt(StatusKey, 0);
                RelicSaveData.SetInt(CooldownDayKey, day + 3);
                RelicDialogueHelper.EndWithLeave(
                    reply.SetText(
                        name,
                        LocUtil.Format("consign_broken_reply", null, damagedCompensation)));
            });

            string lostBtn = LocUtil.Format("consign_choice_lost", null, lostCompensation);
            RelicDialogueHelper.AddBranch(tail, null, lostBtn, lostBtn, node =>
            {
                Dialogue reply = new Dialogue();
                node.SetNextDialogue(reply);

                string factionId = isUpper ? StoreReputation.FACTION_UPPER_LEVEL : StoreReputation.FACTION_LOWER_LEVEL;
                if (!RelicDialogueHelper.HasCash(lostCompensation))
                {
                    StoreReputation.ModReputation(factionId, -5, notify: true);
                    RelicSaveData.SetInt(DueDayKey, day + 1);
                    RelicDialogueHelper.EndWithLeave(
                        reply.SetText(
                            name,
                            LocUtil.Format("consign_lost_no_cash", null, lostCompensation)));
                    return;
                }

                DestroyConsignSlips();
                RelicDialogueHelper.SpendCash(lostCompensation);
                StoreReputation.ModReputation(factionId, -15, notify: true);
                RelicSaveData.SetInt(StatusKey, 0);
                RelicSaveData.SetInt(CooldownDayKey, day + 5);
                RelicDialogueHelper.EndWithLeave(
                    reply.SetText(
                        name,
                        LocUtil.Format("consign_lost_reply", null, lostCompensation)));
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        public static StoreClient CreateFollowupClient()
        {
            string name = LocUtil.Get("npc_relic_consign_name");
            bool isUpper = RelicSaveData.GetBool(IsUpperKey, false);
            string spriteName = RelicSaveData.GetString(SpriteNameKey, string.Empty);
            StoreClient client = CreateShell(FollowupClientId, name, isUpper, spriteName);

            string targetId = RelicSaveData.GetString(TargetIdKey, string.Empty);
            RelicQuality expectedQuality = RelicSaveData.GetInt(ExpectedQualityKey, (int)RelicQuality.Normal) == (int)RelicQuality.Perfect
                ? RelicQuality.Perfect
                : RelicQuality.Normal;
            int expectedValue = RelicCatalog.TryGetRelic(targetId, out RelicDefinition def)
                ? ComputeExpectedValue(def, expectedQuality)
                : 300;
            string targetName = LocUtil.Get($"item_{targetId}_name", targetId);
            int penalty = Math.Max(150, (int)Math.Round(expectedValue * 1.30, MidpointRounding.AwayFromZero));
            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Format("consign_followup_1", null, targetName),
                LocUtil.Format("consign_followup_2", null, penalty));

            string payBtn = LocUtil.Format("consign_choice_pay_penalty", null, penalty);
            RelicDialogueHelper.AddBranch(tail, "$", payBtn, payBtn, node =>
            {
                Dialogue reply = new Dialogue();
                node.SetNextDialogue(reply);

                if (!RelicDialogueHelper.HasCash(penalty))
                {
                    reply.SetText(
                        name,
                        LocUtil.Format("consign_penalty_no_cash", null, penalty))
                        .SetNextDialogue(tail);
                    return;
                }

                RelicDialogueHelper.SpendCash(penalty);
                RelicSaveData.SetInt(StatusKey, 0);
                RelicSaveData.SetInt(CooldownDayKey, day + 6);
                RelicDialogueHelper.EndWithLeave(
                    reply.SetText(
                        name,
                        LocUtil.Get("consign_pay_penalty_reply")));
            });

            string refuseBtn = LocUtil.Get("consign_choice_refuse_penalty");
            RelicDialogueHelper.AddBranch(tail, null, refuseBtn, refuseBtn, node =>
            {
                string factionId = isUpper ? StoreReputation.FACTION_UPPER_LEVEL : StoreReputation.FACTION_LOWER_LEVEL;
                StoreReputation.ModReputation(factionId, -30, notify: true);
                if (UnityEngine.Random.Range(0, 100) < 50)
                {
                    RelicMarketEvents.TryQueueCounterfeitScandal();
                }
                RelicSaveData.SetInt(StatusKey, 0);
                RelicSaveData.SetInt(CooldownDayKey, day + 14);
                RelicDialogueHelper.EndWithLeave(
                    node.NextDialogue().SetText(
                        name,
                        LocUtil.Get("consign_refuse_penalty_reply")));
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient CreateShell(string id, string name, bool isUpper, string spriteName)
        {
            StoreClient client = new StoreClient();
            client.identifier = id;
            client.displayName = name;
            client.spriteName = !string.IsNullOrEmpty(spriteName)
                ? spriteName
                : (isUpper ? SpriteDict.GetRandomUpperSpriteName() : SpriteDict.GetRandomLowerLevelSpriteName());
            client.dismissable = false;
            client.clientIntent = StoreClient.ClientIntent.DIALOGUE;
            client.clientFaction = isUpper ? StoreReputation.FACTION_UPPER_LEVEL : StoreReputation.FACTION_LOWER_LEVEL;
            if (isUpper)
            {
                StoreClientFactionSetup.InitUpperLevelCitizen(client);
            }
            else
            {
                StoreClientFactionSetup.InitLowerLevelCitizen(client);
            }
            return client;
        }

        private static RelicDefinition RollConsignTarget(int day)
        {
            int midChance = day >= 50 ? 10 : (day >= 20 ? 25 : 50);
            RelicTier desiredTier = UnityEngine.Random.Range(0, 100) < midChance
                ? RelicTier.Mid
                : RelicTier.High;
            var pool = new List<RelicDefinition>();
            foreach (RelicDefinition def in RelicCatalog.Relics)
            {
                if (RelicQuestState.IsEligibleCommissionTarget(def) && def.Tier == desiredTier)
                {
                    pool.Add(def);
                }
            }
            return pool.Count > 0
                ? pool[UnityEngine.Random.Range(0, pool.Count)]
                : RelicCatalog.Relics[0];
        }

        private static int ComputeExpectedValue(RelicDefinition def, RelicQuality quality)
        {
            int mult = RelicBalance.GetQualityMultiplierPercent(quality);
            return Math.Max(50, (int)Math.Round(def.BaseValue * (mult / 100.0), MidpointRounding.AwayFromZero));
        }

        private static GameItem FindHonestMatchOnCounter(string targetId, RelicQuality expectedQuality)
        {
            return FindCounterMatchingRelic(item =>
                item.identifier == targetId &&
                RelicStateHelper.IsAuthentic(item) &&
                RelicStateHelper.GetQuality(item) >= expectedQuality);
        }

        private static GameItem FindDamagedMatchOnCounter(string targetId)
        {
            return FindCounterMatchingRelic(item =>
                item.identifier == targetId &&
                RelicStateHelper.IsAuthentic(item) &&
                RelicStateHelper.GetQuality(item) == RelicQuality.Damaged);
        }

        private static GameItem FindCheatMatchOnCounter(string targetId, RelicQuality expectedQuality)
        {
            return FindCounterMatchingRelic(item =>
                item.identifier == targetId &&
                RelicStateHelper.GetDisplayedQuality(item) >= expectedQuality &&
                (!RelicStateHelper.IsAuthentic(item) || RelicStateHelper.GetQuality(item) < expectedQuality));
        }

        private static bool HasAnyItemOnCounter()
        {
            return FindCounterMatchingRelic(_ => true) != null;
        }

        private static GameItem CreateConsignSlip(string targetName, string qualityLabel, int dueDay, int fee)
        {
            try
            {
                GameItem slip = DirectoryMaster.Item("slip");
                if (slip == null)
                {
                    return null;
                }

                string title = LocUtil.Get("item_consign_slip_title");
                string body = LocUtil.Format("item_consign_slip_body", null,
                    targetName,
                    qualityLabel,
                    dueDay,
                    fee);

                slip.name = title;
                slip.ModifyTag("SLIP_TITLE", t => t.Enable().SetString(title), skipValidate: true);
                slip.ModifyTag("SLIP_BODY", t => t.Enable().SetString(body), skipValidate: true);
                slip.EnableTag("TAG_CONSIGN_SLIP");
                return slip;
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("CreateConsignSlip failed: " + ex);
                return null;
            }
        }

        private static void DestroyConsignSlips()
        {
            try
            {
                GameItem slip;
                int guard = 0;
                while (guard++ < 8 && (slip = RelicDialogueHelper.FindEmporiumItem(i => i.IsTag("TAG_CONSIGN_SLIP"))) != null)
                {
                    slip.Destroy();
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("DestroyConsignSlips failed: " + ex);
            }
        }

        private static GameItem FindCounterMatchingRelic(Func<GameItem, bool> predicate)
        {
            if (EmporiumEntry.Instance == null || predicate == null)
            {
                return null;
            }

            var counters = new[]
            {
                EmporiumEntry.Instance.backInvinvElement,
                EmporiumEntry.Instance.frontInvinvElement,
                EmporiumEntry.Instance.backInvinvElementCounter,
            };

            foreach (var counter in counters)
            {
                if (counter == null)
                {
                    continue;
                }
                var items = GraphUtils.FindAllChildrenType<GameItem>(counter);
                if (items == null)
                {
                    continue;
                }
                foreach (GameItem item in items)
                {
                    if (item != null && predicate(item))
                    {
                        return item;
                    }
                }
            }
            return null;
        }
    }
}
