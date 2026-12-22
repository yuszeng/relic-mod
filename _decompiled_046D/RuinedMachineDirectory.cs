public class RuinedMachineDirectory : ItemDirectory
{
	protected override void InitDirectory()
	{
		Add("rm_screw_set", () => CreateScrewSet());
		Add("rm_access_panel", () => CreateAccessPanel());
		Add("rm_access_panel_small", () => CreateAccessPanelSmall());
		Add("rm_card_swiper", () => CreateCardSwiper());
		Add("rm_wire_set", () => CreateWireSet());
		Add("rm_structural_panel", () => CreateStructuralPanel());
		Add("rm_reinforced_panel", () => CreateReinforcedPanel());
		Add("rm_anti_tamper_powered", () => CreateAntiTamper());
		Add("ruined_machine_small", () => RuinedMachineHelper.CreateSmallRuinedMachine());
		Add("ruined_machine_medium", () => RuinedMachineHelper.CreateMediumRuinedMachine());
		Add("ruined_machine_large", () => RuinedMachineHelper.CreateLargeRuinedMachine());
		Add("deconstructor", () => MachineDeconstructor.Deconstructor());
	}

	private GameItem CreateScrewSet()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_broken_machine", "rm_screw_set");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_rm_screw_set_name", "Screw (Set)");
		gameItem.unitValue = 0L;
		AudioHelper.InitSmallModule(gameItem);
		RuinedMachineHelper.InitScrewSet(gameItem);
		return gameItem;
	}

	private GameItem CreateAccessPanel()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_broken_machine", "rm_access_panel");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_rm_access_panel_name", "Access Panel");
		gameItem.unitValue = 0L;
		AudioHelper.InitSmallModule(gameItem);
		RuinedMachineHelper.InitAccessPanel(gameItem);
		return gameItem;
	}

	private GameItem CreateAccessPanelSmall()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_broken_machine", "rm_access_panel_small");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_rm_access_panel_name", "Access Panel");
		gameItem.unitValue = 0L;
		AudioHelper.InitSmallModule(gameItem);
		RuinedMachineHelper.InitAccessPanel(gameItem, "rm_access_panel_base_small");
		return gameItem;
	}

	private GameItem CreateCardSwiper()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_broken_machine", "rm_card_swiper_lock");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_rm_card_swiper_name", "Card Swiper");
		gameItem.unitValue = 0L;
		AudioHelper.InitSmallModule(gameItem);
		RuinedMachineHelper.InitCardSwiper(gameItem, "LOCK_ID_ENG");
		return gameItem;
	}

	private GameItem CreateWireSet()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_broken_machine", "rm_wire_horizontal");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_rm_wire_set_name", "Wire (Set)");
		gameItem.unitValue = 0L;
		AudioHelper.InitSmallModule(gameItem);
		RuinedMachineHelper.InitWireSet(gameItem);
		return gameItem;
	}

	private GameItem CreateStructuralPanel()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_broken_machine", "rm_structural_panel");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_rm_structural_panel_name", "Structural Panel");
		gameItem.unitValue = 0L;
		AudioHelper.InitSmallModule(gameItem);
		RuinedMachineHelper.InitStructuralPanel(gameItem);
		return gameItem;
	}

	private GameItem CreateReinforcedPanel()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_broken_machine", "rm_reinforced_panel");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_rm_reinforced_panel_name", "Reinforced Panel");
		gameItem.unitValue = 0L;
		RuinedMachineHelper.InitReinforcedPanel(gameItem);
		return gameItem;
	}

	private GameItem CreateAntiTamper()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_broken_machine", "rm_anti_tamper_disarmed");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_rm_anti_tamper_name", "Anti-Tamper Device");
		gameItem.unitValue = 0L;
		AudioHelper.InitSmallModule(gameItem);
		RuinedMachineHelper.InitAntiTamper(gameItem);
		return gameItem;
	}
}
