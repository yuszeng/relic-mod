using System;
using HarmonyLib;
using RelicArchive.Core;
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

                // 售假事后追责回访不受橱窗是否有遗物限制
                RelicFraudPenaltyService.TrySpawnConfrontClient(manager);

                int relicCount = ShowcaseHelper.GetTypeCount(RelicItemIds.TypeRelic);
                if (relicCount <= 0)
                {
                    return;
                }

                int chance = Math.Min(70, 35 + relicCount * 10);
                if (UnityEngine.Random.Range(0, 100) >= chance)
                {
                    return;
                }

                // 橱窗放有遗物时，优先吸引上层区原版立绘顾客（65% 上层区 / 35% 普通散客）
                int roll = UnityEngine.Random.Range(0, 100);
                StoreClient buyer = roll < 35
                    ? RelicBuyerFactory.CreateNormalBuyer()
                    : RelicBuyerFactory.CreateUpperBuyer();

                manager.TryAddClient(buyer, noDuplicate: true);
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicTradeModule OnGenerateCustomers failed: " + ex);
            }
        }
    }
}
