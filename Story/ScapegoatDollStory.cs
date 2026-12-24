using System;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;
using RelicArchive.Showcase;

namespace RelicArchive.Story
{
    /// <summary>
    /// 古代替罪泥偶剧情线（霍克线）：
    /// - 仅当「古代替罪泥偶」摆放在橱窗（Showcase）上时触发霍克。
    /// - 第 1 幕：认偶（A 砸碎破咒进矿业公司线 / B 高价卖给他 / C 拒绝出售，几天后上层区猎奇收藏家高价收走）。
    /// - 第 2 幕：A 线隔几天回访，霍克创业成立「遗物矿工公司」。
    /// - 第 3 幕：常驻 NPC，定期供应封存土块/冰块，并收购店里遗物。
    /// </summary>
    internal static class ScapegoatDollStory
    {
        public const string HawkClientId = "relic_hawk_miner";
        public const string CurioCollectorClientId = "relic_curio_collector";

        private const string StageKey = "scapegoat_doll_stage";
        private const string BreakCurseDayKey = "scapegoat_break_curse_day";
        private const string RefusedDayKey = "scapegoat_refused_day";
        private const string LastVisitDayKey = "scapegoat_last_visit_day";

        private const int SellToHawkPrice = 2800;
        private const int CurioCollectorPrice = 3500;
        private const int HawkBuyerBudget = 2200;

        // 0=未触发, 1=拒绝过霍克(等待猎奇收藏家), 2=已破咒(等待第2幕), 3=矿工公司常驻, 10=B线结束, 11=C线结束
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
                StoreClientListDict.storeClientDict[CurioCollectorClientId] = CreateCurioCollectorClient;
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

            // 第 1 幕：仅当古代替罪泥偶摆放在橱窗上时触发霍克
            if (stage == 0)
            {
                if (FindDollInShowcase() != null)
                {
                    RelicSaveData.SetInt(LastVisitDayKey, day);
                    manager.TryAddClient(CreateHawkClient(), noDuplicate: true);
                }
                return;
            }

            // C 线：拒绝出售后隔几天，若泥偶仍在橱窗，上层区猎奇收藏家高价收走
            if (stage == 1)
            {
                int refusedDay = RelicSaveData.GetInt(RefusedDayKey, day);
                if (day >= refusedDay + 3 && FindDollInShowcase() != null)
                {
                    RelicSaveData.SetInt(LastVisitDayKey, day);
                    manager.TryAddClient(CreateCurioCollectorClient(), noDuplicate: true);
                }
                return;
            }

            // 第 2 幕：A 线破咒隔几天后回访成立遗物矿工公司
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

            // 第 3 幕：常驻 NPC，每 3 天来访一次
            if (stage >= 3 && day % 3 == 1)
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

                GameGridInventory inner = RelicShowcaseItem.GetInnerGrid(item);
                if (inner?.childItems != null)
                {
                    foreach (GameItem innerItem in inner.childItems)
                    {
                        if (innerItem != null && innerItem.identifier == RelicItemIds.AncientScapegoatDoll)
                        {
                            return innerItem;
                        }
                    }
                }
            }

            return null;
        }

        public static StoreClient CreateHawkClient()
        {
            int stage = GetStage();
            if (stage == 2)
            {
                return BuildAct2CompanyFounded();
            }
            if (stage >= 3)
            {
                return BuildAct3ResidentHawk();
            }
            return BuildAct1RecognizeDoll();
        }

        private static StoreClient BuildAct1RecognizeDoll()
        {
            string name = LocUtil.Get("npc_hawk_name", "霍克");
            StoreClient client = CreateShell(
                HawkClientId,
                name,
                SpriteDict.GetRandomLowerLevelSpriteName(),
                "FACTION_LOWER_LEVEL",
                isUpper: false,
                StoreClient.ClientIntent.BUY,
                budget: 600);

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("hawk_act1_1", "等等……店主！你橱窗里摆着的那尊古怪泥偶，能让我凑近看看吗？"),
                LocUtil.Get("hawk_act1_2", "（他颤抖着掏出一枚褪色的金属徽章，贴在泥偶底座的刻痕上——纹路竟然严丝合缝。）"),
                LocUtil.Get("hawk_act1_3", "不可能……我太爷爷原本也是上层区的人！当年他撞破矿主违禁走私，就是被这尊「古代替罪泥偶」暗算顶罪，我们一家才被放逐到底层挖矿至今！"));

            // A 线：交给他并砸碎破咒
            string choiceA = LocUtil.Get("hawk_act1_choice_a", "拿去吧，亲手砸碎它破除咒印");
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
                    LocUtil.Get("hawk_act1_reply_a1", "（霍克接过泥偶，深吸一口气，狠狠将它摔在柜台旁的铁砧上——碎裂声中，底座的暗红刻痕瞬间黯淡。）"),
                    LocUtil.Get("hawk_act1_reply_a2", "谢谢你，店主！这份恩情我记下了。等我把矿洞里的旧账清理干净，过几天一定回来报答你！"));
                RelicDialogueHelper.EndWithLeave(replyA);
            });

            // B 线：高价卖给他
            string choiceB = LocUtil.Format("hawk_act1_choice_b", "既然对你意义重大，{0} 信用点卖给你", SellToHawkPrice);
            RelicDialogueHelper.AddBranch(tail, "$", choiceB, choiceB, nodeB =>
            {
                GameItem doll = FindDollInShowcase();
                if (doll != null)
                {
                    doll.parentInventory?.Expel(doll);
                    doll.Destroy();
                }
                RelicDialogueHelper.GrantCash(SellToHawkPrice);
                SetStage(10);

                Dialogue replyB = RelicDialogueHelper.ChainLines(
                    nodeB.NextDialogue(),
                    name,
                    LocUtil.Format("hawk_act1_reply_b1", "……行，这是 {0} 信用点，我倾家荡产也认了。", SellToHawkPrice),
                    LocUtil.Get("hawk_act1_reply_b2", "拿走它之后，霍克家的旧债也算有个了断。以后两不相欠了。"));
                RelicDialogueHelper.EndWithLeave(replyB);
            });

            // C 线：拒绝出售，继续挂橱窗
            string choiceC = LocUtil.Get("hawk_act1_choice_c", "非卖品，我想继续摆在橱窗里");
            RelicDialogueHelper.AddBranch(tail, null, choiceC, choiceC, nodeC =>
            {
                int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
                RelicSaveData.SetInt(RefusedDayKey, day);
                SetStage(1);

                Dialogue replyC = RelicDialogueHelper.ChainLines(
                    nodeC.NextDialogue(),
                    name,
                    LocUtil.Get("hawk_act1_reply_c", "……好吧，东西在你店里，我没资格强求。不过摆在橱窗这么显眼的地方，迟早会引来上层区那帮猎奇的收藏家。"));
                RelicDialogueHelper.EndWithLeave(replyC);
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildAct2CompanyFounded()
        {
            string name = LocUtil.Get("npc_hawk_name", "霍克");
            StoreClient client = CreateShell(
                HawkClientId,
                name,
                SpriteDict.GetRandomLowerLevelSpriteName(),
                "FACTION_LOWER_LEVEL",
                isUpper: false,
                StoreClient.ClientIntent.BUY,
                budget: HawkBuyerBudget);
            client.clientBuyingTagList.Add(RelicItemIds.TypeRelic);

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("hawk_act2_1", "店主，好久不见！你看我这身新工装——自从砸碎那尊替罪泥偶后，连塌方十年的老矿道都奇迹般地打通了！"),
                LocUtil.Get("hawk_act2_2", "我联合几个老伙计正式成立了「遗物矿工公司」，专门采掘深层封存土块与冰块！"),
                LocUtil.Get("hawk_act2_3", "以后我会定期带一批封存块摆到你柜台上供货，顺便也从你店里高价收购切出来的遗物藏品。今天这批货先给你放下了！"));

            RelicDialogueHelper.EndWithShop(tail, client, StockMinerBlocks);
            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("hawk_trade_accept", "成色不错，公司展厅正缺这种遗物！") },
                new[] { LocUtil.Get("hawk_trade_done", "今天就先收到这儿，下回我再带新挖的封存块过来！") },
                LocUtil.Get("hawk_trade_wrong", "我们矿工公司只收旧时代遗物，别的东西不收。"));
            SetStage(3);
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildAct3ResidentHawk()
        {
            string name = LocUtil.Get("npc_hawk_name", "霍克");
            StoreClient client = CreateShell(
                HawkClientId,
                name,
                SpriteDict.GetRandomLowerLevelSpriteName(),
                "FACTION_LOWER_LEVEL",
                isUpper: false,
                StoreClient.ClientIntent.BUY,
                budget: HawkBuyerBudget);
            client.clientBuyingTagList.Add(RelicItemIds.TypeRelic);

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("hawk_act3_greet", "店主，遗物矿工公司最新一轮采掘的封存块已经给你放柜台上了！顺便让我挑几件店里的遗物带回去。"));

            RelicDialogueHelper.EndWithShop(tail, client, StockMinerBlocks);
            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("hawk_trade_accept", "成色不错，公司展厅正缺这种遗物！") },
                new[] { LocUtil.Get("hawk_trade_done", "今天就先收到这儿，下回我再带新挖的封存块过来！") },
                LocUtil.Get("hawk_trade_wrong", "我们矿工公司只收旧时代遗物，别的东西不收。"));
            client.CompleteClientCreation(false);
            return client;
        }

        public static StoreClient CreateCurioCollectorClient()
        {
            string name = LocUtil.Get("npc_curio_collector_name", "上层区猎奇收藏家");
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
                LocUtil.Get("curio_act1_1", "啧啧，听说你橱窗里挂着一尊带旧时代咒印的「古代替罪泥偶」？"),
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

        private static void StockMinerBlocks()
        {
            if (PlayerStore.Instance == null)
            {
                return;
            }

            string[] pool =
            {
                RelicItemIds.EarthBlock2,
                RelicItemIds.EarthBlock3,
                RelicItemIds.EarthBlock4,
                RelicItemIds.IceBlock2,
                RelicItemIds.IceBlock3,
                RelicItemIds.IceBlock4,
            };

            const int count = 3;
            for (int i = 0; i < count; i++)
            {
                string id = pool[UnityEngine.Random.Range(0, pool.Length)];
                GameItem block = ItemSpawner.Spawn(id);
                if (block != null)
                {
                    PlayerStore.Instance.AddDirectSellingItemToTable(block, isOwend: false);
                }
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
