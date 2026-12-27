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
                name = LocUtil.Get("npc_relic_informant_name", "导师");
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
                LocUtil.Get("informant_news_1", "刚收到一条地下黑市都在传的大新闻，顺路过来给你透个底！"),
                LocUtil.Get("informant_news_2", "勘探队最近在地下深处同时发现了两处大型旧时代遗迹——封存着高科技造物的「寒星遗迹」，还有埋藏着古老王朝秘宝的「地脉遗迹」。"),
                LocUtil.Get("informant_news_3", "消息已经传开了，往后拾荒客和遗物挖掘师都会频繁带回大量封存冰块和封存土块，店里少不了这门生意。"),
                LocUtil.Get("informant_news_4", "要是想把里面的遗物完好开出来，回头找熟门熟路的门路——或者去博士那边打听打听，弄一台「遗物切开机」，把冰块或土块放进去就能完整取出来了。"));

            RelicDialogueHelper.EndWithLeave(tail);
            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }
    }
}
