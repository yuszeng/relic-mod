using System;
using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 古代电池封装机（艾琳娜追加解锁）：
    /// - 规格 3×3，售价 1000，需接电网或电池驱动（基础耗电 10 kJ/晚），支持通用模组槽（性能提速 / 效率省电 / 质量无影响）。
    /// - 输入区（6×4）仅接受已拥有的「损坏的古代能源电池」（真品与伪造仿品均可）。
    /// - 注能液区（4×2）接受已拥有、真品、仍有次数的「古代冷核注能液」（每修复 1 块消耗 1 次）。
    /// - 基础速度 24/晚，单块工作量 72（3 晚出 1 块，插全能模组可缩至 2 晚），完成后在输出区生成 1 块满电可用的普通「古代能量电池」。
    /// </summary>
    internal static class BatteryPackerMachine
    {
        public const int Price = 1000;
        public const int BasePowerDraw = 10;
        public const int BaseSpeed = 24;
        public const int WorkPerBattery = 72;
        private const int GridW = 6;
        private const int GridH = 4;
        private const int JuiceGridW = 4;
        private const int JuiceGridH = 2;

        public static GameItem Create()
        {
            GameSlotInventory batterySlot = new GameSlotInventory();
            GameGridInventory moduleGrid = new GameGridInventory(
                MachineHelper.DEFAULT_MODULE_BAY_CONFIG, MachineHelper.DEFAULT_MODULE_BAY_WIDTH);
            GameGridInventory inputGrid = new GameGridInventory(GridW, GridH);
            GameGridInventory juiceGrid = new GameGridInventory(JuiceGridW, JuiceGridH);
            GameGridInventory outputGrid = new GameGridInventory(GridW, GridH);
            GameSlotInventory noteSlot = new GameSlotInventory();
            MachineryText statusText = new MachineryText();

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.PowerPanel(batterySlot),
                MachineHelper.Panel(LocUtil.Get("mech_label_module", "模块"), moduleGrid, "module"),
                MachineHelper.Panel(LocUtil.Get("mech_label_packer_input", "废旧电池"), inputGrid, "input"),
                MachineHelper.Panel(LocUtil.Get("mech_label_packer_juice", "注能液"), juiceGrid, "juice"),
                MachineHelper.Panel(LocUtil.Get("mech_label_output", "输出"), outputGrid, "output"),
                MachineHelper.Panel(LocUtil.Get("mech_label_status", "状态"), statusText, "status"),
                MachineHelper.NotePanel(noteSlot));

            GameItem machine = RelicMachineCommon.CreateShell(
                RelicItemIds.BatteryPackerMachine,
                "Items/items_furniture",
                "dna_manipulator",
                3,
                3,
                Price,
                window);

            RelicMachineCommon.InitProcessing(machine, batterySlot, moduleGrid, BasePowerDraw);
            machine.ModifyTag(MachineProgressHelper.BASE_PROCESSING_SPEED_TAG, s => s.Enable().SetInt(BaseSpeed));
            machine.ModifyTag(MachineProgressHelper.CURRENT_PROCESSING_SPEED_TAG, s => s.Enable().SetInt(BaseSpeed));
            machine.ModifyTag(MachineHelper.MACHINE_PERFORMANCE_RATIO_INT, s => s.Enable().SetInt(1));

            ContainerHelper.AllowOnlyOwnedItemsExcludeContainers(inputGrid);
            Func<GameItem, GameInventory, bool> prevInputRule = inputGrid.mayInventoryAddItemFunc;
            inputGrid.mayInventoryAddItemFunc = (item, inv) =>
                item != null
                && item.identifier == RelicItemIds.IceEnergyCell
                && (prevInputRule == null || prevInputRule(item, inv));
            RelicMachineCommon.RefuseTurboBoosters(inputGrid);

            ContainerHelper.AllowOnlyOwnedItemsExcludeContainers(juiceGrid);
            Func<GameItem, GameInventory, bool> prevJuiceRule = juiceGrid.mayInventoryAddItemFunc;
            juiceGrid.mayInventoryAddItemFunc = (item, inv) =>
                item != null
                && item.identifier == RelicItemIds.IceBatteryJuice
                && RelicStateHelper.IsAuthentic(item)
                && RelicConsumableTargetHelper.GetRemainingCharges(item, 2) > 0
                && (prevJuiceRule == null || prevJuiceRule(item, inv));
            RelicMachineCommon.RefuseTurboBoosters(juiceGrid);

            outputGrid.mayInventoryAddItemFunc = (_, __) => false;
            RelicMachineCommon.SetupGuideNote(machine, noteSlot, "mech_note_battery_packer_name", "mech_note_battery_packer_body");

            BatteryPackerEngine engine = new BatteryPackerEngine(machine, batterySlot, moduleGrid, inputGrid, juiceGrid, outputGrid, statusText);
            batterySlot.mayInventoryRemoveItemFunc = (_, __) => !engine.IsWorking();
            moduleGrid.mayInventoryRemoveItemFunc = (_, __) => !engine.IsWorking();
            RelicMachineCommon.BindStatusRefresh(engine.RefreshStatus, batterySlot, moduleGrid, inputGrid, juiceGrid, outputGrid);
            Action sanitizeAndRefresh = () =>
            {
                RelicMachineCommon.SanitizeStrayGuideNotes(batterySlot, moduleGrid, inputGrid, juiceGrid, outputGrid);
                if (juiceGrid.childItems != null)
                {
                    for (int i = juiceGrid.childItems.Count - 1; i >= 0; i--)
                    {
                        GameItem item = juiceGrid.childItems[i];
                        if (item != null && item.identifier == RelicItemIds.RepairedEnergyCell)
                        {
                            juiceGrid.Expel(item);
                            RelicMachineCommon.PlaceInOutputOrInventory(outputGrid, item);
                        }
                    }
                }
                engine.RefreshStatus();
            };
            machine.onLoaded = (Action<GameItem>)Delegate.Combine(
                machine.onLoaded,
                (Action<GameItem>)(_ => sanitizeAndRefresh()));
            ModHook.OnGameLoadedLate += sanitizeAndRefresh;
            window.AddInventoryStateChangeAction(engine.RefreshStatus);
            machine.onCycleEndSlotItemFunc = (item, parentInventory, slot) => engine.RunCycle();

            engine.RefreshStatus();
            RelicMachineAnimator.SetActiveChecker(machine, () => engine.CanAnimate());
            return machine;
        }
    }

    internal sealed class BatteryPackerEngine
    {
        private const string TagProcessingCell = "RELIC_PACKER_ACTIVE_CELL_TAG";

        private readonly GameItem machine;
        private readonly GameSlotInventory batterySlot;
        private readonly GameGridInventory moduleGrid;
        private readonly GameGridInventory inputGrid;
        private readonly GameGridInventory juiceGrid;
        private readonly GameGridInventory outputGrid;
        private readonly MachineryText statusText;

        public BatteryPackerEngine(
            GameItem machine,
            GameSlotInventory batterySlot,
            GameGridInventory moduleGrid,
            GameGridInventory inputGrid,
            GameGridInventory juiceGrid,
            GameGridInventory outputGrid,
            MachineryText statusText)
        {
            this.machine = machine;
            this.batterySlot = batterySlot;
            this.moduleGrid = moduleGrid;
            this.inputGrid = inputGrid;
            this.juiceGrid = juiceGrid;
            this.outputGrid = outputGrid;
            this.statusText = statusText;
        }

        public bool IsWorking()
        {
            return machine != null && MachineProgressHelper.GetMachineState(machine) == MachineProgressHelper.STATE_WORKING;
        }

        public bool CanAnimate()
        {
            if (machine == null || !RelicMachineCommon.IsPowered(machine, batterySlot))
            {
                return false;
            }
            return IsWorking() || (FindFirstInputCell() != null && FindValidJuice() != null);
        }

        public void RunCycle()
        {
            try
            {
                if (machine == null)
                {
                    return;
                }

                ApplyModuleEffects();
                string state = MachineProgressHelper.GetMachineState(machine);
                if (state == MachineProgressHelper.STATE_READY)
                {
                    TryStartBatch();
                }

                if (MachineProgressHelper.GetMachineState(machine) == MachineProgressHelper.STATE_WORKING)
                {
                    if (!RelicMachineCommon.TryDrawCyclePower(machine, batterySlot))
                    {
                        RefreshStatus();
                        return;
                    }

                    MachineProgressHelper.ContinueProgressTypeMachine(machine);
                    MachineHelper.OnMachineActioned(machine, moduleGrid);

                    if (MachineProgressHelper.IsProgressTypeMachineFinished(machine))
                    {
                        CompleteBatch();
                    }
                }

                RefreshStatus();
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("BatteryPackerEngine RunCycle failed: " + ex);
            }
        }

        private void TryStartBatch()
        {
            GameItem cell = FindFirstInputCell();
            GameItem juice = FindValidJuice();
            if (cell == null || juice == null)
            {
                return;
            }

            RelicConsumableTargetHelper.ConsumeCharge(juice, 2);
            cell.EnableTag(TagProcessingCell, skipValidate: true);
            GeneralHelper.LockItem(cell);
            MachineProgressHelper.StartProgressTypeMachine(machine, BatteryPackerMachine.WorkPerBattery);
        }

        private void CompleteBatch()
        {
            GameItem activeCell = FindProcessingCell() ?? FindFirstInputCell();
            RelicQuality sourceQuality = activeCell != null ? RelicStateHelper.GetQuality(activeCell) : RelicQuality.Normal;
            if (activeCell != null)
            {
                GeneralHelper.UnlockItem(activeCell);
                inputGrid.Expel(activeCell);
                activeCell.Destroy();
            }

            GameItem repaired = ItemSpawner.Spawn(RelicItemIds.RepairedEnergyCell);
            if (repaired != null)
            {
                RelicRepairHelper.ApplyBatteryQualityStats(repaired, sourceQuality);
                GeneralHelper.SetItemOwned(repaired, true);
                RelicMachineCommon.PlaceInOutputOrInventory(outputGrid, repaired);
            }

            MachineProgressHelper.FinishProgressTypeMachine(machine);
            AudioManager.Instance?.Play3("repair");
        }

        private GameItem FindProcessingCell()
        {
            List<GameItem> items = inputGrid?.childItems;
            if (items == null)
            {
                return null;
            }
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].IsTag(TagProcessingCell))
                {
                    return items[i];
                }
            }
            return null;
        }

        private GameItem FindFirstInputCell()
        {
            List<GameItem> items = inputGrid?.childItems;
            if (items == null)
            {
                return null;
            }
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].identifier == RelicItemIds.IceEnergyCell)
                {
                    return items[i];
                }
            }
            return null;
        }

        private GameItem FindValidJuice()
        {
            List<GameItem> items = juiceGrid?.childItems;
            if (items == null)
            {
                return null;
            }
            for (int i = 0; i < items.Count; i++)
            {
                GameItem item = items[i];
                if (item != null
                    && item.identifier == RelicItemIds.IceBatteryJuice
                    && RelicStateHelper.IsAuthentic(item)
                    && RelicConsumableTargetHelper.GetRemainingCharges(item, 2) > 0)
                {
                    return item;
                }
            }
            return null;
        }

        private void ApplyModuleEffects()
        {
            float effRatio = 1f;
            float perfRatio = 1f;
            if (moduleGrid?.childItems != null)
            {
                foreach (GameItem mod in moduleGrid.childItems)
                {
                    if (mod == null)
                    {
                        continue;
                    }
                    if (mod.identifier == RelicItemIds.RepairedNeuralModule)
                    {
                        perfRatio += 0.50f;
                        effRatio -= 0.50f;
                    }
                    else
                    {
                        if (mod.IsTag("MODULE_PERFORMANCE_TAG"))
                        {
                            perfRatio += 0.25f;
                        }
                        if (mod.IsTag("MODULE_EFFICIENCY_TAG"))
                        {
                            effRatio -= 0.25f;
                        }
                    }
                }
            }

            int powerDraw = Math.Max(1, (int)Math.Round(BatteryPackerMachine.BasePowerDraw * Math.Max(0.15f, effRatio), MidpointRounding.AwayFromZero));
            int speed = Math.Max(1, (int)Math.Round(BatteryPackerMachine.BaseSpeed * Math.Max(0.25f, perfRatio), MidpointRounding.AwayFromZero));
            machine.ModifyTag("machinery_power_draw_int", s => s.Enable().SetInt(powerDraw));
            machine.ModifyTag(MachineProgressHelper.CURRENT_PROCESSING_SPEED_TAG, s => s.Enable().SetInt(speed));
        }

        public void RefreshStatus()
        {
            if (statusText == null || machine == null)
            {
                return;
            }

            ApplyModuleEffects();
            int speed = machine.ReadTagInt(MachineProgressHelper.CURRENT_PROCESSING_SPEED_TAG);
            int power = machine.ReadTagInt("machinery_power_draw_int");
            string header = LocUtil.Format(
                "machine_battery_packer_header",
                "封装速度: {0}/晚 (单块 {1}) | 耗电: {2} kJ/晚",
                speed, BatteryPackerMachine.WorkPerBattery, power);

            if (IsWorking())
            {
                var (progress, total) = MachineProgressHelper.GetProgress(machine);
                bool powered = RelicMachineCommon.IsPowered(machine, batterySlot);
                string line = powered
                    ? LocUtil.Format("machine_battery_packer_working", "封装中: {0}/{1}", progress, total)
                    : LocUtil.Format("machine_battery_packer_nopower", "缺少电力: 暂停封装 ({0}/{1})", progress, total);
                statusText.SetText(header + "\n" + line);
                return;
            }

            int count = inputGrid?.childItems?.Count ?? 0;
            bool hasJuice = FindValidJuice() != null;
            string idleLine;
            if (count <= 0)
            {
                idleLine = LocUtil.Get("machine_battery_packer_idle", "待机: 请放入「损坏的古代能源电池」");
            }
            else if (!hasJuice)
            {
                idleLine = LocUtil.Get("machine_battery_packer_nojuice", "缺少注能液: 请放入真品「古代冷核注能液」");
            }
            else if (!RelicMachineCommon.IsPowered(machine, batterySlot))
            {
                idleLine = LocUtil.Get("machine_battery_packer_nopower_idle", "缺少电力: 请接入电池或电网");
            }
            else
            {
                idleLine = LocUtil.Format("machine_battery_packer_ready", "就绪: 今晚开始封装废旧电池（待处理 {0} 块）", count);
            }
            statusText.SetText(header + "\n" + idleLine);
        }
    }
}
