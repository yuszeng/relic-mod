using System;
using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;
using RelicArchive.Story;
using UnityEngine;

namespace RelicArchive.Supply
{
    /// <summary>
    /// 由「遗物收购灯牌」吸引上门的成品遗物贩子（诚实拾荒古董商 / 黑市遗物贩子）：
    /// - 定位为常规中低档遗物与低级修复材料（电子组件、金属零件等）的收购渠道，不提供快速批发；
    /// - 不刷新传世档遗物，且排除所有高阶功能消耗品，保留封存块切开机的核心价值；
    /// - 黑市贩子（以及极少数诚实贩子）会混入贴了假品质标签的残缺/仿制遗物，
    ///   需配合「遗物光谱鉴定仪」验明真伪并对质压价（尤其修复材料仅真品有效）。
    /// </summary>
    internal static class RelicDealerNpc
    {
        public const string HonestDealerId = "relic_dealer_honest";
        public const string ShadyDealerId = "relic_dealer_shady";
        public const int BaseAttractionChance = 55;
        private const int HighTierUnlockDay = 14;
        private const string DaysMissedSaveKey = "relic_dealer_sign_days_missed";

        public static int GetDaysMissed()
        {
            return Math.Max(0, RelicSaveData.GetInt(DaysMissedSaveKey, 0));
        }

        public static int GetAttractionChance()
        {
            return Math.Min(100, BaseAttractionChance * (2 + GetDaysMissed()) / 2);
        }

        public static void OnRolled(bool hasBuySign, bool spawnedDealer)
        {
            if (!hasBuySign)
            {
                return;
            }
            RelicSaveData.SetInt(DaysMissedSaveKey, spawnedDealer ? 0 : GetDaysMissed() + 1);
        }

        private static int cachedDay = -1;
        private static string cachedDealerId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            cachedDay = -1;
            cachedDealerId = null;
        }

        public static void Init()
        {
            if (StoreClientListDict.storeClientDict == null)
            {
                return;
            }
            StoreClientListDict.storeClientDict[HonestDealerId] = CreateHonestDealer;
            StoreClientListDict.storeClientDict[ShadyDealerId] = CreateShadyDealer;
        }

        public static void Shutdown()
        {
            ResetDailyCache();
        }

        public static void ResetDailyCache()
        {
            cachedDay = -1;
            cachedDealerId = null;
        }

        /// <summary>
        /// 按下层拾荒者与黑市声望权重决定当日上门的遗物贩子，并按天缓存避免橱窗预测每帧抖动。
        /// </summary>
        public static string PickDailyDealerId()
        {
            int today = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            if (cachedDay == today && !string.IsNullOrEmpty(cachedDealerId))
            {
                return cachedDealerId;
            }

            int llWeight = Mathf.Max(10, StoreReputation.GetLLReputation() + 25);
            int bmWeight = Mathf.Max(10, StoreReputation.GetBMReputation() + 15);
            int roll = UnityEngine.Random.Range(0, llWeight + bmWeight);
            cachedDealerId = roll < llWeight ? HonestDealerId : ShadyDealerId;
            cachedDay = today;
            return cachedDealerId;
        }

        public static StoreClient CreateHonestDealer()
        {
            string displayName = LocUtil.Get("npc_relic_dealer_honest_name");
            string greeting = LocUtil.Get("npc_relic_dealer_honest_greet");
            string offer = LocUtil.Get("npc_relic_dealer_honest_offer");

            StoreClient client = new StoreClient();
            client.identifier = HonestDealerId;
            client.displayName = displayName;
            client.spriteName = SpriteDict.GetRandomScavSpriteName();
            client.clientFaction = "FACTION_LOWER_LEVEL";
            StoreClientFactionSetup.InitScav(client);
            client.clientIntent = StoreClient.ClientIntent.SELL;
            client.isOfferWholesale = false;
            client.isBargainAvailable = true;
            client.acceptRetailMarkup = false;

            int count = RollStockCount();
            client.mainDialogue
                .SetText(displayName, greeting)
                .NextDialogue()
                .SetText(displayName, offer)
                .SetEndAction(delegate
                {
                    AddDealerStock(count, isShady: false);
                    client.OnIntroduced();
                });

            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                displayName,
                new[] { LocUtil.Get("npc_relic_dealer_honest_sold") },
                new[] { LocUtil.Get("npc_relic_dealer_honest_done") });
            client.CompleteClientCreation();
            return client;
        }

        public static StoreClient CreateShadyDealer()
        {
            string displayName = LocUtil.Get("npc_relic_dealer_shady_name");
            string greeting = LocUtil.Get("npc_relic_dealer_shady_greet");
            string offer = LocUtil.Get("npc_relic_dealer_shady_offer");

            StoreClient client = new StoreClient();
            client.identifier = ShadyDealerId;
            client.displayName = displayName;
            client.spriteName = SpriteDict.GetRandomShadySpriteName();
            client.clientFaction = "FACTION_BLACK_MARKET";
            StoreClientFactionSetup.InitBlackMarket(client);
            client.clientIntent = StoreClient.ClientIntent.SELL;
            client.isOfferWholesale = false;
            client.isBargainAvailable = true;
            client.acceptRetailMarkup = false;

            int count = RollStockCount();
            client.mainDialogue
                .SetText(displayName, greeting)
                .NextDialogue()
                .SetText(displayName, offer)
                .SetEndAction(delegate
                {
                    AddDealerStock(count, isShady: true);
                    client.OnIntroduced();
                });

            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                displayName,
                new[] { LocUtil.Get("npc_relic_dealer_shady_sold") },
                new[] { LocUtil.Get("npc_relic_dealer_shady_done") });
            client.CompleteClientCreation();
            return client;
        }

        private static void AddDealerStock(int count, bool isShady)
        {
            if (PlayerStore.Instance == null)
            {
                return;
            }

            bool bringMaterial = UnityEngine.Random.Range(0, 100) < (isShady ? 30 : 50);
            var usedIds = new HashSet<string>(StringComparer.Ordinal);
            if (bringMaterial)
            {
                GameItem materialItem = SpawnDealerRelic(isShady, spawnMaterialSlot: true, usedIds);
                if (materialItem != null)
                {
                    usedIds.Add(materialItem.identifier);
                    PlayerStore.Instance.AddDirectSellingItemToTable(materialItem);
                }
            }
            for (int i = 0; i < count; i++)
            {
                GameItem item = SpawnDealerRelic(isShady, spawnMaterialSlot: false, usedIds);
                if (item != null)
                {
                    usedIds.Add(item.identifier);
                    PlayerStore.Instance.AddDirectSellingItemToTable(item);
                }
            }
        }

        private static GameItem SpawnDealerRelic(bool isShady, bool spawnMaterialSlot, HashSet<string> usedIds)
        {
            RelicDefinition def = spawnMaterialSlot
                ? PickCoreMaterialDefinition()
                : PickDefinitionByTier(PickTier(isShady), allowCoreMaterial: false, usedIds);
            if (def == null)
            {
                def = PickDefinitionByTier(PickTier(isShady), allowCoreMaterial: false, usedIds);
            }
            if (def == null)
            {
                return null;
            }

            GameItem item = DirectoryMaster.Create<GameItem>(def.Id);
            if (item == null)
            {
                return null;
            }

            RelicQuality realQuality = PickRealQuality(def, isShady);
            int agingNights = (!item.IsTag(RelicItemIds.TagUseCharges) && UnityEngine.Random.Range(0, 100) < (isShady ? 15 : 22))
                ? UnityEngine.Random.Range(1, 4)
                : 0;

            RelicStateHelper.ApplyState(item, def, realQuality, agingNights);

            // 不诚实贩子高概率给残缺/仿制遗物贴假标签；诚实贩子偶有眼拙看走眼的情况
            if (ShouldApplyFakeLabel(def, realQuality, isShady))
            {
                RelicQuality fakeQuality = PickFakeDisplayQuality(def, realQuality, isShady);
                if (fakeQuality != realQuality)
                {
                    RelicStateHelper.ApplyDeceptiveLabel(item, fakeQuality);
                }
            }

            // 诚实贩子进货价 85%~90%（10%~15% 折），黑市贩子进货价 88%~92%（8%~12% 折）；买入后自动清除 TemporaryBuying
            int discountPct = isShady
                ? UnityEngine.Random.Range(8, 13)
                : UnityEngine.Random.Range(10, 16);
            ItemFeature discountFeature = new ItemFeature(ItemFeature.FeatureType.TemporaryBuying);
            discountFeature.identifier = "relic_dealer_discount";
            discountFeature.category = "relic_dealer_discount";
            discountFeature.valueStage = ItemFeature.ValueStage.Final;
            discountFeature.isDisabled = false;
            string discountDisplay = LocUtil.Get("item_feature_dealer_discount");
            discountFeature.SetPublicDisplay(discountDisplay);
            discountFeature.SetActualDisplay(discountDisplay);
            discountFeature.isFeatureMatch = true;
            discountFeature.isExposable = false;
            discountFeature.SetPreExposedValueMod(-discountPct);
            item.AddItemFeature(discountFeature);
            item.SyncModifiedState();

            return item;
        }

        private static int RollStockCount()
        {
            int today = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            if (today >= 60) return UnityEngine.Random.Range(4, 7);
            if (today >= 30) return UnityEngine.Random.Range(3, 6);
            return UnityEngine.Random.Range(2, 5);
        }

        private static RelicTier PickTier(bool isShady)
        {
            int today = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            int roll = UnityEngine.Random.Range(0, 100);

            if (isShady)
            {
                if (today >= 40)
                {
                    if (roll < 30) return RelicTier.Low;
                    if (roll < 80) return RelicTier.Mid;
                    return RelicTier.High;
                }
                bool allowHigh = today >= HighTierUnlockDay;
                if (roll < 50) return RelicTier.Low;
                if (roll < 85 || !allowHigh) return RelicTier.Mid;
                return RelicTier.High;
            }

            if (today >= 50)
            {
                if (roll < 30) return RelicTier.Low;
                if (roll < 85) return RelicTier.Mid;
                return RelicTier.High;
            }
            if (today >= 20)
            {
                if (roll < 45) return RelicTier.Low;
                if (roll < 90) return RelicTier.Mid;
                return RelicTier.High;
            }
            if (roll < 75) return RelicTier.Low;
            return RelicTier.Mid;
        }

        private static RelicDefinition PickCoreMaterialDefinition()
        {
            List<RelicDefinition> pool = new List<RelicDefinition>();
            for (int i = 0; i < RelicCatalog.Relics.Count; i++)
            {
                RelicDefinition def = RelicCatalog.Relics[i];
                if (def != null && !def.BrokerExclusive && def.Role == RelicRole.CoreMaterial && def.Tier != RelicTier.Top)
                {
                    pool.Add(def);
                }
            }
            return pool.Count > 0 ? pool[UnityEngine.Random.Range(0, pool.Count)] : null;
        }

        private static RelicDefinition PickDefinitionByTier(RelicTier tier, bool allowCoreMaterial, HashSet<string> usedIds)
        {
            List<RelicDefinition> pool = new List<RelicDefinition>();
            for (int i = 0; i < RelicCatalog.Relics.Count; i++)
            {
                RelicDefinition def = RelicCatalog.Relics[i];
                if (def != null
                    && !def.BrokerExclusive
                    && def.Tier == tier
                    && def.Tier != RelicTier.Top
                    && def.Role != RelicRole.Consumable
                    && (allowCoreMaterial || def.Role != RelicRole.CoreMaterial)
                    && (usedIds == null || !usedIds.Contains(def.Id)))
                {
                    pool.Add(def);
                }
            }

            if (pool.Count == 0)
            {
                for (int i = 0; i < RelicCatalog.Relics.Count; i++)
                {
                    RelicDefinition def = RelicCatalog.Relics[i];
                    if (def != null
                        && !def.BrokerExclusive
                        && def.Tier != RelicTier.Top
                        && def.Role != RelicRole.Consumable
                        && (allowCoreMaterial || def.Role != RelicRole.CoreMaterial)
                        && (usedIds == null || !usedIds.Contains(def.Id)))
                    {
                        pool.Add(def);
                    }
                }
            }

            return pool.Count > 0 ? pool[UnityEngine.Random.Range(0, pool.Count)] : null;
        }

        private static RelicQuality PickRealQuality(RelicDefinition def, bool isShady)
        {
            int roll = UnityEngine.Random.Range(0, 100);
            if (isShady)
            {
                if (roll < 35) return RelicQuality.Counterfeit;
                if (roll < 65) return RelicQuality.Damaged;
                if (roll < 92) return RelicQuality.Normal;
                return RelicQuality.Perfect;
            }

            if (roll < 5) return RelicQuality.Counterfeit;
            if (roll < 35) return RelicQuality.Damaged;
            if (roll < 90) return RelicQuality.Normal;
            return RelicQuality.Perfect;
        }

        private static bool ShouldApplyFakeLabel(RelicDefinition def, RelicQuality realQuality, bool isShady)
        {
            if (realQuality != RelicQuality.Counterfeit && realQuality != RelicQuality.Damaged)
            {
                return false;
            }

            int chance = isShady ? 68 : 15;
            return UnityEngine.Random.Range(0, 100) < chance;
        }

        private static RelicQuality PickFakeDisplayQuality(RelicDefinition def, RelicQuality realQuality, bool isShady)
        {
            if (RelicStateHelper.IsTopTier(def))
            {
                return RelicQuality.Normal;
            }

            if (isShady)
            {
                return UnityEngine.Random.Range(0, 100) < 45
                    ? RelicQuality.Perfect
                    : RelicQuality.Normal;
            }

            return RelicQuality.Normal;
        }
    }
}
