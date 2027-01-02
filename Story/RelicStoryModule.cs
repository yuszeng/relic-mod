using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;
using RelicArchive.Supply;
using RelicArchive.Trade;

namespace RelicArchive.Story
{
    /// <summary>
    /// 剧情模块入口：统一协调山姆·高、旧时代研究家、上层区收藏家与顽固贵族奇遇线的注册与调度。
    /// </summary>
    public sealed class RelicStoryModule : IRelicModule
    {
        public const string SamClientId = SamGaoStory.SamClientId;
        public const string OfficerClientId = SamGaoStory.OfficerClientId;

        private const string ResearcherVisitDayKey = "researcher_last_visit_day";
        private const string CollectorVisitDayKey = "collector_last_visit_day";

        private Harmony harmony;

        public string ModuleName => "Story";

        public void RegisterItems(ModItemDirectory directory)
        {
            directory.Add(RelicItemIds.HydroreedFilterChip, HydroreedChipItem.Create);
            directory.Add(RelicItemIds.AncientDreamDust, AncientDreamDustItem.Create);
            directory.Add(RelicItemIds.AstroPowder, RelicAlchemySystem.CreateAstroPowder);
            directory.Add(RelicItemIds.AstroHerbSeed, RelicAstroHerbHelper.CreateSeed);
            directory.Add(RelicItemIds.AstroHerb, RelicAstroHerbHelper.CreateHerb);
            directory.Add(RelicItemIds.AncientStardust, RelicAlchemySystem.CreateAncientStardust);
            directory.Add(RelicItemIds.AncientSalve, RelicAlchemySystem.CreateAncientSalve);
            directory.Add(RelicItemIds.FailedSludge, RelicAlchemySystem.CreateFailedSludge);
            directory.Add(RelicItemIds.AncientSoulDice, SpecialRelicItems.CreateSoulDice);
            directory.Add(RelicItemIds.AncientFoldingBox, FoldingBoxItem.CreateAncientFoldingBox);
            directory.Add(RelicItemIds.SimpleFoldingBox, FoldingBoxItem.CreateSimpleFoldingBox);
            directory.Add(RelicItemIds.AncientScapegoatDoll, SpecialRelicItems.CreateScapegoatDoll);
            directory.Add(RelicItemIds.StoryPager, StoryPagerItem.Create);
        }

        public void OnEnable()
        {
            harmony = new Harmony("com.relicarchive.story");
            RelicDialogueHelper.InstallPatches(harmony);
            MoistureLimitPatch.InstallPatches(harmony);
            SwapDiceStory.InstallPatches(harmony);
            FoldingBoxItem.InstallPatches(harmony);
            RelicAlchemySystem.InstallPatches(harmony);
            RelicAstroHerbHelper.InstallPatches(harmony);
            RegisterAllClients();
            ModHook.OnGenerateCustomerVeryEarly += OnGenerateEarlyVisitors;
            ModHook.OnGenerateCustomerNormal += OnGenerateScheduledVisitors;
            RelicDropTable.RegisterQuestNeedProvider("researcher", GetResearcherQuestNeeds);
            RelicDropTable.RegisterQuestNeedProvider("collector", GetCollectorQuestNeeds);
            CustomUIDebugPanel.Add(
                "Special",
                "Relic: 剧情与事件调试",
                StoryPagerItem.OpenPagerUI,
                tall: true,
                source: "RelicArchive",
                info: "打开旧时代遗物剧情 NPC 呼叫与次日市场事件调试面板。");
        }

        public void OnDisable()
        {
            RelicDropTable.UnregisterQuestNeedProvider("researcher");
            RelicDropTable.UnregisterQuestNeedProvider("collector");
            CustomUIDebugPanel.Remove("RelicArchive");
            ModHook.OnGenerateCustomerVeryEarly -= OnGenerateEarlyVisitors;
            ModHook.OnGenerateCustomerNormal -= OnGenerateScheduledVisitors;
            harmony?.UnpatchAll(harmony.Id);
            harmony = null;
        }

        public void OnGameReady()
        {
            RegisterAllClients();
            RelicPortraitRegistry.EnsureRegistered();
            RelicAlchemySystem.RegisterCustomLiquids();
            RelicAlchemySystem.RegisterRecipes();
            RelicAstroHerbHelper.RegisterPlantDefinition();
        }

        private static void RegisterAllClients()
        {
            SamGaoStory.RegisterClients();
            StubbornNobleQuest.RegisterClientFactory();
            ScapegoatDollStory.RegisterClientFactories();
            FoldingBoxStory.RegisterClientFactories();
            RuinsNewsInformantStory.RegisterClientFactory();
            RelicConsignStory.RegisterClientFactories();
            SwapDiceStory.RegisterClientFactories();
            RelicWorkshopStory.RegisterClientFactory();
        }

        private static void OnGenerateEarlyVisitors(StoreClientManager manager)
        {
            try
            {
                if (manager == null || StoreStation.Instance == null || PlayerStore.Instance == null)
                {
                    return;
                }

                // 首次安装模组：每个存档来访一次的导师，在拾荒者/供应商生成之前先来播报遗迹新闻
                if (RelicBalance.EnableNpcInformant)
                {
                    RuinsNewsInformantStory.TrySpawnVisitor(manager);
                }

                // 拥有「遗物切开机」后触发一次玛琪拜访，解锁夜间「遗物工坊」（新老存档通用）
                if (RelicBalance.EnableNpcWorkshopMaki)
                {
                    RelicWorkshopStory.TrySpawnVisitor(manager);
                }

                // 古代替罪泥偶与古代空间折叠匣剧情线：提到最前面，避免橱窗原件先被普通/橱窗顾客买走
                if (WildeMinerService.IsStarterUnlocked())
                {
                    int earlyDay = StoreStation.Instance.dayCounter;
                    if (RelicBalance.EnableNpcScapegoatDoll)
                    {
                        ScapegoatDollStory.TrySpawnVisitors(manager, earlyDay);
                    }
                    if (RelicBalance.EnableNpcFoldingBox)
                    {
                        FoldingBoxStory.TrySpawnVisitors(manager, earlyDay);
                    }
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicStoryModule OnGenerateEarlyVisitors failed: " + ex);
            }
        }

        private static void OnGenerateScheduledVisitors(StoreClientManager manager)
        {
            try
            {
                if (manager == null || StoreStation.Instance == null || PlayerStore.Instance == null)
                {
                    return;
                }

                // 尚未解锁遗物起步套组时，不触发遗物剧情 NPC（导师除外，导师在 OnGenerateEarlyVisitors 单独触发）
                if (!WildeMinerService.IsStarterUnlocked())
                {
                    return;
                }

                int day = StoreStation.Instance.dayCounter;
                int dow = day % 7;

                // 周三：旧时代研究家
                if (RelicBalance.EnableNpcResearcher && dow == 3 && RelicSaveData.GetInt(ResearcherVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(ResearcherVisitDayKey, day);
                    manager.TryAddClient(ResearcherStory.CreateResearcherBuyer(), noDuplicate: true);
                }

                // 周五：山姆·高 & 危机警官盘查
                if (RelicBalance.EnableNpcSam)
                {
                    SamGaoStory.TrySpawnVisitors(manager, day, dow);
                }

                // 周六：上层区收藏家
                if (RelicBalance.EnableNpcCollector && dow == 6 && RelicSaveData.GetInt(CollectorVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(CollectorVisitDayKey, day);
                    manager.TryAddClient(CollectorStory.CreateCollectorBuyer(), noDuplicate: true);
                }

                // 上城区顽固男子奇遇线
                if (RelicBalance.EnableNpcStubbornNoble)
                {
                    StubbornNobleQuest.TrySpawnVisitor(manager);
                }

                // 开窗赌石 / 代切掉包委托线
                if (RelicBalance.EnableNpcConsign)
                {
                    RelicConsignStory.TrySpawnVisitor(manager, day);
                }

                // 超古代互换骰子五阶段支线（希尔薇 × 露比）
                if (RelicBalance.EnableNpcSwapDice)
                {
                    SwapDiceStory.TrySpawnVisitors(manager, day);
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicStoryModule OnGenerateScheduledVisitors failed: " + ex);
            }
        }

        public static StoreClient CreateSamClient() => SamGaoStory.CreateSamClient();

        public static StoreClient CreateOfficerClient() => SamGaoStory.CreateOfficerClient();

        private static IEnumerable<string> GetResearcherQuestNeeds()
        {
            int stage = RelicQuestState.GetResearcherStage();
            if (stage < 3 && RelicQuestState.GetResearcherAssignedStage() == stage)
            {
                string targetId = RelicQuestState.GetOrRollResearcherTarget();
                if (!string.IsNullOrEmpty(targetId))
                {
                    yield return targetId;
                }
            }
        }

        private static IEnumerable<string> GetCollectorQuestNeeds()
        {
            int stage = RelicQuestState.GetCollectorStage();
            if (stage < 3 && RelicQuestState.GetCollectorAssignedStage() == stage)
            {
                string targetId = RelicQuestState.GetOrRollCollectorTarget();
                if (!string.IsNullOrEmpty(targetId))
                {
                    yield return targetId;
                }
            }
            else if (stage >= 3 && !RelicQuestState.IsLeylineInfuserUnlocked())
            {
                yield return RelicItemIds.EarthInfusionConduit;
                yield return RelicItemIds.EarthSpiritDew;
            }
        }
    }
}
