using HarmonyLib;
using RelicArchive.Core;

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
            WildeMinerService.Init(harmony);
        }

        public void OnDisable()
        {
            WildeMinerService.Shutdown();
            RelicExcavatorNpc.Shutdown();
            harmony?.UnpatchAll(harmony.Id);
            harmony = null;
        }

        public void RegisterItems(ModItemDirectory directory)
        {
        }

        public void OnGameReady()
        {
            WildeMinerService.RegisterNetworkUpgrades();
        }
    }
}
