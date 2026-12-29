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

            string name = LocUtil.Get("npc_folding_youth_name", "楚楚可怜的少女");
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
                    LocUtil.Get("folding_youth_1", "呜……您好，店主先生！听说您店里收到了我们家弄丢的「古代空间折叠匣」，求您行行好还给我吧……"),
                    LocUtil.Get("folding_youth_2", "我都把密码抄下来带来啦，匣盖上那圈亮晶晶的花边就是我们家的印记……里头大概就是个装旧衣服的小暗格吧？您可千万别卖给别人呀……"));

                tail.SetStartAction(() => PopulateYouthRound1Choices(tail, name));
                PopulateYouthRound1Choices(tail, name);
            }
            else
            {
                Dialogue tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("folding_youth_revisit", "店主先生，您都考虑好了吗？那只「古代空间折叠匣」……求您快点还给我吧，我真的好怕被别人抢走……"));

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

            string waitChoice = LocUtil.Get("folding_youth_choice_wait", "我再考虑下");
            RelicDialogueHelper.AddBranch(tail, null, waitChoice, waitChoice, waitNode =>
            {
                RelicSaveData.SetBool(YouthMetKey, true);
                RelicDialogueHelper.EndWithLeave(waitNode.NextDialogue().SetText(
                    name,
                    LocUtil.Get("folding_youth_intro_wait", "我知道啦，店主先生肯定要先确认清楚……等您想好了，我晚点再来求您哦。")));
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

            string giveYouth = LocUtil.Get("folding_youth_choice_give", "将折叠匣交给这位柔弱的女孩");
            RelicDialogueHelper.AddBranch(tail, RelicItemIds.AncientFoldingBox, giveYouth, giveYouth, giveNode =>
            {
                GameItem box = FindOwnedFoldingBox();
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
                RelicSaveData.SetInt(GivenDayKey, day);
                SetStage(1);
                GrantPerfectLabeledCounterfeit();

                Dialogue reply = RelicDialogueHelper.ChainLines(
                    giveNode.NextDialogue(),
                    name,
                    LocUtil.Get("folding_youth_reveal_1", "太好了，谢谢店主先生！我试试看……咔哒，真的打开了！"),
                    LocUtil.Get("folding_youth_reveal_2", "呵，果然好骗……啊不是，我是说外婆教我的密码果然没记错，真谢谢您这么好心帮我保管。"),
                    LocUtil.Get("folding_youth_reveal_3", "喏，这件贴着「完美」标签的“传家宝”赏给你当谢礼啦——我有急事，先走一步咯～"));
                RelicDialogueHelper.EndWithLeave(reply);
            });

            string keepChoice = LocUtil.Get("folding_choice_keep", "我再留着确认一下");
            RelicDialogueHelper.AddBranch(tail, null, keepChoice, keepChoice, keepNode =>
            {
                RelicDialogueHelper.EndWithLeave(keepNode.NextDialogue().SetText(
                    name,
                    LocUtil.Get("folding_youth_keep_reply", "唔……谨慎一点也是应该的嘛……那我晚点再来拜访您。")));
            });
        }

        private static StoreClient BuildYouthLuxuryBuyer()
        {
            string name = LocUtil.Get("npc_folding_youth_rich_name", "发迹的走私女孩");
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
                LocUtil.Get("folding_youth_bad_1", "哟，老店主，近来发财啊？托你那只空间折叠匣的福，姐现在可是这片街区最风光的走私大亨啦！"),
                LocUtil.Get("folding_youth_bad_2", "顺带告诉你个乐子：上面怀疑某个上层区家族跟我串通，直接把那大小姐发配到了下层区，前几天已经被我的人挤兑得没了活路，咽气咯。"),
                LocUtil.Get("folding_youth_bad_3", "对了，我留给你的“传家宝”还好用吧？哈哈哈，我就顺路来看看你有多蠢，懒得在你这破店买东西，拜拜咯～"));

            string badChoice = LocUtil.Get("folding_youth_bad_choice", "……（目送她离开）");
            RelicDialogueHelper.AddBranch(tail, null, badChoice, badChoice, choiceNode =>
            {
                RelicSaveData.SetBool(YouthBadVisitedKey, true);
                Dialogue leaveNode = choiceNode.NextDialogue().SetText(
                    name,
                    LocUtil.Get("folding_youth_bad_leave", "哈哈哈，拜拜咯～"));
                RelicDialogueHelper.EndWithLeave(leaveNode);
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        public static StoreClient CreateOfficerClient()
        {
            string name = LocUtil.Get("npc_folding_officer_name", "巡逻警官");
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
                LocUtil.Get("folding_officer_1", "打扰了，店主。最近下层区出了个棘手的角色——我们要找一名看起来楚楚可怜的下层区少女，你见过吗？"),
                LocUtil.Get("folding_officer_2", "别被她的长相骗了，她现在是下层区最大的走私犯！听说她不知从哪儿弄到了一件能藏违禁品、避开安检的折叠匣，短短几天就把整条黑市走私线吃下来了。"),
                LocUtil.Get("folding_officer_3", "有目击者说，那只折叠匣上清清楚楚印着上层区某个家族的家徽！上面现在怀疑那个家族跟这走私犯串通，正准备发配查办呢。你要是见过人或者收到怪货，记得第一时间上报。"));

            string denyChoice = LocUtil.Get("folding_officer_choice_deny", "没见过，我这儿都是正经买卖");
            RelicDialogueHelper.AddBranch(tail, null, denyChoice, denyChoice, denyNode =>
            {
                MarkOfficerVisitedToday();
                RelicDialogueHelper.EndWithLeave(denyNode.NextDialogue().SetText(
                    name,
                    LocUtil.Get("folding_officer_reply_deny", "行吧，我就随口一问。那丫头狡猾得很，你自己也留个心眼。")));
            });

            string vagueChoice = LocUtil.Get("folding_officer_choice_vague", "前几天好像有个类似的女孩路过……");
            RelicDialogueHelper.AddBranch(tail, null, vagueChoice, vagueChoice, vagueNode =>
            {
                MarkOfficerVisitedToday();
                RelicDialogueHelper.EndWithLeave(vagueNode.NextDialogue().SetText(
                    name,
                    LocUtil.Get("folding_officer_reply_vague", "哦？看来她确实在这一带活动过。谢了店主，有了线索我就先去布控了。")));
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
            string name = LocUtil.Get("npc_folding_noble_name", "冷艳的上层区小姐");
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
                    LocUtil.Get("folding_noble_1", "少废话！把我家族的「古代空间折叠匣」交出来！"),
                    LocUtil.Get("folding_noble_2", "那匣子内层左角第三道暗锁上有我祖父当年磕出的划痕，夹层底还压着半枚黑色火漆印——除了我，没人能说得出来！"));

                tail.SetStartAction(() => PopulateNobleRound1Choices(tail, name));
                PopulateNobleRound1Choices(tail, name);
            }
            else
            {
                Dialogue tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("folding_noble_revisit", "考虑得怎么样了？我家族的「古代空间折叠匣」，今天到底交不交？"));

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

            string waitChoice = LocUtil.Get("folding_noble_choice_wait", "我再考虑下");
            RelicDialogueHelper.AddBranch(tail, null, waitChoice, waitChoice, waitNode =>
            {
                RelicSaveData.SetBool(NobleMetKey, true);
                RelicDialogueHelper.EndWithLeave(waitNode.NextDialogue().SetText(
                    name,
                    LocUtil.Get("folding_noble_intro_wait", "哼，谨慎点也好，省得你被什么阿猫阿狗的鬼话骗了。等你查清楚，我再来取。")));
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

            string giveNoble = LocUtil.Get("folding_noble_choice_give", "将折叠匣归还给这位大小姐");
            RelicDialogueHelper.AddBranch(tail, RelicItemIds.AncientFoldingBox, giveNoble, giveNoble, giveNode =>
            {
                GameItem box = FindOwnedFoldingBox();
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
                RelicSaveData.SetInt(GivenDayKey, day);
                SetStage(2);

                Dialogue reply = RelicDialogueHelper.ChainLines(
                    giveNode.NextDialogue(),
                    name,
                    LocUtil.Get("folding_noble_good_1", "暗锁上的划痕还在……算你保管得不错。"),
                    LocUtil.Get("folding_noble_good_2", "东西我拿走了。研究所那个叫艾琳娜的丫头一直在求我借她研究几天空间结构，我索性顺水推舟借她了，回头让她替我谢你。"));
                RelicDialogueHelper.EndWithLeave(reply);
            });

            string keepChoice = LocUtil.Get("folding_choice_keep", "我再留着确认一下");
            RelicDialogueHelper.AddBranch(tail, null, keepChoice, keepChoice, keepNode =>
            {
                RelicDialogueHelper.EndWithLeave(keepNode.NextDialogue().SetText(
                    name,
                    LocUtil.Get("folding_noble_keep_reply", "哼！这匣子锁死了你也打不开。想通了就等着我再来取！")));
            });
        }

        private static void AddSoldOrGivenBranch(Dialogue tail, string name, bool isNoble)
        {
            bool alreadyGivenToOther = GetStage() == 1 || GetStage() == 2;
            string choiceLabel = alreadyGivenToOther
                ? LocUtil.Get("folding_choice_given_away", "已经出掉了")
                : LocUtil.Get("folding_choice_sold", "已经卖掉了");
            string replyText = isNoble
                ? LocUtil.Get("folding_noble_missing", "……慢了一步？匣子已经被人拿走了？！可恶！")
                : LocUtil.Get("folding_missing_box", "咦，折叠匣已经不在您手上了吗？那真是太遗憾了……");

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
                string perfectLabel = LocUtil.Get("tt_relic_quality_perfect", "品质: 完美");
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
