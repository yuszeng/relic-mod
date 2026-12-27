using System;
using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 遗物修复机（Phase 4，不允许安装模组）：
    /// - 玩家在状态栏选择目标品质：
    ///   0: 修复至普通（废金属×2 + 线缆×1，工作量 12 / 1 晚，残缺可用）
    ///   1: 修复至完美（废金属×3 + 线缆×2 + 普通电子元件×1，工作量 24 / 2 晚，高阶遗物额外消耗真品古代合金锭×1）
    /// - 过夜按工作量推进进度，100% 成功；仿制品与顶级遗物不可修复。
    /// 面板顺序（发布后不可变更）：电源(0) / 遗物(1) / 材料(2) / 输出(3) / 状态与目标选择(4) / 便签(5) / 操作按钮(6)。
    /// </summary>
    internal static class RefurbishMachine
    {
        public const int Price = 600;
        private const int PowerDraw = 5;
        private const int MaterialGridW = 9;
        private const int MaterialGridH = 6;

        public static GameItem Create()
        {
            GameSlotInventory batterySlot = new GameSlotInventory();
            GameSlotInventory relicSlot = new GameSlotInventory();
            GameGridInventory materialGrid = new GameGridInventory(MaterialGridW, MaterialGridH);
            GameSlotInventory outputSlot = new GameSlotInventory();
            GameSlotInventory noteSlot = new GameSlotInventory();
            MachineryText statusText = new MachineryText();
            MachineryButton restoreButton = new MachineryButton(LocUtil.Get("mech_btn_restore", "开始修复"));
            MachineryButton cancelButton = new MachineryButton(LocUtil.Get("mech_btn_cancel_restore", "取消修复"));
            MachineryRadioList targetList = new MachineryRadioList(new[]
            {
                LocUtil.Get("restore_target_normal", "修复至普通"),
                LocUtil.Get("restore_target_perfect", "修复至完美")
            });

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.PowerPanel(batterySlot),
                MachineHelper.Panel(LocUtil.Get("mech_label_relic_in", "遗物"), relicSlot, "relic"),
                MachineHelper.Panel(LocUtil.Get("mech_label_material_parts", "材料"), materialGrid, "material"),
                MachineHelper.Panel(LocUtil.Get("mech_label_output", "输出"), outputSlot, "output"),
                MachineHelper.Panel(LocUtil.Get("mech_label_status", "状态"),
                    MachineryStack.Vertical(targetList, statusText), "status"),
                MachineHelper.NotePanel(noteSlot),
                MachineHelper.Panel(LocUtil.Get("mech_label_control", "操作"),
                    MachineryStack.Vertical(restoreButton, cancelButton), "control"));

            GameItem machine = RelicMachineCommon.CreateShell(
                RelicItemIds.RefurbishMachine,
                "Items/items_furniture",
                "dna_manipulator",
                3,
                3,
                Price,
                window);

            MachineryHelper.InitMachinery(machine, PowerDraw);
            MachineHelper.SetupBatterySlot(batterySlot, machine);
            MachineProgressHelper.InitProgressTypeMachine(machine, RelicMachineCommon.BaseProcessingSpeed);
            machine.EnableTag("TURBO_BOOST_ELIGIBLE_TAG");
            machine.onLoaded = (Action<GameItem>)Delegate.Combine(
                machine.onLoaded,
                (Action<GameItem>)(m => m?.EnableTag("TURBO_BOOST_ELIGIBLE_TAG", skipValidate: true)));

            relicSlot.mayInventoryAddItemFunc = (item, _) =>
                item != null
                && GeneralHelper.IsItemOwned(item)
                && item.IsTag(RelicItemIds.TagRelic)
                && !(RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition relicDef) && relicDef.Tier == RelicTier.Top);

            ContainerHelper.AllowOnlyOwnedItemsExcludeContainers(materialGrid);
            Func<GameItem, GameInventory, bool> prevMatRule = materialGrid.mayInventoryAddItemFunc;
            materialGrid.mayInventoryAddItemFunc = (item, inv) =>
            {
                if (item == null)
                {
                    return false;
                }
                string matId = MaterialCompactorHelper.MaterialIdOf(item);
                bool valid = matId == "scrap_metal"
                    || matId == "wire"
                    || matId == "common_electronic"
                    || (item.identifier == RelicItemIds.IceAlloyIngot && RelicStateHelper.IsAuthentic(item));
                return valid && (prevMatRule == null || prevMatRule(item, inv));
            };
            RelicMachineCommon.RefuseTurboBoosters(materialGrid);

            outputSlot.mayInventoryAddItemFunc = (_, __) => false;
            RelicMachineCommon.SetupGuideNote(machine, noteSlot, "mech_note_refurbish_name", "mech_note_refurbish_body");

            RefurbishEngine engine = new RefurbishEngine(machine, batterySlot, relicSlot, materialGrid, outputSlot, statusText);
            relicSlot.mayInventoryRemoveItemFunc = (_, __) => !engine.IsWorking();
            batterySlot.mayInventoryRemoveItemFunc = (_, __) => !engine.IsWorking();
            BindTargetSelector(machine, targetList, engine);
            restoreButton.SetCallback(engine.TryQueueRestore);
            cancelButton.SetCallback(engine.TryCancelRestore);
            RelicMachineCommon.BindStatusRefresh(engine.RefreshStatus, batterySlot, relicSlot, materialGrid, outputSlot);
            ModHook.OnGameLoadedLate += engine.RefreshStatus;
            window.AddInventoryStateChangeAction(engine.RefreshStatus);
            machine.onCycleEndSlotItemFunc = (item, parentInventory, slot) => engine.RunCycle();
            engine.RefreshStatus();
            RelicMachineAnimator.SetActiveChecker(machine, () => engine.CanAnimate());
            return machine;
        }

        private static void BindTargetSelector(GameItem machine, MachineryRadioList targetList, RefurbishEngine engine)
        {
            const string TargetTag = "RELIC_RESTORE_TARGET_TAG";
            int saved = Math.Clamp(machine.GetTagReadonly(TargetTag).GetInt(), 0, 1);
            targetList.Select(saved);
            engine.SetTargetIndex(saved);

            targetList.group.onChanged = index =>
            {
                int savedIdx = Math.Clamp(machine.GetTagReadonly(TargetTag).GetInt(), 0, 1);
                if (engine.IsWorking())
                {
                    if (index != savedIdx)
                    {
                        targetList.Select(savedIdx);
                    }
                    return;
                }
                int clamped = Math.Clamp(index, 0, 1);
                machine.ModifyTag(TargetTag, s => s.Enable().SetInt(clamped), skipValidate: true);
                engine.SetTargetIndex(clamped);
            };
        }
    }

    internal sealed class RefurbishEngine
    {
        private const string BatchQualityTag = "RELIC_RESTORE_BATCH_QUALITY";
        private const string StateReady = "STATE_READY";
        private const string StateWorking = "STATE_WORKING";

        private readonly GameItem machine;
        private readonly GameSlotInventory batterySlot;
        private readonly GameSlotInventory relicSlot;
        private readonly GameGridInventory materialGrid;
        private readonly GameSlotInventory outputSlot;
        private readonly MachineryText statusText;

        private int targetIndex;

        public RefurbishEngine(
            GameItem machine,
            GameSlotInventory batterySlot,
            GameSlotInventory relicSlot,
            GameGridInventory materialGrid,
            GameSlotInventory outputSlot,
            MachineryText statusText)
        {
            this.machine = machine;
            this.batterySlot = batterySlot;
            this.relicSlot = relicSlot;
            this.materialGrid = materialGrid;
            this.outputSlot = outputSlot;
            this.statusText = statusText;
        }

        public void SetTargetIndex(int index)
        {
            targetIndex = Math.Clamp(index, 0, 1);
            RefreshStatus();
        }

        private RelicQuality TargetQuality => targetIndex == 1 ? RelicQuality.Perfect : RelicQuality.Normal;
        private int ReqScrap => targetIndex == 1 ? 3 : 2;
        private int ReqWire => targetIndex == 1 ? 2 : 1;
        private int ReqElec => targetIndex == 1 ? 1 : 0;

        private int ReqIngot(GameItem relic)
        {
            if (targetIndex == 1 && relic != null && RelicCatalog.TryGetRelic(relic.identifier, out RelicDefinition def))
            {
                return def.Tier == RelicTier.High ? 1 : 0;
            }
            return 0;
        }

        public bool IsWorking()
        {
            return machine != null && MachineProgressHelper.GetMachineState(machine) == StateWorking;
        }

        public void TryQueueRestore()
        {
            try
            {
                if (machine == null || IsWorking() || !RelicMachineCommon.IsPowered(machine, batterySlot))
                {
                    AudioManager.Instance?.Play3("click_vintage");
                    RefreshStatus();
                    return;
                }

                if (TryStartBatch())
                {
                    AudioManager.Instance?.Play3("module_insert");
                }
                else
                {
                    AudioManager.Instance?.Play3("click_vintage");
                }
                RefreshStatus();
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RefurbishEngine TryQueueRestore failed: " + ex);
            }
        }

        public void TryCancelRestore()
        {
            try
            {
                if (machine == null || !IsWorking())
                {
                    AudioManager.Instance?.Play3("click_vintage");
                    RefreshStatus();
                    return;
                }

                GameItem relic = FindFirstRelic();
                if (relic != null)
                {
                    GeneralHelper.UnlockItem(relic);
                }

                int rawQuality = machine.GetTagReadonly(BatchQualityTag).GetInt();
                bool isPerfectBatch = rawQuality == (int)RelicQuality.Perfect;
                RefundMaterials("scrap_metal", isPerfectBatch ? 3 : 2);
                RefundMaterials("wire", isPerfectBatch ? 2 : 1);
                if (isPerfectBatch)
                {
                    RefundMaterials("common_electronic", 1);
                    if (relic != null && RelicCatalog.TryGetRelic(relic.identifier, out RelicDefinition def) && def.Tier == RelicTier.High)
                    {
                        RefundAuthenticAlloyIngot();
                    }
                }

                MachineProgressHelper.FinishProgressTypeMachine(machine);
                AudioManager.Instance?.Play3("battery_removed");
                RefreshStatus();
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RefurbishEngine TryCancelRestore failed: " + ex);
            }
        }

        public void RunCycle()
        {
            try
            {
                if (machine == null)
                {
                    return;
                }

                if (MachineProgressHelper.GetMachineState(machine) == StateReady)
                {
                    TryStartBatch();
                }

                if (MachineProgressHelper.GetMachineState(machine) != StateWorking)
                {
                    RefreshStatus();
                    return;
                }

                if (!RelicMachineCommon.TryDrawCyclePower(machine, batterySlot))
                {
                    RefreshStatus();
                    return;
                }

                (int cur, int target) = MachineProgressHelper.GetProgress(machine);
                int nextCur = cur + RelicMachineCommon.BaseProcessingSpeed;
                if (nextCur >= target)
                {
                    machine.ModifyTag(MachineProgressHelper.MACHINE_PROGRESS_CURRENT_TAG, t => t.Enable().SetInt(target));
                    CompleteBatch();
                }
                else
                {
                    machine.ModifyTag(MachineProgressHelper.MACHINE_PROGRESS_CURRENT_TAG, t => t.Enable().SetInt(nextCur));
                }

                RefreshStatus();
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RefurbishEngine RunCycle failed: " + ex);
            }
        }

        private bool TryStartBatch()
        {
            if (outputSlot?.childItem != null || !CanStartNextBatch(out GameItem relic))
            {
                return false;
            }

            ConsumeMaterials("scrap_metal", ReqScrap);
            ConsumeMaterials("wire", ReqWire);
            ConsumeMaterials("common_electronic", ReqElec);
            ConsumeAuthenticAlloyIngots(ReqIngot(relic));

            RelicQuality nextQuality = TargetQuality;
            int workload = nextQuality == RelicQuality.Perfect
                ? Math.Max(1, RelicBalance.RefurbishWork * 2)
                : Math.Max(1, RelicBalance.RefurbishWork);

            machine.ModifyTag(BatchQualityTag, s => s.Enable().SetInt((int)nextQuality), skipValidate: true);
            GeneralHelper.LockItem(relic);
            MachineProgressHelper.StartProgressTypeMachine(machine, workload);
            return true;
        }

        private void CompleteBatch()
        {
            GameItem relic = FindFirstRelic();
            int rawQuality = machine.GetTagReadonly(BatchQualityTag).GetInt();
            RelicQuality nextQuality = rawQuality == (int)RelicQuality.Perfect
                ? RelicQuality.Perfect
                : RelicQuality.Normal;

            if (relic != null)
            {
                GeneralHelper.UnlockItem(relic);
                RelicQuality prevQuality = RelicStateHelper.GetQuality(relic);
                RelicStateHelper.SetQuality(relic, nextQuality);
                if (relic.IsTag(RelicItemIds.TagUseCharges))
                {
                    int prevMax = RelicConsumableTargetHelper.GetMaxChargesForQuality(relic, prevQuality);
                    int nextMax = RelicConsumableTargetHelper.GetMaxChargesForQuality(relic, nextQuality);
                    int curCharges = RelicConsumableTargetHelper.GetRemainingCharges(relic, prevMax);
                    int bonus = Math.Max(0, nextMax - prevMax);
                    int updated = Math.Min(nextMax, curCharges + bonus);
                    relic.ModifyTag(RelicItemIds.TagUseCharges, t => t.Enable().SetInt(updated), skipValidate: true);
                    if (updated < nextMax && nextMax > 0)
                    {
                        relic.unitValue = Math.Max(1L, (long)Math.Round(relic.unitValue * (double)updated / nextMax));
                    }
                    relic.SyncModifiedState();
                }
                RelicMachineCommon.PlaceInOutputOrInventory(outputSlot, relic);
                if (relic.parentInventory == relicSlot)
                {
                    GraphUtils.EmporiumTryAdd(relic);
                }
                AudioManager.Instance?.Play2("blender");
                ModContext.Log?.Log($"Restorer completed: {relic.identifier} -> {nextQuality}.");
            }

            MachineProgressHelper.FinishProgressTypeMachine(machine);
        }

        public void RefreshStatus()
        {
            if (statusText == null || machine == null)
            {
                return;
            }

            if (IsWorking())
            {
                (int cur, int target) = MachineProgressHelper.GetProgress(machine);
                int curNights = cur / RelicMachineCommon.BaseProcessingSpeed;
                int totalNights = Math.Max(1, (target + RelicMachineCommon.BaseProcessingSpeed - 1) / RelicMachineCommon.BaseProcessingSpeed);
                statusText.SetText(LocUtil.Format(
                    "mech_refurb_working",
                    "修复中:\n({0}/{1})晚",
                    curNights,
                    totalNights));
                return;
            }

            if (CanStartNextBatch(out _))
            {
                string qualityLabel = TargetQuality == RelicQuality.Perfect
                    ? LocUtil.Get(RelicTextKeys.QualityPerfect, "完美")
                    : LocUtil.Get(RelicTextKeys.QualityNormal, "普通");
                int nights = TargetQuality == RelicQuality.Perfect ? 2 : 1;
                string readyText = RelicMachineCommon.IsPowered(machine, batterySlot)
                    ? LocUtil.Format(RelicTextKeys.MachineRefurbReady, "就绪:\n修复至 {0} (0/{1})晚", qualityLabel, nights)
                    : LocUtil.Get(RelicTextKeys.MachineRefurbNoPower, "就绪:\n缺少电力");
                statusText.SetText(readyText);
                return;
            }

            statusText.SetText(GetBlockReason());
        }

        private string GetBlockReason()
        {
            GameItem relic = FindFirstRelic();
            if (relic == null)
            {
                return LocUtil.Get(RelicTextKeys.MachineRefurbIdle, "待机:\n请放入待修复遗物");
            }

            if (RelicCatalog.TryGetRelic(relic.identifier, out RelicDefinition relicDef) && relicDef.Tier == RelicTier.Top)
            {
                return LocUtil.Get("machine_refurb_err_top", "不可修复:\n顶级遗物无分级");
            }
            RelicQuality q = RelicStateHelper.GetQuality(relic);
            if (q == RelicQuality.Counterfeit)
            {
                return LocUtil.Get(RelicTextKeys.MachineRefurbErrCounterfeit, "不可修复:\n仿制品无法修复");
            }
            if (q == RelicQuality.Perfect)
            {
                return LocUtil.Get(RelicTextKeys.MachineRefurbErrPerfect, "不可修复:\n已达完美品质");
            }
            if (q == RelicQuality.Normal && TargetQuality == RelicQuality.Normal)
            {
                return LocUtil.Get(RelicTextKeys.MachineRefurbErrAlreadyNormal, "不可修复:\n已是普通品质，\n请切换至「完美」");
            }
            if (q == RelicQuality.Damaged && TargetQuality == RelicQuality.Perfect)
            {
                return LocUtil.Get("mech_refurb_err_skip_level", "不可跳级:\n残缺请先修至普通");
            }

            int scrap = CountMaterial("scrap_metal");
            int wire = CountMaterial("wire");
            int elec = CountMaterial("common_electronic");
            int reqIngot = ReqIngot(relic);
            int ingot = CountAuthenticAlloyIngots();
            if (scrap < ReqScrap || wire < ReqWire || elec < ReqElec || ingot < reqIngot)
            {
                if (reqIngot > 0)
                {
                    return LocUtil.Format("mech_refurb_missing_4", "缺少材料:\n废金属 {0}/{1} 线缆 {2}/{3}\n电子元件 {4}/{5} 古代合金锭 {6}/{7}", scrap, ReqScrap, wire, ReqWire, elec, ReqElec, ingot, reqIngot);
                }
                return targetIndex == 1
                    ? LocUtil.Format(RelicTextKeys.MachineRefurbMissing3, "缺少材料:\n废金属 {0}/{1} 线缆 {2}/{3}\n电子元件 {4}/{5}", scrap, ReqScrap, wire, ReqWire, elec, ReqElec)
                    : LocUtil.Format(RelicTextKeys.MachineRefurbMissing2, "缺少材料:\n废金属 {0}/{1} 线缆 {2}/{3}", scrap, ReqScrap, wire, ReqWire);
            }

            return LocUtil.Get("machine_idle_short", "待机");
        }

        public bool CanAnimate()
        {
            if (machine == null)
            {
                return false;
            }
            return IsWorking()
                || (outputSlot?.childItem == null
                    && RelicMachineCommon.IsPowered(machine, batterySlot)
                    && CanStartNextBatch(out _));
        }

        private bool CanStartNextBatch(out GameItem relic)
        {
            relic = FindFirstRelic();
            if (relic == null)
            {
                return false;
            }

            if (RelicCatalog.TryGetRelic(relic.identifier, out RelicDefinition relicDef) && relicDef.Tier == RelicTier.Top)
            {
                return false;
            }
            RelicQuality current = RelicStateHelper.GetQuality(relic);
            if (current == RelicQuality.Counterfeit || current == RelicQuality.Perfect)
            {
                return false;
            }
            if (current == RelicQuality.Normal && TargetQuality == RelicQuality.Normal)
            {
                return false;
            }
            if (current == RelicQuality.Damaged && TargetQuality == RelicQuality.Perfect)
            {
                return false;
            }

            return CountMaterial("scrap_metal") >= ReqScrap
                && CountMaterial("wire") >= ReqWire
                && CountMaterial("common_electronic") >= ReqElec
                && CountAuthenticAlloyIngots() >= ReqIngot(relic);
        }

        private GameItem FindFirstRelic()
        {
            GameItem item = relicSlot?.childItem;
            return item != null && item.IsTag(RelicItemIds.TagRelic) ? item : null;
        }

        private int CountMaterial(string itemId)
        {
            return MaterialCompactorHelper.CountUnits(materialGrid?.childItems, itemId);
        }

        private int CountAuthenticAlloyIngots()
        {
            List<GameItem> items = materialGrid?.childItems;
            if (items == null)
            {
                return 0;
            }
            int count = 0;
            foreach (GameItem item in items)
            {
                if (item != null && item.identifier == RelicItemIds.IceAlloyIngot && RelicStateHelper.IsAuthentic(item))
                {
                    count++;
                }
            }
            return count;
        }

        private void ConsumeAuthenticAlloyIngots(int needed)
        {
            List<GameItem> items = materialGrid?.childItems;
            if (items == null || needed <= 0)
            {
                return;
            }
            List<GameItem> toConsume = new List<GameItem>(needed);
            foreach (GameItem item in items)
            {
                if (item != null && item.identifier == RelicItemIds.IceAlloyIngot && RelicStateHelper.IsAuthentic(item))
                {
                    toConsume.Add(item);
                    if (toConsume.Count >= needed)
                    {
                        break;
                    }
                }
            }
            foreach (GameItem item in toConsume)
            {
                item.Destroy();
            }
        }

        private void RefundMaterials(string itemId, int count)
        {
            for (int i = 0; i < count; i++)
            {
                GameItem item = DirectoryMaster.Item(itemId);
                if (item != null)
                {
                    RelicMachineCommon.PlaceInOutputOrInventory(materialGrid, item);
                }
            }
        }

        private void RefundAuthenticAlloyIngot()
        {
            if (!RelicCatalog.TryGetRelic(RelicItemIds.IceAlloyIngot, out RelicDefinition def))
            {
                return;
            }
            GameItem ingot = ItemSpawner.Spawn(RelicItemIds.IceAlloyIngot);
            if (ingot != null)
            {
                RelicStateHelper.ApplyState(ingot, def, RelicQuality.Normal, 0);
                RelicMachineCommon.PlaceInOutputOrInventory(materialGrid, ingot);
            }
        }

        private void ConsumeMaterials(string itemId, int needed)
        {
            List<GameItem> items = materialGrid?.childItems;
            if (items == null || needed <= 0)
            {
                return;
            }

            List<GameItem> units = MaterialCompactorHelper.PickUnits(items, itemId, needed);
            foreach (GameItem unit in units)
            {
                MaterialCompactorHelper.ConsumeInput(unit);
            }
        }
    }
}
