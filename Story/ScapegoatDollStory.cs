using System;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;
using RelicArchive.Supply;
using RelicArchive.Trade;

namespace RelicArchive.Story
{
    /// <summary>
    /// 古代替罪泥偶剧情线（米露 · 非酋变锦鲤）：
    /// - 仅当「古代替罪泥偶」摆放在橱窗（Showcase）上时触发第 1 幕。
    /// - 结局 A：帮米露砸碎泥偶破除咒印 → 3 天后蜕变为「下层区小锦鲤」常驻，高溢价（1.25x）收购残缺品 / 仿制品 / 低阶废料。
    /// - 结局 B：暂不砸碎 → 3 天后若泥偶仍在橱窗，神秘买家以 3500 信用点收购；若玩家提前拿走或卖掉，剧情静默中止无负面影响。
    /// </summary>
    internal static class ScapegoatDollStory
    {
        public const string HawkClientId = "relic_hawk_miner";
        public const string CurioCollectorClientId = "relic_curio_collector";

        private const string StageKey = "scapegoat_doll_stage";
        private const string BreakCurseDayKey = "scapegoat_break_curse_day";
        private const string RefusedDayKey = "scapegoat_refused_day";
        private const string LastVisitDayKey = "scapegoat_last_visit_day";
        private const string EarthRingsEggSeenKey = "scapegoat_egg_earth_rings_seen";
        private const string MiningHornEggSeenKey = "scapegoat_egg_mining_horn_seen";
        private const string LuckyBonusFeatureId = "relic_milu_lucky_bonus";

        private const int CurioCollectorPrice = 3500;
        private const int MiluBaseBudget = 2200;
        private const int MiluPremiumPercent = 25;

        // 0=未触发, 1=选择不砸(等待神秘买家), 2=已破咒(等待第2幕), 3=锦鲤小福星常驻, 10=旧存档弃用分支(静默结束), 11=结局B完成
        public static int GetStage() => RelicSaveData.GetInt(StageKey, 0);
        public static void SetStage(int stage) => RelicSaveData.SetInt(StageKey, stage);

        public static void RegisterClientFactories()
        {
            if (StoreClientListDict.storeClientDict == null)
            {
                return;
            }
            if (!StoreClientListDict.storeClientDict.ContainsKey(HawkClientId))
            {
                StoreClientListDict.storeClientDict[HawkClientId] = CreateHawkClient;
            }
            if (!StoreClientListDict.storeClientDict.ContainsKey(CurioCollectorClientId))
            {
                StoreClientListDict.storeClientDict[CurioCollectorClientId] = CreateMysteryBuyerClient;
            }
        }

        public static void TrySpawnVisitors(StoreClientManager manager, int day)
        {
            if (manager == null || RelicSaveData.GetInt(LastVisitDayKey, -1) == day)
            {
                return;
            }

            int stage = GetStage();
            if (stage == 10 || stage == 11)
            {
                return;
            }

            // 第 1 幕：仅当古代替罪泥偶摆放在橱窗上时触发米露
            if (stage == 0)
            {
                if (FindDollInShowcase() != null)
                {
                    RelicSaveData.SetInt(LastVisitDayKey, day);
                    manager.TryAddClient(CreateHawkClient(), noDuplicate: true);
                }
                return;
            }

            // 结局 B：选择不砸 3 天后，若泥偶仍在橱窗则刷出神秘买家；已拿走/提前卖掉则静默跳过
            if (stage == 1)
            {
                int refusedDay = RelicSaveData.GetInt(RefusedDayKey, day);
                if (day >= refusedDay + 3 && FindDollInShowcase() != null)
                {
                    RelicSaveData.SetInt(LastVisitDayKey, day);
                    manager.TryAddClient(CreateMysteryBuyerClient(), noDuplicate: true);
                }
                return;
            }

            // 第 2 幕：破咒 3 天后回访蜕变
            if (stage == 2)
            {
                int breakDay = RelicSaveData.GetInt(BreakCurseDayKey, day);
                if (day >= breakDay + 3)
                {
                    RelicSaveData.SetInt(LastVisitDayKey, day);
                    manager.TryAddClient(CreateHawkClient(), noDuplicate: true);
                }
                return;
            }

            // 第 3 幕：锦鲤小福星常驻，每周来访一次（周一，避开周三研究家/周五山姆/周六收藏家）
            if (stage >= 3 && day % 7 == 1)
            {
                RelicSaveData.SetInt(LastVisitDayKey, day);
                manager.TryAddClient(CreateHawkClient(), noDuplicate: true);
            }
        }

        public static GameItem FindDollInShowcase()
        {
            if (EmporiumEntry.Instance?.showcaseElement?.childItems == null)
            {
                return null;
            }

            foreach (GameItem item in EmporiumEntry.Instance.showcaseElement.childItems)
            {
                if (item == null)
                {
                    continue;
                }
                if (item.identifier == RelicItemIds.AncientScapegoatDoll)
                {
                    return item;
                }
            }

            return null;
        }

        public static StoreClient CreateHawkClient()
        {
            int stage = GetStage();
            if (stage == 2)
            {
                return BuildAct2LuckyReturn();
            }
            if (stage >= 3)
            {
                return BuildAct3ResidentLucky();
            }
            return BuildAct1RecognizeDoll();
        }

        public static StoreClient CreateCurioCollectorClient() => CreateMysteryBuyerClient();

        private static StoreClient BuildAct1RecognizeDoll()
        {
            string name = LocUtil.Get("npc_hawk_name", "米露");
            string unluckySprite = RelicPortraitRegistry.Resolve(
                RelicPortraitRegistry.MiluUnlucky,
                SpriteDict.GetRandomLowerLevelSpriteName());
            StoreClient client = CreateShell(
                HawkClientId,
                name,
                unluckySprite,
                "FACTION_LOWER_LEVEL",
                isUpper: false,
                StoreClient.ClientIntent.BUY,
                budget: 600);

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("hawk_act1_1", "唔哇……对不起对不起！刚才被门槛绊了一跤，没把店长你的地板砸坏吧？"),
                LocUtil.Get("hawk_act1_2", "咦？我兜里掉出来的破铁片，怎么正好贴在橱窗那个泥偶底座上了……纹路竟然一模一样？"),
                LocUtil.Get("hawk_act1_3", "听爸爸说，太爷爷当年在上层区撞破走私，被这东西暗算顶了罪，我们家就一直倒霉到现在……"),
                LocUtil.Get("hawk_act1_4", "爷爷下井踩空，爸爸煮面把勺子断在锅里，我连走在路上都能撞到门框呢。"));

            // 选项 A：帮她砸碎破咒 → 锦鲤小福星常驻
            string choiceA = LocUtil.Get("hawk_act1_choice_a", "那你拿去吧，狠狠摔碎它破除咒印");
            RelicDialogueHelper.AddBranch(tail, RelicItemIds.AncientScapegoatDoll, choiceA, choiceA, nodeA =>
            {
                GameItem doll = FindDollInShowcase();
                if (doll != null)
                {
                    doll.parentInventory?.Expel(doll);
                    doll.Destroy();
                }
                int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
                RelicSaveData.SetInt(BreakCurseDayKey, day);
                SetStage(2);

                Dialogue replyA = RelicDialogueHelper.ChainLines(
                    nodeA.NextDialogue(),
                    name,
                    LocUtil.Get("hawk_act1_reply_a1", "真、真的可以摔吗？那我就不客气啦——看招！"),
                    LocUtil.Get("hawk_act1_reply_a2", "咦，底座的红光暗下去了，头上晃了半天的招牌也不晃了……谢谢店长！过几天我一定回来报答你！"));
                RelicDialogueHelper.EndWithLeave(replyA);
            });

            // 选项 B：暂不砸碎，继续摆在橱窗
            string choiceB = LocUtil.Get("hawk_act1_choice_c", "先不砸，我想继续摆在橱窗里");
            RelicDialogueHelper.AddBranch(tail, null, choiceB, choiceB, nodeB =>
            {
                int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
                RelicSaveData.SetInt(RefusedDayKey, day);
                SetStage(1);

                Dialogue replyB = RelicDialogueHelper.ChainLines(
                    nodeB.NextDialogue(),
                    name,
                    LocUtil.Get("hawk_act1_reply_c", "唔……这样呀。虽然有点可惜，但东西是店长的嘛……那我先走啦，希望出门别再撞到门了。"));
                RelicDialogueHelper.EndWithLeave(replyB);
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildAct2LuckyReturn()
        {
            string name = LocUtil.Get("npc_hawk_name", "米露");
            StoreClient client = CreateMiluBuyerShell(name);

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("hawk_act2_1", "店长早上好呀！你看你看，我脸上的创可贴全撕掉啦！"),
                LocUtil.Get("hawk_act2_2", "砸碎泥偶之后，我出门就捡到了掉落的信用点，天天故障的矿灯也不闪了，大家现在都叫我下层区小锦鲤呢！"),
                LocUtil.Get("hawk_act2_3", "我想好了，以后我隔几天就来逛一圈，专门帮你把卖不出去的残次品、低阶废料还有假货全收走——说不定我拿着拿着，它们自己就变值钱了呢！"));

            RelicDialogueHelper.EndWithShop(tail, client);
            client.AddBasicDialog();
            ApplyMiluTradeDialogues(client, name);
            SetStage(3);
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildAct3ResidentLucky()
        {
            string name = LocUtil.Get("npc_hawk_name", "米露");
            StoreClient client = CreateMiluBuyerShell(name);

            string[] greetKeys =
            {
                "hawk_act3_greet",
                "hawk_act3_greet_2",
                "hawk_act3_greet_3"
            };
            string[] greetFallbacks =
            {
                "店长！我今天又是顺顺当当走过来的，一次都没摔跤哦！店里有没有沾了霉运的残次品、废料或者假货呀？",
                "店长早呀！今天路上捡到一枚亮闪闪的硬币，心情超好！店里有卖不出去的残缺遗物、废料或者仿制品吗？",
                "店长，小锦鲤来巡店啦！有没有压箱底的残次品或者假货呀？拿出来让我帮店长转转运吧！"
            };
            int greetIdx = Math.Abs((StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0) % greetKeys.Length);

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get(greetKeys[greetIdx], greetFallbacks[greetIdx]));

            // 彩蛋 1：拥有地脉十环或黄金征矿号角时触发一次性专属感叹
            if (PlayerStore.Instance != null)
            {
                if (PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.EarthRuneRings) &&
                    !RelicSaveData.GetBool(EarthRingsEggSeenKey, false))
                {
                    RelicSaveData.SetBool(EarthRingsEggSeenKey, true);
                    tail = tail.NextDialogue().SetText(
                        name,
                        LocUtil.Get("milu_egg_earth_rings", "哇——店长你店里那套「地脉十环」居然在发金光耶！我太爷爷的旧笔记里提过它，说是地脉神殿最顶级的镇矿圣物，隔着柜台都能感觉到满满的好运！"));
                }
                else if (PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.EarthMiningHorn) &&
                    !RelicSaveData.GetBool(MiningHornEggSeenKey, false))
                {
                    RelicSaveData.SetBool(MiningHornEggSeenKey, true);
                    tail = tail.NextDialogue().SetText(
                        name,
                        LocUtil.Get("milu_egg_mining_horn", "咦，那是「黄金征矿号角」吗？以前听老矿工们吹牛说听见号角声就能挖到富矿，没想到真的能在店长这里见到实物，太厉害啦！"));
                }
            }

            // 彩蛋 2：9808 切石局处于可预约状态时，随机附带一句轻量级锦鲤直觉提示
            if (RelicStoneBrokerService.IsBookableNow(out bool nextIsIce) && UnityEngine.Random.Range(0, 100) < 60)
            {
                string hintText = nextIsIce
                    ? LocUtil.Get("milu_broker_hint_ice", "对了店长，我今天右眼皮轻轻跳了一下，感觉冷飕飕又亮晶晶的——要是你打算拨 9808 约寒星原冰上门开料，最近手气说不定很旺哦！")
                    : LocUtil.Get("milu_broker_hint_earth", "对了店长，我刚才路过巷口闻到一股暖烘烘的泥土香——要是你打算拨 9808 约地脉原石上门开料，感觉最近挺适合去试试手气的！");
                tail = tail.NextDialogue().SetText(name, hintText);
            }

            RelicDialogueHelper.EndWithShop(tail, client);
            client.AddBasicDialog();
            ApplyMiluTradeDialogues(client, name);
            client.CompleteClientCreation(false);
            return client;
        }

        public static StoreClient CreateMysteryBuyerClient()
        {
            string name = LocUtil.Get("npc_curio_collector_name", "神秘买家");
            StoreClient client = CreateShell(
                CurioCollectorClientId,
                name,
                SpriteDict.GetRandomUpperMaleSpriteName(),
                "FACTION_UPPER_LEVEL",
                isUpper: true,
                StoreClient.ClientIntent.BUY,
                budget: CurioCollectorPrice);

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("curio_act1_1", "啧啧，听说你橱窗里供着一尊带旧时代咒印的「古代替罪泥偶」？"),
                LocUtil.Format("curio_act1_2", "我专好这种带晦气传说的奇珍异玩。开个实在价——{0} 信用点，我直接抱走。", CurioCollectorPrice));

            string sellChoice = LocUtil.Format("curio_choice_sell", "成交，{0} 信用点归你了", CurioCollectorPrice);
            RelicDialogueHelper.AddBranch(tail, "$", sellChoice, sellChoice, sellNode =>
            {
                GameItem doll = FindDollInShowcase();
                if (doll == null)
                {
                    RelicDialogueHelper.EndWithLeave(sellNode.NextDialogue().SetText(
                        name,
                        LocUtil.Get("curio_missing", "咦？橱窗里怎么没了？算了，白跑一趟。")));
                    return;
                }
                doll.parentInventory?.Expel(doll);
                doll.Destroy();
                RelicDialogueHelper.GrantCash(CurioCollectorPrice);
                SetStage(11);

                RelicDialogueHelper.EndWithLeave(sellNode.NextDialogue().SetText(
                    name,
                    LocUtil.Get("curio_sold_reply", "爽快！这尊泥偶摆在我的密室陈列柜里再合适不过了。")));
            });

            string keepChoice = LocUtil.Get("curio_choice_keep", "再留几天看看");
            RelicDialogueHelper.AddBranch(tail, null, keepChoice, keepChoice, keepNode =>
            {
                int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
                RelicSaveData.SetInt(RefusedDayKey, day);
                RelicDialogueHelper.EndWithLeave(keepNode.NextDialogue().SetText(
                    name,
                    LocUtil.Get("curio_keep_reply", "呵，随你便，只要还挂在橱窗里我过几天再来问。")));
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient CreateMiluBuyerShell(string displayName)
        {
            string luckySprite = RelicPortraitRegistry.Resolve(
                RelicPortraitRegistry.MiluLucky,
                SpriteDict.GetRandomLowerLevelSpriteName());
            StoreClient client = CreateShell(
                HawkClientId,
                displayName,
                luckySprite,
                "FACTION_LOWER_LEVEL",
                isUpper: false,
                StoreClient.ClientIntent.BUY,
                budget: GetScaledMiluBudget());
            client.acceptRetailMarkup = true;
            client.willAcceptItem = AcceptsUnluckyRelic;
            RelicAppraisalService.SetAppraiserDevice(client, false);
            AttachLuckyPremium(client);
            return client;
        }

        private static int GetScaledMiluBudget()
        {
            int day = StoreStation.Instance != null ? Math.Max(0, StoreStation.Instance.dayCounter) : 0;
            return MiluBaseBudget + day * 2;
        }

        private static bool AcceptsUnluckyRelic(GameItem item)
        {
            if (item == null || !RelicStateHelper.IsRelic(item))
            {
                return false;
            }

            RelicQuality quality = RelicStateHelper.GetQuality(item);
            if (quality == RelicQuality.Damaged || quality == RelicQuality.Counterfeit)
            {
                return true;
            }

            if (RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition def) &&
                def.Tier == RelicTier.Low &&
                def.AllowFabrication &&
                !def.BrokerExclusive)
            {
                return true;
            }

            return false;
        }

        private static void AttachLuckyPremium(StoreClient client)
        {
            if (client == null)
            {
                return;
            }

            client.onItemAddedToWeighted = (Action<GameItem>)Delegate.Combine(
                client.onItemAddedToWeighted,
                (Action<GameItem>)delegate(GameItem item)
                {
                    if (item == null || !GeneralHelper.IsItemOwned(item) || !AcceptsUnluckyRelic(item))
                    {
                        return;
                    }
                    if (item.FindItemFeatureByID(LuckyBonusFeatureId) != null)
                    {
                        return;
                    }

                    ItemFeature bonus = new ItemFeature(ItemFeature.FeatureType.TemporarySelling);
                    bonus.identifier = LuckyBonusFeatureId;
                    bonus.category = LuckyBonusFeatureId;
                    bonus.valueStage = ItemFeature.ValueStage.Final;
                    string label = LocUtil.Get("milu_lucky_bonus_feature", "锦鲤转运溢价");
                    bonus.SetPublicDisplay(label);
                    bonus.SetActualDisplay(label);
                    bonus.isFeatureMatch = true;
                    bonus.SetPreExposedValueMod(MiluPremiumPercent);
                    item.AddItemFeature(bonus);
                });
        }

        private static void ApplyMiluTradeDialogues(StoreClient client, string name)
        {
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("hawk_trade_accept", "嘿嘿，看着破破烂烂的，但摸起来暖暖的，肯定能转运！") },
                new[] { LocUtil.Get("hawk_trade_done", "那我背回去啦，店长也要天天走好运哦！") },
                LocUtil.Get("hawk_trade_wrong", "唔……这东西太崭新太正常啦，我只收残缺品、低阶废料或者仿制品哦。"));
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
