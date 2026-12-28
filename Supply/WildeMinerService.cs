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
        /// 是否已解锁遗物起步套组（兼容旧存档：已买切开机或已解锁 8842 勘探队均视为已解锁）。
        /// </summary>
        public static bool IsStarterUnlocked()
        {
            return RelicSaveData.GetBool(StarterUnlockedKey, false)
                || ModHelper.IsNetworkUpgradeUnlocked(StarterPackUpgradeId)
                || ModHelper.IsNetworkUpgradeUnlocked(MinerUnlockUpgradeId)
                || (PlayerStore.Instance != null && PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.CutterMachine));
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
                        CardSubtitle,
                        () => LocUtil.Get("network_starter_pack_title", "遗物起步套组（切开机 + 封块灯牌）"),
                        () => LocUtil.Get("network_starter_pack_desc", "购置第一台「遗物切开机」与「封块霓虹灯牌」，正式开启遗物发掘与封存块收购渠道；解锁后亦可在博士处复购补买。"),
                        onUnlock: OnStarterPackUnlocked,
                        tab: null,
                        iconKey: ResolveNetworkIconKey(modId, "relic_network_starter"),
                        prerequisites: null,
                        cooldownDays: 0,
                        subtitleLabel: () => LocUtil.Get("network_relic_group_title", "遗物开采"),
                        alreadyBought: () => LocUtil.Get("network_starter_pack_already", "已购入遗物起步套组。"),
                        recommended: true);

                    ModHelper.AddNetworkUpgrade(
                        modId,
                        MinerUnlockUpgradeId,
                        RelicBalance.MinerUnlockCost,
                        CardSubtitle,
                        () => LocUtil.Get("network_miner_unlock_title", "雇佣勘探队渠道（电话 8842）"),
                        () => LocUtil.Get("network_miner_unlock_desc", "向王尔德打通旧时代遗迹勘探队联络线。解锁后立即配发勘探队名片，拨打 8842 即可雇队前往寒星与地脉遗迹打捞封存块；后续可在王尔德处继续升级高阶编队。"),
                        onUnlock: OnMinerNetworkUnlocked,
                        tab: null,
                        iconKey: modId + ":relic_network_miner",
                        prerequisites: new[] { StarterPackUpgradeId },
                        cooldownDays: 0,
                        subtitleLabel: () => LocUtil.Get("network_relic_group_title", "遗物开采"),
                        alreadyBought: () => LocUtil.Get("network_miner_unlock_already", "已打通遗物勘探队联络线。"),
                        recommended: true);

                    ModHelper.AddNetworkUpgrade(
                        modId,
                        MinerUpgrade1Id,
                        RelicBalance.MinerUpgrade1Cost,
                        CardSubtitle,
                        () => LocUtil.Get("network_miner_upgrade_1_title", "探险队扩编：重装运载编队"),
                        () => LocUtil.Get("network_miner_upgrade_1_desc", "为 8842 勘探队扩编重装运载人手与货箱。派遣重装运载编队单趟带回 6-8 块，保底至少 1 块 3 阶及以上，主打走量与材料补全。"),
                        onUnlock: null,
                        tab: null,
                        iconKey: ResolveNetworkIconKey(modId, "relic_network_miner_upgrade_1"),
                        prerequisites: new[] { MinerUnlockUpgradeId },
                        cooldownDays: 0,
                        subtitleLabel: () => LocUtil.Get("network_relic_group_title", "遗物开采"),
                        alreadyBought: () => LocUtil.Get("network_miner_upgrade_1_already", "已解锁重装运载编队。"),
                        recommended: false);

                    ModHelper.AddNetworkUpgrade(
                        modId,
                        MinerUpgrade2Id,
                        RelicBalance.MinerUpgrade2Cost,
                        CardSubtitle,
                        () => LocUtil.Get("network_miner_upgrade_2_title", "探险队特化：深渊特遣编队"),
                        () => LocUtil.Get("network_miner_upgrade_2_desc", "组建直插寒星冰渊与地脉核心的精锐特遣队。派遣深渊编队单趟带回 3-5 块（剔除 1 阶浅层块，大幅提升 4 阶权重，保底至少 2 块 4 阶封存块）。"),
                        onUnlock: null,
                        tab: null,
                        iconKey: ResolveNetworkIconKey(modId, "relic_network_miner_upgrade_2"),
                        prerequisites: new[] { MinerUnlockUpgradeId },
                        cooldownDays: 0,
                        subtitleLabel: () => LocUtil.Get("network_relic_group_title", "遗物开采"),
                        alreadyBought: () => LocUtil.Get("network_miner_upgrade_2_already", "已解锁深渊特遣编队。"),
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
            }
        }

        /// <summary>
        /// 将旧存档已满足的起步套组 / 重装编队条件静默写入人脉解锁列表，不触发发物品回调。
        /// 「累计消费 >= 500 解锁重装编队」仅作为一次性旧档迁移，完成后写入标记，新存档不会再被雇佣消费触发。
        /// </summary>
        private static void BackfillLegacyNetworkUnlocks()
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
            // 两条升级分支互相独立：只买深渊的玩家不应看到重装选项。
            bool hasHeavy = HasMinerUpgrade1();
            bool hasAbyss = HasMinerUpgrade2();
            bool isIntro = client == null || !client.dialedBefore || client.phoneState == StorePhoneClient.PhoneState.Introduction;

            Dialogue askNode = new Dialogue();
            string askText;
            if (hasHeavy && hasAbyss)
            {
                askText = LocUtil.Get("phone_miner_ask_abyss", "老主顾了，这趟派普通小队、重装运载编队，还是直接出动深渊特遣编队？");
            }
            else if (hasHeavy)
            {
                askText = LocUtil.Get("phone_miner_ask_heavy", "老主顾了，这趟按普通小队走，还是直接上重装运载编队？");
            }
            else if (hasAbyss)
            {
                askText = LocUtil.Get("phone_miner_ask_abyss_only", "老主顾了，这趟派普通小队，还是直接出动深渊特遣编队？");
            }
            else
            {
                askText = LocUtil.Get("phone_miner_ask", "说说吧，这趟要派队去一趟吗？");
            }
            askNode.SetText(name, askText);

            string hireText = LocUtil.Get("phone_miner_choice_hire", "派一支普通勘探队，{0} 信用点（3~5 块，2 天后送达）。").Replace("{0}", cost.ToString());
            Dialogue hireNode = new Dialogue();
            hireNode.SetText("PLAYER", hireText);
            askNode.AddChoice(DirectoryMaster.Item("$"), "", "", hireNode, () =>
                TryHireExpedition(client, hireNode, name, cost, tier: 0));

            if (hasHeavy)
            {
                int heavyCost = RelicBalance.MinerHeavyHireCost;
                string heavyText = LocUtil.Get("phone_miner_choice_hire_heavy", "上重装运载编队，{0} 信用点（6~8 块走量货，2 天后送达）。").Replace("{0}", heavyCost.ToString());
                Dialogue heavyNode = new Dialogue();
                heavyNode.SetText("PLAYER", heavyText);
                askNode.AddChoice(DirectoryMaster.Item("$"), "", "", heavyNode, () =>
                    TryHireExpedition(client, heavyNode, name, heavyCost, tier: 1));
            }

            if (hasAbyss)
            {
                int abyssCost = RelicBalance.MinerAbyssHireCost;
                string abyssText = LocUtil.Get("phone_miner_choice_hire_abyss", "出动深渊特遣编队，{0} 信用点（3~5 块高阶精锐货，保底 2 块 4 阶，2 天后送达）。").Replace("{0}", abyssCost.ToString());
                Dialogue abyssNode = new Dialogue();
                abyssNode.SetText("PLAYER", abyssText);
                askNode.AddChoice(DirectoryMaster.Item("$"), "", "", abyssNode, () =>
                    TryHireExpedition(client, abyssNode, name, abyssCost, tier: 2));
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

        private static void TryHireExpedition(StorePhoneClient client, Dialogue choiceNode, string name, int cost, int tier)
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
                // stockType 记录本次实际雇佣档位，不再用累计消费或串行阶梯推断。
                client.stockType = tier;
            }
            RelicSaveData.SetBool(MinerPendingKey, true);
            RelicSaveData.SetBool(MinerHeavyTierKey, tier >= 1);
            RelicSaveData.SetInt(MinerExpeditionTierKey, tier);
            StartingPerkContent.QueueSupplierDelivery(MinerCourierId, DeliveryDelayDays);
            ModContext.Log?.Log($"Expedition hired via phone (tier={tier}, cost={cost}, totalSpent={client?.amountSpent ?? 0}); queued courier delivery.");

            string okText = tier >= 2
                ? LocUtil.Get("phone_miner_hired_abyss_ok", "明白！深渊特遣编队立刻下井直取核心区，两天后把高阶封存块准时送店里。")
                : (tier == 1
                    ? LocUtil.Get("phone_miner_hired_heavy_ok", "行，重装编队这就直插遗迹核心区，两天后准时送货上门。")
                    : LocUtil.Get("phone_miner_hired_ok", "收到，人手这就动身，两天后把货给你送店里。"));
            choiceNode.NextDialogue()
                .SetText(name, okText)
                .SetEndAction((Action)(() => FinishCall(client, hired: true)));
        }

        private static StoreClient CreateMinerCourierClient()
        {
            string displayName = LocUtil.Get("npc_relic_miner_crew_name", "遗物勘探队");
            int tier = RelicSaveData.GetInt(
                MinerExpeditionTierKey,
                RelicSaveData.GetBool(MinerHeavyTierKey, false) ? 1 : 0);
            int yieldCount = RelicLootPicker.PickMinerYieldCount(tier);
            RelicSaveData.SetBool(MinerPendingKey, false);
            RelicSaveData.SetBool(MinerHeavyTierKey, false);
            RelicSaveData.SetInt(MinerExpeditionTierKey, 0);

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

            int spawned = 0;

            // 先写入保底的高阶封存块，再按对应渠道随机补齐剩余数量
            if (tier >= 2)
            {
                int guaranteedGrade4 = Math.Min(2, yieldCount);
                for (int i = 0; i < guaranteedGrade4; i++)
                {
                    SpawnAndStockBlock(Domain.SealedGrade.Grade4);
                    spawned++;
                }
            }
            else if (tier == 1 && yieldCount > 0)
            {
                Domain.SealedGrade picked = RelicLootPicker.PickGrade(channel);
                if (picked < Domain.SealedGrade.Grade3)
                {
                    // 重装档 3/4 阶权重为 35%/20%，保底时按 20/(35+20)≈36% 判 4 阶。
                    picked = RelicLootPicker.RollPercent(36) ? Domain.SealedGrade.Grade4 : Domain.SealedGrade.Grade3;
                }
                SpawnAndStockBlock(picked);
                spawned++;
            }

            for (int i = spawned; i < yieldCount; i++)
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
