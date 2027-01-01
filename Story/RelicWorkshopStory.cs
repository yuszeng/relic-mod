using RelicArchive.Core;
using RelicArchive.Items;

namespace RelicArchive.Story
{
    /// <summary>
    /// 玛琪（Maki）一次性白天拜访事件：
    /// 当玩家拥有王尔德处的「遗物切开机」后触发（新老存档通用），
    /// 对话结束后永久解锁夜间地图上的「遗物工坊」。
    /// </summary>
    internal static class RelicWorkshopStory
    {
        public const string ClientId = "relic_workshop_maki";
        private const string UnlockedFlagKey = "workshop_unlocked";
        private const string IntroSeenFlagKey = "workshop_maki_intro_seen";

        public static bool IsWorkshopUnlocked()
        {
            return RelicSaveData.GetBool(UnlockedFlagKey, false);
        }

        public static void UnlockWorkshop()
        {
            RelicSaveData.SetBool(UnlockedFlagKey, true);
            RelicSaveData.SetBool(IntroSeenFlagKey, true);
        }

        public static void RegisterClientFactory()
        {
            if (StoreClientListDict.storeClientDict != null)
            {
                StoreClientListDict.storeClientDict[ClientId] = CreateClient;
            }
        }

        public static void TrySpawnVisitor(StoreClientManager manager)
        {
            if (manager == null || PlayerStore.Instance == null)
            {
                return;
            }
            if (IsWorkshopUnlocked() || RelicSaveData.GetBool(IntroSeenFlagKey, false))
            {
                return;
            }
            if (!PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.CutterMachine))
            {
                return;
            }

            RelicSaveData.SetBool(IntroSeenFlagKey, true);
            manager.TryAddClient(CreateClient(), noDuplicate: true);
        }

        public static StoreClient CreateClient()
        {
            string name = LocUtil.Get("npc_relic_workshop_maki_name", "玛琪");
            StoreClient client = new StoreClient();
            client.identifier = ClientId;
            client.displayName = name;
            client.spriteName = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.WorkshopMaki, "femaleSci_0");
            client.clientFaction = "FACTION_LOWER_LEVEL";
            StoreClientFactionSetup.InitLowerLevelCitizen(client);
            client.dismissable = false;
            client.clientIntent = StoreClient.ClientIntent.DIALOGUE;

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("maki_intro_1"),
                LocUtil.Get("maki_intro_2"),
                LocUtil.Get("maki_intro_3"),
                LocUtil.Get("maki_intro_4"));

            tail.SetEndAction(delegate
            {
                UnlockWorkshop();
                RelicArchive.Supply.RelicWorkshopLocation.EnsureMondayEventActive();
                ReputationUIManager.Instance?.Notify(LocUtil.Get("workshop_unlocked_notify", "已解锁夜间地点：遗物工坊（周一至周四晚开放）"));
                DialogUIManager.Instance?.CurrentClientLeave();
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }
    }
}
