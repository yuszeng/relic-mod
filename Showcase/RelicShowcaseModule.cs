using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Items;

namespace RelicArchive.Showcase
{
    /// <summary>
    /// 阶段 7 模块：注册遗物展示柜与遗物灯牌、安装橱窗统计补丁，并上架至商店。
    /// </summary>
    public sealed class RelicShowcaseModule : IRelicModule
    {
        private static readonly string[] ShopItemIds =
        {
            RelicItemIds.RelicSign,
        };

        private Harmony harmony;

        public string ModuleName => "Showcase";

        public void RegisterItems(ModItemDirectory directory)
        {
            directory.Add(RelicItemIds.RelicShowcase, RelicShowcaseItem.CreateShowcase);
            directory.Add(RelicItemIds.RelicSign, RelicShowcaseItem.CreateSign);
        }

        public void OnEnable()
        {
            harmony = new Harmony("com.relicarchive.showcase");
            RelicShowcasePatches.InstallPatches(harmony);
            ModHook.OnPlaceInventorInventoryItemEarly += OnPlaceInventorItems;
        }

        public void OnDisable()
        {
            ModHook.OnPlaceInventorInventoryItemEarly -= OnPlaceInventorItems;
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
