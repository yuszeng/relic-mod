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
                MachineHelper.Panel(LocUtil.Get("mech_label_module"), moduleGrid, "module"),
                MachineHelper.Panel(LocUtil.Get("mech_label_material"), materialGrid, "material"),
                MachineHelper.Panel(LocUtil.Get("mech_label_output"), outputGrid, "output"),
                MachineHelper.Panel(LocUtil.Get("mech_label_status"), statusText, "status"),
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
            moduleGrid.mayInventoryRemoveItemFunc = (_, __) => !engine.IsWorking();
            RelicMachineCommon.BindStatusRefresh(engine.RefreshStatus, batterySlot, moduleGrid, materialGrid, outputGrid);
            RelicMachineCommon.BindOnGameLoadedLate(machine, engine.RefreshStatus);
            window.AddInventoryStateChangeAction(engine.RefreshStatus);
            machine.onCycleEndEarlySlotItemFunc = (item, parentInventory, slot) => engine.CaptureNightlyLuck();
            machine.onCycleEndSlotItemFunc = (item, parentInventory, slot) => engine.RunCycle();
            engine.RefreshStatus();
            RelicMachineAnimator.SetActiveChecker(machine, () => engine.CanAnimate());
            RelicMachineAnimator.SetKeyResolver(machine, () => engine.ResolveSpriteKey());
            return machine;
        }
    }

    internal sealed class CutterEngine
    {
        private const string BatchBlockIdTag = "RELIC_CUTTER_BATCH_BLOCK_ID";
        private const string ActiveBlockTag = "RELIC_CUTTER_ACTIVE_TAG";
        private const string StateReady = "STATE_READY";
        private const string StateWorking = "STATE_WORKING";

        private readonly GameItem machine;
        private readonly GameSlotInventory batterySlot;
        private readonly GameGridInventory moduleGrid;
        private readonly GameGridInventory materialGrid;
        private readonly GameGridInventory outputGrid;
        private readonly MachineryText statusText;
        private double? nightlyLuckSnapshot;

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

        public void CaptureNightlyLuck()
        {
            // PlayerStore.EndNight() 会先执行 healthData.OnSleep() 扣减液体幸运天数，再跑 onCycleEndSlotItemFunc；
            // 在 Early 阶段先快照有效幸运，保证液体幸运第 3 晚仍与白天面板显示一致。
            nightlyLuckSnapshot = RelicBalance.GetEffectiveLuck();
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
                        nextBlock.EnableTag(ActiveBlockTag, skipValidate: true);
                        nextBlock.SyncModifiedState();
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
            finally
            {
                nightlyLuckSnapshot = null;
            }
        }

        public bool IsWorking()
        {
            return machine != null && MachineProgressHelper.GetMachineState(machine) == StateWorking;
        }

        public bool CanAnimate()
        {
            if (machine == null || !RelicMachineCommon.IsPowered(machine, batterySlot))
            {
                return false;
            }
            return IsWorking() || (materialGrid.childItems != null && materialGrid.childItems.Count > 0);
        }

        public string ResolveSpriteKey()
        {
            if (!CanAnimate())
            {
                return RelicItemIds.CutterMachine;
            }

            GameItem block = FindActiveWorkingBlock();
            if (block != null
                && RelicCatalog.TryGetSealedBlock(block.identifier, out SealedBlockDefinition def)
                && def.Category == RelicCategory.HistoryEarth)
            {
                return RelicItemIds.CutterMachine + "_2";
            }
            return RelicItemIds.CutterMachine + "_1";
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
            GameItem active = FindActiveWorkingBlock();
            return item == active;
        }

        private void CompleteBatch()
        {
            GameItem blockItem = FindActiveWorkingBlock();
            if (blockItem != null && RelicCatalog.TryGetSealedBlock(blockItem.identifier, out SealedBlockDefinition blockDef))
            {
                bool leylineResonant = blockItem.IsTag(RelicItemIds.TagLeylineResonant);
                blockItem.DisableTag(ActiveBlockTag, skipValidate: true);
                GeneralHelper.UnlockItem(blockItem);
                blockItem.Destroy();

                int level = CutterUpgrade.GetLevel(machine);
                int qualityBonus = GetQualityBonus(machine);
                int qualityTier = RelicBalance.GetCutterQualityTier(qualityBonus);
                bool quantumScan = RelicAuraManager.HasQuantumScanAura();
                bool isConsigned = TrySpawnConsignedRelic(blockItem, level);
                if (!isConsigned)
                {
                    TrySpawnHeteroPart(blockDef);
                    if (TrySpawnUniqueSpecialRelic(blockDef))
                    {
                    }
                    else if (RelicDropTable.ResolveCut(blockDef, level, out RelicDefinition relicDef, out RelicQuality quality, out bool wasDamaged, leylineResonant, quantumScan, qualityTier, nightlyLuckSnapshot))
                    {
                        GameItem relic = ItemSpawner.Spawn(relicDef.Id);
                        if (relic != null)
                        {
                            if (relic.IsTag(RelicItemIds.TagUseCharges))
                            {
                                int initCharges = RelicConsumableTargetHelper.GetMaxChargesForQuality(relic, quality);
                                relic.ModifyTag(RelicItemIds.TagUseCharges, t => t.Enable().SetInt(initCharges), skipValidate: true);
                            }
                            RelicStateHelper.ApplyState(relic, relicDef, quality, 0);
                            RelicMachineCommon.PlaceInOutputOrInventory(outputGrid, relic);
                        }
                        RelicCollectionTracker.MarkUnlocked(relicDef.Id);
                        double usedLuck = nightlyLuckSnapshot ?? RelicBalance.GetEffectiveLuck();
                        ModContext.Log?.Log($"Cutter opened {blockDef.Id} -> {relicDef.Id} ({quality}, damaged={wasDamaged}, leyline={leylineResonant}, effLuck={usedLuck:F1}).");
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

            int damageChance = Math.Max(5, RelicDropTable.GetDamageChancePercent(cutterLevel));
            bool damaged = UnityEngine.Random.Range(0, 100) < damageChance;
            RelicQuality actualQuality = damaged ? RelicQuality.Damaged : expectedQuality;

            GameItem relic = ItemSpawner.Spawn(targetDef.Id);
            if (relic == null)
            {
                return false;
            }

            RelicStateHelper.ApplyState(relic, targetDef, actualQuality, 0);
            relic.ModifyTag("TAG_CONSIGN_RELIC", t => t.Enable().SetInt((int)expectedQuality), skipValidate: true);
            RelicMachineCommon.PlaceInOutputOrInventory(outputGrid, relic);
            RelicCollectionTracker.MarkUnlocked(targetDef.Id);
            ModContext.Log?.Log($"Cutter opened consigned block -> {targetDef.Id} ({actualQuality}, damaged={damaged}).");
            return true;
        }

        private bool TrySpawnHeteroPart(SealedBlockDefinition blockDef)
        {
            string partId = HeteroRelicSystem.TryRollHeteroDrop(blockDef);
            if (string.IsNullOrEmpty(partId))
            {
                return false;
            }
            GameItem part = ItemSpawner.Spawn(partId);
            if (part == null)
            {
                return false;
            }
            GeneralHelper.SetItemOwned(part, true);
            RelicCollectionTracker.MarkUnlocked(partId);
            RelicMachineCommon.PlaceInOutputOrInventory(outputGrid, part);
            string partName = LocUtil.Get($"item_{partId}_name", partId);
            StoreUIManager.Instance?.Notify(LocUtil.Format("msg_hetero_part_dropped", null, partName));
            ModContext.Log?.Log($"Cutter opened {blockDef.Id} -> {partId} (hetero special).");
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
                if (ModHelper.IsNetworkUpgradeUnlocked(NetworkUpgrade.RETIRED_FARMER) &&
                    !RelicSaveData.GetBool(AncientHydroponicMachine.DroppedSaveKey, false) &&
                    UnityEngine.Random.Range(0, 100) < 15)
                {
                    return GrantUniqueSpecialRelic(RelicItemIds.HydroponicMachine, AncientHydroponicMachine.DroppedSaveKey, blockDef.Id);
                }
            }
            else if (blockDef.Id == RelicItemIds.IceBlock4)
            {
                if (!RelicSaveData.GetBool("relic_charger_machine_dropped", false) &&
                    UnityEngine.Random.Range(0, 100) < 35)
                {
                    return GrantUniqueSpecialRelic(RelicItemIds.ChargerMachine, "relic_charger_machine_dropped", blockDef.Id);
                }
                if (ModHelper.IsNetworkUpgradeUnlocked(NetworkUpgrade.RETIRED_FARMER) &&
                    !RelicSaveData.GetBool(AncientHydroponicMachine.DroppedSaveKey, false) &&
                    UnityEngine.Random.Range(0, 100) < 35)
                {
                    return GrantUniqueSpecialRelic(RelicItemIds.HydroponicMachine, AncientHydroponicMachine.DroppedSaveKey, blockDef.Id);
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
            if (statusText == null || !RelicMachineCommon.IsMachineAlive(machine))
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
            int qualityBonus = GetQualityBonus(machine);
            int qualityTier = RelicBalance.GetCutterQualityTier(qualityBonus);
            int damagePct = RelicDropTable.GetDamageChancePercent(level);
            string levelLine = LocUtil.Format(RelicTextKeys.MachineCutterLevel, null, level, CutterUpgrade.MaxLevel, damagePct);
            if (level < CutterUpgrade.MaxLevel)
            {
                int pts = CutterUpgrade.GetPoints(machine);
                int req = CutterUpgrade.GetNextLevelRequirement(level);
                string matHint = level >= 2
                    ? LocUtil.Get("machine_cutter_upg_mat_lv2")
                    : LocUtil.Get("machine_cutter_upg_mat_low");
                levelLine += $" [{pts}/{req}] ({matHint})";
            }

            string speedLine = LocUtil.Format(RelicTextKeys.MachineCutterSpeed, null, speed);
            string bonusStr = qualityBonus >= 0 ? $"+{qualityBonus}" : qualityBonus.ToString();
            string qualityLine = LocUtil.Format(
                qualityTier > 0 ? "machine_cutter_quality_active" : "machine_cutter_quality_idle",
                null,
                bonusStr,
                qualityTier);
            string state = MachineProgressHelper.GetMachineState(machine);
            bool working = state == StateWorking;
            GameItem targetBlock = working
                ? FindActiveWorkingBlock()
                : FindFirstSealedBlock();

            string workLine;
            string probLine = string.Empty;
            if (working)
            {
                (int cur, int target) = MachineProgressHelper.GetProgress(machine);
                string blockName = targetBlock != null
                    ? LocUtil.Get($"item_{targetBlock.identifier}_name", targetBlock.identifier)
                    : LocUtil.Get("machine_cutter_unknown_block");
                workLine = RelicMachineCommon.IsPowered(machine, batterySlot)
                    ? LocUtil.Format(RelicTextKeys.MachineCutterCutting, null, blockName, cur, target)
                    : LocUtil.Format(RelicTextKeys.MachineCutterNoPowerProg, null, blockName, cur, target);
                probLine = BuildCutProbabilitySummary(targetBlock, level, damagePct, qualityTier);
            }
            else if (targetBlock != null)
            {
                int reqWork = RelicCatalog.TryGetSealedBlock(targetBlock.identifier, out SealedBlockDefinition def) && def.Grade == SealedGrade.Grade4
                    ? RelicBalance.CutterWorkGrade4
                    : RelicBalance.CutterWorkNormal;
                string blockName = LocUtil.Get($"item_{targetBlock.identifier}_name", targetBlock.identifier);
                workLine = RelicMachineCommon.IsPowered(machine, batterySlot)
                    ? LocUtil.Format(RelicTextKeys.MachineCutterReady, null, blockName, reqWork)
                    : LocUtil.Format(RelicTextKeys.MachineCutterNoPowerWork, null, blockName, reqWork);
                probLine = BuildCutProbabilitySummary(targetBlock, level, damagePct, qualityTier);
            }
            else
            {
                workLine = LocUtil.Get(RelicTextKeys.MachineCutterIdle);
            }

            int rawLuck = RelicBalance.GetRawLuck();
            string text = levelLine + "\n" + speedLine + "\n" + qualityLine;
            if (rawLuck != 0)
            {
                string luckStr = rawLuck > 0 ? $"+{rawLuck}" : rawLuck.ToString();
                text += "\n" + LocUtil.Format("machine_cutter_luck_line", "幸运加成: {0}", luckStr);
            }
            text += "\n" + workLine;
            string chainLine = BuildChainCutPreview(speed, working, targetBlock);
            if (!string.IsNullOrEmpty(chainLine))
            {
                text += "\n" + chainLine;
            }
            if (!string.IsNullOrEmpty(probLine))
            {
                text += "\n" + probLine;
            }
            statusText.SetText(text);
        }

        private string BuildChainCutPreview(int speed, bool working, GameItem firstBlock)
        {
            if (firstBlock == null || materialGrid?.childItems == null || speed <= 0)
            {
                return string.Empty;
            }

            int remaining;
            if (working)
            {
                (int cur, int target) = MachineProgressHelper.GetProgress(machine);
                int need = Math.Max(1, target - cur);
                remaining = speed - need;
            }
            else
            {
                int firstReq = GetBlockWorkload(firstBlock);
                remaining = speed - firstReq;
            }

            if (remaining <= 0)
            {
                return string.Empty;
            }

            List<GameItem> sorted = GetSortedSealedBlocks();
            List<string> chainParts = new List<string>();
            string firstName = LocUtil.Get($"item_{firstBlock.identifier}_name", firstBlock.identifier);
            chainParts.Add(firstName);

            foreach (GameItem block in sorted)
            {
                if (block == null || block == firstBlock || remaining <= 0)
                {
                    continue;
                }

                int req = GetBlockWorkload(block);
                string name = LocUtil.Get($"item_{block.identifier}_name", block.identifier);
                if (remaining >= req)
                {
                    chainParts.Add(name);
                    remaining -= req;
                }
                else
                {
                    chainParts.Add($"{name} ({remaining}/{req})");
                    remaining = 0;
                    break;
                }
            }

            if (chainParts.Count <= 1)
            {
                return string.Empty;
            }

            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < chainParts.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(i % 2 == 0 ? "\n→ " : " → ");
                }
                sb.Append(chainParts[i]);
            }

            return LocUtil.Format("machine_cutter_chain_cut", null,
                sb.ToString());
        }

        private static int GetBlockWorkload(GameItem block)
        {
            if (block != null && RelicCatalog.TryGetSealedBlock(block.identifier, out SealedBlockDefinition def) && def.Grade == SealedGrade.Grade4)
            {
                return RelicBalance.CutterWorkGrade4;
            }
            return RelicBalance.CutterWorkNormal;
        }

        private List<GameItem> GetSortedSealedBlocks()
        {
            List<GameItem> result = new List<GameItem>();
            if (materialGrid?.childItems == null)
            {
                return result;
            }

            foreach (GameItem item in materialGrid.childItems)
            {
                if (item != null && item.IsTag(RelicItemIds.TagSealedBlock))
                {
                    result.Add(item);
                }
            }

            result.Sort((a, b) =>
            {
                int ay = a.modifiedShape?.minY ?? int.MaxValue;
                int by = b.modifiedShape?.minY ?? int.MaxValue;
                int cmp = ay.CompareTo(by);
                if (cmp != 0)
                {
                    return cmp;
                }
                int ax = a.modifiedShape?.minX ?? int.MaxValue;
                int bx = b.modifiedShape?.minX ?? int.MaxValue;
                return ax.CompareTo(bx);
            });
            return result;
        }

        private static int GetQualityBonus(GameItem targetMachine)
        {
            return targetMachine != null
                ? targetMachine.GetTagReadonly("TOTAL_PERCENTAGE_QUALITY_BONUS_INT").GetInt()
                : 0;
        }

        private static string BuildCutProbabilitySummary(GameItem targetBlock, int level, int damagePct, int qualityTier)
        {
            if (targetBlock == null)
            {
                return string.Empty;
            }

            if (targetBlock.IsTag("TAG_CONSIGN_TARGET_ID"))
            {
                int consignDamagePct = Math.Max(5, damagePct);
                return LocUtil.Format("machine_cutter_consign_prob", null,
                    consignDamagePct);
            }

            if (!RelicCatalog.TryGetSealedBlock(targetBlock.identifier, out SealedBlockDefinition def))
            {
                return string.Empty;
            }

            bool leylineResonant = targetBlock.IsTag(RelicItemIds.TagLeylineResonant);
            bool quantumScan = RelicAuraManager.HasQuantumScanAura(allowCache: true);
            int emptyPct = RelicDropTable.GetEmptyChancePercent(def.Grade, level, leylineResonant, quantumScan);
            RelicDropTable.GetTierProbabilities(def.Grade, leylineResonant, out int lowPct, out int midPct, out int highPct, out int topPct);
            RelicDropTable.GetQualityProbabilities(quantumScan, out _, out int baseNormalPct, out int basePerfectPct, qualityTier);

            int effNormalPct = baseNormalPct * (100 - damagePct) / 100;
            int effPerfectPct = basePerfectPct * (100 - damagePct) / 100;
            int effDamagedPct = Math.Max(0, 100 - effNormalPct - effPerfectPct);

            List<string> tierParts = new List<string>(4);
            if (lowPct > 0) tierParts.Add(LocUtil.Format("machine_cutter_tier_low", null, lowPct));
            if (midPct > 0) tierParts.Add(LocUtil.Format("machine_cutter_tier_mid", null, midPct));
            if (highPct > 0) tierParts.Add(LocUtil.Format("machine_cutter_tier_high", null, highPct));
            if (topPct > 0) tierParts.Add(LocUtil.Format("machine_cutter_tier_top", null, topPct));

            return LocUtil.Format("machine_cutter_prob_summary", null,
                emptyPct,
                effDamagedPct,
                effNormalPct,
                effPerfectPct,
                string.Join(" ", tierParts));
        }

        private void SyncWorkingBlockLock()
        {
            if (machine == null)
            {
                return;
            }

            bool working = MachineProgressHelper.GetMachineState(machine) == StateWorking;
            if (working)
            {
                MachineHelper.LockModuleInv(machine);
            }
            else
            {
                MachineHelper.UnlockModuleInv(machine);
            }

            GameItem battery = batterySlot?.childItem;
            if (battery != null && GeneralHelper.IsItemLocked(battery))
            {
                GeneralHelper.UnlockItem(battery);
            }

            if (materialGrid?.childItems == null)
            {
                return;
            }

            GameItem active = working ? FindActiveWorkingBlock() : null;
            foreach (GameItem item in materialGrid.childItems)
            {
                if (item == null)
                {
                    continue;
                }
                if (active != null && item == active)
                {
                    if (!item.IsTag(ActiveBlockTag))
                    {
                        item.EnableTag(ActiveBlockTag, skipValidate: true);
                    }
                    GeneralHelper.LockItem(item);
                }
                else
                {
                    if (item.IsTag(ActiveBlockTag))
                    {
                        item.DisableTag(ActiveBlockTag, skipValidate: true);
                    }
                    if (GeneralHelper.IsItemLocked(item))
                    {
                        GeneralHelper.UnlockItem(item);
                    }
                }
            }
        }

        private GameItem FindActiveWorkingBlock()
        {
            List<GameItem> items = materialGrid?.childItems;
            if (items != null)
            {
                foreach (GameItem item in items)
                {
                    if (item != null && item.IsTag(RelicItemIds.TagSealedBlock) && item.IsTag(ActiveBlockTag))
                    {
                        return item;
                    }
                }
            }
            return FindSealedBlockById(GetBatchBlockId()) ?? FindFirstSealedBlock();
        }

        private GameItem FindFirstSealedBlock()
        {
            List<GameItem> items = materialGrid?.childItems;
            if (items == null)
            {
                return null;
            }
            GameItem best = null;
            int bestY = int.MaxValue;
            int bestX = int.MaxValue;
            foreach (GameItem item in items)
            {
                if (item == null || !item.IsTag(RelicItemIds.TagSealedBlock))
                {
                    continue;
                }
                int y = item.modifiedShape?.minY ?? int.MaxValue;
                int x = item.modifiedShape?.minX ?? int.MaxValue;
                if (best == null || y < bestY || (y == bestY && x < bestX))
                {
                    best = item;
                    bestY = y;
                    bestX = x;
                }
            }
            return best;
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
