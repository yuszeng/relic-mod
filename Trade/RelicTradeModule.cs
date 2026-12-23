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
            RelicBuyerFactory.RegisterClients();
            ModHook.OnGenerateCustomerNormal += OnGenerateCustomers;
        }

        public void OnDisable()
        {
            ModHook.OnGenerateCustomerNormal -= OnGenerateCustomers;
            harmony?.UnpatchAll(harmony.Id);
            harmony = null;
        }

        public void OnGameReady()
        {
            RelicBuyerFactory.RegisterClients();
        }

        private static void OnGenerateCustomers(StoreClientManager manager)
        {
            try
            {
                if (manager == null)
                {
                    return;
                }

                int relicCount = ShowcaseHelper.GetTypeCount(RelicItemIds.TypeRelic);
                bool hasSign = ShowcaseHelper.IsShowcaseContainItemById(RelicItemIds.RelicSign);

                if (relicCount <= 0 && !hasSign)
                {
                    return;
                }

                int chance = hasSign ? 65 : 35;
                if (UnityEngine.Random.Range(0, 100) >= chance)
                {
                    return;
                }

                int roll = UnityEngine.Random.Range(0, 100);
                StoreClient buyer = roll < 60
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
