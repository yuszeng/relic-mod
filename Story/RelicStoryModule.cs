using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Items;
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
            directory.Add(RelicItemIds.AncientSoulDice, SpecialRelicItems.CreateSoulDice);
            directory.Add(RelicItemIds.AncientFoldingBox, FoldingBoxItem.CreateAncientFoldingBox);
            directory.Add(RelicItemIds.SimpleFoldingBox, FoldingBoxItem.CreateSimpleFoldingBox);
            directory.Add(RelicItemIds.AncientScapegoatDoll, SpecialRelicItems.CreateScapegoatDoll);
            directory.Add(RelicItemIds.StoryPager, StoryPagerItem.Create);
        }

        public void OnEnable()
        {
            harmony = new Harmony("com.relicarchive.story");
            MoistureLimitPatch.InstallPatches(harmony);
            RegisterAllClients();
            ModHook.OnPlaceInventorInventoryItemEarly += OnPlaceInventorItems;
            ModHook.OnGenerateCustomerNormal += OnGenerateScheduledVisitors;
        }

        public void OnDisable()
        {
            ModHook.OnGenerateCustomerNormal -= OnGenerateScheduledVisitors;
            ModHook.OnPlaceInventorInventoryItemEarly -= OnPlaceInventorItems;
            harmony?.UnpatchAll(harmony.Id);
            harmony = null;
        }

        public void OnGameReady()
        {
            RegisterAllClients();
            RelicPortraitRegistry.EnsureRegistered();
        }

        private static void RegisterAllClients()
        {
            SamGaoStory.RegisterClients();
            StubbornNobleQuest.RegisterClientFactory();
            ScapegoatDollStory.RegisterClientFactories();
            FoldingBoxStory.RegisterClientFactories();
            RuinsNewsInformantStory.RegisterClientFactory();
            RelicConsignStory.RegisterClientFactories();
        }

        private static void OnGenerateScheduledVisitors(StoreClientManager manager)
        {
            try
            {
                if (manager == null || StoreStation.Instance == null)
                {
                    return;
                }

                int day = StoreStation.Instance.dayCounter;
                int dow = day % 7;

                // 首次安装模组：每个存档来访一次的情报贩子，播报寒星/地脉遗迹新闻
                RuinsNewsInformantStory.TrySpawnVisitor(manager);

                // 周三：旧时代研究家
                if (dow == 3 && RelicSaveData.GetInt(ResearcherVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(ResearcherVisitDayKey, day);
                    manager.TryAddClient(ResearcherStory.CreateResearcherBuyer(), noDuplicate: true);
                }

                // 周五：山姆·高 & 危机警官盘查
                SamGaoStory.TrySpawnVisitors(manager, day, dow);

                // 周六：上层区收藏家
                if (dow == 6 && RelicSaveData.GetInt(CollectorVisitDayKey, -1) != day)
                {
                    RelicSaveData.SetInt(CollectorVisitDayKey, day);
                    manager.TryAddClient(CollectorStory.CreateCollectorBuyer(), noDuplicate: true);
                }

                // 上城区顽固男子奇遇线
                StubbornNobleQuest.TrySpawnVisitor(manager);

                // 古代替罪泥偶（霍克线）与古代空间折叠匣（双人反差线）
                ScapegoatDollStory.TrySpawnVisitors(manager, day);
                FoldingBoxStory.TrySpawnVisitors(manager, day);

                // 开窗赌石 / 代切掉包委托线
                RelicConsignStory.TrySpawnVisitor(manager, day);
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicStoryModule OnGenerateScheduledVisitors failed: " + ex);
            }
        }

        public static StoreClient CreateSamClient() => SamGaoStory.CreateSamClient();

        public static StoreClient CreateOfficerClient() => SamGaoStory.CreateOfficerClient();

        private static void OnPlaceInventorItems(List<GameItem> playerOwnedItems)
        {
            try
            {
                if (PlayerStore.Instance == null)
                {
                    return;
                }

                TryStockItem(playerOwnedItems, RelicItemIds.StoryPager);

                if (RelicQuestState.IsHydroreedChipUnlocked())
                {
                    TryStockItem(playerOwnedItems, RelicItemIds.HydroreedFilterChip);
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicStoryModule OnPlaceInventorItems failed: " + ex);
            }
        }

        private static void TryStockItem(List<GameItem> playerOwnedItems, string itemId)
        {
            if (PlayerStore.Instance.IsPlayerOwnThisItem(itemId))
            {
                return;
            }

            if (playerOwnedItems != null)
            {
                foreach (GameItem item in playerOwnedItems)
                {
                    if (item != null && item.identifier == itemId)
                    {
                        return;
                    }
                }
            }

            PlayerStore.Instance.AddDirectSellingItemToTable(itemId);
        }
    }
}
