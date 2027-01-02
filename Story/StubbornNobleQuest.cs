using System;
using RelicArchive.Core;
using RelicArchive.Items;

namespace RelicArchive.Story
{
    /// <summary>
    /// 特殊委托遗物：古代特殊幻尘（上城区顽固男子任务道具）。
    /// </summary>
    internal static class AncientDreamDustItem
    {
        public const int BasePrice = 1500;

        public static GameItem Create()
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.AncientDreamDust}_name"));

            ModContext.ApplySpriteWithFallback(item, RelicItemIds.AncientDreamDust, "Items/items_amenities", "perfume1", 1, 1);
            item.SetShape(new GridShapeBuilder(1, 1).SetDataFill(1, 1, 1));
            item.shortDescription = LocUtil.Get($"item_{RelicItemIds.AncientDreamDust}_desc");
            item.flavorText = LocUtil.Get($"item_{RelicItemIds.AncientDreamDust}_flavor");
            item.unitValue = BasePrice;
            item.SetGameItemType(RelicItemIds.TypeRelic);
            item.EnableTag(RelicItemIds.TagRelic);
            item.EnableTag("IMPORTANT_TAG");
            return item;
        }
    }

    /// <summary>
    /// 上城区顽固男子（罗兰）奇遇任务线（Stage 0 -> 1 -> 2 -> 3 -> 4 -> 分支A(5) / 分支B(6)）。
    /// </summary>
    internal static class StubbornNobleQuest
    {
        public const string ClientId = "relic_stubborn_noble";

        private const string StageKey = "stubborn_quest_stage";
        private const string VisitCountKey = "stubborn_visit_count";
        private const string StoryIdxKey = "stubborn_story_idx";
        private const string TycoonIntroDoneKey = "stubborn_tycoon_intro_done";
        private const string LastVisitDayKey = "stubborn_last_visit_day";
        private const string NextVisitDayKey = "stubborn_next_visit_day";
        private const string Stage1MetKey = "stubborn_stage1_met";
        private const string Stage2MetKey = "stubborn_stage2_met";

        private const int DustReward = 1500;
        private const int EarliestVisitDay = 8;
        private const int RevisitCooldownDays = 4;
        private const int DeferCooldownDays = 6;

        public static int GetStage() => RelicSaveData.GetInt(StageKey, 0);
        public static void SetStage(int stage) => RelicSaveData.SetInt(StageKey, stage);

        public static void RegisterClientFactory()
        {
            if (StoreClientListDict.storeClientDict != null &&
                !StoreClientListDict.storeClientDict.ContainsKey(ClientId))
            {
                StoreClientListDict.storeClientDict[ClientId] = CreateClient;
            }
        }

        public static void TrySpawnVisitor(StoreClientManager manager)
        {
            if (manager == null || StoreStation.Instance == null)
            {
                return;
            }

            int day = StoreStation.Instance.dayCounter;
            if (RelicSaveData.GetInt(LastVisitDayKey, -1) == day)
            {
                return;
            }

            int stage = GetStage();
            if (stage == 0 && day < EarliestVisitDay)
            {
                return;
            }
            int dow = day % 7;

            // 分支 B（肉类经销商）：每周二固定来给店主送 8 折肉
            if (stage == 6)
            {
                if (dow != 2)
                {
                    return;
                }
                RelicSaveData.SetInt(LastVisitDayKey, day);
                manager.TryAddClient(CreateClient(), noDuplicate: true);
                return;
            }

            bool hasDustReady = stage == 1
                && PlayerStore.Instance != null
                && PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.AncientDreamDust);
            if (!hasDustReady && day < RelicSaveData.GetInt(NextVisitDayKey, 0))
            {
                return;
            }

            int chance = (stage >= 2 && stage <= 4) ? 55 : 35;
            if (UnityEngine.Random.Range(0, 100) >= chance)
            {
                return;
            }

            RelicSaveData.SetInt(LastVisitDayKey, day);
            RelicSaveData.SetInt(NextVisitDayKey, day + RevisitCooldownDays);
            manager.TryAddClient(CreateClient(), noDuplicate: true);
        }

        private static void SetVisitCooldown(int days)
        {
            if (StoreStation.Instance == null || days <= 0)
            {
                return;
            }
            int targetDay = StoreStation.Instance.dayCounter + days;
            int currentNextDay = RelicSaveData.GetInt(NextVisitDayKey, 0);
            if (targetDay > currentNextDay)
            {
                RelicSaveData.SetInt(NextVisitDayKey, targetDay);
            }
        }

        public static StoreClient CreateClient()
        {
            switch (GetStage())
            {
                case 0: return BuildStage0StubbornBuyer();
                case 1: return BuildStage1DustRequest();
                case 2: return BuildStage2TransformedGirl();
                case 3: return BuildStage3RatFarmer();
                case 4: return BuildStage4Crossroads();
                case 5: return BuildStage5Courtesan();
                default: return BuildStage6MeatDistributor();
            }
        }

        private static StoreClient BuildStage0StubbornBuyer()
        {
            string name = LocUtil.Get("npc_stubborn_male_name");
            int visits = RelicSaveData.GetInt(VisitCountKey, 0) + 1;
            RelicSaveData.SetInt(VisitCountKey, visits);

            StoreClient client = CreateBaseClient(
                name,
                RelicPortraitRegistry.Resolve(RelicPortraitRegistry.RolandMale, SpriteDict.GetRandomUpperMaleSpriteName()),
                "FACTION_UPPER_LEVEL",
                isUpper: true,
                StoreClient.ClientIntent.BUY,
                budget: 900);
            client.clientBuyingTagList.Add("SUBSTANCE");
            client.clientBuyingTagList.Add("WINE");

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get(RelicTextKeys.NobleStage0Line1),
                LocUtil.Get("noble_stage0_line1b"),
                LocUtil.Get(RelicTextKeys.NobleStage0Line2),
                LocUtil.Get("noble_stage0_line2b"));

            RelicDialogueHelper.EndWithShop(tail, client, () =>
            {
                SetStage(1);
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildStage1DustRequest()
        {
            string name = LocUtil.Get("npc_stubborn_male_name");
            StoreClient client = CreateBaseClient(
                name,
                RelicPortraitRegistry.Resolve(RelicPortraitRegistry.RolandMale, SpriteDict.GetRandomUpperMaleSpriteName()),
                "FACTION_UPPER_LEVEL",
                isUpper: true,
                StoreClient.ClientIntent.BUY,
                budget: 1000);
            client.clientBuyingTagList.Add("SUBSTANCE");
            client.clientBuyingTagList.Add("WINE");

            bool metBefore = RelicSaveData.GetBool(Stage1MetKey, false);
            client.mainDialogue.SetStartAction(delegate
            {
                RelicSaveData.SetBool(Stage1MetKey, true);
            });

            Dialogue stage1Tail = metBefore
                ? RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("noble_stage1_revisit_line1"),
                    LocUtil.Format("noble_stage1_revisit_ask", null, DustReward))
                : RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("noble_stage1_open"),
                    LocUtil.Get("noble_stage1_open_2"),
                    LocUtil.Format("noble_stage1_ask", null, DustReward));

            string submitText = LocUtil.Get(RelicTextKeys.NobleStage1ChoiceSubmit);
            RelicDialogueHelper.AddBranch(stage1Tail, "$", submitText, submitText, submitNode =>
            {
                GameItem dust = RelicDialogueHelper.FindEmporiumItem(item => item.identifier == RelicItemIds.AncientDreamDust);
                if (dust == null)
                {
                    SetVisitCooldown(DeferCooldownDays);
                    RelicDialogueHelper.EndWithShop(
                        submitNode.NextDialogue().SetText(name, LocUtil.Get(RelicTextKeys.NobleStage1Missing)),
                        client);
                    return;
                }

                dust.Destroy();
                RelicDialogueHelper.GrantCash(DustReward);
                SetStage(2);

                Dialogue successTail = RelicDialogueHelper.ChainLines(
                    submitNode.NextDialogue(),
                    name,
                    LocUtil.Format(RelicTextKeys.NobleStage1Success, null, DustReward),
                    LocUtil.Get("noble_stage1_success_2"),
                    LocUtil.Get("noble_stage1_success_3"));
                RelicDialogueHelper.EndWithShop(successTail, client);
            });

            RelicDialogueHelper.AddBranch(
                stage1Tail,
                null,
                LocUtil.Get(RelicTextKeys.NobleStage1WaitBtn),
                LocUtil.Get(RelicTextKeys.NobleStage1ChoiceWait),
                waitNode =>
                {
                    SetVisitCooldown(DeferCooldownDays);
                    RelicDialogueHelper.EndWithShop(
                        waitNode.NextDialogue().SetText(name, LocUtil.Get("noble_stage1_wait_reply")),
                        client);
                });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildStage2TransformedGirl()
        {
            string name = LocUtil.Get("npc_stubborn_girl_name");
            StoreClient client = CreateBaseClient(
                name,
                RelicPortraitRegistry.Resolve(
                    RelicPortraitRegistry.RolandGirlV2,
                    RelicPortraitRegistry.Resolve(RelicPortraitRegistry.RolandGirl, SpriteDict.GetRandomUpperMaleSpriteName())),
                "FACTION_UPPER_LEVEL",
                isUpper: true,
                StoreClient.ClientIntent.BUY,
                budget: 50);
            client.clientBuyingTagList.Add("FOOD");

            bool metBefore = RelicSaveData.GetBool(Stage2MetKey, false);
            client.mainDialogue.SetStartAction(delegate
            {
                RelicSaveData.SetBool(Stage2MetKey, true);
            });

            Dialogue stage2Tail = metBefore
                ? RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("noble_stage2_revisit_line1"))
                : RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("noble_stage2_first_1"),
                    LocUtil.Get("noble_stage2_first_2"),
                    LocUtil.Get("noble_stage2_first_3"),
                    LocUtil.Get("noble_stage2_first_4"));

            RelicDialogueHelper.AddBranch(
                stage2Tail,
                "water_ration",
                LocUtil.Get(RelicTextKeys.NobleStage2ChoiceFoodBtn),
                LocUtil.Get(RelicTextKeys.NobleStage2ChoiceFood),
                giveFoodNode =>
                {
                    GameItem food = RelicDialogueHelper.FindEmporiumItem(item => item.IsGameItemType("FOOD"));
                    if (food == null)
                    {
                        SetVisitCooldown(DeferCooldownDays);
                        RelicDialogueHelper.EndWithShop(
                            giveFoodNode.NextDialogue().SetText(name, LocUtil.Get(RelicTextKeys.NobleStage2NoFood)),
                            client);
                        return;
                    }

                    food.Destroy();
                    SetStage(3);
                    Dialogue foodOkTail = RelicDialogueHelper.ChainLines(
                        giveFoodNode.NextDialogue(),
                        name,
                        LocUtil.Get(RelicTextKeys.NobleStage2FoodSuccess),
                        LocUtil.Get("noble_stage2_food_success_2"));
                    RelicDialogueHelper.EndWithShop(foodOkTail, client);
                });

            RelicDialogueHelper.AddBranch(
                stage2Tail,
                null,
                LocUtil.Get(RelicTextKeys.NobleStage2PassBtn),
                LocUtil.Get(RelicTextKeys.NobleStage2ChoicePass),
                passNode =>
                {
                    SetStage(3);
                    SetVisitCooldown(DeferCooldownDays);
                    RelicDialogueHelper.EndWithShop(
                        passNode.NextDialogue().SetText(name, LocUtil.Get(RelicTextKeys.NobleStage2PassReply)),
                        client);
                });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildStage3RatFarmer()
        {
            string name = LocUtil.Get("npc_stubborn_scav_name");
            StoreClient client = CreateBaseClient(
                name,
                RelicPortraitRegistry.Resolve(
                    RelicPortraitRegistry.RolandScavV2,
                    RelicPortraitRegistry.Resolve(RelicPortraitRegistry.RolandScav, SpriteDict.GetRandomScavFemaleSpriteName())),
                "FACTION_LOWER_LEVEL",
                isUpper: false,
                StoreClient.ClientIntent.SELL,
                budget: 0);

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("noble_stage3_line1"),
                LocUtil.Get("noble_stage3_line2"),
                LocUtil.Get("noble_stage3_line2b"),
                LocUtil.Get("noble_stage3_line3"),
                LocUtil.Get("noble_stage3_line3b"));

            RelicDialogueHelper.EndWithShop(tail, client, () =>
            {
                StockRatMeat();
                SetStage(4);
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildStage4Crossroads()
        {
            string name = LocUtil.Get("npc_stubborn_scav_name");
            StoreClient client = CreateBaseClient(
                name,
                RelicPortraitRegistry.Resolve(
                    RelicPortraitRegistry.RolandScavV2,
                    RelicPortraitRegistry.Resolve(RelicPortraitRegistry.RolandScav, SpriteDict.GetRandomScavFemaleSpriteName())),
                "FACTION_LOWER_LEVEL",
                isUpper: false,
                StoreClient.ClientIntent.BUY,
                budget: 50);

            Dialogue stage4Tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("noble_stage4_line1"),
                LocUtil.Get("noble_stage4_line2"));

            string opt1Text = LocUtil.Get(RelicTextKeys.NobleStage4ChoiceA);
            RelicDialogueHelper.AddBranch(stage4Tail, null, opt1Text, opt1Text, opt1 =>
            {
                SetStage(5);
                RelicSaveData.SetInt(StoryIdxKey, 0);
                RelicDialogueHelper.EndWithShop(
                    opt1.NextDialogue().SetText(name, LocUtil.Get(RelicTextKeys.NobleStage4ReplyA)),
                    client);
            });

            string opt2Text = LocUtil.Get(RelicTextKeys.NobleStage4ChoiceB);
            RelicDialogueHelper.AddBranch(stage4Tail, null, opt2Text, opt2Text, opt2 =>
            {
                SetStage(6);
                RelicDialogueHelper.EndWithShop(
                    opt2.NextDialogue().SetText(name, LocUtil.Get(RelicTextKeys.NobleStage4ReplyB)),
                    client);
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildStage5Courtesan()
        {
            string name = LocUtil.Get("npc_stubborn_courtesan_name");
            int storyIdx = RelicSaveData.GetInt(StoryIdxKey, 0);

            StoreClient client = CreateBaseClient(
                name,
                RelicPortraitRegistry.Resolve(
                    RelicPortraitRegistry.RolandCourtesanV2,
                    RelicPortraitRegistry.Resolve(RelicPortraitRegistry.RolandCourtesan, SpriteDict.GetRandomUpperFemaleSpriteName())),
                "FACTION_UPPER_LEVEL",
                isUpper: true,
                StoreClient.ClientIntent.BUY,
                budget: 1500);
            client.clientBuyingTagList.Add("SUBSTANCE");
            client.clientBuyingTagList.Add("WINE");

            if (storyIdx == 0)
            {
                Dialogue introTail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("noble_stage5_intro1"),
                    LocUtil.Get("noble_stage5_intro1b"),
                    LocUtil.Get("noble_stage5_intro2"),
                    LocUtil.Get("noble_stage5_intro2b"),
                    LocUtil.Get("noble_stage5_intro3"),
                    LocUtil.Get("noble_stage5_intro3b"));

                RelicDialogueHelper.EndWithShop(
                    introTail,
                    client,
                    () => RelicSaveData.SetInt(StoryIdxKey, 1));
            }
            else if (storyIdx <= 5)
            {
                string[][] storyLines =
                {
                    new[] { "" },
                    new[]
                    {
                        LocUtil.Get("noble_stage5_story1_1"),
                        LocUtil.Get("noble_stage5_story1_2"),
                        LocUtil.Get("noble_stage5_story1_3")
                    },
                    new[]
                    {
                        LocUtil.Get("noble_stage5_story2_1"),
                        LocUtil.Get("noble_stage5_story2_2")
                    },
                    new[]
                    {
                        LocUtil.Get("noble_stage5_story3_1"),
                        LocUtil.Get("noble_stage5_story3_2")
                    },
                    new[]
                    {
                        LocUtil.Get("noble_stage5_story4_1"),
                        LocUtil.Get("noble_stage5_story4_2")
                    },
                    new[]
                    {
                        LocUtil.Get("noble_stage5_story5_1"),
                        LocUtil.Get("noble_stage5_story5_2")
                    }
                };

                Dialogue storyTail = RelicDialogueHelper.ChainLines(client.mainDialogue, name, storyLines[storyIdx]);
                RelicDialogueHelper.EndWithShop(
                    storyTail,
                    client,
                    () => RelicSaveData.SetInt(StoryIdxKey, storyIdx + 1));
            }
            else
            {
                RelicDialogueHelper.EndWithShop(
                    client.mainDialogue.SetText(name, LocUtil.Get("noble_stage5_repeat")),
                    client);
            }

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildStage6MeatDistributor()
        {
            string name = LocUtil.Get("npc_stubborn_tycoon_name");
            StoreClient client = CreateBaseClient(
                name,
                RelicPortraitRegistry.Resolve(
                    RelicPortraitRegistry.RolandTycoonV2,
                    RelicPortraitRegistry.Resolve(RelicPortraitRegistry.RolandTycoon, SpriteDict.GetRandomLowerLevelSpriteName())),
                "FACTION_LOWER_LEVEL",
                isUpper: false,
                StoreClient.ClientIntent.SELL,
                budget: 0);

            bool introDone = RelicSaveData.GetBool(TycoonIntroDoneKey, false);
            if (!introDone)
            {
                Dialogue tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("noble_stage6_intro1"),
                    LocUtil.Get("noble_stage6_intro1b"),
                    LocUtil.Get("noble_stage6_intro2"),
                    LocUtil.Get("noble_stage6_intro3"),
                    LocUtil.Get("noble_stage6_intro3b"),
                    LocUtil.Get("noble_stage6_intro4"),
                    LocUtil.Get("noble_stage6_intro4b"));

                RelicDialogueHelper.EndWithShop(tail, client, () =>
                {
                    RelicSaveData.SetBool(TycoonIntroDoneKey, true);
                    StockDiscountedMeat();
                });
            }
            else
            {
                RelicDialogueHelper.EndWithShop(
                    client.mainDialogue.SetText(name, LocUtil.Get("noble_stage6_repeat")),
                    client,
                    StockDiscountedMeat);
            }

            client.buyPriceModifier = -20;
            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("noble_stage6_trade_accept") },
                new[] { LocUtil.Get("noble_stage6_trade_done") });
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient CreateBaseClient(
            string displayName,
            string spriteName,
            string faction,
            bool isUpper,
            StoreClient.ClientIntent intent,
            int budget)
        {
            StoreClient client = new StoreClient();
            client.identifier = ClientId;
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
            client.dismissable = GetStage() >= 6;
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

        private static void StockRatMeat()
        {
            if (PlayerStore.Instance == null)
            {
                return;
            }
            string[] ratIds = { "small_raw_meat", "small_raw_meat", "small_raw_meat", "small_raw_meat" };
            foreach (string id in ratIds)
            {
                GameItem meat = ItemSpawner.Spawn(id);
                if (meat != null)
                {
                    PlayerStore.Instance.AddDirectSellingItemToTable(meat, isOwend: false);
                }
            }
        }

        private static void StockDiscountedMeat()
        {
            if (PlayerStore.Instance == null)
            {
                return;
            }
            const int batchCount = 8;
            for (int i = 0; i < batchCount; i++)
            {
                GameItem meat = ItemSpawner.Spawn("raw_meat");
                if (meat != null)
                {
                    PlayerStore.Instance.AddDirectSellingItemToTable(meat, isOwend: false);
                }
            }
        }
    }
}
