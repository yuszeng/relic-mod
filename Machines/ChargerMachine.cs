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
    /// - 核心槽仅接受「完美品质」的真品「永恒之火」或「古代高能量核心」。
    /// - 电池区可放入任意可充电电池（含古代超大容量电池），点击按钮即可极速充满。
    /// </summary>
    internal static class ChargerMachine
    {
        public const int Price = 900;
        private const int GridW = 4;
        private const int GridH = 4;

        public static GameItem Create()
        {
            GameSlotInventory coreSlot = new GameSlotInventory();
            GameGridInventory batteryGrid = new GameGridInventory(GridW, GridH);
            GameSlotInventory noteSlot = new GameSlotInventory();
            MachineryText statusText = new MachineryText();
            MachineryButton chargeButton = new MachineryButton(LocUtil.Get("mech_btn_charge_now", "极速充能"));

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.Panel(LocUtil.Get("mech_label_charger_core", "能量核心"), coreSlot, "core"),
                MachineHelper.Panel(LocUtil.Get("mech_label_charger_batteries", "待充电池"), batteryGrid, "battery"),
                MachineHelper.Panel(LocUtil.Get("mech_label_status", "状态"), statusText, "status"),
                MachineHelper.NotePanel(noteSlot),
                MachineHelper.Panel(LocUtil.Get("mech_label_control", "操作"), chargeButton, "control"));

            GameItem machine = RelicMachineCommon.CreateShell(
                RelicItemIds.ChargerMachine,
                "Items/items_furniture",
                "dna_manipulator",
                2,
                2,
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

            ChargerEngine engine = new ChargerEngine(coreSlot, batteryGrid, statusText);
            chargeButton.SetCallback(engine.TryChargeNow);
            RelicMachineCommon.BindStatusRefresh(engine.RefreshStatus, coreSlot, batteryGrid);
            ModHook.OnGameLoadedLate += engine.RefreshStatus;
            window.AddInventoryStateChangeAction(engine.RefreshStatus);
            engine.RefreshStatus();
            RelicMachineAnimator.SetActiveChecker(machine, () =>
                coreSlot.childItem != null
                && batteryGrid.childItems != null
                && batteryGrid.childItems.Count > 0);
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
        private readonly GameSlotInventory coreSlot;
        private readonly GameGridInventory batteryGrid;
        private readonly MachineryText statusText;
        private string transientError;

        public ChargerEngine(
            GameSlotInventory coreSlot,
            GameGridInventory batteryGrid,
            MachineryText statusText)
        {
            this.coreSlot = coreSlot;
            this.batteryGrid = batteryGrid;
            this.statusText = statusText;
        }

        public void TryChargeNow()
        {
            transientError = null;
            GameItem core = coreSlot.childItem;
            if (!ChargerMachine.IsValidChargingCore(core))
            {
                transientError = LocUtil.Get(
                    "mech_charger_err_no_core",
                    "请放入完美真品「古代高能量核心」或蕴含不灭热能的古老火种");
                RefreshStatus();
                return;
            }

            List<GameItem> batteries = batteryGrid.childItems;
            if (batteries == null || batteries.Count == 0)
            {
                transientError = LocUtil.Get("mech_charger_err_no_battery", "请放入需要充电的电池");
                RefreshStatus();
                return;
            }

            int chargedCount = 0;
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
                    PowerHelper.ChargeBattery(battery, max - cur, ignoreBlackout: true);
                    chargedCount++;
                }
            }

            if (chargedCount == 0)
            {
                transientError = LocUtil.Get("mech_charger_err_already_full", "电池电量已满，无需充能");
            }
            else
            {
                StoreUIManager.Instance?.Notify(LocUtil.Format(
                    "mech_charger_done_notify",
                    "已为 {0} 块电池极速充满电！",
                    chargedCount));
            }
            RefreshStatus();
        }

        public void RefreshStatus()
        {
            if (statusText == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(transientError))
            {
                statusText.SetText(transientError);
                return;
            }

            GameItem core = coreSlot.childItem;
            if (!ChargerMachine.IsValidChargingCore(core))
            {
                statusText.SetText(LocUtil.Get(
                    "mech_charger_need_core",
                    "缺少核心（需完美真品高能量核心或古老火种）"));
                return;
            }

            List<GameItem> batteries = batteryGrid.childItems;
            if (batteries == null || batteries.Count == 0)
            {
                statusText.SetText(LocUtil.Get(
                    "mech_charger_core_ready_empty",
                    "核心已就绪，请放入待充电池"));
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
                ? LocUtil.Format("mech_charger_ready", "核心就绪：可为 {0} 块电池极速充能", needCharge)
                : LocUtil.Get("mech_charger_all_full", "电池均已满电"));
        }
    }
}
