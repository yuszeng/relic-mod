using System;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Items;
using RelicArchive.Story;

namespace RelicArchive.Supply
{
    /// <summary>
    /// 王尔德人脉「雇人挖矿」：
    /// 1. 在王尔德人脉面板购买「雇佣矿工渠道」（500）解锁矿工队电话号码 8842；
    /// 2. 拨打 8842 支付 100 雇佣矿工外出挖掘（冷却 2 天）；
    /// 3. 2 天后矿工配送员到店柜台出售 0~3 件随机封存冰块/土块（参考原版 GP 采矿部配送机制）。
    /// </summary>
    internal static class WildeMinerService
    {
        public const string MinerUnlockUpgradeId = "relic_unlock_miner";
        public const string MinerCourierId = "relic_miner_courier";
        public const long MinerPhoneNumber = 8842L;

        private const string CardSubtitle = "RelicMining";
        private const string MinerDialogKey = "relic_miner_crew_dialog";
        private const string MinerLocId = "relic_miner_crew_name";
        private const string MinerPendingKey = "miner_pending";
        private const int SettlementCycleDays = 1;

        private static bool networkRegistered;
        private static bool dialogRegistered;

        public static void Init(Harmony harmony)
        {
            if (harmony != null)
            {
                try
                {
                    var nameMethod = AccessTools.Method(typeof(LocHelper), nameof(LocHelper.GetLocalizedClientName), new[] { typeof(string) });
                    if (nameMethod != null)
                    {
                        harmony.Patch(nameMethod, prefix: new HarmonyMethod(typeof(WildeMinerService), nameof(ClientNamePrefix)));
                    }
                }
                catch (Exception ex)
                {
                    ModContext.Log?.Error("WildeMinerService ClientNamePrefix patch failed: " + ex);
                }
            }

            RegisterDialogAndCourierOnce();
        }

        public static void Shutdown()
        {
            networkRegistered = false;
        }

        private static bool ClientNamePrefix(string key, ref string __result)
        {
            if (key == MinerLocId)
            {
                __result = LocUtil.Get("npc_relic_miner_crew_name", "遗物矿工队");
                return false;
            }
            return true;
        }

        private static void RegisterDialogAndCourierOnce()
        {
            if (StoreClientListDict.storeClientDict != null &&
                !StoreClientListDict.storeClientDict.ContainsKey(MinerCourierId))
            {
                StoreClientListDict.storeClientDict[MinerCourierId] = CreateMinerCourierClient;
            }

            if (dialogRegistered)
            {
                return;
            }

            if (PhoneClientList.DialogFuncs != null && !PhoneClientList.DialogFuncs.ContainsKey(MinerDialogKey))
            {
                PhoneClientList.DialogFuncs[MinerDialogKey] = BuildPhoneDialog;
            }
            dialogRegistered = true;
        }

        /// <summary>
        /// 仅在存档加载后或新游戏开始后调用（切勿在 Init/OnEnable 中调用）。
        /// </summary>
        public static void RegisterNetworkUpgrades()
        {
            RegisterDialogAndCourierOnce();

            string modId = ModContext.ModId;
            if (string.IsNullOrEmpty(modId))
            {
                return;
            }

            if (!networkRegistered)
            {
                try
                {
                    ModHelper.AddNetworkUpgrade(
                        modId,
                        MinerUnlockUpgradeId,
                        RelicBalance.MinerUnlockCost,
                        CardSubtitle,
                        () => LocUtil.Get("network_miner_unlock_title", "雇佣矿工渠道（电话 8842）"),
                        () => LocUtil.Get("network_miner_unlock_desc", "向王尔德打通旧时代矿工队联络线。解锁后立即配发切开机，拨打 8842 即可支付 100 雇人外出挖矿，2 天后派人带货上门出售。"),
                        onUnlock: OnMinerNetworkUnlocked,
                        tab: null,
                        iconKey: modId + ":relic_network_miner",
                        prerequisites: null,
                        cooldownDays: 0,
                        subtitleLabel: () => LocUtil.Get("network_relic_group_title", "遗物开采"),
                        alreadyBought: null,
                        recommended: true);

                    networkRegistered = true;
                }
                catch (Exception ex)
                {
                    ModContext.Log?.Error("WildeMinerService RegisterNetworkUpgrades failed: " + ex);
                }
            }

            if (ModHelper.IsNetworkUpgradeUnlocked(MinerUnlockUpgradeId))
            {
                EnsurePhoneClientRegistered();
            }
        }

        private static void OnMinerNetworkUnlocked()
        {
            EnsurePhoneClientRegistered();
            try
            {
                if (PlayerStore.Instance != null && !PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.CutterMachine))
                {
                    GameItem cutter = DirectoryMaster.Item(RelicItemIds.CutterMachine);
                    if (cutter != null)
                    {
                        RelicDialogueHelper.GiveItemOnTableOrEmporium(cutter);
                    }
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("OnMinerNetworkUnlocked grant cutter failed: " + ex);
            }
        }

        private static void EnsurePhoneClientRegistered()
        {
            try
            {
                RegisterDialogAndCourierOnce();

                if (PlayerStore.Instance == null || PlayerStore.Instance.PhoneClientDict == null)
                {
                    return;
                }

                string displayName = LocUtil.Get("npc_relic_miner_crew_name", "遗物矿工队");
                if (!PlayerStore.Instance.PhoneClientDict.TryGetValue(MinerPhoneNumber, out StorePhoneClient client) || client == null)
                {
                    client = new StorePhoneClient
                    {
                        phoneClientType = StorePhoneClient.PhoneClientType.Supplier,
                        displayName = displayName,
                        locID = MinerLocId,
                        dialogFuncId = MinerDialogKey,
                        cooldownDuration = SettlementCycleDays,
                        phoneState = StorePhoneClient.PhoneState.Introduction
                    };
                    PlayerStore.Instance.PhoneClientDict[MinerPhoneNumber] = client;
                    ModContext.Log?.Log("Registered Relic Miner Crew phone contact: " + MinerPhoneNumber);
                }
                else
                {
                    client.dialogFuncId = MinerDialogKey;
                    client.cooldownDuration = SettlementCycleDays;
                    client.locID = MinerLocId;
                    client.displayName = displayName;
                    if (client.phoneState == StorePhoneClient.PhoneState.NotResponding)
                    {
                        client.phoneState = StorePhoneClient.PhoneState.Introduction;
                    }
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("WildeMinerService EnsurePhoneClientRegistered failed: " + ex);
            }
        }

        private static Dialogue BuildPhoneDialog(StorePhoneClient client)
        {
            string name = LocUtil.Get("npc_relic_miner_crew_name", "遗物矿工队");
            Dialogue dialogue = new Dialogue();

            if (client != null && client.phoneState == StorePhoneClient.PhoneState.Cooldown)
            {
                int daysLeft = Math.Max(1, client.currentCooldown);
                dialogue.SetText(name, LocUtil.Get("phone_miner_cooldown", "兄弟，人手还在遗迹深层挖着呢，再等 {0} 天就带货上门。").Replace("{0}", daysLeft.ToString()))
                    .SetEndAction((Action)EndCall);
                return dialogue;
            }

            if (RelicSaveData.GetBool(MinerPendingKey, false))
            {
                dialogue.SetText(name, LocUtil.Get("phone_miner_pending", "这趟货已经在路上了，送货员马上就到你店里。"))
                    .SetEndAction((Action)EndCall);
                return dialogue;
            }

            int cost = RelicBalance.MinerHireCost;
            dialogue.SetText(name, LocUtil.Get("phone_miner_greet", "喂？王尔德介绍的老板吧，我们随时能下井，单趟劳务费 {0}。").Replace("{0}", cost.ToString()));

            Dialogue hireNode = new Dialogue();
            hireNode.SetText("PLAYER", LocUtil.Get("phone_miner_choice_hire", "雇人挖矿（支付 {0}）").Replace("{0}", cost.ToString()));

            Dialogue hangNode = new Dialogue();
            hangNode.SetText("PLAYER", LocUtil.Get("phone_miner_choice_hangup", "先挂了"));

            dialogue.AddChoice(DirectoryMaster.Item("$"), LocUtil.Get("phone_miner_choice_hire", "雇人挖矿（支付 {0}）").Replace("{0}", cost.ToString()), string.Empty, hireNode, () =>
            {
                if (PlayerStore.Instance == null || PlayerStore.Instance.GetCash() < cost)
                {
                    hireNode.NextDialogue()
                        .SetText(name, LocUtil.Get("phone_miner_no_cash", "老板，你手头现金不够 {0} 啊，凑齐了再打来。").Replace("{0}", cost.ToString()))
                        .SetEndAction((Action)(() => FinishCall(client, hired: false)));
                    return;
                }

                PlayerStore.Instance.PayMoney(cost, playRegisterSound: true);
                RelicSaveData.SetBool(MinerPendingKey, true);
                StartingPerkContent.QueueSupplierDelivery(MinerCourierId, SettlementCycleDays);
                ModContext.Log?.Log("Miner hired via phone; queued courier delivery.");

                hireNode.NextDialogue()
                    .SetText(name, LocUtil.Get("phone_miner_hired_ok", "钱收到了！我们这就带家伙下井，2 天后派人把挖到的货送到你柜台挑。"))
                    .SetEndAction((Action)(() => FinishCall(client, hired: true)));
            });

            dialogue.AddChoice(DirectoryMaster.Item("$"), LocUtil.Get("phone_miner_choice_hangup", "先挂了"), string.Empty, hangNode, () =>
            {
                hangNode.NextDialogue()
                    .SetText(name, LocUtil.Get("phone_miner_bye", "行，需要下井随时拨 8842。"))
                    .SetEndAction((Action)(() => FinishCall(client, hired: false)));
            });

            return dialogue;
        }

        private static StoreClient CreateMinerCourierClient()
        {
            string displayName = LocUtil.Get("npc_relic_miner_crew_name", "遗物矿工队");
            int yieldCount = RelicLootPicker.PickMinerYieldCount();
            RelicSaveData.SetBool(MinerPendingKey, false);

            StoreClient client = new StoreClient();
            client.identifier = MinerCourierId;
            client.displayName = displayName;
            client.spriteName = SpriteDict.GetRandomScavSpriteName();
            client.clientFaction = "FACTION_LOWER_LEVEL";
            StoreClientFactionSetup.InitScav(client);
            client.clientIntent = StoreClient.ClientIntent.SELL;
            client.isOfferWholesale = false;
            client.isBargainAvailable = false;
            client.acceptRetailMarkup = false;
            client.tradeReputationMultiplier = 0.0;

            if (yieldCount <= 0)
            {
                client.mainDialogue
                    .SetText(displayName, LocUtil.Get("courier_miner_empty", "老板抱歉，这趟矿道塌了，一块像样的封存物都没挖出来！"))
                    .SetEndAction(delegate { client.OnIntroduced(); });
            }
            else
            {
                client.mainDialogue
                    .SetText(displayName, LocUtil.Get("courier_miner_deliver", "老板，矿工队这趟挖到 {0} 件封存货，全摆柜台上了，你挑着买吧！").Replace("{0}", yieldCount.ToString()))
                    .SetEndAction(delegate
                    {
                        AddCourierStock(yieldCount);
                        client.OnIntroduced();
                    });
            }

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static void AddCourierStock(int yieldCount)
        {
            if (PlayerStore.Instance == null)
            {
                return;
            }

            for (int i = 0; i < yieldCount; i++)
            {
                var grade = RelicLootPicker.PickGrade(SupplyChannel.WildeMiner);
                var category = RelicLootPicker.PickCategory();
                int price = RelicBalance.GetScavengerPrice(grade);
                GameItem item = RelicLootPicker.SpawnSealedBlock(category, grade, price);
                if (item != null)
                {
                    PlayerStore.Instance.AddDirectSellingItemToTable(item);
                }
            }
            ModContext.Log?.Log($"Miner courier arrived with {yieldCount} sealed block(s) for sale.");
        }

        private static void FinishCall(StorePhoneClient client, bool hired)
        {
            if (client != null)
            {
                client.dialedBefore = true;
                if (hired)
                {
                    client.UseService();
                }
                else if (client.phoneState != StorePhoneClient.PhoneState.Cooldown)
                {
                    client.phoneState = StorePhoneClient.PhoneState.Regular;
                }
            }
            EndCall();
        }

        private static void EndCall()
        {
            PhoneUIManager.Instance?.OnPhoneDialogEnd();
        }
    }
}
