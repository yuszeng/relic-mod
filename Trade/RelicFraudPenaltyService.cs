using System;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;
using RelicArchive.Story;

namespace RelicArchive.Trade
{
    /// <summary>
    /// 平时售卖伪造标签 / 未揭露仿制遗物的事后追责系统：
    /// - 保留原版“顾客进门可提示是否带鉴定仪”的博弈玩法；
    /// - 当玩家将贴了虚高假标签或未揭露的仿制遗物卖给任意顾客时，记录售假事件并在 1~3 天后按概率触发买家上门索赔；
    /// - 赔付仅需按触发追责的那一单全额退款（不叠加多笔、不额外罚金或扣声望）；拒不认账则重扣声望 -15、封禁遗物买家上门 3 天并高概率引发「仿制遗物泛滥风波」市场事件。
    /// </summary>
    internal static class RelicFraudPenaltyService
    {
        public const string ConfrontClientId = "relic_fraud_confront";

        private const string PendingKey = "relic_fraud_pending";
        private const string DueDayKey = "relic_fraud_due_day";
        private const string VisitDayKey = "relic_fraud_visit_day";
        private const string ClientNameKey = "relic_fraud_client_name";
        private const string ClientSpriteKey = "relic_fraud_client_sprite";
        private const string IsUpperKey = "relic_fraud_is_upper";
        private const string ItemNameKey = "relic_fraud_item_name";
        private const string SoldPriceKey = "relic_fraud_sold_price";
        private const string IsCounterfeitKey = "relic_fraud_is_counterfeit";
        private const string ChanceKey = "relic_fraud_chance";
        public const string FraudBanUntilDayKey = "relic_fraud_ban_until_day";

        public static bool IsRelicBuyersBanned(int day)
        {
            return day < RelicSaveData.GetInt(FraudBanUntilDayKey, 0);
        }

        public static void RegisterClientFactory()
        {
            if (StoreClientListDict.storeClientDict != null)
            {
                StoreClientListDict.storeClientDict[ConfrontClientId] = CreateConfrontClient;
            }
        }

        public static void InstallPatches(Harmony harmony)
        {
            if (harmony == null)
            {
                return;
            }

            try
            {
                var method = AccessTools.Method(typeof(PlayerStore), nameof(PlayerStore.SellItem), new[] { typeof(GameItem) });
                if (method != null)
                {
                    harmony.Patch(method, postfix: new HarmonyMethod(typeof(RelicFraudPenaltyService), nameof(SellItemPostfix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicFraudPenaltyService InstallPatches failed: " + ex);
            }
        }

        private static void SellItemPostfix(GameItem item)
        {
            try
            {
                if (item == null || !RelicStateHelper.IsRelic(item) || PlayerStore.Instance == null)
                {
                    return;
                }

                StoreClient client = PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
                if (client == null || client.isAug)
                {
                    return;
                }

                if (!IsFraudulentRelicSale(item, out bool isCounterfeit, out bool isFakeLabel))
                {
                    return;
                }

                int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
                int soldPrice = Math.Max(1, (int)item.GetNegociatedValue());
                bool isUpper = string.Equals(client.clientFaction, StoreReputation.FACTION_UPPER_LEVEL, StringComparison.Ordinal);

                int baseChance = 0;
                if (isFakeLabel && isCounterfeit)
                {
                    baseChance = isUpper ? 35 : 30;
                }
                else if (isFakeLabel)
                {
                    baseChance = isUpper ? 25 : 20;
                }
                else if (isCounterfeit)
                {
                    baseChance = isUpper ? 15 : 10;
                }

                string itemName = LocUtil.Get($"item_{item.identifier}_name", item.name ?? item.identifier);
                string clientName = !string.IsNullOrEmpty(client.displayName)
                    ? client.displayName
                    : LocUtil.Get("npc_relic_fraud_buyer_default", "受骗的古玩买家");

                bool alreadyPending = RelicSaveData.GetBool(PendingKey, false);
                if (alreadyPending)
                {
                    int existingPrice = RelicSaveData.GetInt(SoldPriceKey, 0);
                    if (soldPrice >= existingPrice)
                    {
                        RelicSaveData.SetInt(SoldPriceKey, soldPrice);
                        RelicSaveData.SetInt(ChanceKey, Math.Min(95, baseChance));
                        RelicSaveData.SetString(ClientNameKey, clientName);
                        RelicSaveData.SetString(ClientSpriteKey, client.spriteName ?? string.Empty);
                        RelicSaveData.SetBool(IsUpperKey, isUpper);
                        RelicSaveData.SetString(ItemNameKey, itemName);
                        RelicSaveData.SetBool(IsCounterfeitKey, isCounterfeit);
                    }
                }
                else
                {
                    RelicSaveData.SetBool(PendingKey, true);
                    RelicSaveData.SetInt(DueDayKey, day + UnityEngine.Random.Range(1, 4));
                    RelicSaveData.SetString(ClientNameKey, clientName);
                    RelicSaveData.SetString(ClientSpriteKey, client.spriteName ?? string.Empty);
                    RelicSaveData.SetBool(IsUpperKey, isUpper);
                    RelicSaveData.SetString(ItemNameKey, itemName);
                    RelicSaveData.SetInt(SoldPriceKey, soldPrice);
                    RelicSaveData.SetBool(IsCounterfeitKey, isCounterfeit);
                    RelicSaveData.SetInt(ChanceKey, Math.Min(95, baseChance));
                }

                ModContext.Log?.Log($"Tracked fraudulent relic sale: {item.identifier} (fakeLabel={isFakeLabel}, counterfeit={isCounterfeit}, price={soldPrice}, upper={isUpper}).");
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicFraudPenaltyService SellItemPostfix failed: " + ex);
            }
        }

        private static bool IsFraudulentRelicSale(GameItem item, out bool isCounterfeit, out bool isFakeLabel)
        {
            isCounterfeit = !RelicStateHelper.IsAuthentic(item);
            isFakeLabel = false;

            ItemFeature qualityFeature = item.FindItemFeatureByID(RelicItemIds.TagQuality);
            if (qualityFeature != null &&
                !qualityFeature.isDisabled &&
                !qualityFeature.IsExposed() &&
                !qualityFeature.IsFeatureMatch() &&
                RelicStateHelper.GetDisplayedQuality(item) > RelicStateHelper.GetQuality(item))
            {
                isFakeLabel = true;
            }

            ItemFeature authFeature = item.FindItemFeatureByID("relic_authenticity");
            bool unexposedCounterfeit = isCounterfeit && (authFeature == null || !authFeature.IsExposed());
            return isFakeLabel || unexposedCounterfeit;
        }

        public static void TrySpawnConfrontClient(StoreClientManager manager)
        {
            if (manager == null || StoreStation.Instance == null || !RelicSaveData.GetBool(PendingKey, false))
            {
                return;
            }

            int day = StoreStation.Instance.dayCounter;
            if (RelicSaveData.GetInt(VisitDayKey, -1) == day)
            {
                return;
            }

            int dueDay = RelicSaveData.GetInt(DueDayKey, day + 1);
            if (day < dueDay)
            {
                return;
            }

            int chance = RelicSaveData.GetInt(ChanceKey, 50);
            if (UnityEngine.Random.Range(0, 100) < chance)
            {
                RelicSaveData.SetInt(VisitDayKey, day);
                manager.TryAddClient(CreateConfrontClient(), noDuplicate: true);
            }
            else
            {
                ClearPending();
            }
        }

        public static StoreClient CreateConfrontClient()
        {
            string name = RelicSaveData.GetString(ClientNameKey, LocUtil.Get("npc_relic_fraud_buyer_default", "受骗的古玩买家"));
            bool isUpper = RelicSaveData.GetBool(IsUpperKey, false);
            string spriteName = RelicSaveData.GetString(ClientSpriteKey, string.Empty);
            string itemName = RelicSaveData.GetString(ItemNameKey, LocUtil.Get("relic_fraud_default_item_name", "旧时代遗物"));
            int soldPrice = Math.Max(80, RelicSaveData.GetInt(SoldPriceKey, 200));
            bool isCounterfeit = RelicSaveData.GetBool(IsCounterfeitKey, false);
            int penalty = soldPrice;
            const int FraudBanDays = 3;

            StoreClient client = new StoreClient();
            client.identifier = ConfrontClientId;
            client.displayName = name;
            client.spriteName = !string.IsNullOrEmpty(spriteName)
                ? spriteName
                : (isUpper ? SpriteDict.GetRandomUpperSpriteName() : SpriteDict.GetRandomLowerLevelSpriteName());
            client.dismissable = false;
            client.clientIntent = StoreClient.ClientIntent.DIALOGUE;
            client.clientFaction = isUpper ? StoreReputation.FACTION_UPPER_LEVEL : StoreReputation.FACTION_LOWER_LEVEL;
            if (isUpper)
            {
                StoreClientFactionSetup.InitUpperLevelCitizen(client);
            }
            else
            {
                StoreClientFactionSetup.InitLowerLevelCitizen(client);
            }

            string reason = isCounterfeit
                ? LocUtil.Format("fraud_confront_reason_fake", "我把从你这儿买的「{0}」拿去给带鉴定仪的行家一照，居然是件仿制品！", itemName)
                : LocUtil.Format("fraud_confront_reason_label", "我把从你这儿买的「{0}」拿去复检了，品相标签完全是伪造的，成色根本对不上！", itemName);

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("fraud_confront_1", "黑心老板，你还敢开门做生意？！"),
                reason,
                LocUtil.Format("fraud_confront_2", "今天你必须把这单的 {0} 信用点全额退给我，不然我就把这事捅到街面上！", penalty));

            string payBtn = LocUtil.Format("fraud_choice_pay", "全额退款息事宁人（-{0} 信用点）", penalty);
            RelicDialogueHelper.AddBranch(tail, "$", payBtn, payBtn, node =>
            {
                Dialogue reply = new Dialogue();
                node.SetNextDialogue(reply);

                if (!RelicDialogueHelper.HasCash(penalty))
                {
                    reply.SetText(
                        name,
                        LocUtil.Format("fraud_pay_no_cash", "你手头连 {0} 信用点都凑不齐？别拿空话糊弄我，没钱就别想息事宁人！", penalty))
                        .SetNextDialogue(tail);
                    return;
                }

                RelicDialogueHelper.SpendCash(penalty);
                ClearPending();
                RelicDialogueHelper.EndWithLeave(
                    reply.SetText(
                        name,
                        LocUtil.Get("fraud_pay_reply", "哼，算你识相！这笔赔偿我收下了，以后少干这种缺德买卖。")));
            });

            string refuseBtn = LocUtil.Format("fraud_choice_refuse", "死不认账，赶他出门（声望 -15，{0} 天内无遗物买家上门，高概率引发假货风波）", FraudBanDays);
            RelicDialogueHelper.AddBranch(tail, null, refuseBtn, refuseBtn, node =>
            {
                StoreReputation.ModReputation(client.clientFaction, -15, notify: true);
                int today = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
                RelicSaveData.SetInt(FraudBanUntilDayKey, today + FraudBanDays);
                if (UnityEngine.Random.Range(0, 100) < 60)
                {
                    RelicMarketEvents.TryQueueCounterfeitScandal();
                }
                ClearPending();
                RelicDialogueHelper.EndWithLeave(
                    node.NextDialogue().SetText(
                        name,
                        LocUtil.Format("fraud_refuse_reply", "好啊，还敢赖账！你等着，不出明天全街都会知道你这儿专门拿假货坑人，{0} 天内别想再有遗物买家上门！", FraudBanDays)));
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static void ClearPending()
        {
            RelicSaveData.SetBool(PendingKey, false);
            RelicSaveData.SetInt(SoldPriceKey, 0);
            RelicSaveData.SetInt(ChanceKey, 0);
        }
    }
}
