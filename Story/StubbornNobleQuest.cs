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
        private const int RevisitCooldownDays = 2;
        private const int DeferCooldownDays = 3;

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

            if (day < RelicSaveData.GetInt(NextVisitDayKey, 0))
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
                "要不是顺路，我才懒得踏进这种寒酸店铺。",
                LocUtil.Get(RelicTextKeys.NobleStage0Line2, "你这破店肯定也没什么拿得出手的好货。"),
                "少废话，把烟酒和梦尘拿出来，我勉强挑点凑合用。");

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
            client.clientBuyingTagList.Add(RelicItemIds.TypeRelic);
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
                    LocUtil.Get("noble_stage1_revisit_line1", "老板，上次我说的那件「古代特殊幻尘」有消息了吗？"),
                    LocUtil.Format("noble_stage1_revisit_ask", "弄到了我直接给你 {0} 信用点，别让我等太久啊！", DustReward))
                : RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    "咳……店主，我最近打听到一件独特遗物叫「古代特殊幻尘」，听说吸一口就能爽翻天！",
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
                    "……老实说，之前我不该怀疑你的能力，向你道个歉。",
                    "我这就回去试试这玩意儿！");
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
                RelicPortraitRegistry.Resolve(RelicPortraitRegistry.RolandGirl, SpriteDict.GetRandomUpperMaleSpriteName()),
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
                    "店主……是我啊！救救我……我已经饿了好几天了！",
                    "这到底是怎么回事？！我吸了那包古代特殊幻尘后，整个人居然变成了女生……",
                    "我爸妈根本不认得我，直接把我赶出家门了！",
                    "这身宽松的男装还是我逃出来时穿的……求你给口吃的吧……");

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
                        "我不能一直这样颓废下去，我去拾荒场找点活干……");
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
                RelicPortraitRegistry.Resolve(RelicPortraitRegistry.RolandScav, SpriteDict.GetRandomScavFemaleSpriteName()),
                "FACTION_LOWER_LEVEL",
                isUpper: false,
                StoreClient.ClientIntent.SELL,
                budget: 0);

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("noble_stage3_line1", "店主，我在拾荒场捡了套衣服先穿着……真没想到自己这辈子还会有穿女装的一天。"),
                LocUtil.Get("noble_stage3_line2", "日子太难了，拾荒场那帮拾荒者整天都用色眯眯的眼光盯着我看，让人浑身难受……"),
                "昨晚还差点被一个拾荒者侮辱，我拼命推开他的时候，他的头重重撞到了石头上，不知道现在是生是死……",
                LocUtil.Get("noble_stage3_line3", "不过我不能坐以待毙，还是得努力生活！"),
                "我在拾荒场试着养殖老鼠，今天带了几份老鼠肉过来卖给你，你挑挑看吧。");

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
                RelicPortraitRegistry.Resolve(RelicPortraitRegistry.RolandScav, SpriteDict.GetRandomScavFemaleSpriteName()),
                "FACTION_LOWER_LEVEL",
                isUpper: false,
                StoreClient.ClientIntent.BUY,
                budget: 50);

            Dialogue stage4Tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                "店主，这日子实在太难熬了……拾荒场的老鼠突然染病全死光了，这副破身体还哪哪都不方便。",
                "我真不想做女生了，我想回到原来的生活……店主，我该怎么办才好？");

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
                RelicPortraitRegistry.Resolve(RelicPortraitRegistry.RolandCourtesan, SpriteDict.GetRandomUpperFemaleSpriteName()),
                "FACTION_UPPER_LEVEL",
                isUpper: true,
                StoreClient.ClientIntent.BUY,
                budget: 1500);
            client.clientBuyingTagList.Add("SUBSTANCE");
            client.clientBuyingTagList.Add("WINE");

            if (storyIdx == 0)
            {
                Dialogue preEcstasy = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("noble_stage5_intro1", "嗨，店主～好久不见。那天之后，我认识了一个中层区的人，他把我睡了……"),
                    "那感觉和吸梦尘有的比啊，做女生太爽了，男生这辈子都体验不到的感觉，我不想变回去了！",
                    LocUtil.Get("noble_stage5_intro2", "我现在在中层区做妓女，偶尔还会去上层区的高档场所，万一遇到哪个上层区的人看上我了，我就回到上层区了。"),
                    "现在的日子好爽，腿张开钱就来了，比养老鼠来钱快多了！");

                preEcstasy.SetEndAction(delegate
                {
                    RelicPortraitRegistry.SwitchLiveClientSprite(client, RelicPortraitRegistry.RolandCourtesanEcstasy);
                });

                Dialogue afterEcstasy = preEcstasy
                    .NextDialogue()
                    .SetText(name, LocUtil.Get("noble_stage5_intro3", "（她揉着胸，露出一副高潮脸）这东西还是挺有用的，上层区的人看到都走不动道了～"))
                    .NextDialogue()
                    .SetText(name, "对了店主，你以前帮过我那么多……要不要也和我来一发？先把上好的烟酒和梦尘拿出来吧！");

                afterEcstasy.SetEndAction(delegate
                {
                    RelicPortraitRegistry.SwitchLiveClientSprite(client, RelicPortraitRegistry.RolandCourtesan);
                    RelicSaveData.SetInt(StoryIdxKey, 1);
                    client.dismissable = true;
                    client.OnIntroduced();
                });
            }
            else if (storyIdx <= 5)
            {
                string[][] storyLines =
                {
                    new[] { "" },
                    new[]
                    {
                        "跟你说个乐子～前几天我还去挑逗了我以前的好友，故意露出胸部给他看！",
                        "他对着我穿着丝袜的腿爱不释手，甚至还跪下来舔我的脚呢～",
                        "把上层区的人踩在脚下的感觉真不错呢，谁让他们当初把自己赶出来了！来，给我拿点烟酒提提神。"
                    },
                    new[]
                    {
                        "昨晚在上层区顶层酒会，有个以前还嘲笑过我的老熟人盯着我看了半小时都没认出来，临走还塞了我一大笔小费呢。",
                        "给我拿点烟酒和梦尘吧～"
                    },
                    new[]
                    {
                        "最近几个上层区富商为了包我的场子差点在走廊打起来，看来这副身体比我当年做生意还管用。",
                        "老规矩，烟酒和梦尘都摆出来吧。"
                    },
                    new[]
                    {
                        "前几天在会所门口远远撞见我爸妈了，他们压根没认出这个挽着贵宾的女人就是我……算了，各自安好吧。",
                        "店主，今天有好酒吗？"
                    },
                    new[]
                    {
                        "刚陪完一位出手阔绰的包厢贵客，他夸我这副身子比上层区所有名媛都销魂，顺手又赏了我一把信用点。",
                        "店主，挑几瓶好酒给我带走～"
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
                RelicPortraitRegistry.Resolve(RelicPortraitRegistry.RolandTycoon, SpriteDict.GetRandomLowerLevelSpriteName()),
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
                    LocUtil.Get("noble_stage6_intro1", "店主，我来报恩了！多亏当初你鼓励我继续奋斗，后来我遇到了一位恩人——他夸我养的老鼠又大又多肉，直接收购了一大批肉类！"),
                    "我靠那笔钱白手起家，把事业一步步做大，现在已经是下层区最大的肉类经销商了！",
                    LocUtil.Get("noble_stage6_intro2", "不过老实说，我还是没找到变回男生的方法，但我不会放弃的——拜托店主，如果以后有幸再遇到「古代特殊幻尘」的消息，一定帮我留一下。"),
                    LocUtil.Get("noble_stage6_intro3", "话说回来……平时谈生意的时候，对面那帮家伙都用色眯眯的眼神盯着我看，虽然说让人很不舒服，但是他们和我交易都很爽快，估计是被我的美色迷倒了！"),
                    "不过做女生还是有好处的，我自己夜里也悄咪咪地偷偷自慰，体验着做女生的快感……那感觉太爽了，店主你要不要也试试啊？",
                    "你改天如果有机会变成女生的话一定要试试，太爽了！我现在连梦尘都不想要了，彻底沉迷这个感觉了～",
                    LocUtil.Get("noble_stage6_intro4", "对了店主，你以前帮过我那么大忙，给你一次也不是不行哦～想给你揉揉胸部，或者想睡我一次也是没问题的哦！"),
                    "正事要紧：以后我每次过来都会给你带来一批我的大肉，全部按 8 折卖给你，今天这批先摆柜台上了！");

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

            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { "谢啦店主，这些肉品质绝对扎实！" },
                new[] { "这批货就先放这儿啦，有需要随时跟我说。" });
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
            string[] ratIds = { "small_raw_meat", "meat_scrap", "small_raw_meat", "meat_scrap" };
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
                    meat.unitValue = Math.Max(1L, meat.unitValue * 80L / 100L);
                    PlayerStore.Instance.AddDirectSellingItemToTable(meat, isOwend: false);
                }
            }
        }
    }
}
