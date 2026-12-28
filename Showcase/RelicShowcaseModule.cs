using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Items;
using RelicArchive.Supply;

namespace RelicArchive.Showcase
{
    /// <summary>
    /// 阶段 7 模块：注册遗物灯牌、安装橱窗遗物类型与灯牌吸引补丁，并上架至商店。
    /// </summary>
    public sealed class RelicShowcaseModule : IRelicModule
    {
        private static readonly string[] ShopItemIds =
        {
            RelicItemIds.RelicSign,
            RelicItemIds.RelicBuySign,
            RelicItemIds.RelicScanner,
        };

        private Harmony harmony;

        public string ModuleName => "Showcase";

        public void RegisterItems(ModItemDirectory directory)
        {
            directory.Add(RelicItemIds.RelicSign, RelicShowcaseItem.CreateSign);
            directory.Add(RelicItemIds.RelicBuySign, RelicShowcaseItem.CreateBuySign);
            directory.Add(RelicItemIds.RelicScanner, RelicScannerHelper.CreateScanner);
        }

        public void OnEnable()
        {
            harmony = new Harmony("com.relicarchive.showcase");
            RelicShowcasePatches.InstallPatches(harmony);
            RelicScannerHelper.InstallPatches(harmony);
            ModHook.OnPlaceInventorInventoryItemLate += OnPlaceInventorItems;
            ModHook.OnLeavingStoreEarly += RelicScannerHelper.CloseWindow;
        }

        public void OnDisable()
        {
            ModHook.OnPlaceInventorInventoryItemLate -= OnPlaceInventorItems;
            ModHook.OnLeavingStoreEarly -= RelicScannerHelper.CloseWindow;
            RelicScannerHelper.CloseWindow();
            harmony?.UnpatchAll(harmony.Id);
            harmony = null;
        }

        public void OnGameReady()
        {
        }

        private static void OnPlaceInventorItems(List<GameItem> playerOwnedItems)
        {
            try
            {
                if (PlayerStore.Instance == null)
                {
                    return;
                }

                HashSet<string> ownedIds = new HashSet<string>();
                if (playerOwnedItems != null)
                {
                    foreach (GameItem item in playerOwnedItems)
                    {
                        if (item != null && !string.IsNullOrEmpty(item.identifier))
                        {
                            ownedIds.Add(item.identifier);
                        }
                    }
                }

                foreach (string id in ShopItemIds)
                {
                    if (id == RelicItemIds.RelicSign && !WildeMinerService.IsStarterUnlocked())
                    {
                        continue;
                    }
                    if (ownedIds.Contains(id) || PlayerStore.Instance.IsPlayerOwnThisItem(id))
                    {
                        continue;
                    }
                    PlayerStore.Instance.AddDirectSellingItemToTable(id);
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicShowcaseModule OnPlaceInventorItems failed: " + ex);
            }
        }
    }
}
