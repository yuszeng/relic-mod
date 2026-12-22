using System;

public class MachineDeconstructor
{
	public const int MANUAL_STORAGE_INDEX = 4;

	public static GameItem Deconstructor()
	{
		var (contentWindow, batterySlot, moduleGrid, inputGrid, outputGrid, gameSlotInventory) = CreateMachineInventoryWindow();
		MachineHelper.SetupManualSlot(gameSlotInventory);
		inputGrid.mayInventoryAddItemFunc = (GameItem item, GameInventory inventory) => DeconstructorHelper.MayEnterInput(item, inventory);
		outputGrid.mayInventoryAddItemFunc = (GameItem item, GameInventory inventory) => DeconstructorHelper.MayEnterOutput(item, inventory);
		GameItem machine = ItemDirectory.CreateEmptyItem().SetContentWindow(contentWindow).SetSpriteAndShape("Items/items_broken_machine", "deconstructor");
		machine.name = LocHelper.GetLocalizedOrDefault("Item", "item_deconstructor_name", "Deconstructor");
		machine.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_deconstructor_desc", "Works overnight to take apart Ruined Machines. It can safely disable anti-tamper devices and keycard locks, and extract stuck modules.");
		machine.unitValue = 1200L;
		machine.SetGameItemType("MACHINE");
		machine.EnableTag("CONTAINER_TAG");
		machine.EnableTag("STANDARD_MACHINE_TAG");
		machine.EnableTag("DECONSTRUCTOR_TAG");
		AudioHelper.InitMetalMachine(machine);
		MachineHelper.SetupBatterySlot(batterySlot, machine);
		MachineryHelper.InitMachinery(machine, 12);
		MachineHelper.SetupModuleBay(moduleGrid, machine, delegate
		{
			machine.Validate();
		});
		GameItem gameItem = machine;
		gameItem.onLoaded = (Action<GameItem>)Delegate.Combine(gameItem.onLoaded, (Action<GameItem>)delegate(GameItem loaded)
		{
			loaded.ModifyTag("MACHINERY_DRAWN_POWER_BASE", delegate(TagState state)
			{
				state.Enable().SetInt(12);
			});
			ModuleHelper.ApplyBasicModuleEffect(moduleGrid, null, loaded);
			MachineryHelper.UpdatePowerUsageProcessTypeMachine(loaded);
		});
		batterySlot.slotPriorityFunc = (GameItem _, GameInventory _, SlotMarker _) => 1;
		moduleGrid.slotPriorityFunc = (GameItem _, GameInventory _, SlotMarker _) => 1;
		inputGrid.slotPriorityFunc = (GameItem _, GameInventory _, SlotMarker _) => 1;
		gameSlotInventory.slotPriorityFunc = (GameItem _, GameInventory _, SlotMarker _) => 1;
		machine.onCycleEndSlotItemFunc = delegate(GameItem item, GameInventory parentInventory, SlotMarker slot)
		{
			DeconstructorHelper.RunNight(item, batterySlot, moduleGrid, inputGrid, outputGrid);
		};
		return machine;
	}

	public static (PixelWindow, GameSlotInventory, GameGridInventory, GameGridInventory, GameGridInventory, GameSlotInventory) CreateMachineInventoryWindow(bool isDraggable = true)
	{
		GameSlotInventory gameSlotInventory = new GameSlotInventory();
		GameGridInventory gameGridInventory = new GameGridInventory("10000010001000001110000010001000001", 7);
		GameGridInventory gameGridInventory2 = new GameGridInventory(6, 4);
		GameGridInventory gameGridInventory3 = new GameGridInventory(13, 8);
		GameSlotInventory gameSlotInventory2 = new GameSlotInventory();
		return (MachineHelper.CreateMachineryWindow(isDraggable, MachineHelper.PowerPanel(gameSlotInventory), MachineHelper.Panel(LocHelper.GetLocalizedMechanic("mech_furnace_label_module"), gameGridInventory, "module"), MachineHelper.Panel(LocHelper.GetLocalizedMechanic("mech_furnace_label_input"), gameGridInventory2, "input"), MachineHelper.Panel(LocHelper.GetLocalizedMechanic("mech_furnace_label_output"), gameGridInventory3, "output"), MachineHelper.NotePanel(gameSlotInventory2)), gameSlotInventory, gameGridInventory, gameGridInventory2, gameGridInventory3, gameSlotInventory2);
	}

	public static GameItem CreateWithNote()
	{
		GameItem gameItem = DirectoryMaster.Item("deconstructor");
		GraphUtils.TryAcceptAllOrDestroy(MachineHelper.GetBodyStorage(gameItem, 4), CreateNote(), "deconstructor manual");
		return gameItem;
	}

	public static GameItem CreateNote()
	{
		GameItem gameItem = DirectoryMaster.Item("postit");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_deconstructor_instruction_name", "Deconstructor Instructions");
		gameItem.flavorText = LocHelper.GetLocalizedOrDefault("Item", "item_deconstructor_instruction_flavor", "[Module Impact]: \n  Efficiency: Power Consumption\n  Performance: Parts Deconstructed per Night\n  Quality: Basic Material Yield");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_deconstructor_instruction_short", "Works overnight when power and a Ruined Machine are provided. It takes the machines in its input apart one part at a time, without setting off any anti-tamper device. It automatically defeats keycard locks and extracts stuck modules.");
		gameItem.SetGameItemType("DOCUMENT");
		gameItem.EnableTag("IMPORTANT_TAG");
		gameItem.EnableTag("MACHINE_MANUAL_TAG");
		gameItem.unitValue = 0L;
		return gameItem;
	}
}
