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
                .SetName(LocUtil.Get($"item_{RelicItemIds.AncientDreamDust}_name", "古代特殊幻尘"));

            ModContext.ApplySpriteWithFallback(item, RelicItemIds.AncientDreamDust, "Items/items_amenities", "perfume1", 1, 1);
            item.SetShape(new GridShapeBuilder(1, 1).SetDataFill(1, 1, 1));
            item.shortDescription = LocUtil.Get(
                $"item_{RelicItemIds.AncientDreamDust}_desc",
                "封存自旧时代秘境的奇异结晶粉末，传说吸一口便会飘飘欲仙，似乎还蕴含未知的生物异变成分。");
            item.flavorText = LocUtil.Get(
                $"item_{RelicItemIds.AncientDreamDust}_flavor",
                "上城区地下黑市都在私下打听的传说级古代幻尘。");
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
            string name = LocUtil.Get("npc_stubborn_male_name", "罗兰");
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
                LocUtil.Get(RelicTextKeys.NobleStage0Line1, "啧，下层区这地方真是又破又小，连空气里都是一股穷酸味。"),
                LocUtil.Get("noble_stage0_line1b", "要不是顺路，我才懒得踏进这种寒酸店铺。"),
                LocUtil.Get(RelicTextKeys.NobleStage0Line2, "你这破店肯定也没什么拿得出手的好货。"),
                LocUtil.Get("noble_stage0_line2b", "少废话，把烟酒和梦尘拿出来，我勉强挑点凑合用。"));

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
            string name = LocUtil.Get("npc_stubborn_male_name", "罗兰");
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
                    LocUtil.Get("noble_stage1_revisit_line1", "老板，你这儿还有什么好的烟酒吗？先拿出来让我挑挑——对了，上次说的「古代特殊幻尘」有消息了吗？"),
                    LocUtil.Format("noble_stage1_revisit_ask", "弄到了我直接给你 {0} 信用点，别让我等太久啊！", DustReward))
                : RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("noble_stage1_open", "老板，你这儿还有什么好的烟酒吗？上次挑的那批挺顺口，今天再给我拿点好货。"),
                    LocUtil.Get("noble_stage1_open_2", "咳……顺便一提，我最近还打听到一件独特遗物叫「古代特殊幻尘」，听说吸一口就能爽翻天！"),
                    LocUtil.Format("noble_stage1_ask", "你帮我留意收购一份，成了我直接给你 {0} 信用点丰厚报酬！", DustReward));

            string submitText = LocUtil.Get(RelicTextKeys.NobleStage1ChoiceSubmit, "我这里有你要的「古代特殊幻尘」");
            RelicDialogueHelper.AddBranch(stage1Tail, "$", submitText, submitText, submitNode =>
            {
                GameItem dust = RelicDialogueHelper.FindEmporiumItem(item => item.identifier == RelicItemIds.AncientDreamDust);
                if (dust == null)
                {
                    SetVisitCooldown(DeferCooldownDays);
                    RelicDialogueHelper.EndWithShop(
                        submitNode.NextDialogue().SetText(name, LocUtil.Get(RelicTextKeys.NobleStage1Missing, "你这儿还没有「古代特殊幻尘」啊……行吧，我先随便挑点别的。")),
                        client);
                    return;
                }

                dust.Destroy();
                RelicDialogueHelper.GrantCash(DustReward);
                SetStage(2);

                Dialogue successTail = RelicDialogueHelper.ChainLines(
                    submitNode.NextDialogue(),
                    name,
                    LocUtil.Format(RelicTextKeys.NobleStage1Success, "好家伙，居然真让你弄到了！这是 {0} 信用点，谢谢你，店主！", DustReward),
                    LocUtil.Get("noble_stage1_success_2", "……老实说，之前我不该怀疑你的能力，向你道个歉。"),
                    LocUtil.Get("noble_stage1_success_3", "我这就回去试试这玩意儿！"));
                RelicDialogueHelper.EndWithShop(successTail, client);
            });

            RelicDialogueHelper.AddBranch(
                stage1Tail,
                null,
                LocUtil.Get(RelicTextKeys.NobleStage1WaitBtn, "还没找到，再等等"),
                LocUtil.Get(RelicTextKeys.NobleStage1ChoiceWait, "还没收到，先看看店里的货"),
                waitNode =>
                {
                    SetVisitCooldown(DeferCooldownDays);
                    RelicDialogueHelper.EndWithShop(
                        waitNode.NextDialogue().SetText(name, LocUtil.Get("noble_stage1_wait_reply", "行吧，那我先看看你柜台上别的货。")),
                        client);
                });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildStage2TransformedGirl()
        {
            string name = LocUtil.Get("npc_stubborn_girl_name", "罗兰？");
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
                    LocUtil.Get("noble_stage2_revisit_line1", "店主……还是我……我已经快饿晕了，你店里现在有能填饱肚子的食物了吗？"))
                : RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("noble_stage2_first_1", "店主……是我啊！救救我……我已经饿了好几天了！"),
                    LocUtil.Get("noble_stage2_first_2", "这到底是怎么回事？！我吸了那包古代特殊幻尘后，整个人居然变成了女生……"),
                    LocUtil.Get("noble_stage2_first_3", "我爸妈根本不认得我，直接把我赶出家门了！"),
                    LocUtil.Get("noble_stage2_first_4", "这身宽松的男装还是我逃出来时穿的……求你给口吃的吧……"));

            RelicDialogueHelper.AddBranch(
                stage2Tail,
                "water_ration",
                LocUtil.Get(RelicTextKeys.NobleStage2ChoiceFoodBtn, "赠与食物"),
                LocUtil.Get(RelicTextKeys.NobleStage2ChoiceFood, "赠与一份食物"),
                giveFoodNode =>
                {
                    GameItem food = RelicDialogueHelper.FindEmporiumItem(item => item.IsGameItemType("FOOD"));
                    if (food == null)
                    {
                        SetVisitCooldown(DeferCooldownDays);
                        RelicDialogueHelper.EndWithShop(
                            giveFoodNode.NextDialogue().SetText(name, LocUtil.Get(RelicTextKeys.NobleStage2NoFood, "你店里好像也没有吃的……我先在附近再找找看。")),
                            client);
                        return;
                    }

                    food.Destroy();
                    SetStage(3);
                    Dialogue foodOkTail = RelicDialogueHelper.ChainLines(
                        giveFoodNode.NextDialogue(),
                        name,
                        LocUtil.Get(RelicTextKeys.NobleStage2FoodSuccess, "呜……谢谢你，店主！这口吃的救了我一命。"),
                        LocUtil.Get("noble_stage2_food_success_2", "我不能一直这样颓废下去，我去拾荒场找点活干……"));
                    RelicDialogueHelper.EndWithShop(foodOkTail, client);
                });

            RelicDialogueHelper.AddBranch(
                stage2Tail,
                null,
                LocUtil.Get(RelicTextKeys.NobleStage2PassBtn, "爱莫能助"),
                LocUtil.Get(RelicTextKeys.NobleStage2ChoicePass, "店里暂时腾不出食物"),
                passNode =>
                {
                    SetStage(3);
                    SetVisitCooldown(DeferCooldownDays);
                    RelicDialogueHelper.EndWithShop(
                        passNode.NextDialogue().SetText(name, LocUtil.Get(RelicTextKeys.NobleStage2PassReply, "……好吧，不强求你了。我先去拾荒场碰碰运气，自己找点吃的吧。")),
                        client);
                });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildStage3RatFarmer()
        {
            string name = LocUtil.Get("npc_stubborn_scav_name", "罗兰");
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
                LocUtil.Get("noble_stage3_line1", "店主，我在拾荒场捡了套衣服先穿着……真没想到自己这辈子还会有穿女装的一天。"),
                LocUtil.Get("noble_stage3_line2", "日子太难了，拾荒场那帮家伙整天不怀好意地盯着我看，让人浑身难受……"),
                LocUtil.Get("noble_stage3_line2b", "昨晚还差点被一个醉醺醺的拾荒者拦路纠缠，我拼命推开他才脱身，真是吓出一身冷汗……"),
                LocUtil.Get("noble_stage3_line3", "不过我不能坐以待毙，还是得努力生活！"),
                LocUtil.Get("noble_stage3_line3b", "我在拾荒场试着养殖老鼠，今天带了几份老鼠肉过来卖给你，你挑挑看吧。"));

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
            string name = LocUtil.Get("npc_stubborn_scav_name", "罗兰");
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
                LocUtil.Get("noble_stage4_line1", "店主，这日子实在太难熬了……拾荒场的老鼠突然染病全死光了，这副破身体还哪哪都不方便。"),
                LocUtil.Get("noble_stage4_line2", "我真不想做女生了，我想回到原来的生活……店主，我该怎么办才好？"));

            string opt1Text = LocUtil.Get(RelicTextKeys.NobleStage4ChoiceA, "换个职业试试吧");
            RelicDialogueHelper.AddBranch(stage4Tail, null, opt1Text, opt1Text, opt1 =>
            {
                SetStage(5);
                RelicSaveData.SetInt(StoryIdxKey, 0);
                RelicDialogueHelper.EndWithShop(
                    opt1.NextDialogue().SetText(name, LocUtil.Get(RelicTextKeys.NobleStage4ReplyA, "换个职业吗……也许你是对的。凭我现在的模样，说不定在上层区能找到一条新路子……谢谢你，店主。")),
                    client);
            });

            string opt2Text = LocUtil.Get(RelicTextKeys.NobleStage4ChoiceB, "继续奋斗下试试呢");
            RelicDialogueHelper.AddBranch(stage4Tail, null, opt2Text, opt2Text, opt2 =>
            {
                SetStage(6);
                RelicDialogueHelper.EndWithShop(
                    opt2.NextDialogue().SetText(name, LocUtil.Get(RelicTextKeys.NobleStage4ReplyB, "……你说得对，都熬到这一步了，不能半途而废！我回去重新学养殖和冷链渠道，总有一天能东山再起！")),
                    client);
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildStage5Courtesan()
        {
            string name = LocUtil.Get("npc_stubborn_courtesan_name", "罗兰");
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
                    LocUtil.Get("noble_stage5_intro1", "嗨，店主～好久不见。那天之后，我意外结识了一位中层区的沙龙老板，他带我见识了不少新门路。"),
                    LocUtil.Get("noble_stage5_intro1b", "说来好笑，真正适应了现在的模样之后，我反倒觉得比以前当少爷自在多了——至少眼下，我不想变回去了。"),
                    LocUtil.Get("noble_stage5_intro2", "我现在在中层区的高档沙龙做交际花，偶尔也会受邀去上层区的私人酒会，照这势头，早晚能风风光光地杀回上层区。"),
                    LocUtil.Get("noble_stage5_intro2b", "现在的日子可比在下层区养老鼠体面多了，端端酒杯、聊聊天，信用点就自己往口袋里飞。"),
                    LocUtil.Get("noble_stage5_intro3", "（她得意地轻笑一声，拨了拨头发）看来这副皮囊确实挺管用的，上层区那些眼高于顶的家伙见了都挪不开眼呢～"),
                    LocUtil.Get("noble_stage5_intro3b", "对了店主，以前落魄时多亏你照应……老规矩，先把你店里上好的烟酒和梦尘拿出来吧！"));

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
                        LocUtil.Get("noble_stage5_story1_1", "跟你说个乐子～前几天我在酒会上撞见以前一个老熟人，故意凑过去跟他搭话。"),
                        LocUtil.Get("noble_stage5_story1_2", "那家伙完全没认出我，被我几句话哄得团团转，临走还抢着替我结了整桌的账单呢～"),
                        LocUtil.Get("noble_stage5_story1_3", "看着从前趾高气扬的上层区少爷们围着自己转，这感觉可真解气！来，给我拿点烟酒提提神。")
                    },
                    new[]
                    {
                        LocUtil.Get("noble_stage5_story2_1", "昨晚在上层区顶层酒会，有个以前还嘲笑过我的老熟人盯着我看了半小时都没认出来，临走还塞了我一大笔小费呢。"),
                        LocUtil.Get("noble_stage5_story2_2", "给我拿点烟酒和梦尘吧～")
                    },
                    new[]
                    {
                        LocUtil.Get("noble_stage5_story3_1", "最近几个上层区富商为了请我赴宴差点在走廊吵起来，看来如今这张脸面，比我当年谈生意还管用。"),
                        LocUtil.Get("noble_stage5_story3_2", "老规矩，烟酒和梦尘都摆出来吧。")
                    },
                    new[]
                    {
                        LocUtil.Get("noble_stage5_story4_1", "前几天在会所门口远远撞见我爸妈了，他们压根没认出这个挽着贵宾的人就是我……算了，各自安好吧。"),
                        LocUtil.Get("noble_stage5_story4_2", "店主，今天有好酒吗？")
                    },
                    new[]
                    {
                        LocUtil.Get("noble_stage5_story5_1", "刚陪完一位出手阔绰的包厢贵客，他夸我谈吐举止比上层区所有名媛都迷人，顺手又赏了我一把信用点。"),
                        LocUtil.Get("noble_stage5_story5_2", "店主，挑几瓶好酒给我带走～")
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
                    client.mainDialogue.SetText(name, LocUtil.Get("noble_stage5_repeat", "老规矩，店主，给我挑点上好的烟酒和梦尘，今晚还有几位上层区熟客要应付呢。")),
                    client);
            }

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient BuildStage6MeatDistributor()
        {
            string name = LocUtil.Get("npc_stubborn_tycoon_name", "罗兰");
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
                    LocUtil.Get("noble_stage6_intro1", "店主，我来报恩了！多亏当初你鼓励我继续奋斗，后来我遇到了一位贵人——他夸我养的肉品质扎实，直接签下了长期大单！"),
                    LocUtil.Get("noble_stage6_intro1b", "我靠那笔启动资金白手起家，把养殖和冷链一步步做大，现在已经是下层区最大的肉类经销商了！"),
                    LocUtil.Get("noble_stage6_intro2", "不过老实说，我还是没找到变回原样的方法，但我不会放弃的——拜托店主，如果以后有幸再遇到「古代特殊幻尘」的消息，一定帮我留一下。"),
                    LocUtil.Get("noble_stage6_intro3", "话说回来……现在谈生意时，对面那些大老板一个个都客气得不得了，砍价都不好意思开口，大概是这副模样自带亲和力吧，倒也算因祸得福！"),
                    LocUtil.Get("noble_stage6_intro3b", "连我自己都习惯了现在的节奏，每天忙着跑渠道、算账本，充实得很，现在连梦尘都戒掉了。"),
                    LocUtil.Get("noble_stage6_intro4", "对了店主，你以前帮过我那么大忙，这份情我一直记着！"),
                    LocUtil.Get("noble_stage6_intro4b", "正事要紧：以后我每次过来都会给你带来一批品质最好的大肉，全部按 8 折卖给你，今天这批先摆柜台上了！"));

                RelicDialogueHelper.EndWithShop(tail, client, () =>
                {
                    RelicSaveData.SetBool(TycoonIntroDoneKey, true);
                    StockDiscountedMeat();
                });
            }
            else
            {
                RelicDialogueHelper.EndWithShop(
                    client.mainDialogue.SetText(name, LocUtil.Get("noble_stage6_repeat", "店主，我又带了一批 8 折大肉来报恩啦，全摆你柜台上了，需要多少拿多少～")),
                    client,
                    StockDiscountedMeat);
            }

            client.buyPriceModifier = -20;
            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("noble_stage6_trade_accept", "谢啦店主，这些肉品质绝对扎实！") },
                new[] { LocUtil.Get("noble_stage6_trade_done", "这批货就先放这儿啦，有需要随时跟我说。") });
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
