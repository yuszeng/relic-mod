using System.Collections.Generic;

public class ReloadDirectory : ItemDirectory
{
	public const string GUN_POWDER_ID = "gun_powder";

	public const string PRIMER_ID = "primer";

	public const string CASING_22_ID = "casing_box_22";

	public const string CASING_10_ID = "casing_box_10";

	public const string PROJECTILE_22_ID = "projectile_22";

	public const string PROJECTILE_22_AP_ID = "projectile_22_ap";

	public const string PROJECTILE_22_NL_ID = "projectile_22_nl";

	public const string PROJECTILE_10_ID = "projectile_10";

	public const string PROJECTILE_10_AP_ID = "projectile_10_ap";

	public const string PROJECTILE_10_NL_ID = "projectile_10_nl";

	public const string CASING_12_ID = "casing_box_12";

	public const string PROJECTILE_12_ID = "projectile_12";

	public const string PROJECTILE_12_AP_ID = "projectile_12_ap";

	public const string PROJECTILE_12_NL_ID = "projectile_12_nl";

	public const string CASING_25_ID = "casing_box_25";

	public const string PROJECTILE_25_ID = "projectile_25";

	public const string PROJECTILE_25_AP_ID = "projectile_25_ap";

	public const string PROJECTILE_25_NL_ID = "projectile_25_nl";

	public const string PROJECTILE_25_AB_ID = "projectile_25_ab";

	public const string CHIP_CASING_25_ID = "printer_chip_casing_25";

	public const string CHIP_PROJECTILE_25_ID = "printer_chip_projectile_25";

	public const string CHIP_PROJECTILE_25_AP_ID = "printer_chip_projectile_25_ap";

	public const string CHIP_PROJECTILE_25_NL_ID = "printer_chip_projectile_25_nl";

	public const string CHIP_PROJECTILE_25_AB_ID = "printer_chip_projectile_25_ab";

	public const string USED_CASING_22_ID = "used_casing_22";

	public const string USED_CASING_10_ID = "used_casing_10";

	public const string CHIP_PROJECTILE_22_ID = "printer_chip_projectile_22";

	public const string CHIP_PROJECTILE_22_AP_ID = "printer_chip_projectile_22_ap";

	public const string CHIP_PROJECTILE_22_NL_ID = "printer_chip_projectile_22_nl";

	public const string CHIP_PROJECTILE_10_ID = "printer_chip_projectile_10";

	public const string CHIP_PROJECTILE_10_AP_ID = "printer_chip_projectile_10_ap";

	public const string CHIP_PROJECTILE_10_NL_ID = "printer_chip_projectile_10_nl";

	public const string CHIP_CASING_22_ID = "printer_chip_casing_22";

	public const string CHIP_CASING_10_ID = "printer_chip_casing_10";

	public const string CHIP_PROJECTILE_12_ID = "printer_chip_projectile_12";

	public const string CHIP_PROJECTILE_12_AP_ID = "printer_chip_projectile_12_ap";

	public const string CHIP_PROJECTILE_12_NL_ID = "printer_chip_projectile_12_nl";

	public const string CHIP_CASING_12_ID = "printer_chip_casing_12";

	public const string CHIP_PRIMER_ID = "printer_chip_primer";

	public static readonly string[] CHIP_IDS = new string[18]
	{
		"printer_chip_projectile_22_nl", "printer_chip_projectile_22", "printer_chip_projectile_22_ap", "printer_chip_projectile_10_nl", "printer_chip_projectile_10", "printer_chip_projectile_10_ap", "printer_chip_projectile_12_nl", "printer_chip_projectile_12", "printer_chip_projectile_12_ap", "printer_chip_casing_22",
		"printer_chip_casing_10", "printer_chip_casing_12", "printer_chip_primer", "printer_chip_casing_25", "printer_chip_projectile_25_nl", "printer_chip_projectile_25", "printer_chip_projectile_25_ap", "printer_chip_projectile_25_ab"
	};

	public const string CASING_25_SPRITE = "items_reload_0";

	protected override void InitDirectory()
	{
		Add("ammo_press", () => MachineAmmoPress.AmmoPress());
		Add("gun_powder", () => GunPowder());
		Add("primer", () => Primer());
		Add("casing_box_22", () => Casing22());
		Add("casing_box_10", () => Casing10());
		Add("projectile_22", () => Projectile22());
		Add("projectile_22_ap", () => Projectile22Penetration());
		Add("projectile_22_nl", () => Projectile22NonLethal());
		Add("projectile_10", () => Projectile10());
		Add("projectile_10_ap", () => Projectile10Penetration());
		Add("projectile_10_nl", () => Projectile10NonLethal());
		Add("casing_box_12", () => Casing12());
		Add("projectile_12", () => Projectile12());
		Add("projectile_12_ap", () => Projectile12Penetration());
		Add("projectile_12_nl", () => Projectile12NonLethal());
		Add("casing_box_25", () => Casing25());
		Add("projectile_25_nl", () => Projectile25NonLethal());
		Add("projectile_25", () => Projectile25());
		Add("projectile_25_ap", () => Projectile25Penetration());
		Add("projectile_25_ab", () => Projectile25Airburst());
		Add("used_casing_22", () => UsedCasing22());
		Add("used_casing_10", () => UsedCasing10());
		Add("precision_tool", () => PrecisionTool());
		Add("precision_tool_adv", () => PrecisionToolAdvanced());
		Add("printer_chip_projectile_22_nl", () => CreateChip(LocHelper.GetLocalizedOrDefault("Item", "item_printer_chip_projectile_22_nl_name", "3D Printer Chip (x{0} .22 SR Non-Lethal Projectiles)", 80), "projectile_22_nl", 80, 150, "printer_plastic", 1));
		Add("printer_chip_projectile_10_nl", () => CreateChip(LocHelper.GetLocalizedOrDefault("Item", "item_printer_chip_projectile_10_nl_name", "3D Printer Chip (x{0} 10mm Non-Lethal Projectiles)", 40), "projectile_10_nl", 40, 150, "printer_plastic", 1));
		Add("printer_chip_projectile_22", () => CreateChip(LocHelper.GetLocalizedOrDefault("Item", "item_printer_chip_projectile_22_name", "3D Printer Chip (x{0} .22 SR Projectiles)", 30), "projectile_22", 30, 200, "scrap_metal", 2, requiresMetalPrinting: true));
		Add("printer_chip_projectile_10", () => CreateChip(LocHelper.GetLocalizedOrDefault("Item", "item_printer_chip_projectile_10_name", "3D Printer Chip (x{0} 10mm Projectiles)", 18), "projectile_10", 18, 250, "scrap_metal", 3, requiresMetalPrinting: true));
		Add("printer_chip_projectile_22_ap", () => CreateChip(LocHelper.GetLocalizedOrDefault("Item", "item_printer_chip_projectile_22_ap_name", "3D Printer Chip (.22 SR AP Projectiles)"), "projectile_22_ap", 20, 250, "metal_ingot", 1, requiresMetalPrinting: false, armorPiercing: true));
		Add("printer_chip_projectile_10_ap", () => CreateChip(LocHelper.GetLocalizedOrDefault("Item", "item_printer_chip_projectile_10_ap_name", "3D Printer Chip (10mm AP Projectiles)"), "projectile_10_ap", 14, 300, "metal_ingot", 1, requiresMetalPrinting: false, armorPiercing: true));
		Add("printer_chip_casing_22", () => CreateChip(LocHelper.GetLocalizedOrDefault("Item", "item_printer_chip_casing_22_name", "3D Printer Chip (x{0} .22 SR Brass Casings)", 15), "casing_box_22", 15, 150, "scrap_metal", 3));
		Add("printer_chip_casing_10", () => CreateChip(LocHelper.GetLocalizedOrDefault("Item", "item_printer_chip_casing_10_name", "3D Printer Chip (x{0} 10mm Brass Casings)", 14), "casing_box_10", 14, 200, "scrap_metal", 4));
		Add("printer_chip_projectile_12_nl", () => CreateChip(LocHelper.GetLocalizedOrDefault("Item", "item_printer_chip_projectile_12_nl_name", "3D Printer Chip (x{0} 12 Gauge Non-Lethal Projectiles)", 28), "projectile_12_nl", 28, 150, "printer_plastic", 1));
		Add("printer_chip_projectile_12", () => CreateChip(LocHelper.GetLocalizedOrDefault("Item", "item_printer_chip_projectile_12_name", "3D Printer Chip (x{0} 12 Gauge Projectiles)", 16), "projectile_12", 16, 300, "scrap_metal", 2, requiresMetalPrinting: true));
		Add("printer_chip_projectile_12_ap", () => CreateChip(LocHelper.GetLocalizedOrDefault("Item", "item_printer_chip_projectile_12_ap_name", "3D Printer Chip (12 Gauge Flechettes)"), "projectile_12_ap", 16, 350, "metal_ingot", 1, requiresMetalPrinting: false, armorPiercing: true));
		Add("printer_chip_casing_12", () => CreateChip(LocHelper.GetLocalizedOrDefault("Item", "item_printer_chip_casing_12_name", "3D Printer Chip (x{0} 12 Gauge Hulls)", 16), "casing_box_12", 16, 250, "scrap_metal", 3, requiresMetalPrinting: false, armorPiercing: false, "printer_plastic", 2));
		Add("printer_chip_primer", () => CreateChip(LocHelper.GetLocalizedOrDefault("Item", "item_printer_chip_primer_name", "3D Printer Chip (x{0} Primers)", 100), "primer", 100, 200, "scrap_metal", 1, requiresMetalPrinting: false, armorPiercing: false, "gun_powder", 30, secondMaterialInUses: true, 48));
		Add("printer_chip_casing_25", () => CreateIngotChip(LocHelper.GetLocalizedOrDefault("Item", "item_printer_chip_casing_25_name", "3D Printer Chip (25mm Cartridge Cases)"), "casing_box_25", 6, 250, false));
		Add("printer_chip_projectile_25_nl", () => CreateIngotChip(LocHelper.GetLocalizedOrDefault("Item", "item_printer_chip_projectile_25_nl_name", "3D Printer Chip (25mm Less-Than-Lethal Projectiles)"), "projectile_25_nl", 7, 250, false, ("printer_plastic", 1)));
		Add("printer_chip_projectile_25", () => CreateIngotChip(LocHelper.GetLocalizedOrDefault("Item", "item_printer_chip_projectile_25_name", "3D Printer Chip (25mm High Explosive Projectiles)"), "projectile_25", 4, 300, false, ("scrap_metal", 1), ("gun_powder", 24)));
		Add("printer_chip_projectile_25_ap", () => CreateIngotChip(LocHelper.GetLocalizedOrDefault("Item", "item_printer_chip_projectile_25_ap_name", "3D Printer Chip (25mm AP Projectiles)"), "projectile_25_ap", 4, 350, false, ("scrap_metal", 2), ("gun_powder", 12)));
		Add("printer_chip_projectile_25_ab", () => CreateIngotChip(LocHelper.GetLocalizedOrDefault("Item", "item_printer_chip_projectile_25_ab_name", "3D Printer Chip (25mm High Explosive Airburst Projectiles)"), "projectile_25_ab", 4, 400, true, ("scrap_metal", 1), ("gun_powder", 32), ("common_electronic", 1)));
	}

	private GameItem CreateIngotChip(string name, string componentId, int units, int price, bool requiresCnc, params (string itemID, int count)[] extraMaterials)
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_tool", "printer_chip8");
		gameItem.name = name;
		gameItem.shortDescription = LocHelper.GetLocalizedItem("item_printer_chip_desc");
		gameItem.unitValue = price;
		AmmoPressHelper.InitPrinterChip(gameItem, componentId, units, requiresCnc ? 18 : 24, "metal_ingot", 1, scalesWithIngot: true, requiresMetalPrinting: true, requiresCnc);
		if (extraMaterials.Length != 0)
		{
			List<(string, int)> list = new List<(string, int)> { ("metal_ingot", 1) };
			list.AddRange(extraMaterials);
			MachineProgressHelper.SetAdditionalRequiredItems(gameItem, list);
			MachineProgressHelper.SetRequiredItemCountedInUses(gameItem, "gun_powder");
		}
		AudioHelper.InitSmallModule(gameItem);
		return gameItem;
	}

	private GameItem CreateChip(string name, string componentId, int units, int price, string materialId, int materialCount, bool requiresMetalPrinting = false, bool armorPiercing = false, string secondMaterialId = null, int secondMaterialCount = 0, bool secondMaterialInUses = false, int progress = 0)
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_tool", "printer_chip8");
		gameItem.name = name;
		gameItem.shortDescription = LocHelper.GetLocalizedItem("item_printer_chip_desc");
		gameItem.unitValue = price;
		if (progress <= 0)
		{
			progress = (armorPiercing ? 18 : 24);
		}
		AmmoPressHelper.InitPrinterChip(gameItem, componentId, units, progress, materialId, materialCount, armorPiercing, requiresMetalPrinting || armorPiercing, armorPiercing, secondMaterialId, secondMaterialCount);
		if (secondMaterialInUses)
		{
			MachineProgressHelper.SetRequiredItemCountedInUses(gameItem, secondMaterialId);
		}
		AudioHelper.InitSmallModule(gameItem);
		return gameItem;
	}

	private GameItem GunPowder()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_reload", "gun_powder");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_gun_powder_name", "Gunpowder");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_gun_powder_desc", "Propellant for the Ammo Reloading Press that works for any caliber. Larger calibers take more uses per handful.");
		AmmoPressHelper.InitComponent(gameItem, "powder", 90, 0, 60);
		return gameItem;
	}

	private GameItem Primer()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_reload", "primer");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_primer_name", "Primers");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_primer_desc", "Universal primers for the Ammo Reloading Press. One use per handful, for any caliber.");
		AmmoPressHelper.InitComponent(gameItem, "primer", 50, 0, 50);
		return gameItem;
	}

	private GameItem Casing22()
	{
		GameItem gameItem = CreateCasingBox("casing_label_22", 22, 80, "casing_content_22_");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_casing_box_22_name", ".22 SR Brass Casings");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_casing_box_22_desc", "Empty .22 SR casings for the Ammo Reloading Press. One use per handful.");
		return gameItem;
	}

	private GameItem Casing10()
	{
		GameItem gameItem = CreateCasingBox("casing_label10", 10, 110);
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_casing_box_10_name", "10mm Brass Casings");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_casing_box_10_desc", "Empty 10mm casings for the Ammo Reloading Press. One use per handful.");
		return gameItem;
	}

	private GameItem Casing12()
	{
		GameItem gameItem = CreateCasingBox("casing_label12", 12, 120, "casing_content_12_");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_casing_box_12_name", "12 Gauge Hulls");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_casing_box_12_desc", "Empty 12 gauge hulls for the Ammo Reloading Press. One use per handful.");
		return gameItem;
	}

	private GameItem CreateCasingBox(string labelSprite, int caliber, int value, string contentPrefix = "casing_content_")
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_reload", "casing_box");
		AmmoPressHelper.InitComponent(gameItem, "casing", value, caliber);
		gameItem.getItemSpriteModifierForItemFunc = (GameItem box) => AmmoPressHelper.BuildCasingLayers(box, labelSprite, contentPrefix);
		return gameItem;
	}

	private GameItem UsedCasing22()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_reload", "used_casing_22");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_used_casing_22_name", "Used .22 SR Casings");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_used_casing_22_desc", "Spent .22 SR casings. They must be cleaned in the Ammo Reloading Press before they can be used.");
		AmmoPressHelper.InitUsedCasing(gameItem, 16, 22, "casing_box_22", 5);
		return gameItem;
	}

	private GameItem UsedCasing10()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_reload", "used_casing_10");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_used_casing_10_name", "Used 10mm Casings");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_used_casing_10_desc", "Spent 10mm casings. They must be cleaned in the Ammo Reloading Press before they can be used.");
		AmmoPressHelper.InitUsedCasing(gameItem, 22, 10, "casing_box_10", 8);
		return gameItem;
	}

	private GameItem Projectile22()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_reload", "projectile_22_n");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_22_name", ".22 SR Projectiles");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_22_desc", "Bullets for the Ammo Reloading Press. One use per handful.");
		AmmoPressHelper.InitProjectile(gameItem, 40, 22, "small_pistol_ammo", 20, 2);
		return gameItem;
	}

	private GameItem Projectile22Penetration()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_reload", "projectile_22_ap");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_22_ap_name", ".22 SR Projectiles (AP)");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_22_ap_desc", "Armor-piercing bullets for the Ammo Reloading Press. One use per handful.");
		AmmoPressHelper.InitProjectile(gameItem, 100, 22, "small_pistol_ammo_p", 26, 2);
		ContrabandHelper.InitContrabandItem(gameItem, 1);
		return gameItem;
	}

	private GameItem Projectile22NonLethal()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_reload", "projectile_22_nl");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_22_nl_name", ".22 SR Projectiles (Non-Lethal)");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_22_nl_desc", "Non-lethal bullets for the Ammo Reloading Press. One use per handful.");
		AmmoPressHelper.InitProjectile(gameItem, 10, 22, "small_pistol_ammo_nl", 14, 2);
		return gameItem;
	}

	private GameItem Projectile10()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_reload", "projectile_n_10");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_10_name", "10mm Projectiles");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_10_desc", "Bullets for the Ammo Reloading Press. One use per handful.");
		AmmoPressHelper.InitProjectile(gameItem, 80, 10, "heavy_pistol_ammo", 30, 3);
		return gameItem;
	}

	private GameItem Projectile10Penetration()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_reload", "projectile_10_ap");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_10_ap_name", "10mm Projectiles (AP)");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_10_ap_desc", "Armor-piercing bullets for the Ammo Reloading Press. One use per handful.");
		AmmoPressHelper.InitProjectile(gameItem, 140, 10, "heavy_pistol_ammo_p", 36, 3);
		ContrabandHelper.InitContrabandItem(gameItem, 1);
		return gameItem;
	}

	private GameItem Projectile10NonLethal()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_reload", "projectile_10_nl");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_10_nl_name", "10mm Projectiles (Non-Lethal)");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_10_nl_desc", "Non-lethal bullets for the Ammo Reloading Press. One use per handful.");
		AmmoPressHelper.InitProjectile(gameItem, 20, 10, "heavy_pistol_ammo_nl", 24, 3);
		return gameItem;
	}

	private GameItem Projectile12()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_reload", "projectile_12_n");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_12_name", "12 Gauge Projectiles");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_12_desc", "Buckshot for the Ammo Reloading Press. One use per handful.");
		AmmoPressHelper.InitProjectile(gameItem, 80, 12, "shotgun_ammo", 40, 4);
		return gameItem;
	}

	private GameItem Projectile12Penetration()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_reload", "projectile_12_ap");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_12_ap_name", "12 Gauge Projectiles (Flechettes)");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_12_ap_desc", "Armor-piercing flechettes for the Ammo Reloading Press. One use per handful.");
		AmmoPressHelper.InitProjectile(gameItem, 130, 12, "shotgun_ammo_p", 46, 4);
		ContrabandHelper.InitContrabandItem(gameItem, 1);
		return gameItem;
	}

	private GameItem Projectile12NonLethal()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_reload", "projectile_12_nl");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_12_nl_name", "12 Gauge Projectiles (Non-Lethal)");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_12_nl_desc", "Rubber shot for the Ammo Reloading Press. One use per handful.");
		AmmoPressHelper.InitProjectile(gameItem, 30, 12, "shotgun_ammo_nl", 34, 4);
		return gameItem;
	}

	private GameItem Casing25()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_reload", "items_reload_0");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_casing_box_25_name", "25mm Cartridge Case");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_casing_box_25_desc", "An empty 25mm cartridge case for the Ammo Reloading Press. Makes one grenade.");
		AmmoPressHelper.InitSingleComponent(gameItem, "casing", 13, 25);
		return gameItem;
	}

	private GameItem Projectile25NonLethal()
	{
		GameItem gameItem = CreateProjectile25("grenade_projectile_nl", 13, "grenade_ammo_nl", 60, 0);
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_25_nl_name", "25mm Projectile (Less-Than-Lethal)");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_25_nl_desc", "A less-than-lethal grenade projectile for the Ammo Reloading Press. Takes {0} uses of Gunpowder.", 4);
		return gameItem;
	}

	private GameItem Projectile25()
	{
		GameItem gameItem = CreateProjectile25("grenade_projectile_n", 31, "grenade_ammo", 80, 1);
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_25_name", "25mm Projectile (High Explosive)");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_25_desc", "A high-explosive grenade projectile for the Ammo Reloading Press. Takes {0} uses of Gunpowder.", 4);
		return gameItem;
	}

	private GameItem Projectile25Penetration()
	{
		GameItem gameItem = CreateProjectile25("grenade_projectile_ap", 29, "grenade_ammo_p", 100, 2);
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_25_ap_name", "25mm Projectile (AP)");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_25_ap_desc", "An armor-piercing grenade projectile for the Ammo Reloading Press. Takes {0} uses of Gunpowder.", 4);
		return gameItem;
	}

	private GameItem Projectile25Airburst()
	{
		GameItem gameItem = CreateProjectile25("grenade_projectile_ab", 43, "grenade_ammo_s", 120, 2);
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_25_ab_name", "25mm Projectile (High Explosive Airburst)");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_projectile_25_ab_desc", "A programmable airburst grenade projectile for the Ammo Reloading Press. Takes {0} uses of Gunpowder.", 4);
		return gameItem;
	}

	private GameItem CreateProjectile25(string sprite, int value, string grenadeId, int work, int contrabandLevel)
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_reload", sprite);
		AmmoPressHelper.InitSingleComponent(gameItem, "projectile", value, 25);
		gameItem.ModifyTag("RELOAD_PROJECTILE_AMMO_ID_STRING", delegate(TagState state)
		{
			state.Enable().SetString(grenadeId);
		});
		gameItem.ModifyTag("RELOAD_PROJECTILE_WORK_INT", delegate(TagState state)
		{
			state.Enable().SetInt(work);
		});
		gameItem.EnableTag("RELOAD_PROJECTILE_NO_PRIMER_TAG");
		gameItem.ModifyTag("RELOAD_PROJECTILE_POWDER_USES_INT", delegate(TagState state)
		{
			state.Enable().SetInt(4);
		});
		if (contrabandLevel > 0)
		{
			ContrabandHelper.InitContrabandItem(gameItem, contrabandLevel);
		}
		return gameItem;
	}

	private GameItem PrecisionTool()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_reload", "precision_tool");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_precision_tool_name", "Precision Tools");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_precision_tool_desc", "While in your inventory, adds {0}% to the success chance of refurbishing firearms with Gun Parts. Can also be used on a firearm to disassemble it without losing any material.", 20);
		gameItem.unitValue = 100L;
		PrecisionToolHelper.InitPrecisionTool(gameItem, 20);
		AudioHelper.InitTinyMetal(gameItem);
		return gameItem;
	}

	private GameItem PrecisionToolAdvanced()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_reload", "precision_tool_adv");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_precision_tool_adv_name", "Advanced Precision Tools");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_precision_tool_adv_desc", "While in your inventory, adds {0}% to the success chance of refurbishing firearms with Gun Parts. Can also be used on a firearm to disassemble it without losing any material.", 50);
		gameItem.unitValue = 300L;
		PrecisionToolHelper.InitPrecisionTool(gameItem, 50);
		AudioHelper.InitTinyMetal(gameItem);
		return gameItem;
	}
}
