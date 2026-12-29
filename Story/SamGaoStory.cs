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
            string name = LocUtil.Get(RelicTextKeys.NpcSamName, "山姆·高");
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
                        LocUtil.Get("sam_escaped_1", "老板！我回来啦！多亏你上次替我挡下那位警官。"),
                        LocUtil.Get("sam_escaped_2", "我在拾荒场把那批带老研究所序列号的芯片全拆了熔掉，又托关系把登记记录抹干净。"),
                        LocUtil.Get("sam_escaped_3", "现在风头彻底过去了，稽查队已经结案撤人啦！"),
                        hasGoods
                            ? LocUtil.Get("sam_escaped_4_goods", "制作机和全套芯片我都直接摆你柜台上了，需要啥自己挑！")
                            : LocUtil.Get("sam_escaped_4_empty", "看你之前把制作机和全套芯片都收齐了，今天我纯粹来给你报个平安！"));
                }
                else if (hasGoods)
                {
                    string[] gossipKeys = { RelicTextKeys.SamGossip1, RelicTextKeys.SamGossip2, RelicTextKeys.SamGossip3 };
                    string[] gossipFallbacks =
                    {
                        "老板，照常来报到啦！制作机和全套芯片都摆你柜台上了。\n对了，听说常来你这儿的那位大研究家当年在研究所熬夜写报告写到崩溃，把咖啡全泼在了档案上，差点连夜辞职呢哈哈！",
                        "嘿，老板，现货上门！制作机和全系列芯片都摆这儿了。\n悄悄跟你说个乐子，别看那位研究家平时戴着眼镜一本正经的，她以前其实超怕黑，一停电就抱着仪器不敢动。",
                        "例行来晃一圈～制作机和所有芯片都给你带齐了。\n话说我那位前同事最近心情是不是变好了？以前她整天板着脸，现在居然常来你这小店逛。"
                    };
                    int dayIdx = Math.Abs((StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0) % gossipKeys.Length);
                    tail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get(gossipKeys[dayIdx], gossipFallbacks[dayIdx]).Split('\n'));
                }
                else
                {
                    string[] idleKeys = { "sam_idle_gossip_1", "sam_idle_gossip_2", "sam_idle_gossip_3" };
                    string[] idleGossips =
                    {
                        "老板，看你货架上制作机和全套芯片都齐活了，我今天纯粹来串个门～\n对了，听说常来你这儿的那位大研究家当年在研究所熬夜写报告写到崩溃，把咖啡全泼在了档案上，差点连夜辞职呢哈哈！",
                        "嘿，老板，设备芯片你全都有了，我今天空手来跟你唠两句～\n悄悄跟你说个乐子，别看那位研究家平时戴着眼镜一本正经的，她以前其实超怕黑，一停电就抱着仪器不敢动。",
                        "例行来晃一圈～看你店里芯片都收全了，我就不重复摆货啦。\n话说我那位前同事最近心情是不是变好了？以前她整天板着脸，现在居然常来你这小店逛。"
                    };
                    int dayIdx = Math.Abs((StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0) % idleGossips.Length);
                    tail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get(idleKeys[dayIdx], idleGossips[dayIdx]).Split('\n'));
                }
                AttachSamPostDialogue(client, tail, name, () =>
                {
                    if (!RelicSaveData.GetBool(SamFreeNoteGivenKey, false))
                    {
                        RelicSaveData.SetBool(SamFreeNoteGivenKey, true);
                        RelicQuestState.GiveNoteToPlayer(
                            LocUtil.Get("note_normal_fab_title", "普通遗物制作技术笔记"),
                            LocUtil.Get("note_normal_fab_body", "山姆·高赠予的制作机笔记：已解锁全部 26 种遗物芯片（含 4 种顶级芯片）。"));
                    }
                    StockSamGoods();
                });
            }
            else if (route == SamRouteStatus.Betrayed)
            {
                client.dismissable = true;
                RelicDialogueHelper.EndWithLeave(
                    client.mainDialogue.SetText(name, LocUtil.Get(RelicTextKeys.SamBetrayedLine, "……（山姆·高已在拾荒场被警官带走。）")));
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
                new[] { LocUtil.Get("sam_trade_accept", "谢啦老板，货真价实，拿回去就能直接开工！") },
                new[] { LocUtil.Get("sam_trade_done", "今天就先到这儿，有新路子我再来找你。") });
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
                    LocUtil.Get("sam_stage0_revisit_1", "又见面啦，老板！上次说的「遗物制作机」和仿制芯片渠道，考虑得怎么样了？"),
                    LocUtil.Get("sam_stage0_revisit_2", "只要付一次解锁费，我就把制作机搬进你仓库，仿制芯片也全给你摆柜台上！"))
                : RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get(RelicTextKeys.SamStage0Line1, "老板，初次见面，我叫山姆·高！听说最近常有位戴着黑框眼镜、一脸严肃的“旧时代研究家”来你这儿收样本？"),
                    LocUtil.Get("sam_stage0_line2", "哈哈，别惊讶，我以前跟她可是同一个旧时代研究所的同事！不过她那人最死板了，看见我就像看见黑历史一样。"),
                    LocUtil.Get("sam_stage0_line3", "我手里留着当年实验室流出来的遗物制作机和仿制芯片。"),
                    LocUtil.Get("sam_stage0_line4", "只要付一次解锁费，我就把货源全给你摆上！"));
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
                    ? LocUtil.Get("sam_stage1_open_goods", "又见面啦，老板！今天我也带了批仿制芯片过来。")
                    : LocUtil.Get("sam_stage1_open_empty", "又见面啦，老板！看你上次把常规仿制芯片都收齐了，今天我主要来跟你透个信。"),
                LocUtil.Get("sam_stage1_line2", "跟你说个乐子，前几天我在街角差点撞见我那位前同事，她看见我扭头就走。"),
                LocUtil.Get("sam_stage1_line3", "说正经的，我最近在破解当年研究所封存的 4 种「顶级旧时代遗物」加密芯片——量子星图、失落王冠那种硬货。"),
                LocUtil.Get("sam_stage1_line4", "坏消息是，上层区稽查队最近顺着老研究所的芯片序列号在查人，风声要是再紧点，我可能得避一避。"));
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
                LocUtil.Get(RelicTextKeys.SamStage2Line1, "老板，出大事了……上层区稽查队已经顺着芯片序列号摸到这片街区了，我没法再在街面上露面。"),
                hasGoods
                    ? LocUtil.Get(RelicTextKeys.SamStage2Line2, "我先把今天带来的货摆柜台上给你，卖完这趟我就先去拾荒场避避风头！")
                    : LocUtil.Get("sam_stage2_line2_empty", "今天我也没带新货，专门过来给你打声招呼，我得先去拾荒场避避风头！"),
                LocUtil.Get("sam_stage2_line3", "要是待会儿或这几天有穿制服的警官上门打听我的下落，你可千万帮我兜着点，下回见！"));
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
                LocUtil.Format(RelicTextKeys.SamChoiceUnlockBtn, "解锁遗物制作机，{0} 信用点", unlockCost),
                LocUtil.Format(RelicTextKeys.SamChoiceUnlockPlayer, "花 {0} 信用点解锁「遗物制作机」与芯片渠道", unlockCost),
                unlockNode =>
                {
                    if (!RelicDialogueHelper.HasCash(unlockCost))
                    {
                        Dialogue noCashNode = unlockNode.NextDialogue().SetText(
                            name,
                            LocUtil.Format(RelicTextKeys.SamUnlockNoCash, "老板，解锁制作机需要 {0} 信用点，你手头现金还差了点。等凑够了下次再来找我吧！", unlockCost));
                        noCashNode.SetEndAction(delegate
                        {
                            DialogUIManager.Instance?.CurrentClientLeave(0f);
                        });
                        return;
                    }

                    RelicDialogueHelper.SpendCash(unlockCost);
                    RelicQuestState.UnlockFabricator();
                    if (!PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.FabricatorMachine))
                    {
                        RelicDialogueHelper.GiveDirectItemOrEmporium(RelicItemIds.FabricatorMachine);
                    }
                    RelicDialogueHelper.EndWithShop(
                        RelicDialogueHelper.ChainLines(
                            unlockNode.NextDialogue(),
                            name,
                            LocUtil.Get(RelicTextKeys.SamUnlockSuccess, "痛快！遗物制作机已经给你搬进仓库了，以后万一弄丢了，随时来我这儿都能再补买。"),
                            LocUtil.Get("sam_unlock_success_2", "仿制芯片我也一并给你摆柜台上了，慢慢挑！")),
                        client,
                        onEnterShop);
                });

            string skipText = LocUtil.Get(RelicTextKeys.SamChoiceSkip, "先不解锁");
            RelicDialogueHelper.AddBranch(tail, "postit", skipText, skipText, skipNode =>
            {
                Dialogue skipTail = RelicDialogueHelper.ChainLines(
                    skipNode.NextDialogue(),
                    name,
                    LocUtil.Get("sam_skip_reply_1", "行吧，买卖不成仁义在，先不急着上设备也没事。"),
                    LocUtil.Get(RelicTextKeys.SamSkipReply, "等什么时候想开仿制生产线了，下回再找我解锁呗！"));
                skipTail.SetEndAction(delegate
                {
                    DialogUIManager.Instance?.CurrentClientLeave(0f);
                });
            });
        }

        public static StoreClient CreateOfficerClient()
        {
            string name = LocUtil.Get(RelicTextKeys.NpcOfficerName, "上层区警官");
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
                LocUtil.Get("officer_greet_1", "例行盘查。我们正在追查一批流出的旧时代加密芯片。"),
                LocUtil.Get("officer_greet_2", "有个叫山姆·高的嫌疑人最近应该来过这附近。店主，你见过他吗？"));

            RelicDialogueHelper.AddBranch(
                officerTail,
                "$",
                LocUtil.Get(RelicTextKeys.OfficerChoiceSeenBtn, "见过，他往拾荒场那边去了"),
                LocUtil.Get(RelicTextKeys.OfficerChoiceSeenPlayer, "见过，他刚往拾荒场那边去了"),
                seenNode =>
                {
                    SamRouteState.SetStatus(SamRouteStatus.Betrayed);
                    RelicSaveData.SetInt(SamStoryStageKey, 4);
                    RelicDialogueHelper.GrantCash(500);
                    RelicDialogueHelper.EndWithLeave(
                        seenNode.NextDialogue().SetText(name, LocUtil.Get(RelicTextKeys.OfficerSeenReply, "干得好，配合执法。我们这就带队去拾荒场逮捕山姆·高！这 500 信用点线人赏金归你了。")));
                });

            RelicDialogueHelper.AddBranch(
                officerTail,
                null,
                LocUtil.Get(RelicTextKeys.OfficerChoiceUnseenBtn, "没见过，我这儿只做正经生意"),
                LocUtil.Get(RelicTextKeys.OfficerChoiceUnseenPlayer, "没见过，我这里只做正经古董生意"),
                unseenNode =>
                {
                    SamRouteState.SetStatus(SamRouteStatus.Protected);
                    RelicSaveData.SetInt(SamStoryStageKey, 4);
                    RelicDialogueHelper.EndWithLeave(
                        unseenNode.NextDialogue().SetText(name, LocUtil.Get(RelicTextKeys.OfficerUnseenReply, "……哼，最好是这样。要是让我们查出你包庇非法芯片贩子，后果自负。")));
                });

            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("sam_trade_accept", "谢啦老板，货真价实，拿回去就能直接开工！") },
                new[] { LocUtil.Get("sam_trade_done", "今天就先到这儿，有新路子我再来找你。") });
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

            PlayerStore.Instance.AddDirectSellingItemToTable(RelicItemIds.FabricatorMachine);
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
