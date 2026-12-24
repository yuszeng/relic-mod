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
    ///   0: 修复至普通（废金属×2 + 线缆×1，残缺可用）
    ///   1: 修复至完美（废金属×3 + 线缆×2 + 普通电子元件×1，残缺/普通可用）
    /// - 点击右侧「开始修复」按钮即时完成，100% 成功；仿制品不可修复。
    /// 面板顺序（发布后不可变更）：电源(0) / 遗物(1) / 材料(2) / 输出(3) / 状态与目标选择(4) / 便签(5) / 操作按钮(6)。
    /// </summary>
    internal static class RefurbishMachine
    {
        public const int Price = 600;
        private const int PowerDraw = 5;
        private const int GridW = 6;
        private const int GridH = 6;

        public static GameItem Create()
        {
            GameSlotInventory batterySlot = new GameSlotInventory();
            GameGridInventory relicGrid = new GameGridInventory(GridW, GridH);
            GameGridInventory materialGrid = new GameGridInventory(GridW, GridH);
            GameGridInventory outputGrid = new GameGridInventory(GridW, GridH);
            GameSlotInventory noteSlot = new GameSlotInventory();
            MachineryText statusText = new MachineryText();
            MachineryButton restoreButton = new MachineryButton(LocUtil.Get("mech_btn_restore", "开始修复"));
            MachineryRadioList targetList = new MachineryRadioList(new[]
            {
                LocUtil.Get("restore_target_normal", "修复至普通"),
                LocUtil.Get("restore_target_perfect", "修复至完美")
            });

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.PowerPanel(batterySlot),
                MachineHelper.Panel(LocUtil.Get("mech_label_relic_in", "遗物"), relicGrid, "relic"),
                MachineHelper.Panel(LocUtil.Get("mech_label_material_parts", "材料"), materialGrid, "material"),
                MachineHelper.Panel(LocUtil.Get("mech_label_output", "输出"), outputGrid, "output"),
                MachineHelper.Panel(LocUtil.Get("mech_label_status", "状态"),
                    MachineryStack.Vertical(targetList, statusText), "status"),
                MachineHelper.NotePanel(noteSlot),
                MachineHelper.Panel(LocUtil.Get("mech_label_control", "操作"), restoreButton, "control"));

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

            ContainerHelper.AllowOnlyOwnedItemsExcludeContainers(relicGrid);
            Func<GameItem, GameInventory, bool> prevRelicRule = relicGrid.mayInventoryAddItemFunc;
            relicGrid.mayInventoryAddItemFunc = (item, inv) =>
                item != null
                && item.IsTag(RelicItemIds.TagRelic)
                && !(RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition relicDef) && relicDef.Tier == RelicTier.Top)
                && (relicGrid.childItems == null || relicGrid.childItems.Count == 0 || relicGrid.childItems.Contains(item))
                && (prevRelicRule == null || prevRelicRule(item, inv));
            RelicMachineCommon.RefuseTurboBoosters(relicGrid);

            ContainerHelper.AllowOnlyOwnedItemsExcludeContainers(materialGrid);
            Func<GameItem, GameInventory, bool> prevMatRule = materialGrid.mayInventoryAddItemFunc;
            materialGrid.mayInventoryAddItemFunc = (item, inv) =>
                item != null
                && (item.identifier == "scrap_metal" || item.identifier == "wire" || item.identifier == "common_electronic")
                && (prevMatRule == null || prevMatRule(item, inv));
            RelicMachineCommon.RefuseTurboBoosters(materialGrid);

            outputGrid.mayInventoryAddItemFunc = (_, __) => false;
            RelicMachineCommon.SetupGuideNote(machine, noteSlot, "mech_note_refurbish_name", "mech_note_refurbish_body");

            RefurbishEngine engine = new RefurbishEngine(machine, batterySlot, relicGrid, materialGrid, outputGrid, statusText);
            BindTargetSelector(machine, targetList, engine);
            restoreButton.SetCallback(engine.TryRestoreNow);
            RelicMachineCommon.BindStatusRefresh(engine.RefreshStatus, batterySlot, relicGrid, materialGrid, outputGrid);
            ModHook.OnGameLoadedLate += engine.RefreshStatus;
            window.AddInventoryStateChangeAction(engine.RefreshStatus);
            engine.RefreshStatus();
            RelicMachineAnimator.SetActiveChecker(machine, () =>
                (relicGrid.childItems != null && relicGrid.childItems.Count > 0)
                || (materialGrid.childItems != null && materialGrid.childItems.Count > 0)
                || (outputGrid.childItems != null && outputGrid.childItems.Count > 0));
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
                int clamped = Math.Clamp(index, 0, 1);
                machine.ModifyTag(TargetTag, s => s.Enable().SetInt(clamped), skipValidate: true);
                engine.SetTargetIndex(clamped);
            };
        }
    }

    internal sealed class RefurbishEngine
    {
        private readonly GameItem machine;
        private readonly GameSlotInventory batterySlot;
        private readonly GameGridInventory relicGrid;
        private readonly GameGridInventory materialGrid;
        private readonly GameGridInventory outputGrid;
        private readonly MachineryText statusText;

        private int targetIndex;

        public RefurbishEngine(
            GameItem machine,
            GameSlotInventory batterySlot,
            GameGridInventory relicGrid,
            GameGridInventory materialGrid,
            GameGridInventory outputGrid,
            MachineryText statusText)
        {
            this.machine = machine;
            this.batterySlot = batterySlot;
            this.relicGrid = relicGrid;
            this.materialGrid = materialGrid;
            this.outputGrid = outputGrid;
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

        public void TryRestoreNow()
        {
            try
            {
                if (machine == null)
                {
                    return;
                }

                if (!CanStartNextBatch(out GameItem relic))
                {
                    AudioManager.Instance?.Play3("click_vintage");
                    RefreshStatus();
                    return;
                }

                if (!RelicMachineCommon.TryDrawCyclePower(machine, batterySlot))
                {
                    AudioManager.Instance?.Play3("click_vintage");
                    RefreshStatus();
                    return;
                }

                ConsumeMaterials("scrap_metal", ReqScrap);
                ConsumeMaterials("wire", ReqWire);
                ConsumeMaterials("common_electronic", ReqElec);

                RelicQuality nextQuality = TargetQuality;
                RelicStateHelper.SetQuality(relic, nextQuality);
                RelicMachineCommon.PlaceInOutputOrInventory(outputGrid, relic);
                if (relic.parentInventory == relicGrid)
                {
                    GraphUtils.EmporiumTryAdd(relic);
                }

                AudioManager.Instance?.Play2("blender");
                ModContext.Log?.Log($"Restorer completed: {relic.identifier} -> {nextQuality}.");
                RefreshStatus();
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RefurbishEngine TryRestoreNow failed: " + ex);
            }
        }

        public void RefreshStatus()
        {
            if (statusText == null || machine == null)
            {
                return;
            }

            if (CanStartNextBatch(out _))
            {
                string qualityLabel = TargetQuality == RelicQuality.Perfect
                    ? LocUtil.Get(RelicTextKeys.QualityPerfect, "完美")
                    : LocUtil.Get(RelicTextKeys.QualityNormal, "普通");
                string readyText = RelicMachineCommon.IsPowered(machine, batterySlot)
                    ? LocUtil.Format(RelicTextKeys.MachineRefurbReady, "就绪: 点击右侧按钮修复至 {0}", qualityLabel)
                    : LocUtil.Get(RelicTextKeys.MachineRefurbNoPower, "就绪: 缺少电力");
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
                return LocUtil.Get(RelicTextKeys.MachineRefurbIdle, "待机: 请放入待修复遗物");
            }

            if (RelicCatalog.TryGetRelic(relic.identifier, out RelicDefinition relicDef) && relicDef.Tier == RelicTier.Top)
            {
                return LocUtil.Get("machine_refurb_err_top", "不可修复: 顶级遗物无品质分级");
            }
            RelicQuality q = RelicStateHelper.GetQuality(relic);
            if (q == RelicQuality.Counterfeit)
            {
                return LocUtil.Get(RelicTextKeys.MachineRefurbErrCounterfeit, "不可修复: 仿制品无法修复");
            }
            if (q == RelicQuality.Perfect)
            {
                return LocUtil.Get(RelicTextKeys.MachineRefurbErrPerfect, "不可修复: 已达完美品质");
            }
            if (q == RelicQuality.Normal && TargetQuality == RelicQuality.Normal)
            {
                return LocUtil.Get(RelicTextKeys.MachineRefurbErrAlreadyNormal, "不可修复: 已是普通品质，请切换目标为「完美」");
            }
            if (q == RelicQuality.Damaged && TargetQuality == RelicQuality.Perfect)
            {
                return LocUtil.Get("mech_refurb_err_skip_level", "不可跳级修复: 残缺遗物请先修复至「普通」");
            }

            int scrap = CountMaterial("scrap_metal");
            int wire = CountMaterial("wire");
            int elec = CountMaterial("common_electronic");
            if (scrap < ReqScrap || wire < ReqWire || elec < ReqElec)
            {
                return targetIndex == 1
                    ? LocUtil.Format(RelicTextKeys.MachineRefurbMissing3, "缺少材料: 废金属 {0}/{1}, 线缆 {2}/{3}, 电子元件 {4}/{5}", scrap, ReqScrap, wire, ReqWire, elec, ReqElec)
                    : LocUtil.Format(RelicTextKeys.MachineRefurbMissing2, "缺少材料: 废金属 {0}/{1}, 线缆 {2}/{3}", scrap, ReqScrap, wire, ReqWire);
            }

            return LocUtil.Get("machine_idle_short", "待机");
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
                && CountMaterial("common_electronic") >= ReqElec;
        }

        private GameItem FindFirstRelic()
        {
            List<GameItem> items = relicGrid?.childItems;
            if (items == null)
            {
                return null;
            }
            foreach (GameItem item in items)
            {
                if (item != null && item.IsTag(RelicItemIds.TagRelic))
                {
                    return item;
                }
            }
            return null;
        }

        private int CountMaterial(string itemId)
        {
            int count = 0;
            List<GameItem> items = materialGrid?.childItems;
            if (items == null)
            {
                return 0;
            }
            foreach (GameItem item in items)
            {
                if (item != null && item.identifier == itemId)
                {
                    count += Math.Max(1, item.unitCount);
                }
            }
            return count;
        }

        private void ConsumeMaterials(string itemId, int needed)
        {
            List<GameItem> items = materialGrid?.childItems;
            if (items == null || needed <= 0)
            {
                return;
            }

            List<GameItem> toConsume = new List<GameItem>();
            foreach (GameItem item in items)
            {
                if (item != null && item.identifier == itemId)
                {
                    toConsume.Add(item);
                }
            }

            int remaining = needed;
            foreach (GameItem item in toConsume)
            {
                if (remaining <= 0)
                {
                    break;
                }
                item.Destroy();
                remaining--;
            }
        }
    }
}
