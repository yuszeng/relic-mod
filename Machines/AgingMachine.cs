using System;
using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 做旧机（Phase 4）：
    /// - 每晚固定为仓内所有遗物增加 1 晚做旧（最终售价 +5，不乘品质倍率）。
    /// - 不改变品质与真伪，无累计上限，中途取出保留累计值，放回继续累计，不可安装加速模组。
    /// 面板顺序（发布后不可变更）：电源(0) / 做旧仓(1) / 状态(2) / 便签(3)。
    /// </summary>
    internal static class AgingMachine
    {
        public const int Price = 500;
        private const int PowerDraw = 3;
        private const int GridW = 9;
        private const int GridH = 6;

        public static GameItem Create()
        {
            GameSlotInventory batterySlot = new GameSlotInventory();
            GameGridInventory chamberGrid = new GameGridInventory(GridW, GridH);
            GameSlotInventory noteSlot = new GameSlotInventory();
            MachineryText statusText = new MachineryText();

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.PowerPanel(batterySlot),
                MachineHelper.Panel(LocUtil.Get("mech_label_aging_chamber", "做旧仓"), chamberGrid, "chamber"),
                MachineHelper.Panel(LocUtil.Get("mech_label_status", "状态"), statusText, "status"),
                MachineHelper.NotePanel(noteSlot));

            GameItem machine = RelicMachineCommon.CreateShell(
                RelicItemIds.AgingMachine,
                "Items/items_furniture",
                "dna_manipulator",
                3,
                3,
                Price,
                window);

            MachineryHelper.InitMachinery(machine, PowerDraw);
            MachineHelper.SetupBatterySlot(batterySlot, machine);

            ContainerHelper.AllowOnlyOwnedItemsExcludeContainers(chamberGrid);
            Func<GameItem, GameInventory, bool> prevRule = chamberGrid.mayInventoryAddItemFunc;
            chamberGrid.mayInventoryAddItemFunc = (item, inv) =>
                item != null
                && item.IsTag(RelicItemIds.TagRelic)
                && (prevRule == null || prevRule(item, inv));
            RelicMachineCommon.RefuseTurboBoosters(chamberGrid);

            RelicMachineCommon.SetupGuideNote(machine, noteSlot, "mech_note_aging_name", "mech_note_aging_body");

            AgingEngine engine = new AgingEngine(machine, batterySlot, chamberGrid, statusText);
            RelicMachineCommon.BindStatusRefresh(engine.RefreshStatus, batterySlot, chamberGrid);
            ModHook.OnGameLoadedLate += engine.RefreshStatus;
            window.AddInventoryStateChangeAction(engine.RefreshStatus);
            machine.onCycleEndSlotItemFunc = (item, parentInventory, slot) => engine.RunCycle();
            engine.RefreshStatus();
            RelicMachineAnimator.SetActiveChecker(machine, () =>
                chamberGrid.childItems != null && chamberGrid.childItems.Count > 0);
            return machine;
        }
    }

    internal sealed class AgingEngine
    {
        private readonly GameItem machine;
        private readonly GameSlotInventory batterySlot;
        private readonly GameGridInventory chamberGrid;
        private readonly MachineryText statusText;

        public AgingEngine(
            GameItem machine,
            GameSlotInventory batterySlot,
            GameGridInventory chamberGrid,
            MachineryText statusText)
        {
            this.machine = machine;
            this.batterySlot = batterySlot;
            this.chamberGrid = chamberGrid;
            this.statusText = statusText;
        }

        public void RunCycle()
        {
            try
            {
                if (machine == null)
                {
                    return;
                }

                List<GameItem> relics = GetRelicsInChamber();
                if (relics.Count == 0)
                {
                    RefreshStatus();
                    return;
                }

                if (!RelicMachineCommon.TryDrawCyclePower(machine, batterySlot))
                {
                    RefreshStatus();
                    return;
                }

                foreach (GameItem relic in relics)
                {
                    RelicStateHelper.AddAgingNight(relic, 1);
                }

                ModContext.Log?.Log($"AgingMachine aged {relics.Count} relic(s) by 1 night (+{RelicBalance.AgingValuePerNight}/ea).");
                RefreshStatus();
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("AgingEngine RunCycle failed: " + ex);
            }
        }

        public void RefreshStatus()
        {
            if (statusText == null || machine == null)
            {
                return;
            }

            List<GameItem> relics = GetRelicsInChamber();
            string header = LocUtil.Format(RelicTextKeys.MachineAgingHeader, "做旧收益: +{0}/晚 (无上限 / 不改品质真伪)", RelicBalance.AgingValuePerNight);
            if (relics.Count == 0)
            {
                machine.ModifyTag(RelicMachineAnimator.AgingActiveTag, s => s.Enable().SetInt(0));
                statusText.SetText(header + "\n" + LocUtil.Get(RelicTextKeys.MachineAgingIdle, "待机: 请放入任意遗物"));
                return;
            }

            bool powered = RelicMachineCommon.IsPowered(machine, batterySlot);
            machine.ModifyTag(RelicMachineAnimator.AgingActiveTag, s => s.Enable().SetInt(powered ? 1 : 0));
            string powerLine = powered
                ? LocUtil.Format(RelicTextKeys.MachineAgingRunning, "运行中: 仓内 {0} 件遗物将在今晚做旧", relics.Count)
                : LocUtil.Format(RelicTextKeys.MachineAgingNoPower, "缺少电力: 仓内 {0} 件遗物暂停做旧", relics.Count);
            statusText.SetText(header + "\n" + powerLine);
        }

        private List<GameItem> GetRelicsInChamber()
        {
            List<GameItem> result = new List<GameItem>();
            List<GameItem> items = chamberGrid?.childItems;
            if (items == null)
            {
                return result;
            }
            foreach (GameItem item in items)
            {
                if (item != null && item.IsTag(RelicItemIds.TagRelic))
                {
                    result.Add(item);
                }
            }
            return result;
        }
    }
}
