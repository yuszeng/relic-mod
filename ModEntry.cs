using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Items;
using RelicArchive.Machines;
using RelicArchive.Showcase;
using RelicArchive.Story;
using RelicArchive.Supply;
using RelicArchive.Trade;

namespace RelicArchive
{
    /// <summary>
    /// 模组主入口：只负责组装各分层模块（IRelicModule）与分发生命周期事件，
    /// 不包含任何具体玩法逻辑。后续阶段新增功能只需在此追加模块实例。
    /// </summary>
    public class ModEntry : IMod
    {
        public static ModEntry Instance { get; private set; }

        private readonly List<IRelicModule> modules = new List<IRelicModule>
        {
            new RelicItemModule(),
            new RelicSupplyModule(),
            new RelicMachineModule(),
            new RelicTradeModule(),
            new RelicShowcaseModule(),
            new RelicStoryModule(),
            new RelicScenarioModule(),
        };

        public void Init(ModManifest manifest)
        {
            Instance = this;
            var log = new ModLog(manifest);
            ModContext.Initialize(manifest, log);
            RelicBalance.Define(manifest);
            log.Log($"{manifest.Name} v{manifest.ModVersion} initialized.");
        }

        public void OnEnable()
        {
            RelicDiagnostics.Install();
            RelicGuideShapeFix.Hook();
            RelicAuraManager.Install();
            ModHook.OnModItemDirectoryInit += OnItemDirectoryInit;
            ModHook.OnGameLoadedNormal += OnGameLoadedNormal;
            ModHook.OnGameLoadedLate += OnGameLoadedLate;
            ModHook.OnNewGameStarted += OnNewGameStarted;

            foreach (IRelicModule module in modules)
            {
                module.OnEnable();
            }

            ModContext.Log?.Log("RelicArchive enabled.");
        }

        public void OnDisable()
        {
            RelicDiagnostics.Uninstall();
            RelicGuideShapeFix.Unhook();
            RelicAuraManager.Uninstall();
            ModHook.OnModItemDirectoryInit -= OnItemDirectoryInit;
            ModHook.OnGameLoadedNormal -= OnGameLoadedNormal;
            ModHook.OnGameLoadedLate -= OnGameLoadedLate;
            ModHook.OnNewGameStarted -= OnNewGameStarted;

            for (int i = modules.Count - 1; i >= 0; i--)
            {
                modules[i].OnDisable();
            }

            ModContext.Log?.Log("RelicArchive disabled.");
        }

        private void OnItemDirectoryInit(ModItemDirectory directory)
        {
            RelicGuideShapeFix.OnDirectoryInit(directory);
            foreach (IRelicModule module in modules)
            {
                module.RegisterItems(directory);
            }
        }

        private void OnGameLoadedNormal()
        {
            NotifyGameReady();
        }

        private void OnGameLoadedLate()
        {
            // 物品栏在 OnGameLoadedNormal 之后才反序列化完成，此处再补记旧存档王尔德起步套组解锁状态、清理残留配送标记并检查自动补发指南。
            Supply.WildeMinerService.BackfillLegacyNetworkUnlocks();
            Supply.WildeMinerService.ReconcileLegacyState();
            Supply.RelicStoneBrokerService.ReconcileLegacyState();
            Story.RelicQuestState.RefreshSavedAstroRecipeNotes();
            Supply.WildeMinerService.EnsureGuideIfAutoGrantEnabled();
        }

        private void OnNewGameStarted(string scenarioId)
        {
            NotifyGameReady();
        }

        private void NotifyGameReady()
        {
            foreach (IRelicModule module in modules)
            {
                module.OnGameReady();
            }
        }
    }
}
