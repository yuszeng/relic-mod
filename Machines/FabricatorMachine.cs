using System;
using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 遗物制作机（Phase 5）：
    /// 插入遗物芯片与对应档次通用材料后按工作量制造仿制遗物。
    /// - 芯片购买后不消耗，可重复使用；材料充足时自动连续队列生产。
    /// - 性能模组 +25% 速度，效率模组 -25% 耗电，质量模组不改变仿制品品质/真伪。
    /// - 出卖山姆路线下禁止制造顶级遗物。
    /// 面板顺序（发布后不可变更）：电源(0) / 模块(1) / 芯片(2) / 材料(3) / 输出(4) / 状态(5) / 便签(6)。
    /// </summary>
    internal static class FabricatorMachine
    {
        public const int Price = 500;
        public const int BaseSpeed = 24;
        private const int MaterialGridW = 11;
        private const int MaterialGridH = 8;
        private const int OutputGridW = 6;
        private const int OutputGridH = 6;

        public static GameItem Create()
        {
            GameSlotInventory batterySlot = new GameSlotInventory();
            GameGridInventory moduleGrid = new GameGridInventory(
                MachineHelper.DEFAULT_MODULE_BAY_CONFIG, MachineHelper.DEFAULT_MODULE_BAY_WIDTH);
            GameSlotInventory chipSlot = new GameSlotInventory();
            GameGridInventory materialGrid = new GameGridInventory(MaterialGridW, MaterialGridH);
            GameGridInventory outputGrid = new GameGridInventory(OutputGridW, OutputGridH);
            GameSlotInventory noteSlot = new GameSlotInventory();
            MachineryText statusText = new MachineryText();

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.PowerPanel(batterySlot),
                MachineHelper.Panel(LocUtil.Get("mech_label_module", "模块"), moduleGrid, "module"),
                MachineHelper.Panel(LocUtil.Get("mech_label_chip", "芯片"), chipSlot, "chip"),
                MachineHelper.Panel(LocUtil.Get("mech_label_material_parts", "材料"), materialGrid, "material"),
                MachineHelper.Panel(LocUtil.Get("mech_label_output", "输出"), outputGrid, "output"),
                MachineHelper.Panel(LocUtil.Get("mech_label_status", "状态"), statusText, "status"),
                MachineHelper.NotePanel(noteSlot));

            GameItem machine = RelicMachineCommon.CreateShell(
                RelicItemIds.FabricatorMachine,
                "Items/items_tool2",
                "printer_off",
                3,
                3,
                Price,
                window);

            int basePower = RelicBalance.PrinterPowerPer24Work;
            RelicMachineCommon.InitProcessing(machine, batterySlot, moduleGrid, basePower);
            machine.ModifyTag(MachineProgressHelper.BASE_PROCESSING_SPEED_TAG, s => s.Enable().SetInt(BaseSpeed));
            machine.ModifyTag(MachineProgressHelper.CURRENT_PROCESSING_SPEED_TAG, s => s.Enable().SetInt(BaseSpeed));
            machine.ModifyTag(MachineHelper.MACHINE_PERFORMANCE_RATIO_INT, s => s.Enable().SetInt(1));

            chipSlot.SetBackgroundFadeSprite("Items/items_tool", "printer_chip_pistol");
            ContainerHelper.AllowOnlyTaggedItem(chipSlot, RelicItemIds.TagRelicChip, ownedOnly: true);
            chipSlot.onSlotAddItemFunc += (_, __, ___) => AudioManager.Instance?.Play3("module_insert");
            chipSlot.onSlotRemoveItemFunc += (_, __, ___) => AudioManager.Instance?.Play3("module_remove");

            ContainerHelper.AllowOnlyOwnedItemsExcludeContainers(materialGrid);
            Func<GameItem, GameInventory, bool> prevMatRule = materialGrid.mayInventoryAddItemFunc;
            materialGrid.mayInventoryAddItemFunc = (item, inv) =>
                item != null
                && IsFabricationMaterial(item)
                && (prevMatRule == null || prevMatRule(item, inv));
            RelicMachineCommon.RefuseTurboBoosters(materialGrid);

            outputGrid.mayInventoryAddItemFunc = (_, __) => false;
            RelicMachineCommon.SetupGuideNote(machine, noteSlot, "mech_note_fabricator_name", "mech_note_fabricator_body");

            FabricatorEngine engine = new FabricatorEngine(
                machine, batterySlot, moduleGrid, chipSlot, materialGrid, outputGrid, statusText);

            batterySlot.mayInventoryRemoveItemFunc = (_, __) => !engine.IsWorking();
            RelicMachineCommon.BindStatusRefresh(engine.RefreshStatus, batterySlot, moduleGrid, chipSlot, materialGrid, outputGrid);
            RelicProgrammableChipHelper.OnChipRecipeChanged += changed =>
            {
                if (changed != null && chipSlot.childItem == changed)
                {
                    engine.RefreshStatus();
                }
            };
            ModHook.OnGameLoadedLate += engine.RefreshStatus;
            window.AddInventoryStateChangeAction(engine.RefreshStatus);
            machine.onCycleEndSlotItemFunc = (item, parentInventory, slot) => engine.RunCycle();

            MachineHelper.SetupCancelAction(
                machine,
                item => MachineProgressHelper.GetMachineState(item) == MachineProgressHelper.STATE_WORKING,
                _ => engine.CancelCurrent(),
                () => LocUtil.Get("mech_fabricator_cancel_confirm", "确定要取消当前制造吗？已消耗的材料不会退还。"));

            engine.RefreshStatus();
            RelicMachineAnimator.SetActiveChecker(machine, () => engine.CanAnimate());
            return machine;
        }

        private static bool IsFabricationMaterial(GameItem item)
        {
            if (item == null)
            {
                return false;
            }
            string id = MaterialCompactorHelper.MaterialIdOf(item);
            switch (id)
            {
                case "scrap_metal":
                case "wire":
                case "common_electronic":
                case "metal_ingot":
                case "printer_plastic":
                    return true;
                default:
                    return false;
            }
        }
    }

    internal sealed class FabricatorEngine
    {
        private readonly GameItem machine;
        private readonly GameSlotInventory batterySlot;
        private readonly GameGridInventory moduleGrid;
        private readonly GameSlotInventory chipSlot;
        private readonly GameGridInventory materialGrid;
        private readonly GameGridInventory outputGrid;
        private readonly MachineryText statusText;

        public FabricatorEngine(
            GameItem machine,
            GameSlotInventory batterySlot,
            GameGridInventory moduleGrid,
            GameSlotInventory chipSlot,
            GameGridInventory materialGrid,
            GameGridInventory outputGrid,
            MachineryText statusText)
        {
            this.machine = machine;
            this.batterySlot = batterySlot;
            this.moduleGrid = moduleGrid;
            this.chipSlot = chipSlot;
            this.materialGrid = materialGrid;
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
            if (IsWorking())
            {
                return true;
            }

            GameItem chip = chipSlot.childItem;
            if (chip == null || !chip.IsTag(RelicItemIds.TagRelicChip))
            {
                return false;
            }
            if (!TryGetChipTarget(chip, out RelicDefinition relicDef) || !relicDef.AllowFabrication || !SamRouteState.CanFabricate(relicDef.Tier))
            {
                return false;
            }
            return MachineProgressHelper.HasRequiredAdditionalItems(chip, materialGrid.childItems);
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
                    TryStartNextBatch();
                }

                if (MachineProgressHelper.GetMachineState(machine) == MachineProgressHelper.STATE_WORKING)
                {
                    if (!RelicMachineCommon.TryDrawCyclePower(machine, batterySlot))
                    {
                        RefreshStatus();
                        return;
                    }

                    SetWorkingSprite(true);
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
                ModContext.Log?.Error("FabricatorEngine RunCycle failed: " + ex);
            }
        }

        public void CancelCurrent()
        {
            MachineProgressHelper.FinishProgressTypeMachine(machine);
            if (chipSlot.childItem != null)
            {
                GeneralHelper.UnlockItem(chipSlot.childItem);
            }
            SyncWorkingLocks(false);
            SetWorkingSprite(false);
            RefreshStatus();
        }

        private void TryStartNextBatch()
        {
            GameItem chip = chipSlot.childItem;
            if (chip == null || !chip.IsTag(RelicItemIds.TagRelicChip))
            {
                return;
            }

            if (!TryGetChipTarget(chip, out RelicDefinition relicDef))
            {
                return;
            }

            if (!relicDef.AllowFabrication || !SamRouteState.CanFabricate(relicDef.Tier))
            {
                return;
            }

            if (!RelicMachineCommon.IsPowered(machine, batterySlot))
            {
                return;
            }

            if (!MachineProgressHelper.HasRequiredAdditionalItems(chip, materialGrid.childItems))
            {
                return;
            }

            MachineProgressHelper.ConsumeRequiredAdditionalItems(chip, materialGrid.childItems);
            GeneralHelper.LockItem(chip);
            MachineProgressHelper.StartProgressTypeMachine(machine, chip);
            SyncWorkingLocks(true);
            SetWorkingSprite(true);
        }

        private void CompleteBatch()
        {
            GameItem chip = chipSlot.childItem;
            if (chip != null && TryGetChipTarget(chip, out RelicDefinition relicDef))
            {
                GameItem relic = ItemSpawner.Spawn(relicDef.Id);
                if (relic != null)
                {
                    RelicStateHelper.ApplyState(relic, relicDef, RelicQuality.Counterfeit, 0);
                    int qualityBonusPct = Math.Max(0, machine.GetTagReadonly(ModuleHelper.TOTAL_PERCENTAGE_QUALITY_BONUS_INT).GetInt());
                    if (qualityBonusPct > 0)
                    {
                        relic.ModifyTag(RelicItemIds.TagFakeCraftQuality, t => t.Enable().SetInt(qualityBonusPct), skipValidate: true);
                        relic.SyncModifiedState();
                    }
                    RelicMachineCommon.PlaceInOutputOrInventory(outputGrid, relic);
                }
                ModContext.Log?.Log($"Fabricator produced counterfeit {relicDef.Id}.");
            }

            MachineProgressHelper.FinishProgressTypeMachine(machine);
            if (chip != null)
            {
                GeneralHelper.UnlockItem(chip);
            }
            SyncWorkingLocks(false);
            SetWorkingSprite(false);
        }

        private void ApplyModuleEffects()
        {
            ModuleHelper.ApplyBasicModuleEffect(moduleGrid, machine, machine);
        }

        private void SetWorkingSprite(bool working)
        {
            ModContext.ApplySpriteWithFallback(
                machine,
                RelicItemIds.FabricatorMachine,
                "Items/items_tool2",
                working ? "printer_on" : "printer_off",
                3,
                3);
        }

        private void SyncWorkingLocks(bool working)
        {
            if (machine == null)
            {
                return;
            }

            if (working)
            {
                MachineHelper.LockModuleInv(machine);
            }
            else
            {
                MachineHelper.UnlockModuleInv(machine);
            }

            GameItem battery = batterySlot?.childItem;
            if (battery != null)
            {
                if (working)
                {
                    GeneralHelper.LockItem(battery);
                }
                else if (GeneralHelper.IsItemLocked(battery))
                {
                    GeneralHelper.UnlockItem(battery);
                }
            }
        }

        public void RefreshStatus()
        {
            if (statusText == null || machine == null)
            {
                return;
            }

            SyncWorkingLocks(IsWorking());
            ApplyModuleEffects();
            int speed = machine.GetTagReadonly(MachineProgressHelper.CURRENT_PROCESSING_SPEED_TAG).GetInt();
            int power = MachineryHelper.GetMachinePowerUsage(machine);
            string state = MachineProgressHelper.GetMachineState(machine);
            GameItem chip = chipSlot.childItem;

            if (state == MachineProgressHelper.STATE_WORKING)
            {
                var (cur, target) = MachineProgressHelper.GetProgress(machine);
                int pct = target > 0 ? Math.Min(100, cur * 100 / target) : 0;
                string targetName = chip != null && TryGetChipTarget(chip, out RelicDefinition activeDef)
                    ? LocUtil.Get($"item_{activeDef.Id}_name", activeDef.Id)
                    : LocUtil.Get(RelicTextKeys.QualityCounterfeit, "仿制");
                int queued = chip != null ? CountCraftableBatches(chip) : 0;
                statusText.SetText(LocUtil.Format(
                    RelicTextKeys.MachineFabRunning,
                    "制造中（仿制）: {0}\n进度: {1}/{2} ({3}%)\n速度: {4}/晚 | 耗电: {5}kJ\n材料可续造队列: {6} 件",
                    targetName, cur, target, pct, speed, power, queued).Replace("\\n", "\n"));
                return;
            }

            if (chip == null || !TryGetChipTarget(chip, out RelicDefinition def))
            {
                if (chip != null && RelicProgrammableChipHelper.IsProgrammableChip(chip))
                {
                    statusText.SetText(LocUtil.Format(
                        "mech_fab_prog_chip_blank",
                        "待机 | 速度: {0}/晚 | 耗电: {1}kJ\n集成芯片尚未激活配方，\n请点击芯片选择配方。",
                        speed, power).Replace("\\n", "\n"));
                    return;
                }
                statusText.SetText(LocUtil.Format(
                    RelicTextKeys.MachineFabIdle,
                    "待机 | 速度: {0}/晚 | 耗电: {1}kJ\n请放入遗物制作芯片与对应材料\n（芯片不消耗）。",
                    speed, power).Replace("\\n", "\n"));
                return;
            }

            string relicName = LocUtil.Get($"item_{def.Id}_name", def.Id);
            if (!def.AllowFabrication || !SamRouteState.CanFabricate(def.Tier))
            {
                statusText.SetText(LocUtil.Format(
                    RelicTextKeys.MachineFabTopBlocked,
                    "目标: {0}（仿制）\n当前剧情路线禁止制造顶级遗物。",
                    relicName).Replace("\\n", "\n"));
                return;
            }

            if (!RelicMachineCommon.IsPowered(machine, batterySlot))
            {
                statusText.SetText(LocUtil.Format(
                    RelicTextKeys.MachineFabNoPower,
                    "目标: {0}（仿制）\n速度: {1}/晚 | 耗电: {2}kJ\n电力不足，请接入电源或充电电池。",
                    relicName, speed, power).Replace("\\n", "\n"));
                return;
            }

            int batches = CountCraftableBatches(chip);
            if (batches <= 0)
            {
                statusText.SetText(LocUtil.Format(
                    RelicTextKeys.MachineFabMissingMat,
                    "目标: {0}（仿制）\n速度: {1}/晚 | 耗电: {2}kJ\n材料不足，请参考芯片说明放入材料。",
                    relicName, speed, power).Replace("\\n", "\n"));
                return;
            }

            statusText.SetText(LocUtil.Format(
                RelicTextKeys.MachineFabReady,
                "就绪: {0}（仿制）\n速度: {1}/晚 | 耗电: {2}kJ\n可连续制造: {3} 件",
                relicName, speed, power, batches).Replace("\\n", "\n"));
        }

        private static bool TryGetChipTarget(GameItem chip, out RelicDefinition def)
        {
            def = null;
            if (chip == null)
            {
                return false;
            }
            string targetId = chip.GetTagReadonly(RelicItemIds.TagChipTargetRelic).GetString();
            return !string.IsNullOrEmpty(targetId) && RelicCatalog.TryGetRelic(targetId, out def);
        }

        private int CountCraftableBatches(GameItem chip)
        {
            List<(string itemID, int count)> reqs = MachineProgressHelper.GetAdditionalRequiredItems(chip);
            if (reqs == null || reqs.Count == 0)
            {
                return 0;
            }

            int minBatches = int.MaxValue;
            foreach (var (itemId, reqCount) in reqs)
            {
                if (reqCount <= 0)
                {
                    continue;
                }
                int have = MaterialCompactorHelper.CountUnits(materialGrid?.childItems, itemId);
                int possible = have / reqCount;
                if (possible < minBatches)
                {
                    minBatches = possible;
                }
            }

            return minBatches == int.MaxValue ? 0 : minBatches;
        }
    }
}
