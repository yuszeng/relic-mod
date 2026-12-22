public class MachineRecycler
{
	public const int MANUAL_STORAGE_INDEX = 4;

	public static GameItem Recycler()
	{
		(PixelWindow, GameSlotInventory, GameGridInventory, GameGridInventory, GameGridInventory, GameSlotInventory) tuple = CreateMachineInventoryWindow();
		var (contentWindow, batterySlot, moduleGrid, inputGrid, outputGrid, _) = tuple;
		MachineHelper.SetupManualSlot(tuple.Item6);
		inputGrid.mayInventoryAddItemFunc = (GameItem item, GameInventory inventory) => RecyclerHelper.MayEnterInput(item, inventory);
		outputGrid.mayInventoryAddItemFunc = (GameItem _, GameInventory _) => RecyclerHelper.IsProducing;
		GameItem machine = ItemDirectory.CreateEmptyItem().SetContentWindow(contentWindow).SetSpriteAndShape("Items/items_tool2", "recycler");
		machine.name = LocHelper.GetLocalizedOrDefault("Item", "item_recycler_name", "Recycler");
		machine.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_recycler_desc", "Works overnight to break the items in its input down into basic materials.");
		machine.unitValue = 225L;
		machine.SetGameItemType("MACHINE");
		machine.EnableTag("CONTAINER_TAG");
		machine.EnableTag("STANDARD_MACHINE_TAG");
		machine.EnableTag("RECYCLER_TAG");
		AudioHelper.InitMetalMachine(machine);
		MachineHelper.SetupBatterySlot(batterySlot, machine);
		MachineryHelper.InitMachinery(machine, 6);
		MachineHelper.SetupModuleBay(moduleGrid, machine, delegate
		{
			machine.Validate();
		});
		machine.onCycleEndSlotItemFunc = delegate(GameItem item, GameInventory parentInventory, SlotMarker slot)
		{
			RecyclerHelper.RunNight(item, batterySlot, moduleGrid, inputGrid, outputGrid);
		};
		return machine;
	}

	public static (PixelWindow, GameSlotInventory, GameGridInventory, GameGridInventory, GameGridInventory, GameSlotInventory) CreateMachineInventoryWindow(bool isDraggable = true)
	{
		GameSlotInventory gameSlotInventory = new GameSlotInventory();
		GameGridInventory gameGridInventory = new GameGridInventory("10000010001000001110000010001000001", 7);
		GameGridInventory gameGridInventory2 = new GameGridInventory(7, 5);
		GameGridInventory gameGridInventory3 = new GameGridInventory(7, 5);
		GameSlotInventory gameSlotInventory2 = new GameSlotInventory();
		return (MachineHelper.CreateMachineryWindow(isDraggable, MachineHelper.PowerPanel(gameSlotInventory), MachineHelper.Panel(LocHelper.GetLocalizedMechanic("mech_furnace_label_module"), gameGridInventory, "module"), MachineHelper.Panel(LocHelper.GetLocalizedMechanic("mech_furnace_label_input"), gameGridInventory2, "input"), MachineHelper.Panel(LocHelper.GetLocalizedMechanic("mech_furnace_label_output"), gameGridInventory3, "output"), MachineHelper.NotePanel(gameSlotInventory2)), gameSlotInventory, gameGridInventory, gameGridInventory2, gameGridInventory3, gameSlotInventory2);
	}

	public static GameItem CreateNote()
	{
		GameItem gameItem = DirectoryMaster.Item("postit");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_recycler_instruction_name", "Recycler Instructions");
		gameItem.flavorText = LocHelper.GetLocalizedOrDefault("Item", "item_recycler_instruction_flavor", "[Module Impact]: \n  Efficiency: Power Consumption\n  Performance: Items Recycled per Night\n  Quality: Material Yield");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_recycler_instruction_short", "This machine breaks items down into basic materials, and gives back part of what they were made of. Insert Junk, Glass Shards, empty bottles, ammunition or 3D printed items. Small items can take several to make one material. Requires a power source with enough energy. This is an overnight process. This machine can be improved with Modules.");
		gameItem.SetGameItemType("DOCUMENT");
		gameItem.EnableTag("IMPORTANT_TAG");
		gameItem.EnableTag("MACHINE_MANUAL_TAG");
		gameItem.unitValue = 0L;
		return gameItem;
	}
}
