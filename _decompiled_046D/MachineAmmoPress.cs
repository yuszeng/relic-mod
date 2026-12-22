using System;

public class MachineAmmoPress
{
	public const int BATTERY_STORAGE_INDEX = 0;

	public const int PROJECTILE_STORAGE_INDEX = 1;

	public const int POWDER_STORAGE_INDEX = 2;

	public const int CASING_STORAGE_INDEX = 3;

	public const int PRIMER_STORAGE_INDEX = 4;

	public const int OUTPUT_STORAGE_INDEX = 5;

	public const int CLEAN_INPUT_STORAGE_INDEX = 6;

	public const int CLEAN_OUTPUT_STORAGE_INDEX = 7;

	public static GameItem AmmoPress()
	{
		GameSlotInventory batterySlot = new GameSlotInventory();
		GameGridInventory projectileGrid = new GameGridInventory(4, 4);
		GameGridInventory powderGrid = new GameGridInventory(4, 4);
		GameGridInventory casingGrid = new GameGridInventory(6, 4);
		GameGridInventory primerGrid = new GameGridInventory(6, 4);
		GameGridInventory outputGrid = new GameGridInventory(6, 4);
		GameGridInventory cleanInputGrid = new GameGridInventory(4, 4);
		GameGridInventory cleanOutputGrid = new GameGridInventory(8, 3);
		MachineryProgressBar cleanBar = new MachineryProgressBar();
		MachineryProgressBar progressBar = new MachineryProgressBar();
		MachineryText statusText = new MachineryText(LocHelper.GetLocalizedMechanic("mech_desequencer_status_ready"));
		MachineryPanelRow machineryPanelRow = new MachineryPanelRow(new MachineryPanel(MachineryStyle.IconPower, MachineryStack.Vertical(new MachineryIntake(batterySlot), progressBar, statusText), "power"), MachineHelper.Panel(LocHelper.GetLocalizedMechanicOrDefault("mech_ammo_press_label_projectile", "Projectile"), projectileGrid, "projectile"), MachineHelper.Panel(LocHelper.GetLocalizedMechanicOrDefault("mech_ammo_press_label_powder", "Powder"), powderGrid, "powder"), MachineHelper.Panel(LocHelper.GetLocalizedMechanicOrDefault("mech_ammo_press_label_casing", "Casing"), casingGrid, "casing"), MachineHelper.Panel(LocHelper.GetLocalizedMechanicOrDefault("mech_ammo_press_label_primer", "Primer"), primerGrid, "primer"), MachineHelper.Panel(LocHelper.GetLocalizedMechanic("mech_furnace_label_output"), outputGrid, "output"), new MachineryPanel(LocHelper.GetLocalizedMechanicOrDefault("mech_ammo_press_label_clean_input", "Cleaning Input"), MachineryStack.Vertical(new MachineryIntake(cleanInputGrid), cleanBar), "clean_input"), MachineHelper.Panel(LocHelper.GetLocalizedMechanicOrDefault("mech_ammo_press_label_clean_output", "Cleaning Output"), cleanOutputGrid, "clean_output"));
		machineryPanelRow.SetColumns(3);
		PixelWindow pixelWindow = new PixelWindow(canMove: true, null, WindowStyle.Machinery);
		pixelWindow.Attach(machineryPanelRow);
		GameItem machine = ItemDirectory.CreateEmptyItem().SetContentWindow(pixelWindow).SetSpriteAndShape("Items/items_reload", "ammo_press");
		machine.name = LocHelper.GetLocalizedOrDefault("Item", "item_ammo_press_name", "Ammo Reloading Press");
		machine.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_ammo_press_desc", "Works overnight to assemble ammunition from projectiles, casings, gunpowder and primers. Also cleans used casings.");
		machine.unitValue = 150L;
		machine.SetGameItemType("MACHINE");
		machine.EnableTag("AMMO_PRESS_TAG");
		machine.EnableTag("CONTAINER_TAG");
		machine.EnableTag("TURBO_BOOST_ELIGIBLE_TAG");
		machine.ModifyTag("AMMO_PRESS_SPEED_UPGRADE_COUNT_INT", delegate(TagState state)
		{
			state.Enable().SetInt(0);
		});
		machine.ModifyTag("AMMO_PRESS_POWER_UPGRADE_COUNT_INT", delegate(TagState state)
		{
			state.Enable().SetInt(0);
		});
		AudioHelper.InitMetalMachine(machine);
		MachineHelper.SetupBatterySlot(batterySlot, machine);
		MachineryHelper.InitMachinery(machine, 6);
		MachineProgressHelper.InitProgressTypeMachine(machine, 40);
		projectileGrid.mayInventoryAddItemFunc = (GameItem item, GameInventory _) => AmmoPressHelper.MayEnterGrid(item, "projectile");
		powderGrid.mayInventoryAddItemFunc = (GameItem item, GameInventory _) => AmmoPressHelper.MayEnterGrid(item, "powder");
		casingGrid.mayInventoryAddItemFunc = (GameItem item, GameInventory _) => AmmoPressHelper.MayEnterGrid(item, "casing");
		primerGrid.mayInventoryAddItemFunc = (GameItem item, GameInventory _) => AmmoPressHelper.MayEnterGrid(item, "primer");
		outputGrid.mayInventoryAddItemFunc = (GameItem _, GameInventory _) => AmmoPressHelper.IsProducing;
		cleanInputGrid.mayInventoryAddItemFunc = (GameItem item, GameInventory _) => AmmoPressHelper.MayEnterGrid(item, "used_casing");
		cleanOutputGrid.mayInventoryAddItemFunc = (GameItem _, GameInventory _) => AmmoPressHelper.IsProducing;
		batterySlot.slotPriorityFunc = (GameItem _, GameInventory _, SlotMarker _) => 3;
		machine.onCycleEndSlotItemFunc = delegate(GameItem item, GameInventory parentInventory, SlotMarker slot)
		{
			AmmoPressHelper.RunNightWithCleaning(item, batterySlot, projectileGrid, powderGrid, casingGrid, primerGrid, outputGrid, cleanInputGrid, cleanOutputGrid);
			Refresh();
		};
		GameItem gameItem = machine;
		gameItem.onLoaded = (Action<GameItem>)Delegate.Combine(gameItem.onLoaded, (Action<GameItem>)delegate(GameItem item)
		{
			AmmoPressHelper.ApplyUpgrades(item);
			Refresh();
		});
		Refresh();
		return machine;
		void Refresh()
		{
			progressBar.SetValue(AmmoPressHelper.GetProgressRatio(machine));
			cleanBar.SetValue(AmmoPressHelper.GetCleaningRatio(machine));
			statusText.SetText((AmmoPressHelper.IsWorking(machine) || AmmoPressHelper.IsCleaning(machine)) ? LocHelper.GetLocalizedMechanic("mech_status_working") : LocHelper.GetLocalizedMechanic("mech_desequencer_status_ready"));
		}
	}
}
