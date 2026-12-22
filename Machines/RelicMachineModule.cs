using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Items;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 机器模块入口（Phase 3+）：注册切开机、翻新机、做旧机等机器物品、升级补丁及博士柜台货架。
    /// </summary>
    public sealed class RelicMachineModule : IRelicModule
    {
        private static readonly string[] ShopMachineIds =
        {
            RelicItemIds.CutterMachine,
            RelicItemIds.RefurbishMachine,
            RelicItemIds.AgingMachine,
        };

        private Harmony harmony;

        public string ModuleName => "Machines";

        public void OnEnable()
        {
            harmony = new Harmony("com.relicarchive.machines");
            CutterUpgrade.InstallPatches(harmony);
            ModHook.OnPlaceInventorInventoryItemEarly += OnPlaceInventorItems;
        }

        public void OnDisable()
        {
            ModHook.OnPlaceInventorInventoryItemEarly -= OnPlaceInventorItems;
            harmony?.UnpatchAll(harmony.Id);
            harmony = null;
        }

        public void RegisterItems(ModItemDirectory directory)
        {
            directory.Add(RelicItemIds.CutterMachine, CutterMachine.Create);
            directory.Add(RelicItemIds.RefurbishMachine, RefurbishMachine.Create);
            directory.Add(RelicItemIds.AgingMachine, AgingMachine.Create);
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

                foreach (string machineId in ShopMachineIds)
                {
                    if (ownedIds.Contains(machineId) || PlayerStore.Instance.IsPlayerOwnThisItem(machineId))
                    {
                        continue;
                    }
                    PlayerStore.Instance.AddDirectSellingItemToTable(machineId);
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicMachineModule OnPlaceInventorItems failed: " + ex);
            }
        }
    }
}
