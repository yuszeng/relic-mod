using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Trade
{
    /// <summary>
    /// 阶段 6 模块：安装仿制品鉴定补丁、注册 4 类遗物买家，并根据橱窗库存与遗物灯牌吸引买家到店。
    /// </summary>
    public sealed class RelicTradeModule : IRelicModule
    {
        private Harmony harmony;

        public string ModuleName => "Trade";

        public void RegisterItems(ModItemDirectory directory)
        {
        }

        public void OnEnable()
        {
            harmony = new Harmony("com.relicarchive.trade");
            RelicAppraisalService.InstallPatches(harmony);
            RelicFraudPenaltyService.InstallPatches(harmony);
            RelicMarketEvents.InstallPatches(harmony);
            RelicBuyerFactory.RegisterClients();
            RelicFraudPenaltyService.RegisterClientFactory();
            RelicMarketEvents.Register();
            ModHook.OnGenerateCustomerNormal += OnGenerateCustomers;
        }

        public void OnDisable()
        {
            ModHook.OnGenerateCustomerNormal -= OnGenerateCustomers;
            RelicMarketEvents.Unregister();
            harmony?.UnpatchAll(harmony.Id);
            harmony = null;
        }

        public void OnGameReady()
        {
            RelicBuyerFactory.RegisterClients();
            RelicFraudPenaltyService.RegisterClientFactory();
        }

        private static void OnGenerateCustomers(StoreClientManager manager)
        {
            try
            {
                if (manager == null)
                {
                    return;
                }

                // 售假事后追责回访不受橱窗是否有遗物或停客封杀限制
                // 橱窗遗物买家的生成已统一交由 RelicShowcasePatches.GetDisplayCasePredictionPostfix 处理（避免一天重复刷出多名买家）
                if (RelicBalance.EnableNpcFraudConfront)
                {
                    RelicFraudPenaltyService.TrySpawnConfrontClient(manager);
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicTradeModule OnGenerateCustomers failed: " + ex);
            }
        }

        internal static int GetStoreAttractiveness()
        {
            return PlayerStore.Instance != null
                ? PlayerStore.Instance.GetCurrentStoreAttractiveness()
                : 100;
        }

        /// <summary>
        /// 遗物买家到店概率：基础 35% + 每件展示遗物 +10%（基础上限 70%），
        /// 再叠加店铺吸引力加成（100 为基准，每 +25 点 +1%，最高 +25%；低于 100 最多 -15%），总范围 15%~95%。
        /// 注：买家预算的吸引力加成（300/450/600/750/900 分别 +10%/+25%/+50%/+75%/+100%）由原版 StoreClient.SetBudget 自动生效。
        /// </summary>
        internal static int ComputeRelicBuyerSpawnChance(int relicCount, int attractiveness)
        {
            int baseChance = Math.Min(70, 35 + relicCount * 10);
            int delta = attractiveness - 100;
            int attractBonus = delta >= 0
                ? Math.Min(25, delta / 25)
                : Math.Max(-15, delta / 10);
            return Math.Max(15, Math.Min(95, baseChance + attractBonus));
        }

        internal static bool TryGetShowcaseRelicStats(
            out int relicCount,
            out int maxSingleValue,
            out long totalRelicValue,
            out string sampleRelicId)
        {
            relicCount = 0;
            maxSingleValue = 0;
            totalRelicValue = 0;
            sampleRelicId = null;

            if (EmporiumEntry.Instance == null || EmporiumEntry.Instance.showcaseElement == null)
            {
                return false;
            }

            List<GameItem> allItems = GraphUtils.FindAllChildrenType<GameItem>(EmporiumEntry.Instance.showcaseElement);
            if (allItems == null || allItems.Count == 0)
            {
                return false;
            }

            foreach (GameItem item in allItems)
            {
                if (!RelicStateHelper.IsRelic(item))
                {
                    continue;
                }

                long value = item.GetCurrentValue(
                    useRetailMarkup: false,
                    withChild: true,
                    includeEvents: true,
                    forceMarkup: false,
                    0L);
                relicCount++;
                if (value >= maxSingleValue)
                {
                    maxSingleValue = value > int.MaxValue ? int.MaxValue : (int)value;
                    sampleRelicId = item.identifier;
                }
                totalRelicValue += value;
            }

            return relicCount > 0;
        }

        internal static string PickDynamicRelicBuyerId(int maxSingleValue, long totalRelicValue)
        {
            int roll = UnityEngine.Random.Range(0, 100);
            if (maxSingleValue >= 450 || totalRelicValue >= 1000)
            {
                return roll < 60
                    ? RelicBuyerFactory.WealthyBuyerId
                    : RelicBuyerFactory.UpperBuyerId;
            }

            if (maxSingleValue >= 180 || totalRelicValue >= 350)
            {
                return roll < 65
                    ? RelicBuyerFactory.UpperBuyerId
                    : RelicBuyerFactory.NormalBuyerId;
            }

            return RelicBuyerFactory.NormalBuyerId;
        }

        private static StoreClient PickDynamicRelicBuyer(int maxSingleValue, long totalRelicValue)
        {
            string buyerId = PickDynamicRelicBuyerId(maxSingleValue, totalRelicValue);
            if (buyerId == RelicBuyerFactory.WealthyBuyerId)
            {
                return RelicBuyerFactory.CreateWealthyBuyer(maxSingleValue);
            }
            if (buyerId == RelicBuyerFactory.UpperBuyerId)
            {
                return RelicBuyerFactory.CreateUpperBuyer(maxSingleValue);
            }
            return RelicBuyerFactory.CreateNormalBuyer();
        }
    }
}
