using System;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Story
{
    /// <summary>
    /// 古代空间折叠匣剧情线（双人反差线）：
    /// - 拥有锁定原件后，同日安排「温顺青年（骗子）」与「凶恶上层区贵族（真失主）」登门。
    /// - 交给温顺青年（坏结局）：现场用偷听密码打开并说漏嘴，塞给玩家一件「完美」标签的伪造品；中期贵族被流放欺压致死，青年常驻收购奢侈品。
    /// - 交给凶恶贵族（好结局）：贵族嘴硬心软离开，将折叠匣无偿借给艾琳娜研究；艾琳娜下次来访时赠送「简易空间折叠匣」。
    /// - 强行留着自用：保持锁定状态无法打开，后续仍可触发交付出口。
    /// </summary>
    internal static class FoldingBoxStory
    {
        public const string YouthClientId = "relic_folding_youth";
        public const string NobleClientId = "relic_folding_noble";

        private const string StageKey = "folding_box_stage";
        private const string DealDayKey = "folding_box_deal_day";
        private const string LastDualVisitDayKey = "folding_box_dual_visit_day";
        private const string YouthVisitDayKey = "folding_box_youth_visit_day";
        private const string YouthGossipDoneKey = "folding_box_youth_gossip_done";
        private const string ElenaGiftedKey = "folding_box_elena_gifted";

        // 0=未交付(拥有原件时同日双访客), 1=坏结局(交给温顺青年), 2=好结局(交给凶恶贵族)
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
                if (FindAncientFoldingBox() != null)
                {
                    RelicSaveData.SetInt(LastDualVisitDayKey, day);
                    manager.TryAddClient(CreateYouthClient(), noDuplicate: true);
                    manager.TryAddClient(CreateNobleClient(), noDuplicate: true);
                }
                return;
            }

            // 坏结局中期后：发迹的走私青年大摇大摆来店里收购奢侈品
            if (stage == 1)
            {
                int dealDay = RelicSaveData.GetInt(DealDayKey, day);
                if (day >= dealDay + 3 && day % 4 == 0 && RelicSaveData.GetInt(YouthVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(YouthVisitDayKey, day);
                    manager.TryAddClient(CreateYouthClient(), noDuplicate: true);
                }
            }
        }

        public static GameItem FindAncientFoldingBox()
        {
            return RelicQuestState.FindAuthenticOwnedRelic(RelicItemIds.AncientFoldingBox);
        }

        public static StoreClient CreateYouthClient()
        {
            int stage = GetStage();
            if (stage == 1)
            {
                return BuildYouthLuxuryBuyer();
            }

            string name = LocUtil.Get("npc_folding_youth_name", "温顺青年");
            StoreClient client = CreateShell(
                YouthClientId,
                name,
                SpriteDict.GetRandomUpperMaleSpriteName(),
                "FACTION_UPPER_LEVEL",
                isUpper: true,
                StoreClient.ClientIntent.BUY,
                budget: 500);

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("folding_youth_1", "您好，店主先生！听说您店里收到了我们家失窃已久的「古代空间折叠匣」，真是太感谢了！"),
                LocUtil.Get("folding_youth_2", "我把开启密语都带来了——你看，匣盖上那圈漂亮的镀金花边就是我们家族的徽记……呃，里头大概就是个普通的单层暗格吧？总之请快些交给我吧！"));

            string giveYouth = LocUtil.Get("folding_youth_choice_give", "将折叠匣交给这位和善的青年");
            RelicDialogueHelper.AddBranch(tail, RelicItemIds.AncientFoldingBox, giveYouth, giveYouth, giveNode =>
            {
                GameItem box = FindAncientFoldingBox();
                if (box == null)
                {
                    RelicDialogueHelper.EndWithLeave(giveNode.NextDialogue().SetText(
                        name,
                        LocUtil.Get("folding_missing_box", "咦，折叠匣已经不在您手上了吗？那真是太遗憾了……")));
                    return;
                }

                box.parentInventory?.Expel(box);
                box.Destroy();
                int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
                RelicSaveData.SetInt(DealDayKey, day);
                SetStage(1);
                GrantPerfectLabeledCounterfeit();

                Dialogue reply = RelicDialogueHelper.ChainLines(
                    giveNode.NextDialogue(),
                    name,
                    LocUtil.Get("folding_youth_reveal_1", "（他接过匣子，照着小抄念出一串密码，咔哒一声弹开了折叠空间——）"),
                    LocUtil.Get("folding_youth_reveal_2", "哈哈！果然偷听来的密码就是管用！老头子还真以为只有他知道夹层暗格呢！"),
                    LocUtil.Get("folding_youth_reveal_3", "喏，这是给你的“谢礼”，贴着「完美」标签的遗物，拿去玩吧。我还有大买卖要谈，先走一步！"));
                RelicDialogueHelper.EndWithLeave(reply);
            });

            string keepChoice = LocUtil.Get("folding_choice_keep", "我再留着确认一下");
            RelicDialogueHelper.AddBranch(tail, null, keepChoice, keepChoice, keepNode =>
            {
                RelicDialogueHelper.EndWithLeave(keepNode.NextDialogue().SetText(
                    name,
                    LocUtil.Get("folding_youth_keep_reply", "啊，谨慎一点也是应该的……那我改天再来拜访您。")));
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildYouthLuxuryBuyer()
        {
            string name = LocUtil.Get("npc_folding_youth_rich_name", "发迹的走私青年");
            StoreClient client = CreateShell(
                YouthClientId,
                name,
                SpriteDict.GetRandomUpperMaleSpriteName(),
                "FACTION_UPPER_LEVEL",
                isUpper: true,
                StoreClient.ClientIntent.BUY,
                budget: 3000);
            client.clientBuyingTagList.Add("WINE");
            client.clientBuyingTagList.Add("SUBSTANCE");
            client.clientBuyingTagList.Add(RelicItemIds.TypeRelic);

            bool gossipDone = RelicSaveData.GetBool(YouthGossipDoneKey, false);
            Dialogue tail;
            if (!gossipDone)
            {
                RelicSaveData.SetBool(YouthGossipDoneKey, true);
                tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("folding_youth_bad_1", "哟，老店主，近来发财啊？托你那只空间折叠匣的福，我现在可是上层区最风光的走私大亨！"),
                    LocUtil.Get("folding_youth_bad_2", "顺带告诉你个趣闻：因为这折叠匣的走私通道只认那老贵族家族的秘纹，上面怀疑那老头跟我串通，直接把他放逐到了下层区！前几天他在下层区被我的人挤兑得没了活路，已经咽气啦。"),
                    LocUtil.Get("folding_youth_bad_3", "今天心情好，把你店里最贵的烟酒和稀罕货都摆出来，爷全包了！"));
            }
            else
            {
                tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("folding_youth_bad_repeat", "老店主，把上好的烟酒和值钱玩意儿拿出来吧，钱不是问题！"));
            }

            RelicDialogueHelper.EndWithShop(tail, client);
            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("folding_youth_trade_accept", "哈哈哈，这玩意儿够派头，买了！") },
                new[] { LocUtil.Get("folding_youth_trade_done", "今天就先扫到这儿，下次再来光顾！") });
            client.CompleteClientCreation(false);
            return client;
        }

        public static StoreClient CreateNobleClient()
        {
            string name = LocUtil.Get("npc_folding_noble_name", "凶恶上层区贵族");
            StoreClient client = CreateShell(
                NobleClientId,
                name,
                SpriteDict.GetRandomUpperMaleSpriteName(),
                "FACTION_UPPER_LEVEL",
                isUpper: true,
                StoreClient.ClientIntent.BUY,
                budget: 1000);

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("folding_noble_1", "少废话！把我家族的「古代空间折叠匣」交出来！"),
                LocUtil.Get("folding_noble_2", "别拿外面那个笑眯眯的混账跟我相提并论——那匣子内层左角第三道暗锁上有我祖父当年磕出的划痕，夹层底还压着半枚黑色火漆印，外人根本不可能知道！"));

            string giveNoble = LocUtil.Get("folding_noble_choice_give", "将折叠匣归还给这位贵族");
            RelicDialogueHelper.AddBranch(tail, RelicItemIds.AncientFoldingBox, giveNoble, giveNoble, giveNode =>
            {
                GameItem box = FindAncientFoldingBox();
                if (box == null)
                {
                    RelicDialogueHelper.EndWithLeave(giveNode.NextDialogue().SetText(
                        name,
                        LocUtil.Get("folding_noble_missing", "……慢了一步？匣子已经被人拿走了？！可恶！")));
                    return;
                }

                box.parentInventory?.Expel(box);
                box.Destroy();
                int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
                RelicSaveData.SetInt(DealDayKey, day);
                SetStage(2);

                Dialogue reply = RelicDialogueHelper.ChainLines(
                    giveNode.NextDialogue(),
                    name,
                    LocUtil.Get("folding_noble_good_1", "（他粗鲁地一把夺过匣子，指尖却极其小心地摩挲着暗锁划痕，长舒了一口气。）"),
                    LocUtil.Get("folding_noble_good_2", "……算你还有点眼力。东西我拿走了，不过研究所那位叫艾琳娜的丫头一直在求我借她研究几天空间结构，我索性顺水推舟借她了，回头让她替我谢你！"));
                RelicDialogueHelper.EndWithLeave(reply);
            });

            string keepChoice = LocUtil.Get("folding_choice_keep", "我再留着确认一下");
            RelicDialogueHelper.AddBranch(tail, null, keepChoice, keepChoice, keepNode =>
            {
                RelicDialogueHelper.EndWithLeave(keepNode.NextDialogue().SetText(
                    name,
                    LocUtil.Get("folding_noble_keep_reply", "哼！这匣子锁死了你也打不开。想通了就等着我再来取！")));
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static void GrantPerfectLabeledCounterfeit()
        {
            if (PlayerStore.Instance == null)
            {
                return;
            }

            RelicDefinition target = null;
            foreach (RelicDefinition def in RelicCatalog.Relics)
            {
                if (!def.BrokerExclusive && def.AllowFabrication && def.Tier == RelicTier.High)
                {
                    target = def;
                    break;
                }
            }
            if (target == null)
            {
                return;
            }

            GameItem fake = ItemSpawner.Spawn(target.Id);
            if (fake == null)
            {
                return;
            }

            RelicStateHelper.ApplyState(fake, target, RelicQuality.Counterfeit, 0);
            // 贴上看似「完美」的伪造标签，但实际仍是仿制品
            ItemFeature qualityFeature = fake.FindItemFeatureByID(RelicItemIds.TagQuality);
            if (qualityFeature != null)
            {
                string perfectLabel = LocUtil.Get("tt_relic_quality_perfect", "品质: 完美");
                qualityFeature.SetPublicDisplay(perfectLabel);
            }
            fake.SyncModifiedState();
            GraphUtils.EmporiumTryAdd(fake);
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
            client.isBargainAvailable = false;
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
