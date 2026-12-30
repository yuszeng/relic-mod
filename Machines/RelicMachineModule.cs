using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;
using RelicArchive.Story;
using RelicArchive.Supply;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 机器模块入口（Phase 3+）：注册切开机、翻新机、做旧机等机器物品、升级补丁及博士柜台货架。
    /// </summary>
    public sealed class RelicMachineModule : IRelicModule
    {
        private const string CardSubtitle = "RelicMining";

        private static readonly string[] AlwaysShopIds =
        {
            RelicItemIds.CutterMachine,
        };

        private static readonly string[] RestorationShopIds =
        {
            RelicItemIds.RefurbishMachine,
            RelicItemIds.AgingMachine,
        };

        private Harmony harmony;
        private bool networkRegistered;

        public string ModuleName => "Machines";

        public void OnEnable()
        {
            harmony = new Harmony("com.relicarchive.machines");
            CutterUpgrade.InstallPatches(harmony);
            ChargerUpgrade.Register();
            FurnaceUpgrade.InstallPatches(harmony);
            AgingUpgrade.InstallPatches(harmony);
            ModHook.OnPlaceInventorInventoryItemEarly += OnPlaceInventorItemsEarly;
            ModHook.OnPlaceInventorInventoryItemLate += OnPlaceInventorItemsLate;
        }

        public void OnDisable()
        {
            networkRegistered = false;
            ModHook.OnPlaceInventorInventoryItemEarly -= OnPlaceInventorItemsEarly;
            ModHook.OnPlaceInventorInventoryItemLate -= OnPlaceInventorItemsLate;
            harmony?.UnpatchAll(harmony.Id);
            harmony = null;
        }

        public void RegisterItems(ModItemDirectory directory)
        {
            directory.Add(RelicItemIds.CutterMachine, CutterMachine.Create);
            directory.Add(RelicItemIds.RefurbishMachine, RefurbishMachine.Create);
            directory.Add(RelicItemIds.FabricatorMachine, FabricatorMachine.Create);
            directory.Add(RelicItemIds.AgingMachine, AgingMachine.Create);
            directory.Add(RelicItemIds.ChargerMachine, ChargerMachine.Create);
            directory.Add(RelicItemIds.FurnaceMachine, AncientFurnaceMachine.Create);
            directory.Add(RelicItemIds.BatteryPackerMachine, BatteryPackerMachine.Create);
            directory.Add(RelicItemIds.LeylineInfuserMachine, LeylineInfuserMachine.Create);
            directory.Add(RelicItemIds.HeteroRechargerMachine, HeteroRechargerMachine.Create);
        }

        public void OnGameReady()
        {
            RelicMachineAnimator.EnsureAttached();
            RegisterRestorationUpgrade();
        }

        private void RegisterRestorationUpgrade()
        {
            string modId = ModContext.ModId;
            if (networkRegistered || string.IsNullOrEmpty(modId))
            {
                return;
            }

            try
            {
                ModHelper.AddNetworkUpgrade(
                    modId,
                    RelicQuestState.RestorationUnlockUpgradeId,
                    RelicBalance.RestorationUnlockCost,
                    WildeMinerService.SetupCardSubtitle,
                    () => LocUtil.Get("network_restoration_unlock_title"),
                    () => LocUtil.Get("network_restoration_unlock_desc"),
                    onUnlock: GrantRestorationMachinesIfMissing,
                    tab: null,
                    iconKey: modId + ":relic_network_restoration",
                    prerequisites: null,
                    cooldownDays: 0,
                    subtitleLabel: () => LocUtil.Get("network_relic_setup_group_title"),
                    alreadyBought: null,
                    recommended: true);
                networkRegistered = true;
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicMachineModule RegisterRestorationUpgrade failed: " + ex);
            }
        }

        private static void GrantRestorationMachinesIfMissing()
        {
            try
            {
                if (PlayerStore.Instance == null)
                {
                    return;
                }
                string[] grantIds =
                {
                    RelicItemIds.RefurbishMachine,
                    RelicItemIds.AgingMachine,
                };
                foreach (string machineId in grantIds)
                {
                    if (PlayerStore.Instance.IsPlayerOwnThisItem(machineId))
                    {
                        continue;
                    }
                    GameItem item = DirectoryMaster.Item(machineId);
                    if (item != null)
                    {
                        GeneralHelper.SetItemOwned(item, true);
                        GraphNodeStorage backTable = EmporiumEntry.Instance?.backInvinvElement;
                        if (backTable != null)
                        {
                            GraphUtils.EmporiumTryAdd(backTable, item);
                        }
                        else
                        {
                            GraphUtils.EmporiumTryAdd(item);
                        }
                        ModContext.Log?.Log($"Granted {machineId} on Wilde restoration unlock -> {item.parentInventory?.identifier ?? "UNPLACED"}");
                    }
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("GrantRestorationMachinesIfMissing failed: " + ex);
            }
        }

        private static void OnPlaceInventorItemsEarly(List<GameItem> playerOwnedItems)
        {
            try
            {
                if (PlayerStore.Instance == null)
                {
                    return;
                }

                HashSet<string> ownedIds = CollectOwnedIds(playerOwnedItems);

                if (WildeMinerService.IsStarterUnlocked())
                {
                    foreach (string machineId in AlwaysShopIds)
                    {
                        TryStockMachine(ownedIds, machineId);
                    }
                }

                if (RelicQuestState.IsRestorationUnlocked())
                {
                    foreach (string machineId in RestorationShopIds)
                    {
                        TryStockMachine(ownedIds, machineId);
                    }
                }

                if (RelicQuestState.IsBatteryPackerUnlocked())
                {
                    TryStockMachine(ownedIds, RelicItemIds.BatteryPackerMachine);
                }

                if (RelicQuestState.IsLeylineInfuserUnlocked())
                {
                    TryStockMachine(ownedIds, RelicItemIds.LeylineInfuserMachine);
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicMachineModule OnPlaceInventorItemsEarly failed: " + ex);
            }
        }

        private static void OnPlaceInventorItemsLate(List<GameItem> playerOwnedItems)
        {
            try
            {
                if (PlayerStore.Instance == null || !WildeMinerService.IsStarterUnlocked())
                {
                    return;
                }

                HashSet<string> ownedIds = CollectOwnedIds(playerOwnedItems);
                if (!ownedIds.Contains(RelicItemIds.RelicGuide) && !PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.RelicGuide))
                {
                    PlayerStore.Instance.AddDirectSellingItemToTable(RelicItemIds.RelicGuide);
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicMachineModule OnPlaceInventorItemsLate failed: " + ex);
            }
        }

        private static HashSet<string> CollectOwnedIds(List<GameItem> playerOwnedItems)
        {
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
            return ownedIds;
        }

        private static void TryStockMachine(HashSet<string> ownedIds, string machineId)
        {
            bool owned = ownedIds.Contains(machineId) || PlayerStore.Instance.IsPlayerOwnThisItem(machineId);
            if (!owned || RNG.Roll(55))
            {
                PlayerStore.Instance.AddDirectSellingItemToTable(machineId);
            }
        }
    }
}
