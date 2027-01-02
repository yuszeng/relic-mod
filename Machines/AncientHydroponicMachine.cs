using System;
using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Items;
using UnityEngine;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 寒星古代水培机（3×4 格 / 48×64）：
    /// - 严格复用原版 MachineHydroponic 的 6 列槽位索引（0=电池, 1=模组, 2=水箱, 3=种子, 4=输出, 5=说明）
    ///   并打上 HYDROPONIC_MACHINE_TAG，以零 Harmony 补丁完整兼容原版 HydroponicHelper、种子 Tooltip、
    ///   水肥污染、多年生复果、斧头铲除与所有水培模组。
    /// - 底图严格对齐原版 48×64 轮廓，植物覆盖层直接复用原版 Items/items_hydroponic_plant 的 *_p / *_p2。
    /// </summary>
    internal static class AncientHydroponicMachine
    {
        public const int BaseProcessingSpeed = 12; // 原版 8 的 1.5 倍
        public const int BasePowerUsage = 12;      // 原版 8 的 1.5 倍
        public const int Price = 450;              // 原版 300 的 1.5 倍
        public const string DroppedSaveKey = "relic_hydroponic_machine_dropped";

        private const string OffSpriteKey = "relic_hydroponic_machine_off";
        private const string VanillaAtlas = "Items/items_hydroponic_plant";

        public static GameItem Create()
        {
            var (contentWindow, batterySlot, moduleGrid, waterSlot, inputSlot, outputGrid, manualSlot) =
                MachineHydroponic.CreateMachineInventoryWindow();

            SetupInputSlot(inputSlot);
            SetupWaterSlot(waterSlot);
            SetupOutputGrid(outputGrid);
            outputGrid.SetShape(HydroponicUpgrade.BaseGridWidth, HydroponicUpgrade.BaseGridHeight);

            GameItem machine = ItemDirectory.CreateEmptyItem()
                .SetContentWindow(contentWindow)
                .SetName(LocUtil.Get($"item_{RelicItemIds.HydroponicMachine}_name", "寒星古代水培机"));

            SetupVanillaAlignedNote(machine, manualSlot);

            ModContext.ApplySpriteWithFallback(
                machine,
                RelicItemIds.HydroponicMachine,
                VanillaAtlas,
                "hydroponic",
                3,
                4);
            machine.SetShape(new GridShapeBuilder(3, 4).SetDataFill(3, 4, 1));

            machine.shortDescription = LocUtil.Get($"item_{RelicItemIds.HydroponicMachine}_desc", string.Empty);
            machine.flavorText = LocUtil.Get($"item_{RelicItemIds.HydroponicMachine}_flavor", string.Empty);
            machine.unitValue = Price;
            machine.SetGameItemType(TypeHelper.MACHINE);

            machine.EnableTag("CONTAINER_TAG");
            machine.EnableTag("manufacture");
            machine.EnableTag(MachineHydroponic.HYDROPONIC_MACHINE_TAG);
            machine.EnableTag(MachineHelper.STANDARD_MACHINE_TAG);
            machine.EnableTag(RelicMachineCommon.TagRelicMachine);

            MachineHelper.SetupBatterySlot(batterySlot, machine);
            MachineryHelper.InitMachinery(machine, BasePowerUsage);
            MachineProgressHelper.InitProgressTypeMachine(machine, BaseProcessingSpeed, useDefaultTooltip: false);

            machine.ModifyTag(MachineHelper.MACHINE_PERFORMANCE_RATIO_INT, state => state.Enable().SetInt(3));
            machine.ModifyTag(MachineHelper.MACHIME_QUALITY_RATIO_INT, state => state.Enable().SetInt(3));

            MachineHelper.SetupModuleBay(
                moduleGrid,
                machine,
                null,
                new[] { "MODULE_TYPE_UNIVERSAL", "MODULE_TYPE_HYDROPONIC" });

            machine.onCycleEndSlotItemFunc = (item, _, __) =>
            {
                GameItem seed = inputSlot.childItem;
                string machineState = MachineProgressHelper.GetMachineState(item);
                if (seed == null)
                {
                    if (machineState == "STATE_WORKING")
                    {
                        MachineProgressHelper.FinishProgressTypeMachine(item);
                        MachineHelper.UnlockModuleInv(item);
                    }
                    UpdateSprite(item);
                    return;
                }

                if (!MachineHelper.CanPower(item, batterySlot) || !CanWater(item))
                {
                    UpdateSprite(item);
                    return;
                }

                if (machineState == "STATE_READY")
                {
                    MachineHelper.TryDrawCyclePower(item, batterySlot);
                    HydroponicHelper.StartGrowing(seed, item);
                    seed.name = LocHelper.GetLocalizedMechanic("mech_hydroponic_growing_prefix", seed.name);
                    GrowOneCycle(item, seed, moduleGrid);
                }
                else if (machineState == "STATE_WORKING")
                {
                    MachineHelper.TryDrawCyclePower(item, batterySlot);
                    GrowOneCycle(item, seed, moduleGrid);
                }

                UpdateSprite(item);
            };

            Action syncCapacity = () =>
            {
                int targetW = HydroponicUpgrade.GetGridWidth(machine);
                int targetH = HydroponicUpgrade.BaseGridHeight;
                if (outputGrid.inventoryShape == null || outputGrid.inventoryShape.width != targetW || outputGrid.inventoryShape.height != targetH)
                {
                    outputGrid.SetShape(targetW, targetH);
                }
            };

            HydroponicUpgrade.Upgraded += upgraded =>
            {
                if (ReferenceEquals(upgraded, machine))
                {
                    syncCapacity();
                }
            };
            RelicMachineCommon.BindOnGameLoadedLate(machine, syncCapacity);

            machine.getItemSpriteModifierForItemFunc = self => BuildPlantOverlay(self);
            machine.onLoaded += item =>
            {
                if (item == null)
                {
                    return;
                }
                item.getItemSpriteModifierForItemFunc = self => BuildPlantOverlay(self);
                syncCapacity();
                UpdateSprite(item);
            };

            UpdateSprite(machine);
            return machine;
        }

        private static List<ItemSpriteModifier> BuildPlantOverlay(GameItem self)
        {
            List<ItemSpriteModifier> list = new List<ItemSpriteModifier>();
            if (self == null || MachineProgressHelper.GetMachineState(self) != "STATE_WORKING")
            {
                return list;
            }

            GameItem seed = MachineHydroponic.GetInputSlot(self)?.childItem;
            if (seed == null)
            {
                return list;
            }

            string plantId = HydroponicHelper.GetPlantId(seed);
            string harvestItemId = HydroponicHelper.GetHarvestItemId(seed);
            Sprite sprite = null;
            if (plantId == RelicItemIds.AncientNutrifruitSeed && ModContext.TryGetModSprite("relic_ancient_nutrifruit_p", out Sprite modPlantSprite))
            {
                sprite = modPlantSprite;
            }
            else if (plantId == RelicItemIds.AstroHerbSeed && ModContext.TryGetModSprite("relic_astro_herb_p", out Sprite astroPlantSprite))
            {
                sprite = astroPlantSprite;
            }
            if (sprite == null)
            {
                sprite = RenderHandler.TryLoadFromAtlas(VanillaAtlas, harvestItemId + "_p");
            }
            if (HydroponicHelper.IsPerennial(seed) && HydroponicHelper.IsRipening(seed))
            {
                Sprite ripeningSprite = RenderHandler.TryLoadFromAtlas(VanillaAtlas, harvestItemId + "_p2");
                if (ripeningSprite != null)
                {
                    sprite = ripeningSprite;
                }
            }

            if (sprite != null)
            {
                list.Add(new ItemSpriteModifier(sprite, Vector2.zero, 0, isFlipped: false, 0, haveMask: false, Color.white));
            }
            return list;
        }

        private static void GrowOneCycle(GameItem machine, GameItem seed, GameGridInventory moduleGrid)
        {
            MachineProgressHelper.ContinueProgressTypeMachine(machine);
            int speed = machine.GetTagReadonly("CURRENT_PROCESSING_SPEED_TAG").GetInt();
            HydroponicHelper.ContinueGrowing(seed, speed, machine);
            MachineHelper.OnMachineActioned(machine, moduleGrid);
        }

        private static bool CanWater(GameItem hydroponic)
        {
            GameItem waterItem = MachineHydroponic.GetWaterSlotItem(hydroponic);
            GameItem seed = MachineHydroponic.GetInputSlot(hydroponic)?.childItem;
            if (seed == null || waterItem == null)
            {
                return false;
            }
            return WaterHelper.GetCurrentCapacityML(waterItem) >= HydroponicHelper.GetWaterUsePerCycle(seed);
        }

        private static void UpdateSprite(GameItem hydroponic)
        {
            if (hydroponic == null)
            {
                return;
            }
            bool isOn = MachineProgressHelper.GetMachineState(hydroponic) == "STATE_WORKING"
                && MachineHelper.CanPower(hydroponic)
                && CanWater(hydroponic);

            string targetKey = isOn ? RelicItemIds.HydroponicMachine : OffSpriteKey;
            string fallbackSprite = isOn ? "hydroponic" : "hydroponic_off";
            ModContext.ApplySpriteWithFallback(hydroponic, targetKey, VanillaAtlas, fallbackSprite, 3, 4);
            hydroponic.Validate();
        }

        private static void SetupInputSlot(GameSlotInventory inputSlot)
        {
            inputSlot.mayInventoryAddItemFunc = (item, _) =>
                GeneralHelper.IsItemOwned(item) && item.IsTag("SEED") && !item.IsTag("CONTAINER_TAG");
            inputSlot.SetBackgroundFadeSprite(VanillaAtlas, "nutrifruit_seed");
            inputSlot.mayInventoryRemoveItemFunc = (_, gameInv) =>
            {
                GameItem parentItem = gameInv.GetParentItem();
                return parentItem == null
                    || !parentItem.IsTag(MachineHydroponic.HYDROPONIC_MACHINE_TAG)
                    || MachineProgressHelper.GetMachineState(parentItem) != "STATE_WORKING";
            };
        }

        private static void SetupWaterSlot(GameSlotInventory waterSlot)
        {
            waterSlot.mayInventoryAddItemFunc = (item, _) =>
                GeneralHelper.IsItemOwned(item) && item.IsTag("LIQUID_CONTAINER_TAG");
            waterSlot.SetBackgroundFadeSprite("Items/water_container4", "xl");
        }

        private static void SetupVanillaAlignedNote(GameItem machine, GameSlotInventory manualSlot)
        {
            MachineHelper.SetupManualSlot(manualSlot);

            void SyncNote()
            {
                string title = LocUtil.Get("mech_note_hydroponic_title", LocHelper.GetLocalizedItem("item_hydroponic_instruction_name"));
                string vanillaShort = LocHelper.GetLocalizedItem("item_hydroponic_instruction_short");
                string diffNote = LocUtil.Get("mech_note_hydroponic_diff", string.Empty);
                string shortDesc = string.IsNullOrEmpty(diffNote) ? vanillaShort : (vanillaShort + "\n\n" + diffNote);
                string flavor = LocHelper.GetLocalizedItem("item_hydroponic_instruction_flavor");

                GameItem existing = manualSlot.childItem;
                if (existing == null)
                {
                    GameItem note = MachineHydroponic.CreateNote();
                    if (note != null)
                    {
                        note.name = title;
                        note.shortDescription = shortDesc;
                        note.flavorText = flavor;
                        GraphUtils.TryAcceptAllOrDestroy(manualSlot, note, "hydroponic machine note");
                    }
                    return;
                }

                if (existing.IsTag("MACHINE_MANUAL_TAG"))
                {
                    existing.name = title;
                    existing.shortDescription = shortDesc;
                    existing.flavorText = flavor;
                }
            }

            SyncNote();

            bool synced = false;
            machine.onOneSecondItemFunc += (_, __, ___) =>
            {
                if (synced)
                {
                    return;
                }
                synced = true;
                SyncNote();
            };
        }

        private static void SetupOutputGrid(GameGridInventory outputGrid)
        {
            outputGrid.mayInventoryAddItemFunc = (_, __) => false;
        }
    }
}
