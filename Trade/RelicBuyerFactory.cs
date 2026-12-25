using System;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;
using RelicArchive.Story;

namespace RelicArchive.Trade
{
    /// <summary>
    /// 遗物买家 NPC 工厂与通用壳体构造器：
    /// - 普通遗物买家（低档遗物，预算 300，无鉴定机）
    /// - 上层区顾客（中档遗物，预算 800，25% 概率携带鉴定机）
    /// - 上层区收藏家与旧时代研究家已拆分至 CollectorStory / ResearcherStory
    /// </summary>
    internal static class RelicBuyerFactory
    {
        public const string NormalBuyerId = "relic_buyer_normal";
        public const string UpperBuyerId = "relic_buyer_upper";
        public const string CollectorBuyerId = "relic_collector";
        public const string ResearcherBuyerId = "relic_researcher";

        public static void RegisterClients()
        {
            if (StoreClientListDict.storeClientDict == null)
            {
                return;
            }

            StoreClientListDict.storeClientDict[NormalBuyerId] = CreateNormalBuyer;
            StoreClientListDict.storeClientDict[UpperBuyerId] = CreateUpperBuyer;
            StoreClientListDict.storeClientDict[CollectorBuyerId] = CollectorStory.CreateCollectorBuyer;
            StoreClientListDict.storeClientDict[ResearcherBuyerId] = ResearcherStory.CreateResearcherBuyer;
        }

        public static StoreClient CreateNormalBuyer()
        {
            string name = LocUtil.Get(RelicTextKeys.NpcBuyerNormalName, "古玩散客");
            string greet = LocUtil.Get(RelicTextKeys.BuyerNormalGreet, "听说你这儿最近总能淘到旧时代的小玩意儿？");
            string greet2 = LocUtil.Get("buyer_normal_greet_2", "我也不太懂行，就是图个新鲜，拿出来让我瞅瞅呗。");

            StoreClient client = BuildSimpleRelicBuyer(
                NormalBuyerId,
                name,
                greet,
                greet2,
                "FACTION_LOWER_LEVEL",
                isUpper: false,
                budget: RelicBalance.NormalBuyerBudget,
                hasAppraiser: false,
                item => RelicStateHelper.IsRelic(item));

            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("buyer_normal_sold", "哈哈，这小玩意儿挺有意思，回去摆桌上正合适！") },
                new[] { LocUtil.Get("buyer_normal_done", "行，那我先走啦，回头有新鲜玩意儿再来逛。") },
                LocUtil.Get("buyer_normal_wrong", "哎呀，这个我不太感兴趣，我想看的是旧时代遗物。"));
            return client;
        }

        public static StoreClient CreateUpperBuyer()
        {
            bool hasAppraiser = UnityEngine.Random.Range(0, 100) < 25;
            string name = LocUtil.Get(RelicTextKeys.NpcBuyerUpperName, "上层区雅客");
            string greet = LocUtil.Get("npc_relic_buyer_upper_greet", "听说这间小店偶尔会流出不错的旧时代藏品，我顺路过来看看。");
            string greet2 = hasAppraiser
                ? LocUtil.Get("npc_relic_buyer_upper_greet_appraiser", "我随身带着鉴定仪，成色没问题的话价格好说。")
                : LocUtil.Get("npc_relic_buyer_upper_greet_plain", "只要品相合眼缘，价格不是问题。");

            int budget = RelicBalance.ResearcherBudget > 800 ? RelicBalance.ResearcherBudget : 1500;
            StoreClient client = BuildSimpleRelicBuyer(
                UpperBuyerId,
                name,
                greet,
                greet2,
                "FACTION_UPPER_LEVEL",
                isUpper: true,
                budget: budget,
                hasAppraiser: hasAppraiser,
                item => RelicStateHelper.IsRelic(item));

            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { LocUtil.Get("buyer_upper_sold", "不错，这件的工艺和年代感都很合我心意。") },
                new[] { LocUtil.Get("buyer_upper_done", "今天就先挑到这儿，下次有好货我再过来。") },
                LocUtil.Get("buyer_upper_wrong", "抱歉，我对这件没什么兴趣，我想看的是旧时代遗物。"));
            return client;
        }

        public static StoreClient CreateCollectorBuyer() => CollectorStory.CreateCollectorBuyer();

        public static StoreClient CreateResearcherBuyer() => ResearcherStory.CreateResearcherBuyer();

        internal static StoreClient CreateRelicBuyerShell(
            string id,
            string displayName,
            string faction,
            bool isUpper,
            int budget,
            bool hasAppraiser,
            Func<GameItem, bool> preference,
            bool acceptRetailMarkup = true,
            string spriteOverride = null)
        {
            StoreClient client = new StoreClient();
            client.identifier = id;
            client.displayName = displayName;
            client.spriteName = !string.IsNullOrEmpty(spriteOverride)
                ? spriteOverride
                : (isUpper ? SpriteDict.GetRandomUpperSpriteName() : SpriteDict.GetRandomLowerLevelSpriteName());
            client.clientFaction = faction;
            if (isUpper)
            {
                StoreClientFactionSetup.InitUpperLevelCitizen(client);
            }
            else
            {
                StoreClientFactionSetup.InitLowerLevelCitizen(client);
            }

            client.clientIntent = StoreClient.ClientIntent.BUY;
            client.acceptRetailMarkup = acceptRetailMarkup;
            client.SetBudget(budget);
            client.clientBuyingTagList.Clear();
            if (preference == null)
            {
                client.clientBuyingTagList.Add(RelicItemIds.TypeRelic);
            }
            client.willAcceptItem = preference;
            RelicAppraisalService.SetAppraiserDevice(client, hasAppraiser);
            return client;
        }

        private static StoreClient BuildSimpleRelicBuyer(
            string id,
            string displayName,
            string greeting,
            string greeting2,
            string faction,
            bool isUpper,
            int budget,
            bool hasAppraiser,
            Func<GameItem, bool> preference)
        {
            StoreClient client = CreateRelicBuyerShell(
                id,
                displayName,
                faction,
                isUpper,
                budget,
                hasAppraiser,
                preference);

            Dialogue tail = RelicDialogueHelper.ChainLines(client.mainDialogue, displayName, greeting, greeting2);
            RelicDialogueHelper.EndWithShop(tail, client);

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static bool MatchesTier(GameItem item, RelicTier tier)
        {
            if (!RelicStateHelper.IsRelic(item))
            {
                return false;
            }
            return item.ReadTagInt(RelicItemIds.TagTier) == (int)tier;
        }
    }
}
