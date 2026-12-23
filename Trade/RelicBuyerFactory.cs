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
            string greet = LocUtil.Get(RelicTextKeys.BuyerNormalGreet, "听说店里有旧时代小玩意儿？拿出来让我挑挑看。");

            return BuildSimpleRelicBuyer(
                NormalBuyerId,
                name,
                greet,
                "FACTION_LOWER_LEVEL",
                isUpper: false,
                budget: RelicBalance.NormalBuyerBudget,
                hasAppraiser: false,
                item => RelicStateHelper.IsRelic(item));
        }

        public static StoreClient CreateUpperBuyer()
        {
            bool hasAppraiser = UnityEngine.Random.Range(0, 100) < 25;
            string name = LocUtil.Get(RelicTextKeys.NpcBuyerUpperName, "上层区雅客");
            string greet = hasAppraiser
                ? LocUtil.Get("npc_relic_buyer_upper_greet_appraiser", "我对旧时代遗物很有兴趣。今天随身带了鉴定机，可别拿仿制品糊弄我。")
                : LocUtil.Get("npc_relic_buyer_upper_greet", "我对旧时代遗物很有兴趣，看看你店里今天有什么好藏品。");

            int budget = RelicBalance.ResearcherBudget > 800 ? RelicBalance.ResearcherBudget : 1500;
            return BuildSimpleRelicBuyer(
                UpperBuyerId,
                name,
                greet,
                "FACTION_UPPER_LEVEL",
                isUpper: true,
                budget: budget,
                hasAppraiser: hasAppraiser,
                item => RelicStateHelper.IsRelic(item));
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
            client.clientBuyingTagList.Add(RelicItemIds.TypeRelic);
            client.willAcceptItem = preference;
            RelicAppraisalService.SetAppraiserDevice(client, hasAppraiser);
            return client;
        }

        private static StoreClient BuildSimpleRelicBuyer(
            string id,
            string displayName,
            string greeting,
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

            client.mainDialogue
                .SetText(displayName, greeting)
                .SetEndAction(delegate
                {
                    client.OnIntroduced();
                });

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
