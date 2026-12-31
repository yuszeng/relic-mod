using System;
using RelicArchive.Core;
using RelicArchive.Items;
using RelicArchive.Story;

namespace RelicArchive.Supply
{
    /// <summary>
    /// 放置「封块霓虹灯牌」吸引的「遗物挖掘师」NPC：
    /// 每次展示随机组合的封存冰块/土块，数量随天数温和成长（1-2 → 2-3 → 2-4 → 3-4 块），
    /// 数量与阶数概率均严格低于 8842 勘探队（普通 4-5 / 深渊 6-8 / 重装 7-9 块）。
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
                ? UnityEngine.Random.Range(3, 5)
                : (day >= 50
                    ? UnityEngine.Random.Range(2, 5)
                    : (day >= 20 ? UnityEngine.Random.Range(2, 4) : UnityEngine.Random.Range(1, 3)));
            return CreateClient(stockCount);
        }

        private static StoreClient CreateClient(int stockCount)
        {
            string displayName = LocUtil.Get("npc_relic_excavator_name");
            string greeting = LocUtil.Get("npc_relic_excavator_greet_sign");
            string offer = LocUtil.Get("npc_relic_excavator_offer");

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
                new[] { LocUtil.Get("npc_relic_excavator_sold") },
                new[] { LocUtil.Get("npc_relic_excavator_done") });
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
