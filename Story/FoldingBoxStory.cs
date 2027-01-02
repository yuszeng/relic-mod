using System;
using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Story
{
    /// <summary>
    /// 古代空间折叠匣剧情线（双人反差线）：
    /// - 首次触发需将锁定状态的「古代空间折叠匣」摆放在橱窗（Showcase）中；一旦触发第 1 轮，后续即使取下放入仓库/背包也会继续推进。
    /// - 双轮制解锁：第一轮两位各自陈述并仅显示等待选项；两位均来访后，第二轮复访才解锁交付选项。
    /// - 兜底处理：若第一轮触发后匣子已被卖掉或已先交给另一位，对话选项动态切换为「已经卖掉了」/「已经出掉了」。
    /// - 坏结局（交给弱气少女，stage == 1）：少女零破绽致谢并在前柜台留下一件贴着「完美」假标签的中阶伪造遗物；过 3 天后巡逻警官来访问询，警官来访次日发迹的走私女孩一次性纯嘲笑回访，之后两人彻底退场。
    /// - 好结局（归还冷艳大小姐，stage == 2）：大小姐拿回匣子彻底退场，下次艾琳娜来访赠送「简易空间折叠匣」。
    /// </summary>
    internal static class FoldingBoxStory
    {
        public const string YouthClientId = "relic_folding_youth";
        public const string NobleClientId = "relic_folding_noble";
        public const string OfficerClientId = "relic_folding_officer";

        private const string StageKey = "folding_box_stage";
        private const string GivenDayKey = "folding_box_given_day";
        private const string LegacyDealDayKey = "folding_box_deal_day";
        private const string LastDualVisitDayKey = "folding_box_dual_visit_day";
        private const string YouthMetKey = "folding_youth_met";
        private const string NobleMetKey = "folding_noble_met";
        private const string OfficerVisitedKey = "folding_officer_visited";
        private const string OfficerVisitedDayKey = "folding_officer_visited_day";
        private const string YouthBadVisitedKey = "folding_youth_bad_visited";
        private const string LastOfficerSpawnDayKey = "folding_officer_spawn_day";
        private const string LastBadSpawnDayKey = "folding_youth_bad_spawn_day";
        private const string ElenaGiftedKey = "folding_box_elena_gifted";

        // 0=未交付, 1=坏结局(交给弱气少女), 2=好结局(归还冷艳大小姐), 3=中途卖给他人(剧情结束)
        public static int GetStage() => RelicSaveData.GetInt(StageKey, 0);
        public static void SetStage(int stage) => RelicSaveData.SetInt(StageKey, stage);
        public static bool HasElenaGiftedSimpleBox() => RelicSaveData.GetBool(ElenaGiftedKey, false);
        public static void MarkElenaGiftedSimpleBox() => RelicSaveData.SetBool(ElenaGiftedKey, true);

        public static void RegisterClientFactories()
        {
            if (StoreClientListDict.storeClientDict == null)
            {
                return;
            }
            if (!StoreClientListDict.storeClientDict.ContainsKey(YouthClientId))
            {
                StoreClientListDict.storeClientDict[YouthClientId] = CreateYouthClient;
            }
            if (!StoreClientListDict.storeClientDict.ContainsKey(NobleClientId))
            {
                StoreClientListDict.storeClientDict[NobleClientId] = CreateNobleClient;
            }
            if (!StoreClientListDict.storeClientDict.ContainsKey(OfficerClientId))
            {
                StoreClientListDict.storeClientDict[OfficerClientId] = CreateOfficerClient;
            }
        }

        public static void TrySpawnVisitors(StoreClientManager manager, int day)
        {
            if (manager == null)
            {
                return;
            }

            int stage = GetStage();
            if (stage == 0)
            {
                if (RelicSaveData.GetInt(LastDualVisitDayKey, -1) == day)
                {
                    return;
                }

                bool youthMet = RelicSaveData.GetBool(YouthMetKey, false);
                bool nobleMet = RelicSaveData.GetBool(NobleMetKey, false);
                bool alreadyTriggered = youthMet || nobleMet;

                // 首次触发必须摆在橱窗；第一轮触发后即使取下或已卖掉也会继续刷客收尾
                if (!alreadyTriggered && FindFoldingBoxInShowcase() == null)
                {
                    return;
                }

                RelicSaveData.SetInt(LastDualVisitDayKey, day);
                if (youthMet && nobleMet)
                {
                    manager.TryAddClient(CreateYouthClient(), noDuplicate: true);
                    manager.TryAddClient(CreateNobleClient(), noDuplicate: true);
                }
                else
                {
                    if (!youthMet)
                    {
                        manager.TryAddClient(CreateYouthClient(), noDuplicate: true);
                    }
                    if (!nobleMet)
                    {
                        manager.TryAddClient(CreateNobleClient(), noDuplicate: true);
                    }
                }
                return;
            }

            if (stage == 1)
            {
                int givenDay = RelicSaveData.GetInt(
                    GivenDayKey,
                    RelicSaveData.GetInt(LegacyDealDayKey, day));
                bool officerVisited = RelicSaveData.GetBool(OfficerVisitedKey, false);
                bool badVisited = RelicSaveData.GetBool(YouthBadVisitedKey, false);

                // 坏结局过 3 天后巡逻警官来访
                if (!officerVisited &&
                    day >= givenDay + 3 &&
                    RelicSaveData.GetInt(LastOfficerSpawnDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(LastOfficerSpawnDayKey, day);
                    manager.TryAddClient(CreateOfficerClient(), noDuplicate: true);
                    return;
                }

                // 巡逻警官来访的第二天，发迹的走私女孩回访嘲笑
                if (officerVisited && !badVisited)
                {
                    int officerDay = RelicSaveData.GetInt(OfficerVisitedDayKey, givenDay + 3);
                    if (day >= officerDay + 1 &&
                        RelicSaveData.GetInt(LastBadSpawnDayKey, -1) != day)
                    {
                        RelicSaveData.SetInt(LastBadSpawnDayKey, day);
                        manager.TryAddClient(CreateYouthClient(), noDuplicate: true);
                    }
                }
            }
        }

        public static GameItem FindFoldingBoxInShowcase()
        {
            if (EmporiumEntry.Instance?.showcaseElement?.childItems == null)
            {
                return null;
            }

            foreach (GameItem item in EmporiumEntry.Instance.showcaseElement.childItems)
            {
                if (FoldingBoxItem.IsLocked(item))
                {
                    return item;
                }
            }

            return null;
        }

        public static GameItem FindOwnedFoldingBox()
        {
            GameItem inShowcase = FindFoldingBoxInShowcase();
            if (inShowcase != null)
            {
                return inShowcase;
            }
            return RelicDialogueHelper.FindEmporiumItem(FoldingBoxItem.IsLocked);
        }

        public static GameItem FindAncientFoldingBox() => FindOwnedFoldingBox();

        private static bool HasMetBothSides()
        {
            return RelicSaveData.GetBool(YouthMetKey, false) &&
                   RelicSaveData.GetBool(NobleMetKey, false);
        }

        public static StoreClient CreateYouthClient()
        {
            int stage = GetStage();
            if (stage == 1)
            {
                return BuildYouthLuxuryBuyer();
            }

            string name = LocUtil.Get("npc_folding_youth_name");
            string sprite = RelicPortraitRegistry.Resolve(
                RelicPortraitRegistry.FoldingGirl,
                SpriteDict.GetRandomLowerLevelSpriteName());
            StoreClient client = CreateShell(
                YouthClientId,
                name,
                sprite,
                "FACTION_LOWER_LEVEL",
                isUpper: false,
                StoreClient.ClientIntent.BUY,
                budget: 0);

            bool bothMet = HasMetBothSides();
            if (!bothMet)
            {
                client.mainDialogue.SetStartAction(() => RelicSaveData.SetBool(YouthMetKey, true));
                Dialogue tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("folding_youth_1"),
                    LocUtil.Get("folding_youth_2"));

                tail.SetStartAction(() => PopulateYouthRound1Choices(tail, name));
                PopulateYouthRound1Choices(tail, name);
            }
            else
            {
                Dialogue tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("folding_youth_revisit"));

                tail.SetStartAction(() => PopulateYouthRound2Choices(tail, name));
                PopulateYouthRound2Choices(tail, name);
            }

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static void PopulateYouthRound1Choices(Dialogue tail, string name)
        {
            tail.choices.Clear();
            if (FindOwnedFoldingBox() == null)
            {
                AddSoldOrGivenBranch(tail, name, isNoble: false);
                return;
            }

            string waitChoice = LocUtil.Get("folding_youth_choice_wait");
            RelicDialogueHelper.AddBranch(tail, null, waitChoice, waitChoice, waitNode =>
            {
                RelicSaveData.SetBool(YouthMetKey, true);
                RelicDialogueHelper.EndWithLeave(waitNode.NextDialogue().SetText(
                    name,
                    LocUtil.Get("folding_youth_intro_wait")));
            });
        }

        private static void PopulateYouthRound2Choices(Dialogue tail, string name)
        {
            tail.choices.Clear();
            if (FindOwnedFoldingBox() == null)
            {
                AddSoldOrGivenBranch(tail, name, isNoble: false);
                return;
            }

            string giveYouth = LocUtil.Get("folding_youth_choice_give");
            RelicDialogueHelper.AddBranch(tail, RelicItemIds.AncientFoldingBox, giveYouth, giveYouth, giveNode =>
            {
                GameItem box = FindOwnedFoldingBox();
                if (box == null)
                {
                    RelicDialogueHelper.EndWithLeave(giveNode.NextDialogue().SetText(
                        name,
                        LocUtil.Get("folding_missing_box")));
                    return;
                }

                box.parentInventory?.Expel(box);
                box.Destroy();
                int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
                RelicSaveData.SetInt(GivenDayKey, day);
                SetStage(1);
                GrantPerfectLabeledCounterfeit();

                Dialogue reply = RelicDialogueHelper.ChainLines(
                    giveNode.NextDialogue(),
                    name,
                    LocUtil.Get("folding_youth_reveal_1"),
                    LocUtil.Get("folding_youth_reveal_2"),
                    LocUtil.Get("folding_youth_reveal_3"));
                RelicDialogueHelper.EndWithLeave(reply);
            });

            string keepChoice = LocUtil.Get("folding_choice_keep");
            RelicDialogueHelper.AddBranch(tail, null, keepChoice, keepChoice, keepNode =>
            {
                RelicDialogueHelper.EndWithLeave(keepNode.NextDialogue().SetText(
                    name,
                    LocUtil.Get("folding_youth_keep_reply")));
            });
        }

        private static StoreClient BuildYouthLuxuryBuyer()
        {
            string name = LocUtil.Get("npc_folding_youth_rich_name");
            string sprite = RelicPortraitRegistry.Resolve(
                RelicPortraitRegistry.FoldingGirlRich,
                SpriteDict.GetRandomLowerLevelSpriteName());
            StoreClient client = CreateShell(
                YouthClientId,
                name,
                sprite,
                "FACTION_LOWER_LEVEL",
                isUpper: false,
                StoreClient.ClientIntent.BUY,
                budget: 0);

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("folding_youth_bad_1"),
                LocUtil.Get("folding_youth_bad_2"),
                LocUtil.Get("folding_youth_bad_3"));

            string badChoice = LocUtil.Get("folding_youth_bad_choice");
            RelicDialogueHelper.AddBranch(tail, null, badChoice, badChoice, choiceNode =>
            {
                RelicSaveData.SetBool(YouthBadVisitedKey, true);
                Dialogue leaveNode = choiceNode.NextDialogue().SetText(
                    name,
                    LocUtil.Get("folding_youth_bad_leave"));
                RelicDialogueHelper.EndWithLeave(leaveNode);
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        public static StoreClient CreateOfficerClient()
        {
            string name = LocUtil.Get("npc_folding_officer_name");
            StoreClient client = new StoreClient();
            client.identifier = OfficerClientId;
            client.displayName = name;
            client.spriteName = SpriteDict.GetRandomSecSpriteName();
            StoreClientFactionSetup.InitSecurity(client);
            client.clientIntent = StoreClient.ClientIntent.BUY;
            client.dismissable = false;
            client.isOfferWholesale = false;
            client.isBargainAvailable = false;
            client.acceptRetailMarkup = false;
            client.tradeReputationMultiplier = 0.0;
            client.SetBudget(0);
            client.clientBuyingTagList.Clear();

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("folding_officer_1"),
                LocUtil.Get("folding_officer_2"),
                LocUtil.Get("folding_officer_3"));

            string denyChoice = LocUtil.Get("folding_officer_choice_deny");
            RelicDialogueHelper.AddBranch(tail, null, denyChoice, denyChoice, denyNode =>
            {
                MarkOfficerVisitedToday();
                RelicDialogueHelper.EndWithLeave(denyNode.NextDialogue().SetText(
                    name,
                    LocUtil.Get("folding_officer_reply_deny")));
            });

            string vagueChoice = LocUtil.Get("folding_officer_choice_vague");
            RelicDialogueHelper.AddBranch(tail, null, vagueChoice, vagueChoice, vagueNode =>
            {
                MarkOfficerVisitedToday();
                RelicDialogueHelper.EndWithLeave(vagueNode.NextDialogue().SetText(
                    name,
                    LocUtil.Get("folding_officer_reply_vague")));
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static void MarkOfficerVisitedToday()
        {
            RelicSaveData.SetBool(OfficerVisitedKey, true);
            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            RelicSaveData.SetInt(OfficerVisitedDayKey, day);
        }

        public static StoreClient CreateNobleClient()
        {
            string name = LocUtil.Get("npc_folding_noble_name");
            string sprite = RelicPortraitRegistry.Resolve(
                RelicPortraitRegistry.FoldingNoble,
                SpriteDict.GetRandomUpperFemaleSpriteName());
            StoreClient client = CreateShell(
                NobleClientId,
                name,
                sprite,
                "FACTION_UPPER_LEVEL",
                isUpper: true,
                StoreClient.ClientIntent.BUY,
                budget: 0);

            bool bothMet = HasMetBothSides();
            if (!bothMet)
            {
                client.mainDialogue.SetStartAction(() => RelicSaveData.SetBool(NobleMetKey, true));
                Dialogue tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("folding_noble_1"),
                    LocUtil.Get("folding_noble_2"));

                tail.SetStartAction(() => PopulateNobleRound1Choices(tail, name));
                PopulateNobleRound1Choices(tail, name);
            }
            else
            {
                Dialogue tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("folding_noble_revisit"));

                tail.SetStartAction(() => PopulateNobleRound2Choices(tail, name));
                PopulateNobleRound2Choices(tail, name);
            }

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static void PopulateNobleRound1Choices(Dialogue tail, string name)
        {
            tail.choices.Clear();
            if (FindOwnedFoldingBox() == null)
            {
                AddSoldOrGivenBranch(tail, name, isNoble: true);
                return;
            }

            string waitChoice = LocUtil.Get("folding_noble_choice_wait");
            RelicDialogueHelper.AddBranch(tail, null, waitChoice, waitChoice, waitNode =>
            {
                RelicSaveData.SetBool(NobleMetKey, true);
                RelicDialogueHelper.EndWithLeave(waitNode.NextDialogue().SetText(
                    name,
                    LocUtil.Get("folding_noble_intro_wait")));
            });
        }

        private static void PopulateNobleRound2Choices(Dialogue tail, string name)
        {
            tail.choices.Clear();
            if (FindOwnedFoldingBox() == null)
            {
                AddSoldOrGivenBranch(tail, name, isNoble: true);
                return;
            }

            string giveNoble = LocUtil.Get("folding_noble_choice_give");
            RelicDialogueHelper.AddBranch(tail, RelicItemIds.AncientFoldingBox, giveNoble, giveNoble, giveNode =>
            {
                GameItem box = FindOwnedFoldingBox();
                if (box == null)
                {
                    RelicDialogueHelper.EndWithLeave(giveNode.NextDialogue().SetText(
                        name,
                        LocUtil.Get("folding_noble_missing")));
                    return;
                }

                box.parentInventory?.Expel(box);
                box.Destroy();
                int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
                RelicSaveData.SetInt(GivenDayKey, day);
                SetStage(2);

                Dialogue reply = RelicDialogueHelper.ChainLines(
                    giveNode.NextDialogue(),
                    name,
                    LocUtil.Get("folding_noble_good_1"),
                    LocUtil.Get("folding_noble_good_2"));
                RelicDialogueHelper.EndWithLeave(reply);
            });

            string keepChoice = LocUtil.Get("folding_choice_keep");
            RelicDialogueHelper.AddBranch(tail, null, keepChoice, keepChoice, keepNode =>
            {
                RelicDialogueHelper.EndWithLeave(keepNode.NextDialogue().SetText(
                    name,
                    LocUtil.Get("folding_noble_keep_reply")));
            });
        }

        private static void AddSoldOrGivenBranch(Dialogue tail, string name, bool isNoble)
        {
            bool alreadyGivenToOther = GetStage() == 1 || GetStage() == 2;
            string choiceLabel = alreadyGivenToOther
                ? LocUtil.Get("folding_choice_given_away")
                : LocUtil.Get("folding_choice_sold");
            string replyText = isNoble
                ? LocUtil.Get("folding_noble_missing")
                : LocUtil.Get("folding_missing_box");

            RelicDialogueHelper.AddBranch(tail, null, choiceLabel, choiceLabel, node =>
            {
                if (GetStage() == 0)
                {
                    SetStage(3);
                }
                RelicDialogueHelper.EndWithLeave(node.NextDialogue().SetText(name, replyText));
            });
        }

        private static GameItem CreatePerfectLabeledCounterfeit(RelicDefinition target)
        {
            GameItem fake = DirectoryMaster.Item(target.Id) ?? ItemSpawner.Spawn(target.Id);
            if (fake == null)
            {
                return null;
            }

            RelicStateHelper.ApplyState(fake, target, RelicQuality.Counterfeit, 0);
            // 贴上看似「完美」的伪造标签，但实际仍是仿制品
            ItemFeature qualityFeature = fake.FindItemFeatureByID(RelicItemIds.TagQuality);
            if (qualityFeature != null)
            {
                string perfectLabel = LocUtil.Get("tt_relic_quality_perfect");
                qualityFeature.SetPublicDisplay(perfectLabel);
            }
            fake.SyncModifiedState();
            return fake;
        }

        private static void GrantPerfectLabeledCounterfeit()
        {
            if (PlayerStore.Instance == null)
            {
                return;
            }

            List<RelicDefinition> midRelics = new List<RelicDefinition>();
            foreach (RelicDefinition def in RelicCatalog.Relics)
            {
                if (!def.BrokerExclusive && def.AllowFabrication && def.Tier == RelicTier.Mid)
                {
                    midRelics.Add(def);
                }
            }
            if (midRelics.Count == 0)
            {
                return;
            }

            RelicDefinition target = midRelics[UnityEngine.Random.Range(0, midRelics.Count)];
            GameItem fake = CreatePerfectLabeledCounterfeit(target);
            if (fake == null)
            {
                return;
            }

            bool isOutside = MapUIManager.Instance != null && MapUIManager.Instance.isOutside;
            if (!isOutside &&
                EmporiumEntry.Instance != null &&
                EmporiumEntry.Instance.frontInvinvElement != null &&
                EmporiumEntry.Instance.frontInvinvElement.CanTakeAnything())
            {
                if (PlayerStore.Instance.TryAddDirectSellingItemToTable(fake, isOwend: true))
                {
                    return;
                }
                // 前柜台满时 TryAddDirectSellingItemToTable 会销毁原物品，重新生成同款伪造「完美」遗物放入仓库
                fake = CreatePerfectLabeledCounterfeit(target);
            }

            if (fake != null)
            {
                GeneralHelper.SetItemOwned(fake, true);
                GraphUtils.EmporiumTryAdd(fake);
            }
        }

        private static StoreClient CreateShell(
            string clientId,
            string displayName,
            string spriteName,
            string faction,
            bool isUpper,
            StoreClient.ClientIntent intent,
            int budget)
        {
            StoreClient client = new StoreClient();
            client.identifier = clientId;
            client.displayName = displayName;
            client.spriteName = spriteName;
            client.clientFaction = faction;
            if (isUpper)
            {
                StoreClientFactionSetup.InitUpperLevelCitizen(client);
            }
            else
            {
                StoreClientFactionSetup.InitLowerLevelCitizen(client);
            }
            client.clientIntent = intent;
            client.dismissable = false;
            client.isOfferWholesale = false;
            client.isBargainAvailable = intent != StoreClient.ClientIntent.DIALOGUE;
            client.acceptRetailMarkup = false;
            client.tradeReputationMultiplier = 0.0;
            if (budget > 0)
            {
                client.SetBudget(budget);
            }
            client.clientBuyingTagList.Clear();
            return client;
        }
    }
}
