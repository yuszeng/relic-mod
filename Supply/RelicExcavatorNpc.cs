using System;
using RelicArchive.Core;

namespace RelicArchive.Supply
{
    /// <summary>
    /// 每周三固定来访的「遗物挖掘师」NPC：
    /// 每次展示 3 件随机组合的封存冰块/土块，按挖掘师价格出售，玩家可自由选购任意数量。
    /// </summary>
    internal static class RelicExcavatorNpc
    {
        public const string ClientId = "relic_excavator";
        private const string LastVisitDayKey = "excavator_last_visit_day";
        private const int StockCount = 3;

        private static bool hooksInstalled;

        public static void Init()
        {
            if (StoreClientListDict.storeClientDict != null &&
                !StoreClientListDict.storeClientDict.ContainsKey(ClientId))
            {
                StoreClientListDict.storeClientDict[ClientId] = CreateClient;
            }

            if (hooksInstalled)
            {
                return;
            }

            ModHook.OnGenerateCustomerNormal += OnGenerateCustomers;
            hooksInstalled = true;
        }

        public static void Shutdown()
        {
            if (!hooksInstalled)
            {
                return;
            }

            ModHook.OnGenerateCustomerNormal -= OnGenerateCustomers;
            hooksInstalled = false;
        }

        private static void OnGenerateCustomers(StoreClientManager manager)
        {
            try
            {
                if (manager == null || StoreStation.Instance == null)
                {
                    return;
                }

                int day = StoreStation.Instance.dayCounter;
                // StoreCalendar.cs: dayCounter % 7 == 3 为周三
                if (day % 7 != 3)
                {
                    return;
                }

                if (RelicSaveData.GetInt(LastVisitDayKey, -1) == day)
                {
                    return;
                }

                RelicSaveData.SetInt(LastVisitDayKey, day);
                manager.TryAddClient(CreateClient(), noDuplicate: true);
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicExcavatorNpc OnGenerateCustomers failed: " + ex);
            }
        }

        public static StoreClient CreateClient()
        {
            string displayName = LocUtil.Get("npc_relic_excavator_name", "遗物挖掘师");
            string greeting = LocUtil.Get("npc_relic_excavator_greet", "周三准时开摊！刚从旧时代遗迹层撬出来几块好货，自己挑吧。");
            string offer = LocUtil.Get("npc_relic_excavator_offer", "不用全包，看上哪块拿哪块，价格公道。");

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
                    AddExcavatorStock();
                    client.OnIntroduced();
                });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static void AddExcavatorStock()
        {
            if (PlayerStore.Instance == null)
            {
                return;
            }

            for (int i = 0; i < StockCount; i++)
            {
                var grade = RelicLootPicker.PickGrade();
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
