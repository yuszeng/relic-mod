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
    /// - 过夜自动熔炼：容量 10×4、速度为原版熔炉 3 倍（每晚最多 3 批），熔炼矿石/废金属有 25% 概率额外多产 1 份成品；
    /// - 专属「遗物回炉」：可将残缺金属遗物或仿制遗物投入回炉，稳定产出废金属/金属锭并有概率析出真品「古代精密金属零件」。
    /// </summary>
    internal static class AncientFurnaceMachine
    {
        public const int Price = 900;
        public const int MaxBatchesPerNight = 3;
        private const int GridW = 10;
        private const int GridH = 4;

        private static readonly HashSet<string> MetalRelicIds = new HashSet<string>
        {
            RelicItemIds.IceElecComp,
            RelicItemIds.IceEnergyCell,
            RelicItemIds.IceMetalPart,
            RelicItemIds.IceAlloyIngot,
            RelicItemIds.IceMechHand,
            RelicItemIds.IceMechHeart,
            RelicItemIds.IceHighEnergyCore,
            RelicItemIds.EarthCoin,
            RelicItemIds.EarthOreLantern,
            RelicItemIds.EarthPocketWatch,
            RelicItemIds.EarthRoyalGoldCoin,
            RelicItemIds.EarthBronzeVessel,
            RelicItemIds.EarthGoldStatue,
            RelicItemIds.EarthImperialSeal,
            RelicItemIds.EarthLostCrown,
        };

        public static GameItem Create()
        {
            GameSlotInventory coreSlot = new GameSlotInventory();
            GameGridInventory inputGrid = new GameGridInventory(GridW, GridH);
            GameGridInventory outputGrid = new GameGridInventory(GridW, GridH);
            GameSlotInventory noteSlot = new GameSlotInventory();
            MachineryText statusText = new MachineryText(null, 6, TMPro.HorizontalAlignmentOptions.Left, false).SetFillWidth(false);

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.Panel(LocUtil.Get("mech_label_furnace_core", "地脉火核"), coreSlot, "core"),
                MachineHelper.Panel(LocHelper.GetLocalizedMechanic("mech_furnace_label_input"), inputGrid, "input"),
                MachineHelper.Panel(LocHelper.GetLocalizedMechanic("mech_furnace_label_output"), outputGrid, "output"),
                MachineHelper.Panel(LocUtil.Get("mech_label_status", "状态"), statusText, "status"),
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
            ModHook.OnGameLoadedLate += engine.RefreshStatus;
            window.AddInventoryStateChangeAction(engine.RefreshStatus);
            machine.onCycleEndSlotItemFunc = (item, parentInventory, slot) => engine.RunCycle();
            engine.RefreshStatus();

            RelicMachineAnimator.SetKeyResolver(machine, () =>
            {
                GameItem core = coreSlot.childItem;
                if (core == null)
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
            if (matId == "scrap_metal" || matId == "common_ore" || matId == "flux_agent" || matId == "advanced_flux_agent")
            {
                return true;
            }

            return IsRecyclableRelic(item);
        }

        public static bool IsRecyclableRelic(GameItem item)
        {
            if (!RelicStateHelper.IsRelic(item))
            {
                return false;
            }

            RelicQuality quality = RelicStateHelper.GetQuality(item);
            if (quality == RelicQuality.Counterfeit)
            {
                return true;
            }

            return quality == RelicQuality.Damaged && MetalRelicIds.Contains(item.identifier);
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
                    if (!TrySmeltVanillaBatch() && !TryRecycleRelicBatch())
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

            if (UnityEngine.Random.Range(0, 100) < 25)
            {
                GameItem bonusIngot = DirectoryMaster.Item("metal_ingot");
                if (bonusIngot != null)
                {
                    IngotPurityHelper.SetPurityFromInput(bonusIngot, consumed, fluxLevel);
                    RelicMachineCommon.PlaceInOutputOrInventory(outputGrid, bonusIngot);
                }
            }

            foreach (GameItem input in consumed)
            {
                MaterialCompactorHelper.ConsumeInput(input);
            }

            return true;
        }

        private bool TryRecycleRelicBatch()
        {
            GameItem target = FindFirstRecyclableRelic();
            if (target == null)
            {
                return false;
            }

            bool isHighOrTop = false;
            if (RelicCatalog.TryGetRelic(target.identifier, out RelicDefinition def))
            {
                isHighOrTop = def.Tier == RelicTier.High || def.Tier == RelicTier.Top;
            }

            inputGrid.Expel(target);
            target.Destroy();

            if (isHighOrTop)
            {
                GameItem ingot = DirectoryMaster.Item("metal_ingot");
                if (ingot != null)
                {
                    IngotPurityHelper.InitIngotItem(ingot);
                    IngotPurityHelper.SetPurity(ingot, "INGOT_PURITY_HIGH");
                    RelicMachineCommon.PlaceInOutputOrInventory(outputGrid, ingot);
                }

                if (UnityEngine.Random.Range(0, 100) < 60)
                {
                    SpawnAuthenticMetalPart();
                }
            }
            else
            {
                int scrapCount = UnityEngine.Random.Range(2, 4);
                for (int i = 0; i < scrapCount; i++)
                {
                    GameItem scrap = DirectoryMaster.Item("scrap_metal");
                    if (scrap != null)
                    {
                        RelicMachineCommon.PlaceInOutputOrInventory(outputGrid, scrap);
                    }
                }

                if (UnityEngine.Random.Range(0, 100) < 25)
                {
                    SpawnAuthenticMetalPart();
                }
            }

            return true;
        }

        private void SpawnAuthenticMetalPart()
        {
            GameItem part = ItemSpawner.Spawn(RelicItemIds.IceMetalPart);
            if (part == null)
            {
                return;
            }
            if (RelicCatalog.TryGetRelic(RelicItemIds.IceMetalPart, out RelicDefinition partDef))
            {
                RelicStateHelper.ApplyState(part, partDef, RelicQuality.Normal, 0);
            }
            RelicMachineCommon.PlaceInOutputOrInventory(outputGrid, part);
        }

        private GameItem FindFirstRecyclableRelic()
        {
            if (inputGrid?.childItems == null)
            {
                return null;
            }
            foreach (GameItem item in inputGrid.childItems)
            {
                if (AncientFurnaceMachine.IsRecyclableRelic(item))
                {
                    return item;
                }
            }
            return null;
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

            GameItem core = coreSlot.childItem;
            if (!AncientFurnaceMachine.IsValidFurnaceCore(core))
            {
                statusText.SetText(LocUtil.Get(
                    "mech_furnace_need_core",
                    "缺少火核（需完美真品永恒之火）"));
                return;
            }

            List<GameItem> inputs = inputGrid.childItems;
            if (inputs == null || inputs.Count == 0)
            {
                statusText.SetText(LocUtil.Format(
                    "mech_furnace_core_ready_empty",
                    "火核已就绪（每晚最多 {0} 批），请放入矿石/废金属或待回炉遗物",
                    AncientFurnaceMachine.MaxBatchesPerNight));
                return;
            }

            statusText.SetText(LocUtil.Format(
                "mech_furnace_ready",
                "待熔炼物料 {0} 件（每晚最多 {1} 批，25% 额外产出）",
                inputs.Count,
                AncientFurnaceMachine.MaxBatchesPerNight));
        }
    }
}
