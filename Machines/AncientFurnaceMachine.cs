using System;
using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 古代地脉熔炉：
    /// - 直接从高阶封存土块（3 阶 / 4 阶）中开出，无需接入店面电网。
    /// - 核心槽仅接受「完美品质」的真品「永恒之火」（正统驱动）或隐藏兼容「古代高能量核心」（不消耗）。
    /// - 高性能原版熔炉：基础容量 12×4（可用真品古代合金锭升级扩容至 12×8）、速度为原版熔炉 3 倍（每晚最多 3 次），自带基础纯度加成且每晚每次稳定额外多产 1 份成品。
    /// </summary>
    internal static class AncientFurnaceMachine
    {
        public const int Price = 900;
        public const int MaxBatchesPerNight = 3;
        private const int GridW = FurnaceUpgrade.BaseGridWidth;
        private const int GridH = FurnaceUpgrade.BaseGridHeight;

        public static GameItem Create()
        {
            GameSlotInventory coreSlot = new GameSlotInventory();
            GameGridInventory inputGrid = new GameGridInventory(GridW, GridH);
            GameGridInventory outputGrid = new GameGridInventory(GridW, GridH);
            GameSlotInventory noteSlot = new GameSlotInventory();
            MachineryText statusText = new MachineryText();

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.Panel(LocUtil.Get("mech_label_furnace_core"), coreSlot, "core"),
                MachineHelper.Panel(LocHelper.GetLocalizedMechanic("mech_furnace_label_input"), inputGrid, "input"),
                MachineHelper.Panel(LocHelper.GetLocalizedMechanic("mech_furnace_label_output"), outputGrid, "output"),
                MachineHelper.Panel(LocUtil.Get("mech_label_status"), statusText, "status"),
                MachineHelper.NotePanel(noteSlot));

            GameItem machine = RelicMachineCommon.CreateShell(
                RelicItemIds.FurnaceMachine,
                "Items/items_tool2",
                "furnace",
                3,
                3,
                Price,
                window);

            coreSlot.mayInventoryAddItemFunc = (item, _) =>
                item != null && GeneralHelper.IsItemOwned(item) && IsValidFurnaceCore(item);
            machine.EnableTag("TURBO_BOOST_ELIGIBLE_TAG");

            ContainerHelper.AllowOnlyOwnedItemsExcludeContainers(inputGrid);
            Func<GameItem, GameInventory, bool> prevInputRule = inputGrid.mayInventoryAddItemFunc;
            inputGrid.mayInventoryAddItemFunc = (item, inv) =>
                item != null
                && IsAcceptedInput(item)
                && (prevInputRule == null || prevInputRule(item, inv));
            RelicMachineCommon.RefuseTurboBoosters(inputGrid);

            outputGrid.mayInventoryAddItemFunc = (_, __) => false;

            RelicMachineCommon.SetupGuideNote(machine, noteSlot, "mech_note_furnace_name", "mech_note_furnace_body");

            AncientFurnaceEngine engine = new AncientFurnaceEngine(machine, coreSlot, inputGrid, outputGrid, statusText);
            RelicMachineCommon.BindStatusRefresh(engine.RefreshStatus, coreSlot, inputGrid, outputGrid);
            Action syncCapacity = () =>
            {
                int targetH = FurnaceUpgrade.GetGridHeight(machine);
                if (inputGrid.inventoryShape == null || inputGrid.inventoryShape.width != GridW || inputGrid.inventoryShape.height != targetH)
                {
                    inputGrid.SetShape(GridW, targetH);
                }
                if (outputGrid.inventoryShape == null || outputGrid.inventoryShape.width != GridW || outputGrid.inventoryShape.height != targetH)
                {
                    outputGrid.SetShape(GridW, targetH);
                }
                engine.RefreshStatus();
            };
            machine.onLoaded = (Action<GameItem>)Delegate.Combine(
                machine.onLoaded,
                (Action<GameItem>)(m =>
                {
                    m?.EnableTag("TURBO_BOOST_ELIGIBLE_TAG", skipValidate: true);
                    syncCapacity();
                }));
            FurnaceUpgrade.Upgraded += upgraded =>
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
                if (!AncientFurnaceMachine.IsValidFurnaceCore(core) || !engine.HasSmeltableBatch())
                {
                    return RelicItemIds.FurnaceMachine;
                }
                return core.identifier == RelicItemIds.IceHighEnergyCore
                    ? RelicItemIds.FurnaceMachine + "_2"
                    : RelicItemIds.FurnaceMachine + "_1";
            });

            return machine;
        }

        public static bool IsValidFurnaceCore(GameItem item)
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

        public static bool IsAcceptedInput(GameItem item)
        {
            if (item == null || !GeneralHelper.IsItemOwned(item))
            {
                return false;
            }

            string matId = MaterialCompactorHelper.MaterialIdOf(item);
            return matId == "scrap_metal" || matId == "common_ore" || matId == "flux_agent" || matId == "advanced_flux_agent";
        }
    }

    internal sealed class AncientFurnaceEngine
    {
        private readonly GameItem machine;
        private readonly GameSlotInventory coreSlot;
        private readonly GameGridInventory inputGrid;
        private readonly GameGridInventory outputGrid;
        private readonly MachineryText statusText;

        public AncientFurnaceEngine(
            GameItem machine,
            GameSlotInventory coreSlot,
            GameGridInventory inputGrid,
            GameGridInventory outputGrid,
            MachineryText statusText)
        {
            this.machine = machine;
            this.coreSlot = coreSlot;
            this.inputGrid = inputGrid;
            this.outputGrid = outputGrid;
            this.statusText = statusText;
        }

        public bool HasSmeltableBatch()
        {
            if (inputGrid?.childItems == null || inputGrid.childItems.Count == 0)
            {
                return false;
            }
            int units = 0;
            for (int i = 0; i < inputGrid.childItems.Count; i++)
            {
                GameItem item = inputGrid.childItems[i];
                if (item == null)
                {
                    continue;
                }
                if (item.identifier == "common_ore")
                {
                    units += 1;
                }
                else
                {
                    units += MaterialCompactorHelper.UnitsOf(item, "scrap_metal");
                }
                if (units >= 2)
                {
                    return true;
                }
            }
            return false;
        }

        public void RunCycle()
        {
            try
            {
                if (machine == null || HiddenStashHelper.IsInStash(machine))
                {
                    return;
                }

                if (!AncientFurnaceMachine.IsValidFurnaceCore(coreSlot.childItem))
                {
                    RefreshStatus();
                    return;
                }

                for (int batch = 0; batch < AncientFurnaceMachine.MaxBatchesPerNight; batch++)
                {
                    if (!TrySmeltVanillaBatch())
                    {
                        break;
                    }
                }

                machine.Validate();
                RefreshStatus();
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("AncientFurnaceEngine RunCycle failed: " + ex);
            }
        }

        private bool TrySmeltVanillaBatch()
        {
            List<GameItem> scraps = GraphUtils.FindAllChildrenType<GameItem>(inputGrid, item => MaterialCompactorHelper.IsMaterialOrPacked(item, "scrap_metal"));
            List<GameItem> ores = GraphUtils.FindAllChildrenType<GameItem>(inputGrid, item => item.identifier == "common_ore");
            int totalUnits = MaterialCompactorHelper.CountUnits(scraps, "scrap_metal") + ores.Count;
            if (totalUnits < 2)
            {
                return false;
            }

            GameItem probe = DirectoryMaster.Item("metal_ingot");
            bool canOutput = probe != null && CanOutputItem(probe);
            probe?.Destroy();
            if (!canOutput)
            {
                return false;
            }

            int fluxLevel = 1; // 地脉熔炉基础纯度加成
            GameItem flux = GraphUtils.FindChildType<GameItem>(inputGrid, item => item.identifier == "flux_agent");
            GameItem advFlux = GraphUtils.FindChildType<GameItem>(inputGrid, item => item.identifier == "advanced_flux_agent");
            if (advFlux != null)
            {
                fluxLevel = 2;
            }
            else if (flux != null)
            {
                fluxLevel = 2;
                flux.Destroy();
            }

            int oreCount = Math.Min(ores.Count, 2);
            List<GameItem> consumed = MaterialCompactorHelper.PickUnits(scraps, "scrap_metal", 2 - oreCount);
            if (oreCount > 0)
            {
                consumed.AddRange(ores.GetRange(ores.Count - oreCount, oreCount));
            }

            GameItem ingot = DirectoryMaster.Item("metal_ingot");
            if (ingot != null)
            {
                IngotPurityHelper.SetPurityFromInput(ingot, consumed, fluxLevel);
                RelicMachineCommon.PlaceInOutputOrInventory(outputGrid, ingot);
            }

            GameItem bonusIngot = DirectoryMaster.Item("metal_ingot");
            if (bonusIngot != null)
            {
                IngotPurityHelper.SetPurityFromInput(bonusIngot, consumed, fluxLevel);
                RelicMachineCommon.PlaceInOutputOrInventory(outputGrid, bonusIngot);
            }

            foreach (GameItem input in consumed)
            {
                MaterialCompactorHelper.ConsumeInput(input);
            }

            return true;
        }

        private bool CanOutputItem(GameItem probe)
        {
            var prev = outputGrid.mayInventoryAddItemFunc;
            outputGrid.mayInventoryAddItemFunc = (it, _) => it != null && GeneralHelper.IsItemOwned(it);
            bool ok = GraphUtils.CanAccept(outputGrid, probe);
            outputGrid.mayInventoryAddItemFunc = prev;
            return ok;
        }

        public void RefreshStatus()
        {
            if (statusText == null)
            {
                return;
            }

            int level = FurnaceUpgrade.GetLevel(machine);
            int capH = FurnaceUpgrade.GetGridHeight(machine);
            string capText = level < FurnaceUpgrade.MaxLevel
                ? LocUtil.Format("mech_furnace_cap_progress", null,
                    FurnaceUpgrade.BaseGridWidth, capH, FurnaceUpgrade.GetPoints(machine), FurnaceUpgrade.GetNextLevelRequirement(level))
                : LocUtil.Format("mech_furnace_cap_max", null,
                    FurnaceUpgrade.BaseGridWidth, capH);

            GameItem core = coreSlot.childItem;
            if (!AncientFurnaceMachine.IsValidFurnaceCore(core))
            {
                statusText.SetText(LocUtil.Get("mech_furnace_need_core") + "\n" + capText);
                return;
            }

            List<GameItem> inputs = inputGrid.childItems;
            if (inputs == null || inputs.Count == 0)
            {
                statusText.SetText(LocUtil.Get("mech_furnace_core_ready_empty") + "\n" + capText);
                return;
            }

            statusText.SetText(LocUtil.Format("mech_furnace_ready", null,
                inputs.Count) + "\n" + capText);
        }
    }
}
