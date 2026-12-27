using System;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Items;
using RelicArchive.Story;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
        private const string MinerHeavyTierKey = "relic_miner_heavy_tier";
        private const int DeliveryDelayDays = 2;
        private const int PhoneCooldownDays = 4;
        private const int MinerHeavyUnlockSpent = 500;
        private const int MinerHeavyHireCost = 350;

        private const string MinerCardOpenSpriteKey = "relic_card_miner_open";
        private static bool networkRegistered;
        private static GameObject minerCardPanel;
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
                        () => LocUtil.Get("network_miner_unlock_title", "雇佣勘探队渠道（电话 8842）"),
                        () => LocUtil.Get("network_miner_unlock_desc", "向王尔德打通旧时代遗迹勘探队联络线。解锁后立即配发切开机与名片，拨打 8842 即可雇队前往寒星与地脉遗迹打捞封存块；累计雇佣满 500 后可升级重装编队。"),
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
                if (PlayerStore.Instance == null)
                {
                    return;
                }

                if (!PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.CutterMachine))
                {
                    GameItem cutter = DirectoryMaster.Item(RelicItemIds.CutterMachine);
                    GrantToBackTableOrEmporium(cutter);
                }

                if (!PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.MinerCard))
                {
                    GameItem card = DirectoryMaster.Item(RelicItemIds.MinerCard);
                    GrantToBackTableOrEmporium(card);
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("OnMinerNetworkUnlocked grant cutter failed: " + ex);
            }
        }

        private static void GrantToBackTableOrEmporium(GameItem item)
        {
            if (item == null)
            {
                return;
            }
            GeneralHelper.SetItemOwned(item, true);
            GraphNodeStorage backTable = EmporiumEntry.Instance?.backInvinvElement;
            if (backTable != null)
            {
                GraphUtils.EmporiumTryAdd(backTable, item);
            }
            else
            {
                GraphUtils.EmporiumTryAdd(item);
            }
        }

        public static GameItem CreateMinerCard()
        {
            GameItem card = ItemDirectory.CreateEmptyItem();
            ModContext.ApplySpriteWithFallback(card, RelicItemIds.MinerCard, "Items/items_misc", "card_mining", 2, 1);
            card.name = LocUtil.Get("item_relic_card_miner_name", "遗物勘探队名片");
            card.shortDescription = LocUtil.Get("item_relic_card_miner_desc", "联络号码：8842。点击查看名片详情，拨打后可派遣勘探队前往寒星与地脉遗迹打捞封存块。");
            card.flavorText = LocUtil.Get("item_relic_card_miner_flavor", "“冰渊与地脉深处，只认老主顾的委托。”");
            card.unitValue = 0L;
            card.canActivateSlotItemFunc = (_, __, ___) => true;
            card.mayActivateSlotItemFunc = (_, __, ___) => true;
            card.SetGameItemType("DOCUMENT");
            AudioHelper.InitCartonCard(card);
            card.EnableTag("IMPORTANT_TAG");
            card.onActivateSlotItemFunc = (_, __, ___) =>
            {
                OpenMinerCardPanel();
            };
            return card;
        }

        private static void OpenMinerCardPanel()
        {
            PaperUIManager pm = PaperUIManager.Instance;
            if (pm == null)
            {
                return;
            }

            if (minerCardPanel == null)
            {
                minerCardPanel = CreateMinerCardPanel(pm);
            }

            if (minerCardPanel != null)
            {
                minerCardPanel.SetActive(true);
                if (pm.audioSourcePickup != null)
                {
                    pm.audioSourcePickup.Play();
                }
            }
        }

        private static GameObject CreateMinerCardPanel(PaperUIManager pm)
        {
            if (pm.cardMining != null)
            {
                Transform parent = pm.cardMining.transform.parent != null
                    ? pm.cardMining.transform.parent
                    : (pm.paperUIGroup != null ? pm.paperUIGroup.transform : pm.transform);

                GameObject panel = UnityEngine.Object.Instantiate(pm.cardMining, parent);
                panel.name = "RelicCardMinerPanel";
                panel.SetActive(false);

                foreach (Button btn in panel.GetComponentsInChildren<Button>(true))
                {
                    btn.onClick.AddListener(() =>
                    {
                        panel.SetActive(false);
                        if (pm.audioSourceDrop != null)
                        {
                            pm.audioSourceDrop.Play();
                        }
                    });
                }

                if (ModContext.TryGetModSprite(MinerCardOpenSpriteKey, out Sprite openSprite))
                {
                    foreach (TMP_Text tmp in panel.GetComponentsInChildren<TMP_Text>(true))
                    {
                        tmp.gameObject.SetActive(false);
                    }

                    Image targetImage = null;
                    float bestScore = -1f;
                    foreach (Image img in panel.GetComponentsInChildren<Image>(true))
                    {
                        if (img.sprite == null)
                        {
                            continue;
                        }

                        string imgName = img.gameObject.name ?? string.Empty;
                        if (imgName.IndexOf("close", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            imgName.IndexOf("btn", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            continue;
                        }

                        Rect r = img.rectTransform != null ? img.rectTransform.rect : default(Rect);
                        float area = Mathf.Abs(r.width * r.height);
                        if (area > bestScore)
                        {
                            bestScore = area;
                            targetImage = img;
                        }
                    }

                    if (targetImage != null)
                    {
                        targetImage.sprite = openSprite;
                        targetImage.preserveAspect = true;
                    }
                }

                return panel;
            }

            return null;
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

                string displayName = LocUtil.Get("npc_relic_miner_crew_name", "遗物勘探队");
                if (!PlayerStore.Instance.PhoneClientDict.TryGetValue(MinerPhoneNumber, out StorePhoneClient client) || client == null)
                {
                    client = new StorePhoneClient
                    {
                        phoneClientType = StorePhoneClient.PhoneClientType.Supplier,
                        displayName = displayName,
                        locID = MinerLocId,
                        dialogFuncId = MinerDialogKey,
                        cooldownDuration = PhoneCooldownDays,
                        phoneState = StorePhoneClient.PhoneState.Introduction
                    };
                    PlayerStore.Instance.PhoneClientDict[MinerPhoneNumber] = client;
                    ModContext.Log?.Log("Registered Relic Miner Crew phone contact: " + MinerPhoneNumber);
                }
                else
                {
                    client.dialogFuncId = MinerDialogKey;
                    client.cooldownDuration = PhoneCooldownDays;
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
            string name = LocUtil.Get("npc_relic_miner_crew_name", "遗物勘探队");
            Dialogue dialogue = new Dialogue();

            if (client != null && client.phoneState == StorePhoneClient.PhoneState.Cooldown)
            {
                int daysLeft = Math.Max(1, client.currentCooldown);
                dialogue.SetText(name, LocUtil.Get("phone_miner_cooldown", "兄弟，队里刚从遗迹撤出来还在整备呢，再等 {0} 天才能再出发。").Replace("{0}", daysLeft.ToString()))
                    .SetEndAction((Action)EndCall);
                return dialogue;
            }

            if (RelicSaveData.GetBool(MinerPendingKey, false))
            {
                dialogue.SetText(name, LocUtil.Get("phone_miner_pending", "这趟的货已经在路上了，送货员马上就到你店里。"))
                    .SetEndAction((Action)EndCall);
                return dialogue;
            }

            int cost = RelicBalance.MinerHireCost;
            bool heavyUnlocked = client != null && client.amountSpent >= MinerHeavyUnlockSpent;
            bool isIntro = client == null || !client.dialedBefore || client.phoneState == StorePhoneClient.PhoneState.Introduction;

            Dialogue askNode = new Dialogue();
            string askText = heavyUnlocked
                ? LocUtil.Get("phone_miner_ask_heavy", "老主顾了，这趟按普通小队走，还是直接上重装编队？")
                : LocUtil.Get("phone_miner_ask", "说说吧，这趟要派队去一趟吗？");
            askNode.SetText(name, askText);

            string hireText = LocUtil.Get("phone_miner_choice_hire", "派一支普通勘探队，{0} 信用点（3~5 块，2 天后送达）。").Replace("{0}", cost.ToString());
            Dialogue hireNode = new Dialogue();
            hireNode.SetText("PLAYER", hireText);
            askNode.AddChoice(DirectoryMaster.Item("$"), "", "", hireNode, () =>
                TryHireExpedition(client, hireNode, name, cost, heavy: false));

            if (heavyUnlocked)
            {
                string heavyText = LocUtil.Get("phone_miner_choice_hire_heavy", "上重装勘探编队，{0} 信用点（5~7 块高档货，2 天后送达）。").Replace("{0}", MinerHeavyHireCost.ToString());
                Dialogue heavyNode = new Dialogue();
                heavyNode.SetText("PLAYER", heavyText);
                askNode.AddChoice(DirectoryMaster.Item("$"), "", "", heavyNode, () =>
                    TryHireExpedition(client, heavyNode, name, MinerHeavyHireCost, heavy: true));
            }

            string hangText = LocUtil.Get("phone_miner_choice_hangup", "没事了，先挂了。");
            Dialogue hangNode = new Dialogue();
            hangNode.SetText("PLAYER", hangText);
            askNode.AddChoice(DirectoryMaster.Item("$"), "", "", hangNode, () =>
            {
                hangNode.NextDialogue()
                    .SetText(name, LocUtil.Get("phone_miner_bye", "行，要货再打。"))
                    .SetEndAction((Action)(() => FinishCall(client, hired: false)));
            });

            if (!isIntro && PhoneUIManager.Instance != null && PhoneUIManager.Instance.isQuickDialCall)
            {
                return askNode;
            }

            if (isIntro)
            {
                dialogue.SetText(name, LocUtil.Get("phone_miner_intro1", "喂？王尔德介绍来的老板吧？"))
                    .NextDialogue()
                    .SetText(name, LocUtil.Get("phone_miner_intro2", "我们专跑寒星冰渊和地脉深层，给钱就下井捞封存块，两天后给你送店里。"))
                    .SetNextDialogue(askNode);
            }
            else
            {
                dialogue.SetText(name, LocUtil.Get("phone_miner_regular1", "喂？又想进一批遗迹货了？"))
                    .SetNextDialogue(askNode);
            }

            return dialogue;
        }

        private static void TryHireExpedition(StorePhoneClient client, Dialogue choiceNode, string name, int cost, bool heavy)
        {
            if (PlayerStore.Instance == null || PlayerStore.Instance.GetCash() < cost)
            {
                choiceNode.NextDialogue()
                    .SetText(name, LocUtil.Get("phone_miner_no_cash", "老板，你手头现金不够 {0} 啊，凑齐了再打来。").Replace("{0}", cost.ToString()))
                    .SetEndAction((Action)(() => FinishCall(client, hired: false)));
                return;
            }

            PlayerStore.Instance.PayMoney(cost, playRegisterSound: true);
            if (client != null)
            {
                client.amountSpent += cost;
                client.stockType = client.amountSpent >= MinerHeavyUnlockSpent ? 1 : 0;
            }
            RelicSaveData.SetBool(MinerPendingKey, true);
            RelicSaveData.SetBool(MinerHeavyTierKey, heavy);
            StartingPerkContent.QueueSupplierDelivery(MinerCourierId, DeliveryDelayDays);
            ModContext.Log?.Log($"Expedition hired via phone (heavy={heavy}, cost={cost}, totalSpent={client?.amountSpent ?? 0}); queued courier delivery.");

            string okText = heavy
                ? LocUtil.Get("phone_miner_hired_heavy_ok", "行，重装编队这就直插遗迹核心区，两天后准时送货上门。")
                : LocUtil.Get("phone_miner_hired_ok", "收到，人手这就动身，两天后把货给你送店里。");
            choiceNode.NextDialogue()
                .SetText(name, okText)
                .SetEndAction((Action)(() => FinishCall(client, hired: true)));
        }

        private static StoreClient CreateMinerCourierClient()
        {
            string displayName = LocUtil.Get("npc_relic_miner_crew_name", "遗物勘探队");
            bool heavy = RelicSaveData.GetBool(MinerHeavyTierKey, false);
            int yieldCount = RelicLootPicker.PickMinerYieldCount(heavy);
            RelicSaveData.SetBool(MinerPendingKey, false);
            RelicSaveData.SetBool(MinerHeavyTierKey, false);

            StoreClient client = new StoreClient();
            client.identifier = MinerCourierId;
            client.displayName = displayName;
            client.spriteName = "maleScav1";
            client.clientFaction = "FACTION_LOWER_LEVEL";
            StoreClientFactionSetup.InitScav(client);
            client.clientIntent = StoreClient.ClientIntent.SELL;
            client.isOfferWholesale = false;
            client.isBargainAvailable = false;
            client.acceptRetailMarkup = false;
            client.tradeReputationMultiplier = 0.0;

            client.mainDialogue
                .SetText(displayName, LocUtil.Get("courier_miner_deliver", "老板，勘探队这趟从寒星和地脉遗迹抢运回来 {0} 件封存货，全摆柜台上了，你挑着收吧！").Replace("{0}", yieldCount.ToString()))
                .SetEndAction(delegate
                {
                    AddCourierStock(yieldCount, heavy);
                    client.OnIntroduced();
                });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static void AddCourierStock(int yieldCount, bool heavy)
        {
            if (PlayerStore.Instance == null)
            {
                return;
            }

            SupplyChannel channel = heavy ? SupplyChannel.WildeMinerHeavy : SupplyChannel.WildeMiner;
            for (int i = 0; i < yieldCount; i++)
            {
                var grade = RelicLootPicker.PickGrade(channel);
                var category = RelicLootPicker.PickCategory();
                int price = RelicBalance.GetScavengerPrice(grade);
                GameItem item = RelicLootPicker.SpawnSealedBlock(category, grade, price);
                if (item != null)
                {
                    PlayerStore.Instance.AddDirectSellingItemToTable(item);
                }
            }
            ModContext.Log?.Log($"Expedition courier arrived (heavy={heavy}) with {yieldCount} sealed block(s) for sale.");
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
