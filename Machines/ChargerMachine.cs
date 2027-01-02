using System;
using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 古代充能炉：
    /// - 直接从高阶封存冰块（3 阶 / 4 阶）中开出，无需接入店面电网。
    /// - 核心槽仅接受「完美品质」的真品「永恒之火」或「古代高能量核心」（不消耗）。
    /// - 电池区可放入任意可充电电池（含古代超大容量电池），基础容量 10×4、每晚 +10 电量；可用真品古代合金锭升级扩容并提速至 10×8、每晚 +26 电量。
    /// </summary>
    internal static class ChargerMachine
    {
        public const int Price = 900;
        private const int GridW = ChargerUpgrade.BaseGridWidth;
        private const int GridH = ChargerUpgrade.BaseGridHeight;

        public static GameItem Create()
        {
            GameSlotInventory coreSlot = new GameSlotInventory();
            GameGridInventory batteryGrid = new GameGridInventory(GridW, GridH);
            GameSlotInventory noteSlot = new GameSlotInventory();
            MachineryText statusText = new MachineryText();

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.Panel(LocUtil.Get("mech_label_charger_core"), coreSlot, "core"),
                MachineHelper.Panel(LocUtil.Get("mech_label_charger_batteries"), batteryGrid, "battery"),
                MachineHelper.Panel(LocUtil.Get("mech_label_status"), statusText, "status"),
                MachineHelper.NotePanel(noteSlot));

            GameItem machine = RelicMachineCommon.CreateShell(
                RelicItemIds.ChargerMachine,
                "Items/items_furniture",
                "dna_manipulator",
                3,
                3,
                Price,
                window);

            coreSlot.mayInventoryAddItemFunc = (item, _) =>
                item != null && GeneralHelper.IsItemOwned(item) && IsValidChargingCore(item);
            machine.EnableTag("TURBO_BOOST_ELIGIBLE_TAG");

            ContainerHelper.AllowOnlyOwnedItemsExcludeContainers(batteryGrid);
            Func<GameItem, GameInventory, bool> prevBatteryRule = batteryGrid.mayInventoryAddItemFunc;
            batteryGrid.mayInventoryAddItemFunc = (item, inv) =>
                item != null
                && IsRechargeableBattery(item)
                && (prevBatteryRule == null || prevBatteryRule(item, inv));
            RelicMachineCommon.RefuseTurboBoosters(batteryGrid);

            RelicMachineCommon.SetupGuideNote(machine, noteSlot, "mech_note_charger_name", "mech_note_charger_body");

            ChargerEngine engine = new ChargerEngine(machine, coreSlot, batteryGrid, statusText);
            RelicMachineCommon.BindStatusRefresh(engine.RefreshStatus, coreSlot, batteryGrid);
            Action syncCapacity = () =>
            {
                int targetH = ChargerUpgrade.GetGridHeight(machine);
                if (batteryGrid.inventoryShape == null || batteryGrid.inventoryShape.width != GridW || batteryGrid.inventoryShape.height != targetH)
                {
                    batteryGrid.SetShape(GridW, targetH);
                }
                engine.UnlockLockedBatteries();
                engine.RefreshStatus();
            };
            machine.onLoaded = (Action<GameItem>)Delegate.Combine(
                machine.onLoaded,
                (Action<GameItem>)(m =>
                {
                    m?.EnableTag("TURBO_BOOST_ELIGIBLE_TAG", skipValidate: true);
                    syncCapacity();
                }));
            ChargerUpgrade.Upgraded += upgraded =>
            {
                if (ReferenceEquals(upgraded, machine))
                {
                    syncCapacity();
                }
            };
            RelicMachineCommon.BindOnGameLoadedLate(machine, syncCapacity);
            window.AddInventoryStateChangeAction(engine.RefreshStatus);
            machine.onCycleEndSlotItemFunc = (item, parentInventory, slot) => engine.RunCycle();
            engine.RefreshStatus();
            RelicMachineAnimator.SetKeyResolver(machine, () =>
            {
                GameItem core = coreSlot.childItem;
                if (!ChargerMachine.IsValidChargingCore(core) || !engine.HasBatteryToCharge())
                {
                    return RelicItemIds.ChargerMachine;
                }
                return core.identifier == RelicItemIds.EarthEternalFire
                    ? RelicItemIds.ChargerMachine + "_2"
                    : RelicItemIds.ChargerMachine + "_1";
            });
            return machine;
        }

        public static bool IsValidChargingCore(GameItem item)
        {
            if (item == null)
            {
                return false;
            }
            if (item.identifier != RelicItemIds.EarthEternalFire &&
                item.identifier != RelicItemIds.IceHighEnergyCore)
            {
                return false;
            }
            return RelicStateHelper.IsAuthentic(item) &&
                   RelicStateHelper.GetQuality(item) == RelicQuality.Perfect;
        }

        public static bool IsRechargeableBattery(GameItem item)
        {
            if (item == null)
            {
                return false;
            }
            int maxEnergy = item.ReadTagInt("power_source_item_max_energy");
            if (maxEnergy <= 0)
            {
                return false;
            }
            return !PowerHelper.IsDisposablePowerSource(item)
                && !CurrentConverterHelper.IsCurrentConverter(item);
        }
    }

    internal sealed class ChargerEngine
    {
        private readonly GameItem machine;
        private readonly GameSlotInventory coreSlot;
        private readonly GameGridInventory batteryGrid;
        private readonly MachineryText statusText;

        public ChargerEngine(
            GameItem machine,
            GameSlotInventory coreSlot,
            GameGridInventory batteryGrid,
            MachineryText statusText)
        {
            this.machine = machine;
            this.coreSlot = coreSlot;
            this.batteryGrid = batteryGrid;
            this.statusText = statusText;
        }

        public bool HasBatteryToCharge()
        {
            List<GameItem> batteries = batteryGrid.childItems;
            if (batteries == null || batteries.Count == 0)
            {
                return false;
            }
            foreach (GameItem battery in batteries)
            {
                if (!ChargerMachine.IsRechargeableBattery(battery))
                {
                    continue;
                }
                int cur = battery.ReadTagInt("power_source_item_energy");
                int max = battery.ReadTagInt("power_source_item_max_energy");
                if (cur < max)
                {
                    return true;
                }
            }
            return false;
        }

        public int UnlockLockedBatteries()
        {
            List<GameItem> batteries = batteryGrid.childItems;
            if (batteries == null || batteries.Count == 0)
            {
                return 0;
            }

            int unlocked = 0;
            foreach (GameItem battery in batteries)
            {
                if (battery != null && GeneralHelper.IsItemLocked(battery))
                {
                    GeneralHelper.UnlockItem(battery);
                    unlocked++;
                }
            }

            if (unlocked > 0)
            {
                ModContext.Log?.Log($"ChargerMachine unlocked {unlocked} locked battery item(s).");
            }
            return unlocked;
        }

        public void RunCycle()
        {
            try
            {
                if (machine == null || HiddenStashHelper.IsInStash(machine))
                {
                    return;
                }

                UnlockLockedBatteries();

                GameItem core = coreSlot.childItem;
                if (!ChargerMachine.IsValidChargingCore(core))
                {
                    RefreshStatus();
                    return;
                }

                int chargePerNight = ChargerUpgrade.GetChargePerNight(machine);
                List<GameItem> batteries = batteryGrid.childItems;
                if (batteries != null && batteries.Count > 0)
                {
                    foreach (GameItem battery in batteries)
                    {
                        if (!ChargerMachine.IsRechargeableBattery(battery))
                        {
                            continue;
                        }
                        int cur = battery.ReadTagInt("power_source_item_energy");
                        int max = battery.ReadTagInt("power_source_item_max_energy");
                        if (cur < max)
                        {
                            PowerHelper.ChargeBattery(battery, chargePerNight, ignoreBlackout: true);
                        }
                    }
                }

                machine.Validate();
                RefreshStatus();
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("ChargerEngine RunCycle failed: " + ex);
            }
        }

        public void RefreshStatus()
        {
            UnlockLockedBatteries();

            if (statusText == null)
            {
                return;
            }

            int level = ChargerUpgrade.GetLevel(machine);
            int capH = ChargerUpgrade.GetGridHeight(machine);
            int chargePerNight = ChargerUpgrade.GetChargePerNight(machine);
            string capText = level < ChargerUpgrade.MaxLevel
                ? LocUtil.Format("mech_charger_cap_progress", null,
                    ChargerUpgrade.BaseGridWidth, capH, chargePerNight, ChargerUpgrade.GetPoints(machine), ChargerUpgrade.GetNextLevelRequirement(level))
                : LocUtil.Format("mech_charger_cap_max", null,
                    ChargerUpgrade.BaseGridWidth, capH, chargePerNight);

            GameItem core = coreSlot.childItem;
            if (!ChargerMachine.IsValidChargingCore(core))
            {
                statusText.SetText(LocUtil.Get("mech_charger_need_core") + "\n" + capText);
                return;
            }

            List<GameItem> batteries = batteryGrid.childItems;
            if (batteries == null || batteries.Count == 0)
            {
                statusText.SetText(LocUtil.Format("mech_charger_core_ready_empty", null,
                    chargePerNight) + "\n" + capText);
                return;
            }

            int needCharge = 0;
            foreach (GameItem battery in batteries)
            {
                if (!ChargerMachine.IsRechargeableBattery(battery))
                {
                    continue;
                }
                if (battery.ReadTagInt("power_source_item_energy") < battery.ReadTagInt("power_source_item_max_energy"))
                {
                    needCharge++;
                }
            }

            statusText.SetText((needCharge > 0
                ? LocUtil.Format("mech_charger_ready", null, needCharge, chargePerNight)
                : LocUtil.Get("mech_charger_all_full")) + "\n" + capText);
        }
    }
}
