using System;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Items;
using RelicArchive.Machines;
using RelicArchive.Showcase;
using RelicArchive.Story;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RelicArchive.Supply
{
    /// <summary>
    /// 王尔德人脉「遗物起步套组」与「8842 遗物勘探队」服务：
    /// 1. 起步套组（切开机 + 封块霓虹灯牌）与旧存档兼容门控；
    /// 2. 8842 勘探队解锁，以及重装运载 / 深渊特遣两条并行升级分支；
    /// 3. 拨打 8842 雇佣对应编队，2 天后由矿工配送员到店交付封存块。
    /// </summary>
    internal static class WildeMinerService
    {
        public const string StarterPackUpgradeId = "relic_starter_pack";
        public const string MinerUnlockUpgradeId = "relic_unlock_miner";
        public const string MinerUpgrade1Id = "relic_miner_upgrade_1";
        public const string MinerUpgrade2Id = "relic_miner_upgrade_2";
        public const string MinerCourierId = "relic_miner_courier";
        public const long MinerPhoneNumber = 8842L;

        public const string SetupCardSubtitle = "RelicSetup";
        private const string StarterUnlockedKey = "relic_starter_unlocked";
        private const string CardSubtitle = "RelicMining";
        private const string MinerDialogKey = "relic_miner_crew_dialog";
        private const string MinerLocId = "relic_miner_crew_name";
        private const string MinerPendingKey = "miner_pending";
        private const string MinerHeavyTierKey = "relic_miner_heavy_tier";
        private const string MinerExpeditionTierKey = "relic_miner_expedition_tier";
        // 旧存档一次性迁移标记：避免后续雇佣累加 amountSpent 再次触发重装编队解锁。
        private const string MinerLegacyMigratedKey = "relic_miner_legacy_migrated";
        private const int DeliveryDelayDays = 2;
        private const int PhoneCooldownDays = 4;
        private const int MinerHeavyUnlockSpent = 500;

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
                __result = LocUtil.Get("npc_relic_miner_crew_name");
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
        /// 是否已解锁遗物起步套组（兼容旧存档：已买切开机或已解锁 8842 勘探队均视为已解锁）。
        /// </summary>
        public static bool IsStarterUnlocked()
        {
            return RelicSaveData.GetBool(StarterUnlockedKey, false)
                || ModHelper.IsNetworkUpgradeUnlocked(StarterPackUpgradeId)
                || ModHelper.IsNetworkUpgradeUnlocked(MinerUnlockUpgradeId)
                || (PlayerStore.Instance != null && (PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.CutterMachine) || PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.RelicSign)));
        }

        /// <summary>
        /// 是否已解锁重装运载编队。只认人脉解锁状态；旧存档累计消费迁移见 BackfillLegacyNetworkUnlocks。
        /// </summary>
        public static bool HasMinerUpgrade1()
        {
            return ModHelper.IsNetworkUpgradeUnlocked(MinerUpgrade1Id);
        }

        /// <summary>
        /// 是否已解锁深渊特遣编队。
        /// </summary>
        public static bool HasMinerUpgrade2()
        {
            return ModHelper.IsNetworkUpgradeUnlocked(MinerUpgrade2Id);
        }

        private static string ResolveNetworkIconKey(string modId, string preferredKey)
        {
            return ModContext.TryGetModSprite(preferredKey, out _)
                ? modId + ":" + preferredKey
                : modId + ":relic_network_miner";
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
                    int starterCost = CutterMachine.Price + RelicShowcaseItem.SignPrice;
                    ModHelper.AddNetworkUpgrade(
                        modId,
                        StarterPackUpgradeId,
                        starterCost,
                        SetupCardSubtitle,
                        () => LocUtil.Get("network_starter_pack_title"),
                        () => LocUtil.Get("network_starter_pack_desc"),
                        onUnlock: OnStarterPackUnlocked,
                        tab: null,
                        iconKey: ResolveNetworkIconKey(modId, "relic_network_starter"),
                        prerequisites: null,
                        cooldownDays: 0,
                        subtitleLabel: () => LocUtil.Get("network_relic_setup_group_title"),
                        alreadyBought: () => LocUtil.Get("network_starter_pack_already"),
                        recommended: true);

                    ModHelper.AddNetworkUpgrade(
                        modId,
                        MinerUnlockUpgradeId,
                        RelicBalance.MinerUnlockCost,
                        CardSubtitle,
                        () => LocUtil.Get("network_miner_unlock_title"),
                        () => LocUtil.Get("network_miner_unlock_desc"),
                        onUnlock: OnMinerNetworkUnlocked,
                        tab: null,
                        iconKey: modId + ":relic_network_miner",
                        prerequisites: new[] { StarterPackUpgradeId },
                        cooldownDays: 0,
                        subtitleLabel: () => LocUtil.Get("network_relic_group_title"),
                        alreadyBought: () => LocUtil.Get("network_miner_unlock_already"),
                        recommended: true);

                    ModHelper.AddNetworkUpgrade(
                        modId,
                        MinerUpgrade1Id,
                        RelicBalance.MinerUpgrade1Cost,
                        CardSubtitle,
                        () => LocUtil.Get("network_miner_upgrade_1_title"),
                        () => LocUtil.Get("network_miner_upgrade_1_desc"),
                        onUnlock: null,
                        tab: null,
                        iconKey: ResolveNetworkIconKey(modId, "relic_network_miner_upgrade_1"),
                        prerequisites: new[] { MinerUnlockUpgradeId },
                        cooldownDays: 0,
                        subtitleLabel: () => LocUtil.Get("network_relic_group_title"),
                        alreadyBought: () => LocUtil.Get("network_miner_upgrade_1_already"),
                        recommended: false);

                    ModHelper.AddNetworkUpgrade(
                        modId,
                        MinerUpgrade2Id,
                        RelicBalance.MinerUpgrade2Cost,
                        CardSubtitle,
                        () => LocUtil.Get("network_miner_upgrade_2_title"),
                        () => LocUtil.Get("network_miner_upgrade_2_desc"),
                        onUnlock: null,
                        tab: null,
                        iconKey: ResolveNetworkIconKey(modId, "relic_network_miner_upgrade_2"),
                        prerequisites: new[] { MinerUnlockUpgradeId },
                        cooldownDays: 0,
                        subtitleLabel: () => LocUtil.Get("network_relic_group_title"),
                        alreadyBought: () => LocUtil.Get("network_miner_upgrade_2_already"),
                        recommended: false);

                    networkRegistered = true;
                }
                catch (Exception ex)
                {
                    ModContext.Log?.Error("WildeMinerService RegisterNetworkUpgrades failed: " + ex);
                }
            }

            // alreadyBought 仅提供已购文案；IsUnlocked / 前置校验只认内部 state==2。
            // 旧存档需在注册后静默补记，避免重复扣钱，并让并行分支前置生效。
            BackfillLegacyNetworkUnlocks();

            if (ModHelper.IsNetworkUpgradeUnlocked(MinerUnlockUpgradeId))
            {
                EnsurePhoneClientRegistered();
                IsMinerDeliveryActuallyPending();
            }
        }

        internal static bool IsClientQueuedOrActive(string clientId)
        {
            if (string.IsNullOrEmpty(clientId))
            {
                return false;
            }

            PlayerStore store = PlayerStore.Instance;
            if (store == null)
            {
                // 存档尚未就绪时保守视为仍在等待，避免误清标记。
                return true;
            }

            if (store.futurStoreClientIdQueue != null && store.futurStoreClientIdQueue.Contains(clientId))
            {
                return true;
            }

            var stack = store.storeClientManager?.clientStack;
            if (stack != null)
            {
                for (int i = 0; i < stack.Count; i++)
                {
                    if (stack[i] != null && stack[i].identifier == clientId)
                    {
                        return true;
                    }
                }
            }

            if (store.currentClientInstance?.GetClientBlueprint()?.identifier == clientId)
            {
                return true;
            }

            return false;
        }

        internal static void ReconcileLegacyState()
        {
            if (ModHelper.IsNetworkUpgradeUnlocked(MinerUnlockUpgradeId)
                || (PlayerStore.Instance?.PhoneClientDict != null && PlayerStore.Instance.PhoneClientDict.ContainsKey(MinerPhoneNumber)))
            {
                EnsurePhoneClientRegistered();
            }
            IsMinerDeliveryActuallyPending();
        }

        private static bool IsMinerDeliveryActuallyPending()
        {
            if (!RelicSaveData.GetBool(MinerPendingKey, false))
            {
                return false;
            }

            if (IsClientQueuedOrActive(MinerCourierId))
            {
                return true;
            }

            RelicSaveData.SetBool(MinerPendingKey, false);
            RelicSaveData.SetBool(MinerHeavyTierKey, false);
            RelicSaveData.SetInt(MinerExpeditionTierKey, 0);
            ModContext.Log?.Log("Cleared stale miner_pending flag: courier not found in future queue, client stack, or current client.");
            return false;
        }

        /// <summary>
        /// 将旧存档已满足的起步套组 / 重装编队条件静默写入人脉解锁列表，不触发发物品回调。
        /// 「累计消费 >= 500 解锁重装编队」仅作为一次性旧档迁移，完成后写入标记，新存档不会再被雇佣消费触发。
        /// </summary>
        public static void BackfillLegacyNetworkUnlocks()
        {
            try
            {
                if (IsStarterUnlocked() && !ModHelper.IsNetworkUpgradeUnlocked(StarterPackUpgradeId))
                {
                    NetworkUpgrade.MarkUnlockedSilently(StarterPackUpgradeId);
                    RelicSaveData.SetBool(StarterUnlockedKey, true);
                }

                // 仅在尚未迁移时检查旧档累计消费；新游戏首次进入时 amountSpent 为 0，随后标记置位。
                if (!RelicSaveData.GetBool(MinerLegacyMigratedKey, false))
                {
                    if (PlayerStore.Instance?.PhoneClientDict != null
                        && PlayerStore.Instance.PhoneClientDict.TryGetValue(MinerPhoneNumber, out StorePhoneClient client)
                        && client != null
                        && client.amountSpent >= MinerHeavyUnlockSpent
                        && !ModHelper.IsNetworkUpgradeUnlocked(MinerUpgrade1Id))
                    {
                        NetworkUpgrade.MarkUnlockedSilently(MinerUpgrade1Id);
                    }
                    RelicSaveData.SetBool(MinerLegacyMigratedKey, true);
                }

            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("WildeMinerService BackfillLegacyNetworkUnlocks failed: " + ex);
            }
        }

        /// <summary>
        /// 可选配置项：在物品栏反序列化完成后（OnGameLoadedLate）检查，若没有《旧时代遗物指南》，自动补发一本到后屋/仓库。
        /// </summary>
        public static void EnsureGuideIfAutoGrantEnabled()
        {
            try
            {
                if (RelicBalance.AutoGrantGuideOnLoad
                    && PlayerStore.Instance != null
                    && !RelicNightShopCatalog.PlayerOwnsUniqueItem(RelicItemIds.RelicGuide))
                {
                    GameItem guide = DirectoryMaster.Item(RelicItemIds.RelicGuide);
                    if (guide != null)
                    {
                        GrantToBackTableOrEmporium(guide);
                    }
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("WildeMinerService EnsureGuideIfAutoGrantEnabled failed: " + ex);
            }
        }

        private static void OnStarterPackUnlocked()
        {
            RelicSaveData.SetBool(StarterUnlockedKey, true);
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

                if (!PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.RelicSign))
                {
                    GameItem sign = DirectoryMaster.Item(RelicItemIds.RelicSign);
                    GrantToBackTableOrEmporium(sign);
                }

                if (!RelicNightShopCatalog.PlayerOwnsUniqueItem(RelicItemIds.RelicGuide))
                {
                    GameItem guide = DirectoryMaster.Item(RelicItemIds.RelicGuide);
                    GrantToBackTableOrEmporium(guide);
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("OnStarterPackUnlocked grant starter items failed: " + ex);
            }
        }

        private static void OnMinerNetworkUnlocked()
        {
            // 新存档首次打通勘探队渠道时立刻封口旧档迁移，避免后续雇佣累加 amountSpent 误解锁重装编队。
            RelicSaveData.SetBool(MinerLegacyMigratedKey, true);
            EnsurePhoneClientRegistered();
            try
            {
                if (PlayerStore.Instance == null)
                {
                    return;
                }

                if (!PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.MinerCard))
                {
                    GameItem card = DirectoryMaster.Item(RelicItemIds.MinerCard);
                    GrantToBackTableOrEmporium(card);
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("OnMinerNetworkUnlocked grant card failed: " + ex);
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
            card.name = LocUtil.Get("item_relic_card_miner_name");
            card.shortDescription = LocUtil.Get("item_relic_card_miner_desc");
            card.flavorText = LocUtil.Get("item_relic_card_miner_flavor");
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

                string displayName = LocUtil.Get("npc_relic_miner_crew_name");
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
                    else if (client.phoneState == StorePhoneClient.PhoneState.Cooldown && client.currentCooldown <= 0)
                    {
                        client.phoneState = StorePhoneClient.PhoneState.Regular;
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
            string name = LocUtil.Get("npc_relic_miner_crew_name");
            Dialogue dialogue = new Dialogue();

            if (client != null && client.phoneState == StorePhoneClient.PhoneState.Cooldown)
            {
                int daysLeft = Math.Max(1, client.currentCooldown);
                dialogue.SetText(name, LocUtil.Get("phone_miner_cooldown").Replace("{0}", daysLeft.ToString()))
                    .SetEndAction((Action)EndCall);
                return dialogue;
            }

            if (IsMinerDeliveryActuallyPending())
            {
                dialogue.SetText(name, LocUtil.Get("phone_miner_pending"))
                    .SetEndAction((Action)EndCall);
                return dialogue;
            }

            int cost = RelicBalance.MinerHireCost;
            // 两条升级分支互相独立：只买深渊的玩家不应看到重装选项。
            bool hasHeavy = HasMinerUpgrade1();
            bool hasAbyss = HasMinerUpgrade2();
            bool isIntro = client == null || !client.dialedBefore || client.phoneState == StorePhoneClient.PhoneState.Introduction;

            Dialogue askNode = new Dialogue();
            string askText;
            if (hasHeavy && hasAbyss)
            {
                askText = LocUtil.Get("phone_miner_ask_abyss");
            }
            else if (hasHeavy)
            {
                askText = LocUtil.Get("phone_miner_ask_heavy");
            }
            else if (hasAbyss)
            {
                askText = LocUtil.Get("phone_miner_ask_abyss_only");
            }
            else
            {
                askText = LocUtil.Get("phone_miner_ask");
            }
            askNode.SetText(name, askText);

            string hireText = LocUtil.Get("phone_miner_choice_hire").Replace("{0}", cost.ToString());
            Dialogue hireNode = new Dialogue();
            hireNode.SetText("PLAYER", hireText);
            askNode.AddChoice(DirectoryMaster.Item("$"), "", "", hireNode, () =>
                TryHireExpedition(client, hireNode, name, cost, tier: 0));

            if (hasHeavy)
            {
                int heavyCost = RelicBalance.MinerHeavyHireCost;
                string heavyText = LocUtil.Get("phone_miner_choice_hire_heavy").Replace("{0}", heavyCost.ToString());
                Dialogue heavyNode = new Dialogue();
                heavyNode.SetText("PLAYER", heavyText);
                askNode.AddChoice(DirectoryMaster.Item("$"), "", "", heavyNode, () =>
                    TryHireExpedition(client, heavyNode, name, heavyCost, tier: 1));
            }

            if (hasAbyss)
            {
                int abyssCost = RelicBalance.MinerAbyssHireCost;
                string abyssText = LocUtil.Get("phone_miner_choice_hire_abyss").Replace("{0}", abyssCost.ToString());
                Dialogue abyssNode = new Dialogue();
                abyssNode.SetText("PLAYER", abyssText);
                askNode.AddChoice(DirectoryMaster.Item("$"), "", "", abyssNode, () =>
                    TryHireExpedition(client, abyssNode, name, abyssCost, tier: 2));
            }

            string hangText = LocUtil.Get("phone_miner_choice_hangup");
            Dialogue hangNode = new Dialogue();
            hangNode.SetText("PLAYER", hangText);
            askNode.AddChoice(DirectoryMaster.Item("$"), "", "", hangNode, () =>
            {
                hangNode.NextDialogue()
                    .SetText(name, LocUtil.Get("phone_miner_bye"))
                    .SetEndAction((Action)(() => FinishCall(client, hired: false)));
            });

            if (!isIntro && PhoneUIManager.Instance != null && PhoneUIManager.Instance.isQuickDialCall)
            {
                return askNode;
            }

            if (isIntro)
            {
                dialogue.SetText(name, LocUtil.Get("phone_miner_intro1"))
                    .NextDialogue()
                    .SetText(name, LocUtil.Get("phone_miner_intro2"))
                    .SetNextDialogue(askNode);
            }
            else
            {
                dialogue.SetText(name, LocUtil.Get("phone_miner_regular1"))
                    .SetNextDialogue(askNode);
            }

            return dialogue;
        }

        private static void TryHireExpedition(StorePhoneClient client, Dialogue choiceNode, string name, int cost, int tier)
        {
            if (PlayerStore.Instance == null || PlayerStore.Instance.GetCash() < cost)
            {
                choiceNode.NextDialogue()
                    .SetText(name, LocUtil.Get("phone_miner_no_cash").Replace("{0}", cost.ToString()))
                    .SetEndAction((Action)(() => FinishCall(client, hired: false)));
                return;
            }

            PlayerStore.Instance.PayMoney(cost, playRegisterSound: true);
            if (client != null)
            {
                client.amountSpent += cost;
                // stockType 记录本次实际雇佣档位，不再用累计消费或串行阶梯推断。
                client.stockType = tier;
            }
            RelicSaveData.SetBool(MinerPendingKey, true);
            RelicSaveData.SetBool(MinerHeavyTierKey, tier >= 1);
            RelicSaveData.SetInt(MinerExpeditionTierKey, tier);
            StartingPerkContent.QueueSupplierDelivery(MinerCourierId, DeliveryDelayDays);
            ModContext.Log?.Log($"Expedition hired via phone (tier={tier}, cost={cost}, totalSpent={client?.amountSpent ?? 0}); queued courier delivery.");

            string okText = tier >= 2
                ? LocUtil.Get("phone_miner_hired_abyss_ok")
                : (tier == 1
                    ? LocUtil.Get("phone_miner_hired_heavy_ok")
                    : LocUtil.Get("phone_miner_hired_ok"));
            choiceNode.NextDialogue()
                .SetText(name, okText)
                .SetEndAction((Action)(() => FinishCall(client, hired: true)));
        }

        public static StoreClient CreateDebugMinerCourierClient(int tier)
        {
            return BuildMinerCourierClient(tier);
        }

        private static StoreClient CreateMinerCourierClient()
        {
            int tier = RelicSaveData.GetInt(
                MinerExpeditionTierKey,
                RelicSaveData.GetBool(MinerHeavyTierKey, false) ? 1 : 0);
            RelicSaveData.SetBool(MinerPendingKey, false);
            RelicSaveData.SetBool(MinerHeavyTierKey, false);
            RelicSaveData.SetInt(MinerExpeditionTierKey, 0);
            return BuildMinerCourierClient(tier);
        }

        private static StoreClient BuildMinerCourierClient(int tier)
        {
            string displayName = LocUtil.Get("npc_relic_miner_crew_name");
            int yieldCount = RelicLootPicker.PickMinerYieldCount(tier);

            StoreClient client = new StoreClient();
            client.identifier = MinerCourierId;
            client.displayName = displayName;
            client.spriteName = "maleScav1";
            client.clientFaction = "FACTION_LOWER_LEVEL";
            StoreClientFactionSetup.InitScav(client);
            client.clientIntent = StoreClient.ClientIntent.SELL;
            client.isOfferWholesale = false;
            client.isBargainAvailable = true;
            client.acceptRetailMarkup = false;
            client.tradeReputationMultiplier = 0.0;

            client.mainDialogue
                .SetText(displayName, LocUtil.Get("courier_miner_deliver").Replace("{0}", yieldCount.ToString()))
                .SetEndAction(delegate
                {
                    AddCourierStock(yieldCount, tier);
                    client.OnIntroduced();
                });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static void AddCourierStock(int yieldCount, int tier)
        {
            if (PlayerStore.Instance == null)
            {
                return;
            }

            SupplyChannel channel = tier >= 2
                ? SupplyChannel.WildeMinerAbyss
                : (tier == 1 ? SupplyChannel.WildeMinerHeavy : SupplyChannel.WildeMiner);

            for (int i = 0; i < yieldCount; i++)
            {
                var grade = RelicLootPicker.PickGrade(channel);
                SpawnAndStockBlock(grade);
            }
            ModContext.Log?.Log($"Expedition courier arrived (tier={tier}) with {yieldCount} sealed block(s) for sale.");
        }

        private static void SpawnAndStockBlock(Domain.SealedGrade grade)
        {
            var category = RelicLootPicker.PickCategory();
            int price = RelicBalance.GetScavengerPrice(grade);
            GameItem item = RelicLootPicker.SpawnSealedBlock(category, grade, price);
            if (item != null)
            {
                PlayerStore.Instance.AddDirectSellingItemToTable(item);
            }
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
