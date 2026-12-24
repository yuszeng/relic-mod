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
    /// - 电池区可放入任意可充电电池（含古代超大容量电池），每晚过夜充能（原版充能器 3 倍，+9/晚）。
    /// </summary>
    internal static class ChargerMachine
    {
        public const int Price = 900;
        public const int ChargePerNight = 10;
        private const int GridW = 10;
        private const int GridH = 4;

        public static GameItem Create()
        {
            GameSlotInventory coreSlot = new GameSlotInventory();
            GameGridInventory batteryGrid = new GameGridInventory(GridW, GridH);
            GameSlotInventory noteSlot = new GameSlotInventory();
            MachineryText statusText = new MachineryText(null, 6, TMPro.HorizontalAlignmentOptions.Left, false).SetFillWidth(false);

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.Panel(LocUtil.Get("mech_label_charger_core", "能量核心"), coreSlot, "core"),
                MachineHelper.Panel(LocUtil.Get("mech_label_charger_batteries", "待充电池"), batteryGrid, "battery"),
                MachineHelper.Panel(LocUtil.Get("mech_label_status", "状态"), statusText, "status"),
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
            ModHook.OnGameLoadedLate += engine.RefreshStatus;
            window.AddInventoryStateChangeAction(engine.RefreshStatus);
            machine.onCycleEndSlotItemFunc = (item, parentInventory, slot) => engine.RunCycle();
            engine.RefreshStatus();
            RelicMachineAnimator.SetKeyResolver(machine, () =>
            {
                GameItem core = coreSlot.childItem;
                if (core == null)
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

        public void RunCycle()
        {
            try
            {
                if (machine == null || HiddenStashHelper.IsInStash(machine))
                {
                    return;
                }

                GameItem core = coreSlot.childItem;
                if (!ChargerMachine.IsValidChargingCore(core))
                {
                    RefreshStatus();
                    return;
                }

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
                            PowerHelper.ChargeBattery(battery, ChargerMachine.ChargePerNight, ignoreBlackout: true);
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
            if (statusText == null)
            {
                return;
            }

            GameItem core = coreSlot.childItem;
            if (!ChargerMachine.IsValidChargingCore(core))
            {
                statusText.SetText(LocUtil.Get(
                    "mech_charger_need_core",
                    "缺少核心（需完美真品古代高能量核心）"));
                return;
            }

            List<GameItem> batteries = batteryGrid.childItems;
            if (batteries == null || batteries.Count == 0)
            {
                statusText.SetText(LocUtil.Format(
                    "mech_charger_core_ready_empty",
                    "核心已就绪（每晚 +{0} 电量），请放入待充电池",
                    ChargerMachine.ChargePerNight));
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

            statusText.SetText(needCharge > 0
                ? LocUtil.Format("mech_charger_ready", "核心就绪：每晚为全部 {0} 块电池各充能 +{1} 电量", needCharge, ChargerMachine.ChargePerNight)
                : LocUtil.Get("mech_charger_all_full", "电池均已满电"));
        }
    }
}
