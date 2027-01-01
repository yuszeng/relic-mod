using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Items;

namespace RelicArchive.Supply
{
    /// <summary>
    /// 第二阶段供应模块入口：统一装配拾荒客扩展、周三遗物挖掘师、王尔德雇佣矿工。
    /// </summary>
    public sealed class RelicSupplyModule : IRelicModule
    {
        private Harmony harmony;

        public string ModuleName => "Supply";

        public void OnEnable()
        {
            harmony = new Harmony("com.relicarchive.supply");
            ScavengerStockPatch.Apply(harmony);
            RelicExcavatorNpc.Init();
            RelicDealerNpc.Init();
            WildeMinerService.Init(harmony);
            RelicStoneBrokerService.Init(harmony);
        }

        public void OnDisable()
        {
            RelicWorkshopLocation.Unregister();
            RelicWorkshopShopUI.Close();
            RelicNightShopCatalog.ResetCache();
            RelicStoneBrokerService.Shutdown();
            WildeMinerService.Shutdown();
            RelicDealerNpc.Shutdown();
            RelicExcavatorNpc.Shutdown();
            harmony?.UnpatchAll(harmony.Id);
            harmony = null;
        }

        public void RegisterItems(ModItemDirectory directory)
        {
            directory.Add(RelicItemIds.MinerCard, WildeMinerService.CreateMinerCard);
            directory.Add(RelicItemIds.StoneBrokerCard, RelicStoneBrokerService.CreateStoneBrokerCard);
        }

        public void OnGameReady()
        {
            RelicExcavatorNpc.Init();
            RelicDealerNpc.ResetDailyCache();
            RelicDealerNpc.Init();
            WildeMinerService.RegisterNetworkUpgrades();
            RelicStoneBrokerService.RegisterNetworkUpgrades();
            RelicNightShopCatalog.ResetCache();
            RelicWorkshopLocation.EnsureSharpTextures();
            RelicWorkshopLocation.Register();
        }
    }
}
