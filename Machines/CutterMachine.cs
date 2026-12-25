using System;
using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;
using RelicArchive.Story;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 切开机（Phase 3）：
    /// 将封存冰块/土块切开，按 MOD_PLAN 第 5/6/7.1 章规则判定空块、档次、种类、品质与损坏率。
    /// 面板顺序（发布后不可变更）：电源(0) / 模块(1) / 材料(2) / 输出(3) / 状态(4) / 便签(5)。
    /// </summary>
    internal static class CutterMachine
    {
        public const int Price = 250;
        private const int PowerDraw = 4;
        private const int GridW = 9;
        private const int GridH = 6;

        public static GameItem Create()
        {
            GameSlotInventory batterySlot = new GameSlotInventory();
            GameGridInventory moduleGrid = new GameGridInventory(
                MachineHelper.DEFAULT_MODULE_BAY_CONFIG, MachineHelper.DEFAULT_MODULE_BAY_WIDTH);
            GameGridInventory materialGrid = new GameGridInventory(GridW, GridH);
            GameGridInventory outputGrid = new GameGridInventory(GridW, GridH);
            GameSlotInventory noteSlot = new GameSlotInventory();
            MachineryText statusText = new MachineryText();

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.PowerPanel(batterySlot),
                MachineHelper.Panel(LocUtil.Get("mech_label_module", "模块"), moduleGrid, "module"),
                MachineHelper.Panel(LocUtil.Get("mech_label_material", "封存物"), materialGrid, "material"),
                MachineHelper.Panel(LocUtil.Get("mech_label_output", "输出"), outputGrid, "output"),
                MachineHelper.Panel(LocUtil.Get("mech_label_status", "状态"), statusText, "status"),
                MachineHelper.NotePanel(noteSlot));

            GameItem machine = RelicMachineCommon.CreateShell(
                RelicItemIds.CutterMachine,
                "Items/items_furniture",
                "dna_manipulator",
                3,
                3,
                Price,
                window);

            RelicMachineCommon.InitProcessing(machine, batterySlot, moduleGrid, PowerDraw);

            ContainerHelper.AllowOnlyOwnedItemsExcludeContainers(materialGrid);
            Func<GameItem, GameInventory, bool> prevMatRule = materialGrid.mayInventoryAddItemFunc;
            materialGrid.mayInventoryAddItemFunc = (item, inv) =>
                item != null
                && item.IsTag(RelicItemIds.TagSealedBlock)
                && (prevMatRule == null || prevMatRule(item, inv));
            RelicMachineCommon.RefuseTurboBoosters(materialGrid);

            outputGrid.mayInventoryAddItemFunc = (_, __) => false;
            RelicMachineCommon.SetupGuideNote(machine, noteSlot, "mech_note_cutter_name", "mech_note_cutter_body");

            CutterEngine engine = new CutterEngine(machine, batterySlot, moduleGrid, materialGrid, outputGrid, statusText);
            materialGrid.mayInventoryRemoveItemFunc = (item, _) => !engine.IsLockedWorkingBlock(item);
            batterySlot.mayInventoryRemoveItemFunc = (_, __) => !engine.IsWorking();
            moduleGrid.mayInventoryRemoveItemFunc = (_, __) => !engine.IsWorking();
            RelicMachineCommon.BindStatusRefresh(engine.RefreshStatus, batterySlot, moduleGrid, materialGrid, outputGrid);
            ModHook.OnGameLoadedLate += engine.RefreshStatus;
            window.AddInventoryStateChangeAction(engine.RefreshStatus);
            machine.onCycleEndSlotItemFunc = (item, parentInventory, slot) => engine.RunCycle();
            engine.RefreshStatus();
            RelicMachineAnimator.SetActiveChecker(machine, () =>
                (materialGrid.childItems != null && materialGrid.childItems.Count > 0)
                || (outputGrid.childItems != null && outputGrid.childItems.Count > 0));
            return machine;
        }
    }

    internal sealed class CutterEngine
    {
        private const string BatchBlockIdTag = "RELIC_CUTTER_BATCH_BLOCK_ID";
        private const string StateReady = "STATE_READY";
        private const string StateWorking = "STATE_WORKING";

        private readonly GameItem machine;
        private readonly GameSlotInventory batterySlot;
        private readonly GameGridInventory moduleGrid;
        private readonly GameGridInventory materialGrid;
        private readonly GameGridInventory outputGrid;
        private readonly MachineryText statusText;

        public CutterEngine(
            GameItem machine,
            GameSlotInventory batterySlot,
            GameGridInventory moduleGrid,
            GameGridInventory materialGrid,
            GameGridInventory outputGrid,
            MachineryText statusText)
        {
            this.machine = machine;
            this.batterySlot = batterySlot;
            this.moduleGrid = moduleGrid;
            this.materialGrid = materialGrid;
            this.outputGrid = outputGrid;
            this.statusText = statusText;

            CutterUpgrade.Upgraded += OnUpgraded;
        }

        private void OnUpgraded(GameItem upgraded)
        {
            if (upgraded == machine)
            {
                RefreshStatus();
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

                ModuleHelper.ApplyBasicModuleEffect(moduleGrid, machine, machine);
                int speed = machine.GetTagReadonly("CURRENT_PROCESSING_SPEED_TAG").GetInt();
                if (speed <= 0)
                {
                    speed = RelicMachineCommon.BaseProcessingSpeed;
                }

                int remainingWork = speed;
                bool powerDrawn = false;
                bool actioned = false;
                int safety = 0;

                while (remainingWork > 0 && safety++ < 32)
                {
                    string state = MachineProgressHelper.GetMachineState(machine);
                    if (state == StateReady)
                    {
                        GameItem nextBlock = FindFirstSealedBlock();
                        if (nextBlock == null || !RelicCatalog.TryGetSealedBlock(nextBlock.identifier, out SealedBlockDefinition def))
                        {
                            break;
                        }

                        int workload = def.Grade == SealedGrade.Grade4
                            ? RelicBalance.CutterWorkGrade4
                            : RelicBalance.CutterWorkNormal;

                        SetBatchBlockId(def.Id);
                        MachineProgressHelper.StartProgressTypeMachine(machine, workload);
                        GeneralHelper.LockItem(nextBlock);
                    }

                    if (MachineProgressHelper.GetMachineState(machine) != StateWorking)
                    {
                        break;
                    }

                    if (!powerDrawn)
                    {
                        if (!RelicMachineCommon.TryDrawCyclePower(machine, batterySlot))
                        {
                            break;
                        }
                        powerDrawn = true;
                    }

                    if (!actioned)
                    {
                        MachineHelper.OnMachineActioned(machine, moduleGrid);
                        actioned = true;
                    }

                    (int cur, int target) = MachineProgressHelper.GetProgress(machine);
                    int need = Math.Max(1, target - cur);
                    if (remainingWork >= need)
                    {
                        remainingWork -= need;
                        machine.ModifyTag(MachineProgressHelper.MACHINE_PROGRESS_CURRENT_TAG, t => t.Enable().SetInt(target));
                        CompleteBatch();
                    }
                    else
                    {
                        int nextCur = cur + remainingWork;
                        machine.ModifyTag(MachineProgressHelper.MACHINE_PROGRESS_CURRENT_TAG, t => t.Enable().SetInt(nextCur));
                        remainingWork = 0;
                    }
                }

                RefreshStatus();
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("CutterEngine RunCycle failed: " + ex);
            }
        }

        public bool IsWorking()
        {
            return machine != null && MachineProgressHelper.GetMachineState(machine) == StateWorking;
        }

        public bool IsLockedWorkingBlock(GameItem item)
        {
            if (item == null || machine == null)
            {
                return false;
            }
            if (MachineProgressHelper.GetMachineState(machine) != StateWorking)
            {
                return false;
            }
            GameItem active = FindSealedBlockById(GetBatchBlockId()) ?? FindFirstSealedBlock();
            return item == active;
        }

        private void CompleteBatch()
        {
            string batchBlockId = GetBatchBlockId();
            GameItem blockItem = FindSealedBlockById(batchBlockId) ?? FindFirstSealedBlock();
            if (blockItem != null && RelicCatalog.TryGetSealedBlock(blockItem.identifier, out SealedBlockDefinition blockDef))
            {
                bool leylineResonant = blockItem.IsTag(RelicItemIds.TagLeylineResonant);
                GeneralHelper.UnlockItem(blockItem);
                blockItem.Destroy();

                int level = CutterUpgrade.GetLevel(machine);
                bool quantumScan = RelicAuraManager.HasQuantumScanAura();
                if (TrySpawnConsignedRelic(blockItem, level))
                {
                }
                else if (TrySpawnUniqueSpecialRelic(blockDef))
                {
                }
                else if (RelicDropTable.ResolveCut(blockDef, level, out RelicDefinition relicDef, out RelicQuality quality, out bool wasDamaged, leylineResonant, quantumScan))
                {
                    GameItem relic = ItemSpawner.Spawn(relicDef.Id);
                    if (relic != null)
                    {
                        RelicStateHelper.ApplyState(relic, relicDef, quality, 0);
                        RelicMachineCommon.PlaceInOutputOrInventory(outputGrid, relic);
                    }
                    RelicCollectionTracker.MarkUnlocked(relicDef.Id);
                    ModContext.Log?.Log($"Cutter opened {blockDef.Id} -> {relicDef.Id} ({quality}, damaged={wasDamaged}, leyline={leylineResonant}).");
                }
                else
                {
                    GameItem junk = ItemSpawner.Spawn(PickCutEmptyJunkId());
                    if (junk != null)
                    {
                        RelicMachineCommon.PlaceInOutputOrInventory(outputGrid, junk);
                    }
                    ModContext.Log?.Log($"Cutter opened {blockDef.Id} -> empty block (spawned 1 junk).");
                }
            }

            SetBatchBlockId(string.Empty);
            MachineProgressHelper.FinishProgressTypeMachine(machine);
        }

        private static string PickCutEmptyJunkId()
        {
            int roll = UnityEngine.Random.Range(0, 100);
            if (roll < 35) return "junk";
            if (roll < 65) return "glass_shard";
            if (roll < 85) return "empty_beer_bottle";
            return "scrap_metal";
        }

        private bool TrySpawnConsignedRelic(GameItem blockItem, int cutterLevel)
        {
            if (blockItem == null || !blockItem.IsTag("TAG_CONSIGN_TARGET_ID"))
            {
                return false;
            }

            string targetId = blockItem.ReadTagString("TAG_CONSIGN_TARGET_ID");
            if (!RelicCatalog.TryGetRelic(targetId, out RelicDefinition targetDef))
            {
                return false;
            }

            int rawQuality = blockItem.ReadTagInt("TAG_CONSIGN_TARGET_QUALITY");
            RelicQuality expectedQuality = rawQuality == (int)RelicQuality.Perfect
                ? RelicQuality.Perfect
                : RelicQuality.Normal;

            int damageChance = RelicDropTable.GetDamageChancePercent(cutterLevel);
            bool damaged = UnityEngine.Random.Range(0, 100) < damageChance;
            RelicQuality actualQuality = damaged ? RelicQuality.Damaged : expectedQuality;

            GameItem relic = ItemSpawner.Spawn(targetDef.Id);
            if (relic == null)
            {
                return false;
            }

            RelicStateHelper.ApplyState(relic, targetDef, actualQuality, 0);
            RelicMachineCommon.PlaceInOutputOrInventory(outputGrid, relic);
            RelicCollectionTracker.MarkUnlocked(targetDef.Id);
            ModContext.Log?.Log($"Cutter opened consigned block -> {targetDef.Id} ({actualQuality}, damaged={damaged}).");
            return true;
        }

        private bool TrySpawnUniqueSpecialRelic(SealedBlockDefinition blockDef)
        {
            if (blockDef.Id == RelicItemIds.EarthBlock3)
            {
                if (!RelicSaveData.GetBool("relic_furnace_machine_dropped", false) &&
                    UnityEngine.Random.Range(0, 100) < 15)
                {
                    return GrantUniqueSpecialRelic(RelicItemIds.FurnaceMachine, "relic_furnace_machine_dropped", blockDef.Id);
                }
            }
            else if (blockDef.Id == RelicItemIds.EarthBlock4)
            {
                if (!RelicSaveData.GetBool("relic_furnace_machine_dropped", false) &&
                    UnityEngine.Random.Range(0, 100) < 35)
                {
                    return GrantUniqueSpecialRelic(RelicItemIds.FurnaceMachine, "relic_furnace_machine_dropped", blockDef.Id);
                }
                if (StubbornNobleQuest.GetStage() == 1 &&
                    !RelicSaveData.GetBool("ancient_dream_dust_dropped", false) &&
                    UnityEngine.Random.Range(0, 100) < 35)
                {
                    return GrantUniqueSpecialRelic(RelicItemIds.AncientDreamDust, "ancient_dream_dust_dropped", blockDef.Id);
                }
                if (!RelicSaveData.GetBool("ancient_soul_dice_dropped", false) &&
                    UnityEngine.Random.Range(0, 100) < 20)
                {
                    return GrantUniqueSpecialRelic(RelicItemIds.AncientSoulDice, "ancient_soul_dice_dropped", blockDef.Id);
                }
                if (!RelicSaveData.GetBool("ancient_scapegoat_doll_dropped", false) &&
                    UnityEngine.Random.Range(0, 100) < 25)
                {
                    return GrantUniqueSpecialRelic(RelicItemIds.AncientScapegoatDoll, "ancient_scapegoat_doll_dropped", blockDef.Id);
                }
            }
            else if (blockDef.Id == RelicItemIds.IceBlock3)
            {
                if (!RelicSaveData.GetBool("relic_charger_machine_dropped", false) &&
                    UnityEngine.Random.Range(0, 100) < 15)
                {
                    return GrantUniqueSpecialRelic(RelicItemIds.ChargerMachine, "relic_charger_machine_dropped", blockDef.Id);
                }
            }
            else if (blockDef.Id == RelicItemIds.IceBlock4)
            {
                if (!RelicSaveData.GetBool("relic_charger_machine_dropped", false) &&
                    UnityEngine.Random.Range(0, 100) < 35)
                {
                    return GrantUniqueSpecialRelic(RelicItemIds.ChargerMachine, "relic_charger_machine_dropped", blockDef.Id);
                }
                if (!RelicSaveData.GetBool("ancient_folding_box_dropped", false) &&
                    UnityEngine.Random.Range(0, 100) < 25)
                {
                    return GrantUniqueSpecialRelic(RelicItemIds.AncientFoldingBox, "ancient_folding_box_dropped", blockDef.Id);
                }
            }
            return false;
        }

        private bool GrantUniqueSpecialRelic(string itemId, string saveKey, string blockId)
        {
            GameItem special = ItemSpawner.Spawn(itemId);
            if (special == null)
            {
                return false;
            }
            RelicSaveData.SetBool(saveKey, true);
            RelicCollectionTracker.MarkUnlocked(itemId);
            RelicMachineCommon.PlaceInOutputOrInventory(outputGrid, special);
            ModContext.Log?.Log($"Cutter opened {blockId} -> {itemId} (unique).");
            return true;
        }

        public void RefreshStatus()
        {
            if (statusText == null || machine == null)
            {
                return;
            }

            SyncWorkingBlockLock();

            ModuleHelper.ApplyBasicModuleEffect(moduleGrid, machine, machine);
            int speed = machine.GetTagReadonly("CURRENT_PROCESSING_SPEED_TAG").GetInt();
            if (speed <= 0)
            {
                speed = RelicMachineCommon.BaseProcessingSpeed;
            }

            int level = CutterUpgrade.GetLevel(machine);
            int damagePct = RelicDropTable.GetDamageChancePercent(level);
            string levelLine = LocUtil.Format(RelicTextKeys.MachineCutterLevel, "Lv.{0}/{1} (损坏率 {2}%)", level, CutterUpgrade.MaxLevel, damagePct);
            if (level < CutterUpgrade.MaxLevel)
            {
                int pts = CutterUpgrade.GetPoints(machine);
                int req = CutterUpgrade.GetNextLevelRequirement(level);
                levelLine += $" [{pts}/{req}]";
            }

            string speedLine = LocUtil.Format(RelicTextKeys.MachineCutterSpeed, "工作速度: {0}/天 (普通块12 / 极寒·古雕24)", speed);
            string state = MachineProgressHelper.GetMachineState(machine);
            bool working = state == StateWorking;
            GameItem targetBlock = working
                ? (FindSealedBlockById(GetBatchBlockId()) ?? FindFirstSealedBlock())
                : FindFirstSealedBlock();

            string workLine;
            string probLine = string.Empty;
            if (working)
            {
                (int cur, int target) = MachineProgressHelper.GetProgress(machine);
                string blockName = targetBlock != null
                    ? LocUtil.Get($"item_{targetBlock.identifier}_name", targetBlock.identifier)
                    : LocUtil.Get("machine_cutter_unknown_block", "封存块");
                workLine = RelicMachineCommon.IsPowered(machine, batterySlot)
                    ? LocUtil.Format(RelicTextKeys.MachineCutterCutting, "今晚切开: {0} ({1}/{2})", blockName, cur, target)
                    : LocUtil.Format(RelicTextKeys.MachineCutterNoPowerProg, "缺少电力: {0} ({1}/{2})", blockName, cur, target);
                probLine = BuildCutProbabilitySummary(targetBlock, level, damagePct);
            }
            else if (targetBlock != null)
            {
                int reqWork = RelicCatalog.TryGetSealedBlock(targetBlock.identifier, out SealedBlockDefinition def) && def.Grade == SealedGrade.Grade4
                    ? RelicBalance.CutterWorkGrade4
                    : RelicBalance.CutterWorkNormal;
                string blockName = LocUtil.Get($"item_{targetBlock.identifier}_name", targetBlock.identifier);
                workLine = RelicMachineCommon.IsPowered(machine, batterySlot)
                    ? LocUtil.Format(RelicTextKeys.MachineCutterReady, "今晚预计: {0} (需工作量 {1})", blockName, reqWork)
                    : LocUtil.Format(RelicTextKeys.MachineCutterNoPowerWork, "缺少电力: {0} (需工作量 {1})", blockName, reqWork);
                probLine = BuildCutProbabilitySummary(targetBlock, level, damagePct);
            }
            else
            {
                workLine = LocUtil.Get(RelicTextKeys.MachineCutterIdle, "待机: 请放入封存冰块或土块");
            }

            string text = levelLine + "\n" + speedLine + "\n" + workLine;
            if (!string.IsNullOrEmpty(probLine))
            {
                text += "\n" + probLine;
            }
            statusText.SetText(text);
        }

        private static string BuildCutProbabilitySummary(GameItem targetBlock, int level, int damagePct)
        {
            if (targetBlock == null)
            {
                return string.Empty;
            }

            if (targetBlock.IsTag("TAG_CONSIGN_TARGET_ID"))
            {
                return $"委托切开: 必定出货 (损坏率 {damagePct}%)";
            }

            if (!RelicCatalog.TryGetSealedBlock(targetBlock.identifier, out SealedBlockDefinition def))
            {
                return string.Empty;
            }

            bool leylineResonant = targetBlock.IsTag(RelicItemIds.TagLeylineResonant);
            bool quantumScan = RelicAuraManager.HasQuantumScanAura();
            int emptyPct = RelicDropTable.GetEmptyChancePercent(def.Grade, level, leylineResonant, quantumScan);
            RelicDropTable.GetTierProbabilities(def.Grade, leylineResonant, out int lowPct, out int midPct, out int highPct, out int topPct);
            RelicDropTable.GetQualityProbabilities(quantumScan, out _, out int baseNormalPct, out int basePerfectPct);

            int effNormalPct = baseNormalPct * (100 - damagePct) / 100;
            int effPerfectPct = basePerfectPct * (100 - damagePct) / 100;
            int effDamagedPct = Math.Max(0, 100 - effNormalPct - effPerfectPct);

            List<string> tierParts = new List<string>(4);
            if (lowPct > 0) tierParts.Add($"凡品{lowPct}%");
            if (midPct > 0) tierParts.Add($"精良{midPct}%");
            if (highPct > 0) tierParts.Add($"珍稀{highPct}%");
            if (topPct > 0) tierParts.Add($"传世{topPct}%");

            return $"空块率: {emptyPct}% | 品相: 残{effDamagedPct}% 普{effNormalPct}% 完{effPerfectPct}%\n出货档次: {string.Join(" ", tierParts)}";
        }

        private void SyncWorkingBlockLock()
        {
            if (materialGrid?.childItems == null || machine == null)
            {
                return;
            }

            bool working = MachineProgressHelper.GetMachineState(machine) == StateWorking;
            GameItem active = working ? (FindSealedBlockById(GetBatchBlockId()) ?? FindFirstSealedBlock()) : null;
            foreach (GameItem item in materialGrid.childItems)
            {
                if (item == null)
                {
                    continue;
                }
                if (active != null && item == active)
                {
                    GeneralHelper.LockItem(item);
                }
                else if (GeneralHelper.IsItemLocked(item))
                {
                    GeneralHelper.UnlockItem(item);
                }
            }
        }

        private GameItem FindFirstSealedBlock()
        {
            List<GameItem> items = materialGrid?.childItems;
            if (items == null)
            {
                return null;
            }
            foreach (GameItem item in items)
            {
                if (item != null && item.IsTag(RelicItemIds.TagSealedBlock))
                {
                    return item;
                }
            }
            return null;
        }

        private GameItem FindSealedBlockById(string id)
        {
            if (string.IsNullOrEmpty(id) || materialGrid?.childItems == null)
            {
                return null;
            }
            foreach (GameItem item in materialGrid.childItems)
            {
                if (item != null && item.identifier == id)
                {
                    return item;
                }
            }
            return null;
        }

        private string GetBatchBlockId()
        {
            return machine.GetTagReadonly(BatchBlockIdTag)?.valueString ?? string.Empty;
        }

        private void SetBatchBlockId(string id)
        {
            machine.ModifyTag(BatchBlockIdTag, s =>
            {
                s.Enable();
                s.valueString = id ?? string.Empty;
            }, skipValidate: true);
            machine.SyncModifiedState();
        }
    }
}
