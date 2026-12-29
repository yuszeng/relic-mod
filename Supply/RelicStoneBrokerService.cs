using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;
using RelicArchive.Story;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RelicArchive.Supply
{
    /// <summary>
    /// 地下切石掮客（双周白天赌石局）：
    /// 1. 王尔德人脉两阶段解锁：基础渠道（600）发放名片 9808，高阶暗标席位（2000）开放高阶场；
    /// 2. 拨打 9808 预约次日白天营业时段到访（冷却 14 天），来访次数单双轮换寒星冰块/地脉土块；
    /// 3. 预约当日写入确定性种子，三选一封块、皮壳台词暗示（60% 准确 / 40% 烟雾弹）、
    ///    掮客随机多嘴干扰（50% 真话 / 50% 反话）、±10% 现场浮动回购价与第二刀产出全部由固定种子锁定，杜绝 SL；
    /// 4. 高波动「一刀穷、一刀富」：低档保留极小概率越级捡漏（传世/孤品），高档切垮同样无保底，第二刀直报核心战利品名。
    /// </summary>
    internal static class RelicStoneBrokerService
    {
        public const string BrokerUnlockUpgradeId = "relic_stone_broker_unlock";
        public const string BrokerVipUpgradeId = "relic_stone_broker_vip";
        public const string BrokerVisitorId = "relic_stone_broker_visitor";
        public const long BrokerPhoneNumber = 9808L;

        private const string CardSubtitle = "RelicMining";
        private const string BrokerDialogKey = "relic_stone_broker_dialog";
        private const string BrokerLocId = "relic_stone_broker_name";
        private const string BrokerCardOpenSpriteKey = "relic_card_stone_broker_open";
        private const string CardWindowId = "relic_stone_broker_card_info";
        private const string ShowcaseWindowId = "relic_stone_broker_showcase";

        // 12 种 64×64 高密度压缩赌石大封块贴图键（普通场 3 档 + 高阶暗标 3 档 × 冰/土）
        private static readonly string[] IceNormalBlockSpriteKeys =
        {
            "relic_broker_ice_normal_1",
            "relic_broker_ice_normal_2",
            "relic_broker_ice_normal_3",
        };

        private static readonly string[] IceVipBlockSpriteKeys =
        {
            "relic_broker_ice_vip_1",
            "relic_broker_ice_vip_2",
            "relic_broker_ice_vip_3",
        };

        private static readonly string[] EarthNormalBlockSpriteKeys =
        {
            "relic_broker_earth_normal_1",
            "relic_broker_earth_normal_2",
            "relic_broker_earth_normal_3",
        };

        private static readonly string[] EarthVipBlockSpriteKeys =
        {
            "relic_broker_earth_vip_1",
            "relic_broker_earth_vip_2",
            "relic_broker_earth_vip_3",
        };

        // 存档键（RelicSaveData 自动加 "relic_" 前缀）
        private const string VisitCountKey = "stone_broker_visit_count";
        private const string LastCallDayKey = "stone_broker_last_call_day";
        private const string PendingKey = "stone_broker_pending";
        private const string PendingVipKey = "stone_broker_pending_vip";
        private const string SeedKey = "stone_broker_seed";
        private const string SaveSaltKey = "stone_broker_save_salt";

        private static bool networkRegistered;
        private static bool dialogRegistered;
        private static GameObject brokerCardPanel;
        private static TMP_Text brokerCardStatusText;
        private static readonly List<GameItem> ActiveCounterStones = new List<GameItem>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            networkRegistered = false;
            dialogRegistered = false;
            brokerCardPanel = null;
            brokerCardStatusText = null;
            ActiveCounterStones.Clear();
        }

        private enum WindowState
        {
            Bust = 0,
            Flat = 1,
            Surge = 2
        }

        private enum SecondCutOutcome
        {
            TotalBust = 0,
            Bust = 1,
            Solid = 2,
            Upgrade = 3,
            Miracle = 4,
            Jackpot = 5
        }

        private sealed class RewardSpec
        {
            public string RelicId;
            public RelicQuality Quality;
            public int AgingNights;
            public bool FullCharges;
        }

        private sealed class StoneSlot
        {
            public int TierIndex;
            public int Price;
            public WindowState Window;
            public SecondCutOutcome Outcome;
            public string ClueKey;
            public string ClueFallback;
            public int BuybackPrice;
            public int BuybackJitterPct;
            public List<RewardSpec> Rewards = new List<RewardSpec>();
        }

        private sealed class SessionData
        {
            public int VisitNumber;
            public bool IsVip;
            public RelicCategory Faction;
            public StoneSlot[] Stones;
            public string ChatterKey;
            public string ChatterFallback;
            public string ChatterLetter;
        }

        private sealed class DeliveredSummary
        {
            public int Count;
            public string HighlightName;
            public bool HasBrokerExclusive;
            public bool HasTop;
            public bool HasCounterfeitHigh;
        }

        public static void Init(Harmony harmony)
        {
            if (harmony != null)
            {
                try
                {
                    var nameMethod = AccessTools.Method(typeof(LocHelper), nameof(LocHelper.GetLocalizedClientName), new[] { typeof(string) });
                    if (nameMethod != null)
                    {
                        harmony.Patch(nameMethod, prefix: new HarmonyMethod(typeof(RelicStoneBrokerService), nameof(ClientNamePrefix)));
                    }
                }
                catch (Exception ex)
                {
                    ModContext.Log?.Error("RelicStoneBrokerService ClientNamePrefix patch failed: " + ex);
                }
            }

            RegisterDialogAndVisitorOnce();
        }

        public static void Shutdown()
        {
            ClearCounterStones();
            CloseStoneShowcaseWindow();
            networkRegistered = false;
            brokerCardPanel = null;
            brokerCardStatusText = null;
        }

        private static bool ClientNamePrefix(string key, ref string __result)
        {
            if (key == BrokerLocId)
            {
                __result = LocUtil.Get("npc_relic_stone_broker_name", "黑市原石掮客");
                return false;
            }
            return true;
        }

        private static void RegisterDialogAndVisitorOnce()
        {
            if (StoreClientListDict.storeClientDict != null &&
                !StoreClientListDict.storeClientDict.ContainsKey(BrokerVisitorId))
            {
                StoreClientListDict.storeClientDict[BrokerVisitorId] = CreateBrokerClient;
            }

            if (dialogRegistered)
            {
                return;
            }

            if (PhoneClientList.DialogFuncs != null && !PhoneClientList.DialogFuncs.ContainsKey(BrokerDialogKey))
            {
                PhoneClientList.DialogFuncs[BrokerDialogKey] = BuildPhoneDialog;
            }
            dialogRegistered = true;
        }

        public static bool HasUnlock()
        {
            return ModHelper.IsNetworkUpgradeUnlocked(BrokerUnlockUpgradeId);
        }

        public static bool HasVipUpgrade()
        {
            return ModHelper.IsNetworkUpgradeUnlocked(BrokerVipUpgradeId);
        }

        public static bool IsBookableNow(out bool nextIsIce)
        {
            int nextVisit = RelicSaveData.GetInt(VisitCountKey, 0) + 1;
            nextIsIce = GetFactionForVisit(nextVisit) == RelicCategory.TechIce;
            if (!HasUnlock() || RelicSaveData.GetBool(PendingKey, false))
            {
                return false;
            }
            return GetCooldownDaysRemaining(GetCurrentPhoneClient()) <= 0;
        }

        private static string ResolveNetworkIconKey(string modId, string preferredKey)
        {
            return ModContext.TryGetModSprite(preferredKey, out _)
                ? modId + ":" + preferredKey
                : modId + ":relic_network_miner";
        }

        /// <summary>
        /// 仅在存档加载后或新游戏开始后调用（切勿在 OnEnable 中调用）。
        /// </summary>
        public static void RegisterNetworkUpgrades()
        {
            RegisterDialogAndVisitorOnce();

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
                        BrokerUnlockUpgradeId,
                        RelicBalance.StoneBrokerUnlockCost,
                        CardSubtitle,
                        () => LocUtil.Get("network_stone_broker_unlock_title", "地下赌石人脉"),
                        () => LocUtil.Get("network_stone_broker_unlock_desc", "向王尔德打通黑市原石掮客联络线。解锁后发放名片（9808），每 14 天可约掮客次日白天带料上门现切；寒星原冰与地脉原石单双轮换。"),
                        onUnlock: OnBrokerUnlocked,
                        tab: null,
                        iconKey: ResolveNetworkIconKey(modId, "relic_network_stone_broker"),
                        prerequisites: new[] { WildeMinerService.StarterPackUpgradeId },
                        cooldownDays: 0,
                        subtitleLabel: () => LocUtil.Get("network_relic_group_title", "遗物勘探"),
                        alreadyBought: () => LocUtil.Get("network_stone_broker_unlock_already", "已打通地下赌石人脉。"),
                        recommended: false);

                    ModHelper.AddNetworkUpgrade(
                        modId,
                        BrokerVipUpgradeId,
                        RelicBalance.StoneBrokerVipUnlockCost,
                        CardSubtitle,
                        () => LocUtil.Get("network_stone_broker_vip_title", "高阶暗标资格"),
                        () => LocUtil.Get("network_stone_broker_vip_desc", "获得黑市原石掮客的高阶暗标拿货资格。拨打 9808 预约时新增高阶暗标料（750 / 1200 / 1800），同时保留常规毛料选项。"),
                        onUnlock: null,
                        tab: null,
                        iconKey: ResolveNetworkIconKey(modId, "relic_network_stone_broker_vip"),
                        prerequisites: new[] { BrokerUnlockUpgradeId },
                        cooldownDays: 0,
                        subtitleLabel: () => LocUtil.Get("network_relic_group_title", "遗物勘探"),
                        alreadyBought: () => LocUtil.Get("network_stone_broker_vip_already", "已解锁高阶暗标资格。"),
                        recommended: false);

                    networkRegistered = true;
                }
                catch (Exception ex)
                {
                    ModContext.Log?.Error("RelicStoneBrokerService RegisterNetworkUpgrades failed: " + ex);
                }
            }

            if (HasUnlock())
            {
                EnsurePhoneClientRegistered();
            }
        }

        private static void OnBrokerUnlocked()
        {
            EnsurePhoneClientRegistered();
            try
            {
                if (PlayerStore.Instance == null)
                {
                    return;
                }
                if (!PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.StoneBrokerCard))
                {
                    GameItem card = DirectoryMaster.Item(RelicItemIds.StoneBrokerCard);
                    if (card != null)
                    {
                        GeneralHelper.SetItemOwned(card, true);
                        GraphNodeStorage backTable = EmporiumEntry.Instance?.backInvinvElement;
                        if (backTable != null)
                        {
                            GraphUtils.EmporiumTryAdd(backTable, card);
                        }
                        else
                        {
                            GraphUtils.EmporiumTryAdd(card);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicStoneBrokerService OnBrokerUnlocked grant card failed: " + ex);
            }
        }

        public static GameItem CreateStoneBrokerCard()
        {
            GameItem card = ItemDirectory.CreateEmptyItem();
            ModContext.ApplySpriteWithFallback(card, RelicItemIds.StoneBrokerCard, "Items/items_misc", "card_mining", 2, 1);
            card.name = LocUtil.Get("item_relic_card_stone_broker_name", "原石掮客名片");
            card.shortDescription = LocUtil.Get("item_relic_card_stone_broker_desc", "联络号码：9808。点击查看下批轮换毛料（寒星原冰/地脉原石单双轮换）、冷却进度与两刀博弈规则。");
            card.flavorText = LocUtil.Get("item_relic_card_stone_broker_flavor", "“一刀看相，二刀定音。买定离手，神仙难救。”");
            card.unitValue = 0L;
            card.canActivateSlotItemFunc = (_, __, ___) => true;
            card.mayActivateSlotItemFunc = (_, __, ___) => true;
            card.SetGameItemType("DOCUMENT");
            AudioHelper.InitCartonCard(card);
            card.EnableTag("IMPORTANT_TAG");
            card.onActivateSlotItemFunc = (_, __, ___) => OpenBrokerCardPanel();
            return card;
        }

        private static void OpenBrokerCardPanel()
        {
            PaperUIManager pm = PaperUIManager.Instance;
            if (pm != null && pm.cardMining != null)
            {
                if (brokerCardPanel == null)
                {
                    brokerCardPanel = CreateBrokerCardPanel(pm);
                }

                if (brokerCardPanel != null)
                {
                    RefreshBrokerCardStatusText();
                    brokerCardPanel.SetActive(true);
                    return;
                }
            }

            OpenBrokerCardInfoFallback();
        }

        private static GameObject CreateBrokerCardPanel(PaperUIManager pm)
        {
            Transform parent = pm.cardMining.transform.parent != null
                ? pm.cardMining.transform.parent
                : (pm.paperUIGroup != null ? pm.paperUIGroup.transform : pm.transform);

            GameObject panel = UnityEngine.Object.Instantiate(pm.cardMining, parent);
            panel.name = "RelicCardStoneBrokerPanel";
            panel.SetActive(false);

            foreach (Button btn in panel.GetComponentsInChildren<Button>(true))
            {
                btn.onClick.AddListener(() =>
                {
                    panel.SetActive(false);
                });
            }

            TMP_Text templateText = null;
            if (ModContext.TryGetModSprite(BrokerCardOpenSpriteKey, out Sprite openSprite))
            {
                foreach (TMP_Text tmp in panel.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (templateText == null)
                    {
                        templateText = tmp;
                    }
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

                    // 在放大名片底部挂一条简洁的实时轮换/冷却状态栏
                    if (templateText != null)
                    {
                        GameObject statusObj = UnityEngine.Object.Instantiate(templateText.gameObject, targetImage.transform);
                        statusObj.name = "BrokerCardLiveStatus";
                        statusObj.SetActive(true);
                        brokerCardStatusText = statusObj.GetComponent<TMP_Text>();
                        if (brokerCardStatusText != null)
                        {
                            brokerCardStatusText.alignment = TextAlignmentOptions.Center;
                            brokerCardStatusText.fontSize = 16f;
                            brokerCardStatusText.color = new Color(0.96f, 0.88f, 0.66f, 1f);
                            RectTransform rt = brokerCardStatusText.rectTransform;
                            if (rt != null)
                            {
                                rt.anchorMin = new Vector2(0.06f, 0f);
                                rt.anchorMax = new Vector2(0.94f, 0f);
                                rt.pivot = new Vector2(0.5f, 1f);
                                rt.anchoredPosition = new Vector2(0f, -8f);
                                rt.sizeDelta = new Vector2(0f, 34f);
                            }
                        }
                    }
                }
            }

            return panel;
        }

        private static void RefreshBrokerCardStatusText()
        {
            if (brokerCardStatusText == null)
            {
                return;
            }

            int nextVisit = RelicSaveData.GetInt(VisitCountKey, 0) + 1;
            string factionLabel = GetFactionName(GetFactionForVisit(nextVisit));
            int daysLeft = GetCooldownDaysRemaining(GetCurrentPhoneClient());
            bool pending = RelicSaveData.GetBool(PendingKey, false);

            string statusPart;
            if (pending)
            {
                statusPart = LocUtil.Get("ui_broker_card_pending", "状态：已预约，将于次日白天营业时段到店。");
            }
            else if (daysLeft > 0)
            {
                statusPart = LocUtil.Format("ui_broker_card_cooldown", "状态：冷却中，剩余 {0} 天。", daysLeft);
            }
            else
            {
                statusPart = LocUtil.Get("ui_broker_card_ready", "状态：可拨打 9808 预约。");
            }

            brokerCardStatusText.text = LocUtil.Format("ui_broker_card_next", "下批轮换：{0}", factionLabel)
                + "  |  " + statusPart;
        }

        private static void OpenBrokerCardInfoFallback()
        {
            if (CustomUIManager.Instance == null)
            {
                return;
            }

            int nextVisit = RelicSaveData.GetInt(VisitCountKey, 0) + 1;
            RelicCategory nextFaction = GetFactionForVisit(nextVisit);
            string factionLabel = GetFactionName(nextFaction);
            int daysLeft = GetCooldownDaysRemaining(GetCurrentPhoneClient());
            bool pending = RelicSaveData.GetBool(PendingKey, false);

            string title = LocUtil.Get("ui_broker_card_title", "切石掮客名片 · 9808");
            CustomUIBuilder builder = CustomUIManager.Instance.CreateWindow(
                CardWindowId,
                title,
                "overlay",
                style: CustomUIManager.Style.Machinery);
            builder.SetSize(400f, 260f)
                .SetDraggable(true)
                .SetCloseOnEscape();

            builder.AddHeader(LocUtil.Format("ui_broker_card_next", "下批轮换：{0}", factionLabel));
            if (pending)
            {
                builder.AddLabel("<color=#FFD166>" + LocUtil.Get("ui_broker_card_pending", "状态：已预约，将于次日白天营业时段到店。") + "</color>");
            }
            else if (daysLeft > 0)
            {
                builder.AddLabel("<color=#FF9F1C>" + LocUtil.Format("ui_broker_card_cooldown", "状态：冷却中，剩余 {0} 天。", daysLeft) + "</color>");
            }
            else
            {
                builder.AddLabel("<color=#6BCB77>" + LocUtil.Get("ui_broker_card_ready", "状态：可拨打 9808 预约。") + "</color>");
            }

            builder.AddSeparator();
            builder.AddLabel(LocUtil.Get("ui_broker_card_rules",
                "· 轮换规则：奇数次为寒星冰块专场，偶数次为地脉土块专场。\n" +
                "· 三选一封块：普通场 250 / 450 / 700；高阶暗标 750 / 1200 / 1800。\n" +
                "· 看皮听音：每块大封块附带皮壳与手感描述（含真假暗语）。\n" +
                "· 第一刀（开窗）：判定垮相/平相/涨相并报出回购价。\n" +
                "· 第二刀（全开）：一刀穷一刀富——小石也能爆重器，王石照样会切垮。"));

            builder.Center();
            builder.Show();
        }

        private static StorePhoneClient GetCurrentPhoneClient()
        {
            if (PlayerStore.Instance?.PhoneClientDict != null &&
                PlayerStore.Instance.PhoneClientDict.TryGetValue(BrokerPhoneNumber, out StorePhoneClient client))
            {
                return client;
            }
            return null;
        }

        private static void EnsurePhoneClientRegistered()
        {
            try
            {
                RegisterDialogAndVisitorOnce();

                if (PlayerStore.Instance == null || PlayerStore.Instance.PhoneClientDict == null)
                {
                    return;
                }

                string displayName = LocUtil.Get("npc_relic_stone_broker_name", "地下切石掮客");
                if (!PlayerStore.Instance.PhoneClientDict.TryGetValue(BrokerPhoneNumber, out StorePhoneClient client) || client == null)
                {
                    client = new StorePhoneClient
                    {
                        phoneClientType = StorePhoneClient.PhoneClientType.Supplier,
                        displayName = displayName,
                        locID = BrokerLocId,
                        dialogFuncId = BrokerDialogKey,
                        cooldownDuration = RelicBalance.StoneBrokerCooldownDays,
                        phoneState = StorePhoneClient.PhoneState.Introduction
                    };
                    PlayerStore.Instance.PhoneClientDict[BrokerPhoneNumber] = client;
                    ModContext.Log?.Log("Registered Stone Broker phone contact: " + BrokerPhoneNumber);
                }
                else
                {
                    client.dialogFuncId = BrokerDialogKey;
                    client.cooldownDuration = RelicBalance.StoneBrokerCooldownDays;
                    client.locID = BrokerLocId;
                    client.displayName = displayName;
                    if (client.phoneState == StorePhoneClient.PhoneState.NotResponding)
                    {
                        client.phoneState = StorePhoneClient.PhoneState.Introduction;
                    }
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicStoneBrokerService EnsurePhoneClientRegistered failed: " + ex);
            }
        }

        private static int GetCurrentDay()
        {
            return StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
        }

        private static int GetCooldownDaysRemaining(StorePhoneClient client)
        {
            int cd = RelicBalance.StoneBrokerCooldownDays;
            int lastCallDay = RelicSaveData.GetInt(LastCallDayKey, -9999);
            int byDay = 0;
            if (lastCallDay > -999)
            {
                int elapsed = GetCurrentDay() - lastCallDay;
                if (elapsed >= 0 && elapsed < cd)
                {
                    byDay = cd - elapsed;
                }
            }

            int byClient = (client != null && client.phoneState == StorePhoneClient.PhoneState.Cooldown)
                ? Math.Max(0, client.currentCooldown)
                : 0;

            return Math.Max(byDay, byClient);
        }

        private static void ResetCooldown(StorePhoneClient client)
        {
            RelicSaveData.SetInt(LastCallDayKey, -9999);
            if (client != null)
            {
                client.currentCooldown = 0;
                client.phoneState = StorePhoneClient.PhoneState.Regular;
            }
        }

        private static RelicCategory GetFactionForVisit(int visitNumber)
        {
            // 奇数次=寒星冰块，偶数次=地脉土块
            return (visitNumber % 2 == 1) ? RelicCategory.TechIce : RelicCategory.HistoryEarth;
        }

        private static string GetFactionName(RelicCategory category)
        {
            return category == RelicCategory.TechIce
                ? LocUtil.Get("broker_faction_ice", "寒星原冰")
                : LocUtil.Get("broker_faction_earth", "地脉原石");
        }

        private static Dialogue BuildPhoneDialog(StorePhoneClient client)
        {
            string name = LocUtil.Get("npc_relic_stone_broker_name", "黑市原石掮客");
            Dialogue dialogue = new Dialogue();

            if (RelicSaveData.GetBool(PendingKey, false))
            {
                int bookedVisit = RelicSaveData.GetInt(VisitCountKey, 0) + 1;
                string bookedFaction = GetFactionName(GetFactionForVisit(bookedVisit));
                dialogue.SetText(name, LocUtil.Format("phone_broker_pending", "急什么，明天白天营业我就带着「{0}」登门。", bookedFaction))
                    .SetEndAction((Action)EndCall);
                return dialogue;
            }

            int daysLeft = GetCooldownDaysRemaining(client);
            if (daysLeft > 0)
            {
                int nextVisit = RelicSaveData.GetInt(VisitCountKey, 0) + 1;
                string nextFaction = GetFactionName(GetFactionForVisit(nextVisit));
                dialogue.SetText(name, LocUtil.Format("phone_broker_cooldown", "这批原石刚切完，下批好料还在攒着。再等 {0} 天吧，下次轮到「{1}」。", daysLeft, nextFaction))
                    .SetEndAction((Action)EndCall);
                return dialogue;
            }

            int upcomingVisit = RelicSaveData.GetInt(VisitCountKey, 0) + 1;
            string upcomingFaction = GetFactionName(GetFactionForVisit(upcomingVisit));
            bool hasVip = HasVipUpgrade();
            bool isIntro = client == null || !client.dialedBefore || client.phoneState == StorePhoneClient.PhoneState.Introduction;

            Dialogue askNode = new Dialogue();
            string askText = hasVip
                ? LocUtil.Format("phone_broker_ask_vip", "下一批轮到「{0}」。要我明天带常规毛料，还是高阶暗标料上门？", upcomingFaction)
                : LocUtil.Format("phone_broker_ask", "下一批轮到「{0}」。要我明天白天带三块大毛料登门吗？", upcomingFaction);
            askNode.SetText(name, askText);

            string normalChoice = LocUtil.Get("phone_broker_choice_normal", "预约常规毛料（250 / 450 / 700，次日白天带料上门）。");
            Dialogue normalNode = new Dialogue();
            normalNode.SetText("PLAYER", normalChoice);
            askNode.AddChoice(DirectoryMaster.Item("$"), "", "", normalNode, () =>
                BookAppointment(client, normalNode, name, isVip: false, upcomingVisit, upcomingFaction));

            if (hasVip)
            {
                string vipChoice = LocUtil.Get("phone_broker_choice_vip", "预约高阶暗标料（750 / 1200 / 1800，次日白天带料上门）。");
                Dialogue vipNode = new Dialogue();
                vipNode.SetText("PLAYER", vipChoice);
                askNode.AddChoice(DirectoryMaster.Item("$"), "", "", vipNode, () =>
                    BookAppointment(client, vipNode, name, isVip: true, upcomingVisit, upcomingFaction));
            }

            Dialogue hangNode = new Dialogue();
            hangNode.SetText("PLAYER", LocUtil.Get("phone_broker_choice_hangup", "改天再约，先挂了。"));
            askNode.AddChoice(DirectoryMaster.Item("$"), "", "", hangNode, () =>
            {
                hangNode.NextDialogue()
                    .SetText(name, LocUtil.Format("phone_broker_bye", "行，下场还是「{0}」，想赌手气随时打来。", upcomingFaction))
                    .SetEndAction((Action)(() => FinishCall(client, booked: false)));
            });

            if (!isIntro && PhoneUIManager.Instance != null && PhoneUIManager.Instance.isQuickDialCall)
            {
                return askNode;
            }

            if (isIntro)
            {
                dialogue.SetText(name, LocUtil.Get("phone_broker_intro1", "喂？王尔德递的话吧？规矩简单：双周开局，白天进店，不走夜场。"))
                    .NextDialogue()
                    .SetText(name, LocUtil.Get("phone_broker_intro2", "我摆三块特制大封块，你挑一块买断。第一刀开窗报价，第二刀全开定输赢。"))
                    .SetNextDialogue(askNode);
            }
            else
            {
                dialogue.SetText(name, LocUtil.Get("phone_broker_regular1", "喂？手又痒了？"))
                    .SetNextDialogue(askNode);
            }

            return dialogue;
        }

        private static void BookAppointment(StorePhoneClient client, Dialogue choiceNode, string name, bool isVip, int upcomingVisit, string upcomingFaction)
        {
            int today = GetCurrentDay();
            int saveSalt = RelicSaveData.GetInt(SaveSaltKey, 0);
            if (saveSalt == 0)
            {
                saveSalt = UnityEngine.Random.Range(1, 99991);
                RelicSaveData.SetInt(SaveSaltKey, saveSalt);
            }

            int seed = today * 1009 + upcomingVisit * 97 + saveSalt;
            RelicSaveData.SetBool(PendingKey, true);
            RelicSaveData.SetBool(PendingVipKey, isVip);
            RelicSaveData.SetInt(LastCallDayKey, today);
            RelicSaveData.SetInt(SeedKey, seed);

            // 直接调用 QueueFuturClient(..., 1)，保证严格在次日白天营业时段到访
            PlayerStore.Instance?.QueueFuturClient(BrokerVisitorId, 1);

            ModContext.Log?.Log($"Stone Broker booked (visit={upcomingVisit}, vip={isVip}, day={today}, seed={seed}).");

            string fieldLabel = isVip
                ? LocUtil.Get("broker_field_vip", "高阶暗标料")
                : LocUtil.Get("broker_field_normal", "常规毛料");
            string nextAfterFaction = GetFactionName(GetFactionForVisit(upcomingVisit + 1));

            choiceNode.NextDialogue()
                .SetText(name, LocUtil.Format("phone_broker_booked_ok", "成交！明天白天营业我带着「{0} · {1}」登门。备足现金，挑块时付钱。对了，这批之后下次轮到「{2}」。", upcomingFaction, fieldLabel, nextAfterFaction))
                .SetEndAction((Action)(() => FinishCall(client, booked: true)));
        }

        private static void FinishCall(StorePhoneClient client, bool booked)
        {
            if (client != null)
            {
                client.dialedBefore = true;
                if (booked)
                {
                    client.cooldownDuration = RelicBalance.StoneBrokerCooldownDays;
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

        public static StoreClient CreateDebugBrokerClient(bool isVip)
        {
            int nextVisit = RelicSaveData.GetInt(VisitCountKey, 0) + 1;
            int seed = UnityEngine.Random.Range(1, int.MaxValue);
            return BuildBrokerVisitorClient(nextVisit, isVip, seed);
        }

        private static StoreClient CreateBrokerClient()
        {
            int nextVisit = RelicSaveData.GetInt(VisitCountKey, 0) + 1;
            bool isVip = RelicSaveData.GetBool(PendingVipKey, false);
            int seed = RelicSaveData.GetInt(SeedKey, nextVisit * 97 + GetCurrentDay() * 1009);

            RelicSaveData.SetBool(PendingKey, false);
            RelicSaveData.SetBool(PendingVipKey, false);
            RelicSaveData.SetInt(VisitCountKey, nextVisit);

            return BuildBrokerVisitorClient(nextVisit, isVip, seed);
        }

        private static StoreClient BuildBrokerVisitorClient(int visitNumber, bool isVip, int seed)
        {
            string speaker = LocUtil.Get("npc_relic_stone_broker_name", "黑市原石掮客");
            RelicCategory faction = GetFactionForVisit(visitNumber);
            SessionData session = GenerateSession(seed, isVip, faction, visitNumber);

            StoreClient client = new StoreClient();
            client.identifier = BrokerVisitorId;
            client.displayName = speaker;
            client.spriteName = SpriteDict.GetShadyMerchantSpriteName();
            client.clientFaction = "FACTION_UPPER_LEVEL";
            StoreClientFactionSetup.InitUpperLevelCitizen(client);
            client.clientIntent = StoreClient.ClientIntent.DIALOGUE;
            client.dismissable = false;
            client.isOfferWholesale = false;
            client.isBargainAvailable = false;
            client.acceptRetailMarkup = false;
            client.tradeReputationMultiplier = 0.0;

            string fieldLabel = isVip
                ? LocUtil.Get("broker_field_vip", "高阶暗标料")
                : LocUtil.Get("broker_field_normal", "常规毛料");
            string factionLabel = GetFactionName(faction);

            Dialogue intro = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                speaker,
                LocUtil.Format("broker_visit_intro1", "哟，老板！今天给你带来的是「{0} · {1}」。", factionLabel, fieldLabel),
                LocUtil.Get("broker_visit_intro2", "规矩照旧：三块大毛料我都摆到你前柜台上了，听我给你逐块说说皮壳和手感，心里有数再落锤。"));
            intro.SetEndAction(() => PlaceCounterStones(session));
            intro.SetNextDialogue(BuildSelectionNode(speaker, session, includeStoneLines: true));

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static string GetTierDisplayName(int tierIndex)
        {
            switch (tierIndex)
            {
                case 0: return LocUtil.Get("broker_tier_small", "小料");
                case 1: return LocUtil.Get("broker_tier_mid", "中料");
                default: return LocUtil.Get("broker_tier_king", "王料");
            }
        }

        private static GameItem BuildCounterStoneItem(SessionData session, StoneSlot stone, string tierName, int gridSize)
        {
            string spriteKey = GetStoneSpriteKey(session.Faction, session.IsVip, stone.TierIndex);
            string factionLabel = GetFactionName(session.Faction);
            string clue = LocUtil.Get(stone.ClueKey, stone.ClueFallback);

            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Format("broker_stone_item_name", "{0} · {1}（{2} 信用点）", tierName, factionLabel, stone.Price));
            ModContext.ApplySpriteWithFallback(item, spriteKey, "Items/items_misc", "card_mining", gridSize, gridSize);
            item.SetShape(new GridShapeBuilder(gridSize, gridSize).SetDataFill(gridSize, gridSize, 1));
            item.shortDescription = clue;
            item.flavorText = LocUtil.Format("broker_stone_item_flavor", "买断价：{0} 信用点", stone.Price);
            item.unitValue = stone.Price;
            item.SetGameItemType(RelicItemIds.TypeRelic);
            item.mayInventoryRemoveItemFunc = (_, __) => false;
            item.mayActivateSlotItemFunc = (_, __, ___) => false;
            item.canActivateSlotItemFunc = (_, __, ___) => false;
            GeneralHelper.SetItemOwned(item, false);
            item.SyncModifiedState();
            return item;
        }

        private static void PlaceCounterStones(SessionData session)
        {
            ClearCounterStones();
            if (session == null || PlayerStore.Instance == null || EmporiumEntry.Instance?.frontInvinvElement == null)
            {
                return;
            }

            try
            {
                for (int i = 0; i < 3; i++)
                {
                    StoneSlot stone = session.Stones[i];
                    string tierName = GetTierDisplayName(i);

                    // 优先按 4×4（64×64 原图比例）摆上前柜台；若柜台较满则退回 2×2 确保三块都摆得下
                    GameItem item = BuildCounterStoneItem(session, stone, tierName, 4);
                    if (PlayerStore.Instance.TryAddDirectSellingItemToTable(item, isOwend: false))
                    {
                        ActiveCounterStones.Add(item);
                        continue;
                    }

                    item = BuildCounterStoneItem(session, stone, tierName, 2);
                    if (PlayerStore.Instance.TryAddDirectSellingItemToTable(item, isOwend: false))
                    {
                        ActiveCounterStones.Add(item);
                    }
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicStoneBrokerService PlaceCounterStones failed: " + ex);
            }
        }

        private static void ClearCounterStones()
        {
            foreach (GameItem stone in ActiveCounterStones)
            {
                if (stone == null)
                {
                    continue;
                }
                try
                {
                    stone.parentInventory?.Expel(stone);
                    stone.Destroy();
                }
                catch
                {
                }
            }
            ActiveCounterStones.Clear();
        }

        private static string GetStoneSpriteKey(RelicCategory faction, bool isVip, int tierIndex)
        {
            int idx = Math.Max(0, Math.Min(2, tierIndex));
            if (faction == RelicCategory.TechIce)
            {
                return isVip ? IceVipBlockSpriteKeys[idx] : IceNormalBlockSpriteKeys[idx];
            }
            return isVip ? EarthVipBlockSpriteKeys[idx] : EarthNormalBlockSpriteKeys[idx];
        }

        private static void OpenStoneShowcaseWindow(SessionData session, int selectedTier = -1)
        {
            if (session == null || CustomUIManager.Instance == null)
            {
                return;
            }

            try
            {
                string fieldLabel = session.IsVip
                    ? LocUtil.Get("broker_field_vip", "高阶暗标场")
                    : LocUtil.Get("broker_field_normal", "普通切石场");
                string factionLabel = GetFactionName(session.Faction);
                string title = LocUtil.Format("ui_broker_showcase_title", "{0} · {1}", fieldLabel, factionLabel);

                CustomUIBuilder builder = CustomUIManager.Instance.CreateWindow(
                    ShowcaseWindowId,
                    title,
                    "overlay",
                    style: CustomUIManager.Style.Machinery);
                builder.SetSize(450f, selectedTier < 0 ? 360f : 220f)
                    .SetDraggable(true)
                    .SetCloseOnEscape();

                for (int i = 0; i < 3; i++)
                {
                    StoneSlot stone = session.Stones[i];
                    if (selectedTier >= 0 && selectedTier != i)
                    {
                        continue;
                    }

                    string letter = i == 0 ? "A" : (i == 1 ? "B" : "C");
                    string spriteKey = GetStoneSpriteKey(session.Faction, session.IsVip, i);

                    builder.BeginRow(10f, TextAnchor.MiddleLeft);
                    if (ModContext.TryGetModSprite(spriteKey, out Sprite sp) && sp != null)
                    {
                        builder.AddImage(sp, 64f, 64f);
                    }

                    string clue = LocUtil.Get(stone.ClueKey, stone.ClueFallback);
                    string line = $"<color=#FFD166>[{letter}] {stone.Price}</color>  {clue}";
                    builder.AddLabel(line);
                    builder.End();

                    if (selectedTier < 0 && i < 2)
                    {
                        builder.AddSeparator();
                    }
                }

                if (selectedTier < 0 && !string.IsNullOrEmpty(session.ChatterKey))
                {
                    builder.AddSeparator();
                    string chatterBody = LocUtil.Format(session.ChatterKey, session.ChatterFallback, session.ChatterLetter);
                    string chatterLine = LocUtil.Format("broker_chatter_prefix", "掮客压低声音：「{0}」", chatterBody);
                    builder.AddLabel($"<color=#D6C3A5>{chatterLine}</color>");
                }

                builder.SetPosition(new Vector2(-210f, 65f));
                builder.Show();
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicStoneBrokerService OpenStoneShowcaseWindow failed: " + ex);
            }
        }

        private static void CloseStoneShowcaseWindow()
        {
            CustomUIManager.Instance?.CloseWindow(ShowcaseWindowId);
        }

        private static Dialogue BuildSelectionNode(string speaker, SessionData session, bool includeStoneLines = true)
        {
            Dialogue start = new Dialogue();
            Dialogue menu;

            if (includeStoneLines)
            {
                List<string> lines = new List<string>();
                for (int i = 0; i < 3; i++)
                {
                    StoneSlot stone = session.Stones[i];
                    string tierName = GetTierDisplayName(i);
                    string clue = LocUtil.Get(stone.ClueKey, stone.ClueFallback);
                    lines.Add(LocUtil.Format("broker_stone_describe_line", "【{0}】{1} 信用点——{2}", tierName, stone.Price, clue));
                }

                if (!string.IsNullOrEmpty(session.ChatterKey))
                {
                    string chatterBody = LocUtil.Format(session.ChatterKey, session.ChatterFallback, session.ChatterLetter);
                    lines.Add(LocUtil.Format("broker_chatter_prefix", "掮客压低声音：「{0}」", chatterBody));
                }

                string prompt = session.IsVip
                    ? LocUtil.Get("broker_tiers_vip", "三块高阶暗标料都介绍完了，老板想买断哪块？")
                    : LocUtil.Get("broker_tiers_normal", "三块常规毛料都介绍完了，老板想买断哪块？");
                lines.Add(prompt);

                menu = RelicDialogueHelper.ChainLines(start, speaker, lines.ToArray());
            }
            else
            {
                string prompt = session.IsVip
                    ? LocUtil.Get("broker_tiers_vip", "三块高阶暗标料都介绍完了，老板想买断哪块？")
                    : LocUtil.Get("broker_tiers_normal", "三块常规毛料都介绍完了，老板想买断哪块？");
                menu = start.SetText(speaker, prompt);
            }

            for (int i = 0; i < 3; i++)
            {
                StoneSlot stone = session.Stones[i];
                string tierName = GetTierDisplayName(i);
                string choiceLabel = LocUtil.Format("broker_pick_label", "买断「{0}」({1})", tierName, stone.Price);
                string playerSpeech = LocUtil.Format("broker_pick_speech", "就要「{0}」这块，{1} 信用点拿去，开窗！", tierName, stone.Price);

                RelicDialogueHelper.AddBranch(
                    menu,
                    "$",
                    choiceLabel,
                    playerSpeech,
                    reply => OnStoneChosen(speaker, session, stone, tierName, reply));
            }

            RelicDialogueHelper.AddBranch(
                menu,
                "postit",
                LocUtil.Get("broker_cancel_label", "放弃本局"),
                LocUtil.Get("broker_cancel_speech", "今天先放弃，不切了。"),
                reply =>
                {
                    ClearCounterStones();
                    CloseStoneShowcaseWindow();
                    int cheapestPrice = session.Stones[0].Price;
                    // 防刷漏洞：仅当现金连最便宜的小料都买不起时才退回冷却与轮换次数
                    bool refundCooldown = !RelicDialogueHelper.HasCash(cheapestPrice);
                    Dialogue bye;
                    if (refundCooldown)
                    {
                        ResetCooldown(GetCurrentPhoneClient());
                        RelicSaveData.SetInt(VisitCountKey, Math.Max(0, session.VisitNumber - 1));
                        string factionLabel = GetFactionName(session.Faction);
                        bye = reply.NextDialogue()
                            .SetText(speaker, LocUtil.Format("broker_cancel_bye", "看你兜里连最便宜一块都凑不齐，这次不算开局，冷却给你退了。凑够钱随时打 9808，还是「{0}」。", factionLabel));
                    }
                    else
                    {
                        string nextFaction = GetFactionName(GetFactionForVisit(session.VisitNumber + 1));
                        bye = reply.NextDialogue()
                            .SetText(speaker, LocUtil.Format("broker_cancel_bye_nocd", "货都摆上桌了你不落锤，那这趟就算过了。14 天后再约吧，下批轮到「{0}」。", nextFaction));
                    }
                    RelicDialogueHelper.EndWithLeave(bye);
                });

            return start;
        }

        private static void OnStoneChosen(string speaker, SessionData session, StoneSlot stone, string tierName, Dialogue reply)
        {
            if (!RelicDialogueHelper.HasCash(stone.Price))
            {
                Dialogue noCash = reply.NextDialogue()
                    .SetText(speaker, LocUtil.Format("broker_no_cash", "老板，你手头现金不够 {0} 啊。要不换个便宜点的档位，或者先放弃本局？", stone.Price));
                noCash.SetNextDialogue(BuildSelectionNode(speaker, session, includeStoneLines: false));
                return;
            }

            // 选定后立刻收起前柜台上的三块展示毛料，直接公布第一刀开窗结果
            ClearCounterStones();
            RelicDialogueHelper.SpendCash(stone.Price);
            ModContext.Log?.Log($"Stone Broker first cut (visit={session.VisitNumber}, vip={session.IsVip}, tier={stone.TierIndex}, price={stone.Price}, window={stone.Window}, outcome={stone.Outcome}, buyback={stone.BuybackPrice}, jitter={stone.BuybackJitterPct}%).");

            string windowLine = FormatWindowQuoteLine(stone);

            Dialogue decision = reply.NextDialogue().SetText(speaker, windowLine);
            string nextFaction = GetFactionName(GetFactionForVisit(session.VisitNumber + 1));

            RelicDialogueHelper.AddBranch(
                decision,
                "$",
                LocUtil.Format("broker_take_buyback_label", "收手拿现金 ({0})", stone.BuybackPrice),
                LocUtil.Format("broker_take_buyback_speech", "见好就收，{0} 信用点给我，这局不切了。", stone.BuybackPrice),
                acceptReply =>
                {
                    CloseStoneShowcaseWindow();
                    RelicDialogueHelper.GrantCash(stone.BuybackPrice);
                    Dialogue endNode = acceptReply.NextDialogue()
                        .SetText(speaker, LocUtil.Format("broker_buyback_done", "爽快！现金点收。下一局轮到「{0}」，两周后再会！", nextFaction));
                    RelicDialogueHelper.EndWithLeave(endNode);
                });

            RelicDialogueHelper.AddBranch(
                decision,
                RelicItemIds.CutterMachine,
                LocUtil.Get("broker_second_cut_label", "拒绝回购，第二刀全开"),
                LocUtil.Get("broker_second_cut_speech", "不卖！给我彻底切开！"),
                cutReply =>
                {
                    CloseStoneShowcaseWindow();
                    DeliveredSummary delivered = DeliverRewards(stone, session.Faction);
                    string resultLine = FormatSecondCutLine(stone, delivered);
                    Dialogue endNode = RelicDialogueHelper.ChainLines(
                        cutReply.NextDialogue(),
                        speaker,
                        resultLine,
                        LocUtil.Format("broker_leave_next", "这局就到这儿。下次开盘轮到「{0}」，14 天后再约！", nextFaction));
                    RelicDialogueHelper.EndWithLeave(endNode);
                });
        }

        private static string FormatWindowQuoteLine(StoneSlot stone)
        {
            switch (stone.Window)
            {
                case WindowState.Surge:
                    if (stone.BuybackJitterPct >= 4)
                    {
                        return LocUtil.Format("broker_window_surge_high", "第一刀开窗——好家伙，满眼金光！！我咬牙加价到 {0} 信用点现钱收回来！你真敢赌第二刀？切裂了可别怪我不提醒！", stone.BuybackPrice);
                    }
                    if (stone.BuybackJitterPct <= -4)
                    {
                        return LocUtil.Format("broker_window_surge_low", "第一刀开窗——嘿，涨相！看着有点光，不过深浅还难说。我出 {0} 信用点收了，见好就收？还是你要硬切第二刀？", stone.BuybackPrice);
                    }
                    return LocUtil.Format("broker_window_surge", "第一刀开窗——好家伙，涨相！里头透出刺眼金光和高能脉冲！我现场出价 {0} 信用点回购，落袋直接暴赚！还是你要继续第二刀全开？", stone.BuybackPrice);

                case WindowState.Flat:
                    if (stone.BuybackJitterPct >= 4)
                    {
                        return LocUtil.Format("broker_window_flat_high", "第一刀开窗——平相，纹路挺顺眼。看在熟客份上，我多贴点凑个 {0} 信用点收回来；不卖就第二刀全开？", stone.BuybackPrice);
                    }
                    if (stone.BuybackJitterPct <= -4)
                    {
                        return LocUtil.Format("broker_window_flat_low", "第一刀开窗——平相，平平无奇。顶多 {0} 信用点回收，嫌少就自己第二刀全开赌逆袭。", stone.BuybackPrice);
                    }
                    return LocUtil.Format("broker_window_flat", "第一刀开窗——平相。纹路还算规整，有点微弱共鸣。我出 {0} 信用点回购，基本不亏；或者拒绝回购，第二刀全开赌逆袭？", stone.BuybackPrice);

                default:
                    if (stone.BuybackJitterPct >= 4)
                    {
                        return LocUtil.Format("broker_window_bust_high", "第一刀开窗——嘶，垮相，切口发空……念在老主顾，我多添点给 {0} 信用点帮你止血。拿近半本钱收手，还是硬赌第二刀翻盘？", stone.BuybackPrice);
                    }
                    return LocUtil.Format("broker_window_bust", "第一刀开窗——嘶，垮相……切口发空还有暗裂。我最多给你 {0} 信用点止损回购。你是拿这笔钱止血，还是硬赌一把第二刀翻盘？", stone.BuybackPrice);
            }
        }

        private static string FormatSecondCutLine(StoneSlot stone, DeliveredSummary summary)
        {
            if (summary == null || summary.Count <= 0)
            {
                return stone.Outcome == SecondCutOutcome.TotalBust
                    ? LocUtil.Get("broker_cut_empty_total_bust", "咔嚓……彻底切开了——纯空块，里面连渣都不剩。赌石嘛，十赌九空，下次再看手气吧。")
                    : LocUtil.Get("broker_cut_empty_bust", "嘶……切裂了，里头是空的。刚才真该收手拿回购价的……");
            }

            string highlight = string.IsNullOrEmpty(summary.HighlightName) ? "???" : summary.HighlightName;

            if (summary.HasBrokerExclusive)
            {
                return summary.Count == 1
                    ? LocUtil.Format("broker_cut_exclusive_one", "天哪……居然一刀切出了暗标孤品【{0}】！！这玩意儿十年难见一块，柜台放不下就进库房了！", highlight)
                    : LocUtil.Format("broker_cut_exclusive_multi", "天哪……居然切出了暗标孤品【{0}】！！连带其他重器一共 {1} 件，这玩意儿十年难见一块，柜台放不下就进库房了！", highlight, summary.Count);
            }

            switch (stone.Outcome)
            {
                case SecondCutOutcome.Jackpot:
                    if (summary.HasTop)
                    {
                        return summary.Count == 1
                            ? LocUtil.Format("broker_cut_jackpot_top_one", "天糊暴富！！竟然硬生生切出了传世重宝【{0}】！！这一刀直接逆天改命，已放上柜台！", highlight)
                            : LocUtil.Format("broker_cut_jackpot_top_multi", "天糊暴富！！竟然切出了传世重宝【{0}】等 {1} 件大货！！这一刀直接起飞，柜台放不下就进库房了！", highlight, summary.Count);
                    }
                    return summary.Count == 1
                        ? LocUtil.Format("broker_cut_jackpot_one", "天糊暴富！！一刀切出极品【{0}】！这一刀直接起飞，已放上柜台！", highlight)
                        : LocUtil.Format("broker_cut_jackpot", "天糊暴富！！切出【{0}】等整整 {1} 件重器！这一刀直接起飞，柜台放不下就进库房了！", highlight, summary.Count);

                case SecondCutOutcome.Miracle:
                    if (summary.HasTop)
                    {
                        return summary.Count == 1
                            ? LocUtil.Format("broker_cut_miracle_top_one", "绝地翻盘！！烂皮底下居然藏着传世重宝【{0}】！！老板这心脏真大！", highlight)
                            : LocUtil.Format("broker_cut_miracle_top_multi", "绝地翻盘！！烂皮底下居然切出传世重宝【{0}】等 {1} 件好货！！老板这心脏真大！", highlight, summary.Count);
                    }
                    return summary.Count == 1
                        ? LocUtil.Format("broker_cut_miracle_one", "绝地翻盘！！皮烂芯好，硬是切出了【{0}】！老板这心脏真大！", highlight)
                        : LocUtil.Format("broker_cut_miracle", "绝地翻盘！！皮烂芯好，硬是切出【{0}】等 {1} 件好货！老板这心脏真大！", highlight, summary.Count);

                case SecondCutOutcome.Upgrade:
                    return summary.Count == 1
                        ? LocUtil.Format("broker_cut_upgrade_one", "切涨逆袭！里头藏着一件超值的【{0}】，稳稳博大了！", highlight)
                        : LocUtil.Format("broker_cut_upgrade", "切涨逆袭！里头藏着【{0}】等 {1} 件超值好货，稳稳博大了！", highlight, summary.Count);

                case SecondCutOutcome.Solid:
                    return summary.Count == 1
                        ? LocUtil.Format("broker_cut_solid_one", "稳妥落地，切出一件实实在在的【{0}】，已放上柜台。", highlight)
                        : LocUtil.Format("broker_cut_solid", "稳妥落地，切出【{0}】等 {1} 件实实在在的真货，已放上柜台。", highlight, summary.Count);

                case SecondCutOutcome.Bust:
                    if (stone.Window == WindowState.Surge)
                    {
                        return summary.HasCounterfeitHigh
                            ? LocUtil.Format("broker_cut_surge_bust", "反杀切垮！表面金光闪闪，切开居然是个高仿【{0}】……这刀太疼了。", highlight)
                            : LocUtil.Format("broker_cut_surge_bust_generic", "反杀切垮！表面贴金，切开只剩个残次【{0}】……这刀太疼了。", highlight);
                    }
                    return LocUtil.Format("broker_cut_bust", "可惜，切垮了，只剩个残次/仿制的【{0}】，勉强留个纪念吧。", highlight);

                default:
                    return LocUtil.Format("broker_cut_total_bust", "彻底血亏……切开只剩个废料残件【{0}】，已给你放桌上了。", highlight);
            }
        }

        private static DeliveredSummary DeliverRewards(StoneSlot stone, RelicCategory faction)
        {
            DeliveredSummary summary = new DeliveredSummary();
            if (stone?.Rewards == null)
            {
                return summary;
            }

            long bestScore = -1L;

            foreach (RewardSpec spec in stone.Rewards)
            {
                if (spec == null || string.IsNullOrEmpty(spec.RelicId))
                {
                    continue;
                }
                if (!RelicCatalog.TryGetRelic(spec.RelicId, out RelicDefinition def))
                {
                    continue;
                }

                GameItem item = DirectoryMaster.Item(def.Id);
                if (item == null)
                {
                    continue;
                }

                if (spec.FullCharges && item.IsTag(RelicItemIds.TagUseCharges))
                {
                    int maxCharges = RelicConsumableTargetHelper.GetMaxChargesForQuality(item, spec.Quality);
                    item.ModifyTag(RelicItemIds.TagUseCharges, t => t.Enable().SetInt(maxCharges), skipValidate: true);
                }

                int aging = item.IsTag(RelicItemIds.TagUseCharges) ? 0 : spec.AgingNights;
                RelicStateHelper.ApplyState(item, def, spec.Quality, aging);
                if (spec.Quality != RelicQuality.Counterfeit)
                {
                    RelicCollectionTracker.MarkUnlocked(def.Id);
                }
                RelicDialogueHelper.GiveItemOnTableOrEmporium(item, def.Id);

                summary.Count++;
                if (def.BrokerExclusive)
                {
                    summary.HasBrokerExclusive = true;
                }
                if (def.Tier == RelicTier.Top && spec.Quality != RelicQuality.Counterfeit)
                {
                    summary.HasTop = true;
                }
                if (def.Tier == RelicTier.High && spec.Quality == RelicQuality.Counterfeit)
                {
                    summary.HasCounterfeitHigh = true;
                }

                long score = (def.BrokerExclusive ? 1000000L : (def.Tier == RelicTier.Top ? 500000L : 0L))
                    + def.BaseValue * RelicBalance.GetQualityMultiplierPercent(spec.Quality);
                if (score > bestScore)
                {
                    bestScore = score;
                    string fallbackName = item.GetDisplayName();
                    summary.HighlightName = LocUtil.Get($"item_{def.Id}_name", string.IsNullOrEmpty(fallbackName) ? def.Id : fallbackName);
                }
            }

            ModContext.Log?.Log($"Stone Broker delivered {summary.Count} reward item(s) for faction={faction}, tier={stone.TierIndex}, outcome={stone.Outcome}, highlight={summary.HighlightName}.");
            return summary;
        }

        private static SessionData GenerateSession(int seed, bool isVip, RelicCategory faction, int visitNumber)
        {
            System.Random rng = new System.Random(seed);
            int[] prices = isVip ? RelicBalance.StoneBrokerVipPrices : RelicBalance.StoneBrokerNormalPrices;
            StoneSlot[] stones = new StoneSlot[3];
            int jitterCap = Math.Max(0, RelicBalance.StoneBrokerBuybackJitterPct);

            for (int i = 0; i < 3; i++)
            {
                int price = prices[i];
                WindowState window = RollWindowState(rng);
                double buybackMult = window == WindowState.Surge
                    ? RelicBalance.StoneBrokerBuybackSurgeMult
                    : (window == WindowState.Flat
                        ? RelicBalance.StoneBrokerBuybackFlatMult
                        : RelicBalance.StoneBrokerBuybackBustMult);
                int jitterPct = jitterCap > 0 ? rng.Next(-jitterCap, jitterCap + 1) : 0;
                double effectiveMult = buybackMult * (1.0 + jitterPct / 100.0);
                int buybackPrice = Math.Max(1, (int)Math.Round(price * effectiveMult, MidpointRounding.AwayFromZero));

                SecondCutOutcome outcome = RollSecondCutOutcome(rng, window);
                (string clueKey, string clueFallback) = PickClue(rng, faction, window);

                StoneSlot slot = new StoneSlot
                {
                    TierIndex = i,
                    Price = price,
                    Window = window,
                    Outcome = outcome,
                    ClueKey = clueKey,
                    ClueFallback = clueFallback,
                    BuybackPrice = buybackPrice,
                    BuybackJitterPct = jitterPct,
                    Rewards = BuildRewards(rng, isVip, i, faction, window, outcome)
                };
                stones[i] = slot;
            }

            (string chatterKey, string chatterFallback, string chatterLetter) = PickBrokerChatter(rng, stones);

            return new SessionData
            {
                VisitNumber = visitNumber,
                IsVip = isVip,
                Faction = faction,
                Stones = stones,
                ChatterKey = chatterKey,
                ChatterFallback = chatterFallback,
                ChatterLetter = chatterLetter
            };
        }

        private static (string key, string fallback, string letter) PickBrokerChatter(System.Random rng, StoneSlot[] stones)
        {
            int idx = rng.Next(stones.Length);
            string tierName = GetTierDisplayName(idx);
            WindowState trueWindow = stones[idx].Window;

            // 50% 真心话，50% 反话/烟雾弹：让玩家和可疑掮客斗心眼
            bool sincere = rng.Next(2) == 0;
            bool hype;
            if (trueWindow == WindowState.Surge)
            {
                hype = sincere;
            }
            else if (trueWindow == WindowState.Bust)
            {
                hype = !sincere;
            }
            else
            {
                hype = rng.Next(2) == 0;
            }

            int pick = rng.Next(3);
            if (hype)
            {
                switch (pick)
                {
                    case 0: return ("broker_chatter_hype_1", "顺嘴提一句，「{0}」这块我本来打算留着自己切的……今天算你走运。", tierName);
                    case 1: return ("broker_chatter_hype_2", "我经手过上百块老料，「{0}」这成色最合我眼缘，不信你瞧瞧。", tierName);
                    default: return ("broker_chatter_hype_3", "真要我押宝？我会选「{0}」——当然，切垮了别赖我。", tierName);
                }
            }

            switch (pick)
            {
                case 0: return ("broker_chatter_warn_1", "提醒你一句，「{0}」那块皮壳看着有点悬，真不建议碰。", tierName);
                case 1: return ("broker_chatter_warn_2", "「{0}」是上家急着脱手塞过来的，我心里也没底，你看着办。", tierName);
                default: return ("broker_chatter_warn_3", "要我说啊，「{0}」今天邪门得很，换另外两块稳妥些。", tierName);
            }
        }

        private static WindowState RollWindowState(System.Random rng)
        {
            int roll = rng.Next(100);
            if (roll < RelicBalance.StoneBrokerWindowBustChance)
            {
                return WindowState.Bust;
            }
            if (roll < RelicBalance.StoneBrokerWindowBustChance + RelicBalance.StoneBrokerWindowFlatChance)
            {
                return WindowState.Flat;
            }
            return WindowState.Surge;
        }

        private static SecondCutOutcome RollSecondCutOutcome(System.Random rng, WindowState window)
        {
            int roll = rng.Next(100);
            switch (window)
            {
                case WindowState.Surge:
                    if (roll < RelicBalance.StoneBrokerSurgeJackpotChance)
                    {
                        return SecondCutOutcome.Jackpot;
                    }
                    if (roll < RelicBalance.StoneBrokerSurgeJackpotChance + RelicBalance.StoneBrokerSurgeSolidChance)
                    {
                        return SecondCutOutcome.Solid;
                    }
                    return SecondCutOutcome.Bust;

                case WindowState.Flat:
                    if (roll < RelicBalance.StoneBrokerFlatUpgradeChance)
                    {
                        return SecondCutOutcome.Upgrade;
                    }
                    if (roll < RelicBalance.StoneBrokerFlatUpgradeChance + RelicBalance.StoneBrokerFlatSolidChance)
                    {
                        return SecondCutOutcome.Solid;
                    }
                    return SecondCutOutcome.Bust;

                default:
                    return roll < RelicBalance.StoneBrokerBustMiracleChance
                        ? SecondCutOutcome.Miracle
                        : SecondCutOutcome.TotalBust;
            }
        }

        private static (string key, string fallback) PickClue(System.Random rng, RelicCategory faction, WindowState trueWindow)
        {
            // 60% 准确倾向 + 40% 烟雾弹：全凭看皮壳、听暗语博弈
            WindowState clueWindow = trueWindow;
            if (rng.Next(100) >= RelicBalance.StoneBrokerClueAccuracyPercent)
            {
                int shift = rng.Next(2) == 0 ? 1 : 2;
                clueWindow = (WindowState)(((int)trueWindow + shift) % 3);
            }

            int pick = rng.Next(4);
            if (faction == RelicCategory.TechIce)
            {
                switch (clueWindow)
                {
                    case WindowState.Surge:
                        switch (pick)
                        {
                            case 0: return ("broker_clue_ice_surge_1", "表层冰壳透出幽蓝冷光，敲击回声清脆。");
                            case 1: return ("broker_clue_ice_surge_2", "深层封冻极厚，隐约有金属反光。");
                            case 2: return ("broker_clue_ice_surge_3", "贴近能听见极细的低温嗡鸣，分量沉得压手。");
                            default: return ("broker_clue_ice_surge_4", "冰面凝着一层霜花，内里透着深海似的蓝影。");
                        }
                    case WindowState.Flat:
                        switch (pick)
                        {
                            case 0: return ("broker_clue_ice_flat_1", "霜纹分布均匀，重量中规中矩。");
                            case 1: return ("broker_clue_ice_flat_2", "冰芯略显浑浊，但没有明显断层。");
                            case 2: return ("broker_clue_ice_flat_3", "手感扎实，敲起来闷实不发脆，看不透深浅。");
                            default: return ("broker_clue_ice_flat_4", "冻层平整规矩，像是寻常深渊老料。");
                        }
                    default:
                        switch (pick)
                        {
                            case 0: return ("broker_clue_ice_bust_1", "冰面有细密裂纹，手感偏轻。");
                            case 1: return ("broker_clue_ice_bust_2", "边缘似有二次回冻痕迹，叩击声发空。");
                            case 2: return ("broker_clue_ice_bust_3", "表面冰霜发白发酥，指节一敲带点空洞回响。");
                            default: return ("broker_clue_ice_bust_4", "边角隐约有修补冰胶的糊痕，拎着有点飘。");
                        }
                }
            }

            switch (clueWindow)
            {
                case WindowState.Surge:
                    switch (pick)
                    {
                        case 0: return ("broker_clue_earth_surge_1", "土壳沉得异常，边角渗出细碎金粉。");
                        case 1: return ("broker_clue_earth_surge_2", "封土致密如石，隐约散发温热地脉气息。");
                        case 2: return ("broker_clue_earth_surge_3", "压层紧得像铁坨，敲击竟带点金石余音。");
                        default: return ("broker_clue_earth_surge_4", "泥壳缝里夹着几点暗金微光，坠手得很。");
                    }
                case WindowState.Flat:
                    switch (pick)
                    {
                        case 0: return ("broker_clue_earth_flat_1", "陶土包浆规整，分量还算扎实。");
                        case 1: return ("broker_clue_earth_flat_2", "表层干燥板结，看不出大起大落。");
                        case 2: return ("broker_clue_earth_flat_3", "老坑夯土摸着厚实，既无破绽也不见异象。");
                        default: return ("broker_clue_earth_flat_4", "岩土纹路平顺，敲起来沉闷无杂音。");
                    }
                default:
                    switch (pick)
                    {
                        case 0: return ("broker_clue_earth_bust_1", "外壳有修补过的胶痕，叩击声发闷。");
                        case 1: return ("broker_clue_earth_bust_2", "泥壳酥松发粉，侧边似乎有些发轻。");
                        case 2: return ("broker_clue_earth_bust_3", "表土颜色深浅不一，像是后期掺泥回封的。");
                        default: return ("broker_clue_earth_bust_4", "指尖一捻就掉渣，敲上去隐约有点中空。");
                    }
            }
        }

        private static List<RewardSpec> BuildRewards(
            System.Random rng,
            bool isVip,
            int tierIndex,
            RelicCategory faction,
            WindowState window,
            SecondCutOutcome outcome)
        {
            List<RewardSpec> list = new List<RewardSpec>();
            string factionConsumableId = faction == RelicCategory.TechIce
                ? RelicItemIds.IceBatteryJuice
                : RelicItemIds.EarthSpiritDew;

            // ---- 切垮 / 彻底血亏（贵石同样无保底，一刀穷到底） ----
            if (outcome == SecondCutOutcome.Bust || outcome == SecondCutOutcome.TotalBust)
            {
                int emptyChance = isVip ? RelicBalance.StoneBrokerVipBustEmptyChance : RelicBalance.StoneBrokerNormalBustEmptyChance;
                if (rng.Next(100) < emptyChance)
                {
                    return list;
                }

                // 高阶涨相反杀：优先出 1 件「仿制 High」（表面贴金里头是假货，仍血亏 ~80%）
                if (isVip && window == WindowState.Surge && outcome == SecondCutOutcome.Bust)
                {
                    list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Counterfeit, 0));
                    return list;
                }

                RelicTier bustTier = isVip && tierIndex >= 1
                    ? (rng.Next(2) == 0 ? RelicTier.Low : RelicTier.Mid)
                    : RelicTier.Low;
                RelicQuality bustQuality = rng.Next(2) == 0 ? RelicQuality.Damaged : RelicQuality.Counterfeit;
                list.Add(MakeRandomSpec(rng, faction, bustTier, bustQuality, 0));
                return list;
            }

            // ---- 稳妥落地（约 1.2x ~ 1.4x 真实零售回本微赚） ----
            if (outcome == SecondCutOutcome.Solid)
            {
                if (!isVip)
                {
                    if (tierIndex == 0)
                    {
                        // 250：普通 Mid（3~5 晚）
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.Mid, RelicQuality.Normal, rng.Next(3, 6)));
                    }
                    else if (tierIndex == 1)
                    {
                        // 450：完美 Mid（3~5 晚）
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.Mid, RelicQuality.Perfect, rng.Next(3, 6)));
                    }
                    else
                    {
                        // 700：普通 High（6~8 晚）+ 1 普通 Mid（3~5 晚）
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Normal, rng.Next(6, 9)));
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.Mid, RelicQuality.Normal, rng.Next(3, 6)));
                    }
                }
                else
                {
                    if (tierIndex == 0)
                    {
                        // 750：完美 High（4~6 晚）
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, rng.Next(4, 7)));
                    }
                    else if (tierIndex == 1)
                    {
                        // 1200：完美 High（7~9 晚）+ 普通 High（5~7 晚）
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, rng.Next(7, 10)));
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Normal, rng.Next(5, 8)));
                    }
                    else
                    {
                        // 1800：2 件完美 High（6~8 晚）+ 1 辅助功能件
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, rng.Next(6, 9)));
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, rng.Next(6, 9)));
                        list.Add(MakeAuxFunctionalSpec(rng, faction, RelicQuality.Normal));
                    }
                }
                return list;
            }

            // ---- 切涨逆袭 / 垮相绝地翻盘（垮相 16% 绝地翻盘略高于平相逆袭，让止损 vs 赌命势均力敌） ----
            if (outcome == SecondCutOutcome.Upgrade || outcome == SecondCutOutcome.Miracle)
            {
                bool isMiracle = outcome == SecondCutOutcome.Miracle;
                if (!isVip)
                {
                    if (tierIndex == 0)
                    {
                        // 250 翻盘/逆袭：完美 Mid（逆袭 7~10 晚 / 翻盘 9~10 晚）；15% / 30% 惊喜升级为普通 High
                        int highChance = isMiracle ? 30 : 15;
                        if (rng.Next(100) < highChance)
                            list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Normal, isMiracle ? rng.Next(7, 11) : rng.Next(6, 10)));
                        else
                            list.Add(MakeRandomSpec(rng, faction, RelicTier.Mid, RelicQuality.Perfect, isMiracle ? rng.Next(9, 11) : rng.Next(7, 11)));
                    }
                    else if (tierIndex == 1)
                    {
                        // 450 翻盘/逆袭：完美 High（逆袭 4~7 晚 / 翻盘 7~10 晚）
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, isMiracle ? rng.Next(7, 11) : rng.Next(4, 8)));
                    }
                    else
                    {
                        // 700 逆袭：满 10 晚完美 High + 满次消耗品；700 翻盘：满 10 晚完美 High + 完美 Mid（3~6 晚）
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, 10));
                        if (isMiracle)
                            list.Add(MakeRandomSpec(rng, faction, RelicTier.Mid, RelicQuality.Perfect, rng.Next(3, 7)));
                        else
                            list.Add(new RewardSpec { RelicId = factionConsumableId, Quality = RelicQuality.Perfect, AgingNights = 0, FullCharges = true });
                    }
                }
                else
                {
                    if (tierIndex == 0)
                    {
                        // 750 翻盘/逆袭：满 10 晚完美 High + 完美 Mid（逆袭 3~6 晚 / 翻盘 7~9 晚）
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, 10));
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.Mid, RelicQuality.Perfect, isMiracle ? rng.Next(7, 10) : rng.Next(3, 7)));
                    }
                    else if (tierIndex == 1)
                    {
                        // 1200 翻盘/逆袭：2 件满 10 晚完美 High + 完美 Mid（逆袭 3~5 晚 / 翻盘 7~9 晚）
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, 10));
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, 10));
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.Mid, RelicQuality.Perfect, isMiracle ? rng.Next(7, 10) : rng.Next(3, 6)));
                    }
                    else
                    {
                        // 1800 翻盘/逆袭：3 件完美 High（20% / 35% 惊喜升格 1 件为本阵营高价传世）+ 1 满次派系消耗品
                        int topChance = isMiracle ? 35 : 20;
                        int nights = isMiracle ? 10 : rng.Next(8, 11);
                        if (rng.Next(100) < topChance)
                        {
                            list.Add(MakeHighValueTopSpec(faction, nights));
                        }
                        else
                        {
                            list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, nights));
                        }
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, isMiracle ? 10 : rng.Next(8, 11)));
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, isMiracle ? 10 : rng.Next(8, 11)));
                        list.Add(new RewardSpec { RelicId = factionConsumableId, Quality = RelicQuality.Perfect, AgingNights = 0, FullCharges = true });
                    }
                }
                return list;
            }

            // ---- 天糊暴富（Jackpot：低档保留极小概率越级爆神货，整体严格控平衡） ----
            if (!isVip)
            {
                if (tierIndex == 0)
                {
                    // 250 小石爆大货：8% 极小概率越级爆出高价传世（4~7 晚），92% 出 8~10 晚完美 High
                    if (rng.Next(100) < 8)
                    {
                        list.Add(MakeHighValueTopSpec(faction, rng.Next(4, 8)));
                    }
                    else
                    {
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, rng.Next(8, 11)));
                    }
                }
                else if (tierIndex == 1)
                {
                    // 450 一石双宝：10% 极小概率越级爆出高价传世（6~9 晚），90% 出满 10 晚完美 High + 完美 Mid（3~6 晚）
                    if (rng.Next(100) < 10)
                    {
                        list.Add(MakeHighValueTopSpec(faction, rng.Next(6, 10)));
                    }
                    else
                    {
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, 10));
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.Mid, RelicQuality.Perfect, rng.Next(3, 7)));
                    }
                }
                else
                {
                    // 700 一石双宝（零售 ~2,220 = 3.2x）：25% 出高价无功能传世+普通 Mid，75% 出双 10 晚完美 High
                    if (rng.Next(100) < 25)
                    {
                        list.Add(MakeHighValueTopSpec(faction, 10));
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.Mid, RelicQuality.Normal, rng.Next(3, 6)));
                    }
                    else
                    {
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, 10));
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, 10));
                    }
                }
            }
            else
            {
                if (tierIndex == 0)
                {
                    // 750 便宜暗标爆大王（零售 ~2,650~2,800 = 3.5x~3.7x）：6% 极小概率捡漏直出暗标专属孤品（0 晚）
                    int roll = rng.Next(100);
                    if (roll < 6)
                    {
                        list.Add(MakeBrokerExclusiveSpec(faction, 0));
                    }
                    else if (roll < 40)
                    {
                        list.Add(MakeHighValueTopSpec(faction, rng.Next(8, 11)));
                        list.Add(new RewardSpec { RelicId = factionConsumableId, Quality = RelicQuality.Perfect, AgingNights = 0, FullCharges = true });
                    }
                    else
                    {
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, 10));
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, 10));
                        list.Add(new RewardSpec { RelicId = factionConsumableId, Quality = RelicQuality.Perfect, AgingNights = 0, FullCharges = true });
                    }
                }
                else if (tierIndex == 1)
                {
                    // 1200 中阶暗标天糊（零售 ~3,600~3,880 = 3.0x~3.2x）：20% 出赌石专属大件（5~8 晚）+ 1 完美 High（10 晚）
                    if (rng.Next(100) < 20)
                    {
                        list.Add(MakeBrokerExclusiveSpec(faction, rng.Next(5, 9)));
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, 10));
                    }
                    else
                    {
                        list.Add(MakeHighValueTopSpec(faction, 10));
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, 10));
                        list.Add(MakeRandomSpec(rng, faction, RelicTier.Mid, RelicQuality.Perfect, rng.Next(3, 7)));
                    }
                }
                else
                {
                    // 1800 至尊王石天糊（零售 ~5,300~5,550 = 3.0x）：必出 1 件本阵营赌石专属大件（满 10 晚）+ 2 件完美 High（10 晚）+ 1 顶配功能件
                    list.Add(MakeBrokerExclusiveSpec(faction, 10));
                    list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, 10));
                    list.Add(MakeRandomSpec(rng, faction, RelicTier.High, RelicQuality.Perfect, 10));
                    list.Add(MakeTopFunctionalSpec(rng, faction));
                }
            }

            return list;
        }

        private static RewardSpec MakeBrokerExclusiveSpec(RelicCategory faction, int agingNights)
        {
            return new RewardSpec
            {
                RelicId = faction == RelicCategory.TechIce
                    ? RelicItemIds.BrokerIceStarDiamond
                    : RelicItemIds.BrokerEarthMagmaCrystal,
                Quality = RelicQuality.Normal,
                AgingNights = agingNights,
                FullCharges = true
            };
        }

        private static RewardSpec MakeHighValueTopSpec(RelicCategory faction, int agingNights)
        {
            return new RewardSpec
            {
                RelicId = faction == RelicCategory.TechIce
                    ? RelicItemIds.IceCyberSkull
                    : RelicItemIds.EarthRuneRings,
                Quality = RelicQuality.Normal,
                AgingNights = agingNights,
                FullCharges = true
            };
        }

        private static RewardSpec MakeAuxFunctionalSpec(System.Random rng, RelicCategory faction, RelicQuality quality)
        {
            string[] ids = faction == RelicCategory.TechIce
                ? new[] { RelicItemIds.IceBatteryJuice, RelicItemIds.IceEnergyCell, RelicItemIds.IceGrowthSyringe }
                : new[] { RelicItemIds.EarthSpiritDew, RelicItemIds.EarthAgingSand, RelicItemIds.EarthLeylineGunpowder };
            string id = ids[rng.Next(ids.Length)];
            return new RewardSpec
            {
                RelicId = id,
                Quality = quality,
                AgingNights = 0,
                FullCharges = true
            };
        }

        private static RewardSpec MakeTopFunctionalSpec(System.Random rng, RelicCategory faction)
        {
            string[] ids = faction == RelicCategory.TechIce
                ? new[] { RelicItemIds.IceHighEnergyCore, RelicItemIds.IceEnergyCell, RelicItemIds.IceCryoCatalyst }
                : new[] { RelicItemIds.EarthEternalFire, RelicItemIds.EarthInfusionConduit, RelicItemIds.EarthLeylineCompass };
            string id = ids[rng.Next(ids.Length)];
            return new RewardSpec
            {
                RelicId = id,
                Quality = RelicQuality.Perfect,
                AgingNights = 0,
                FullCharges = true
            };
        }

        private static RewardSpec MakeRandomSpec(
            System.Random rng,
            RelicCategory faction,
            RelicTier tier,
            RelicQuality quality,
            int agingNights)
        {
            List<RelicDefinition> pool = new List<RelicDefinition>();
            foreach (RelicDefinition def in RelicCatalog.Relics)
            {
                if (!def.BrokerExclusive && def.Category == faction && def.Tier == tier)
                {
                    pool.Add(def);
                }
            }

            if (pool.Count == 0)
            {
                foreach (RelicDefinition def in RelicCatalog.Relics)
                {
                    if (!def.BrokerExclusive && def.Category == faction)
                    {
                        pool.Add(def);
                    }
                }
            }

            RelicDefinition picked = pool[rng.Next(pool.Count)];
            return new RewardSpec
            {
                RelicId = picked.Id,
                Quality = quality,
                AgingNights = agingNights,
                FullCharges = true
            };
        }
    }
}
