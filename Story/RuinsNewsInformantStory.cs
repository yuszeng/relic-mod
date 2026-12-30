using RelicArchive.Core;

namespace RelicArchive.Story
{
    /// <summary>
    /// 模组启用后每个存档仅来访一次的情报贩子：
    /// 向玩家播报发现「寒星遗迹」与「地脉遗迹」的新闻，提示后续将有大量遗迹块出土并可使用切开机开启。
    /// </summary>
    internal static class RuinsNewsInformantStory
    {
        public const string ClientId = "relic_news_informant";
        private const string SeenFlagKey = "ruins_news_informant_seen";

        public static void RegisterClientFactory()
        {
            if (StoreClientListDict.storeClientDict != null)
            {
                StoreClientListDict.storeClientDict[ClientId] = CreateClient;
            }
        }

        public static void TrySpawnVisitor(StoreClientManager manager)
        {
            if (manager == null || RelicSaveData.GetBool(SeenFlagKey, false))
            {
                return;
            }

            RelicSaveData.SetBool(SeenFlagKey, true);
            manager.TryAddClient(CreateClient(), noDuplicate: true);
        }

        public static StoreClient CreateClient()
        {
            string name = LocHelper.GetLocalizedClientName("name_the_mentor");
            if (string.IsNullOrEmpty(name))
            {
                name = LocUtil.Get("npc_relic_informant_name");
            }
            StoreClient client = new StoreClient();
            client.identifier = ClientId;
            client.displayName = name;
            client.spriteName = "mentor";
            client.clientFaction = "FACTION_LOWER_LEVEL";
            StoreClientFactionSetup.InitLowerLevelCitizen(client);
            client.dismissable = false;
            client.clientIntent = StoreClient.ClientIntent.DIALOGUE;

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("informant_news_1"),
                LocUtil.Get("informant_news_2"),
                LocUtil.Get("informant_news_3"),
                LocUtil.Get("informant_news_4"));

            RelicDialogueHelper.EndWithLeave(tail);
            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }
    }
}
