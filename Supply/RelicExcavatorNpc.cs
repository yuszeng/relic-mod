using System;
using RelicArchive.Core;
using RelicArchive.Items;
using RelicArchive.Story;

namespace RelicArchive.Supply
{
    /// <summary>
    /// 每周三固定来访的「遗物挖掘师」NPC：
    /// 每次展示 3 件随机组合的封存冰块/土块，按挖掘师价格出售，玩家可自由选购任意数量。
    /// </summary>
    internal static class RelicExcavatorNpc
    {
        public const string ClientId = "relic_excavator";
        private const int StockCount = 3;

        public static void Init()
        {
            if (StoreClientListDict.storeClientDict != null &&
                !StoreClientListDict.storeClientDict.ContainsKey(ClientId))
            {
                StoreClientListDict.storeClientDict[ClientId] = CreateClient;
            }
        }

        public static void Shutdown()
        {
        }

        public static StoreClient CreateClient()
        {
            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            int stockCount = day >= 80
                ? UnityEngine.Random.Range(5, 9)
                : (day >= 50
                    ? UnityEngine.Random.Range(4, 7)
                    : (day >= 20 ? UnityEngine.Random.Range(2, 4) : UnityEngine.Random.Range(1, 3)));
            return CreateClient(stockCount);
        }

        private static StoreClient CreateClient(int stockCount)
        {
            string displayName = LocUtil.Get("npc_relic_excavator_name", "遗物挖掘师");
            string greeting = LocUtil.Get("npc_relic_excavator_greet_sign", "看到你橱窗里的遗物灯牌了，我正好刚从遗迹层撬出来点封存货。");
            string offer = LocUtil.Get("npc_relic_excavator_offer", "这东西封着不知道多少年了，切开兴许发财，兴许就一堆废料，你掂量着来。");

            StoreClient client = new StoreClient();
            client.identifier = ClientId;
            client.displayName = displayName;
            client.spriteName = SpriteDict.GetRandomScavSpriteName();
            client.clientFaction = "FACTION_LOWER_LEVEL";
            StoreClientFactionSetup.InitScav(client);
            client.clientIntent = StoreClient.ClientIntent.SELL;
            client.isOfferWholesale = false;
            client.isBargainAvailable = false;
            client.acceptRetailMarkup = false;
            client.tradeReputationMultiplier = 0.0;

            client.mainDialogue
                .SetText(displayName, greeting)
                .NextDialogue()
                .SetText(displayName, offer)
                .SetEndAction(delegate
                {
                    AddExcavatorStock(stockCount);
                    client.OnIntroduced();
                });

            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                displayName,
                new[] { LocUtil.Get("npc_relic_excavator_sold", "谢啦老板，祝你切出好东西！") },
                new[] { LocUtil.Get("npc_relic_excavator_done", "就这些了，我先回矿层那边转转，有新货再来找你。") });
            client.CompleteClientCreation(false);
            return client;
        }

        private static void AddExcavatorStock(int stockCount)
        {
            if (PlayerStore.Instance == null)
            {
                return;
            }

            for (int i = 0; i < stockCount; i++)
            {
                var grade = RelicLootPicker.PickGrade(SupplyChannel.Excavator);
                var category = RelicLootPicker.PickCategory();
                int price = RelicBalance.GetExcavatorPrice(grade);
                GameItem item = RelicLootPicker.SpawnSealedBlock(category, grade, price);
                if (item != null)
                {
                    PlayerStore.Instance.AddDirectSellingItemToTable(item);
                }
            }
        }
    }
}
