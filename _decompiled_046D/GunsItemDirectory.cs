public class GunsItemDirectory : ItemDirectory
{
	public const string ANTIQUE_FIREARM_TAG = "ANTIQUE_FIREARM_TAG";

	public const string STINGER_SMG_FRAME_ID = "stinger_smg_frame";

	public const string DECKER_SMG_FRAME_ID = "decker_smg_frame";

	public const string DOUBLE_BARREL_SHOTGUN_ID = "double_barrel_shotgun";

	public const string DECKER_SMG_ID = "decker_smg";

	public const string STINGER_SMG_ID = "stinger_smg";

	protected override void InitDirectory()
	{
		Add("printed_gun", () => PrintedGun());
		Add("handmade_pistol", () => CreateHandmadePistol());
		Add("heavy_handmade_pistol", () => CreateHeavyHandmadePistol());
		Add("glock_receiver", () => CreateGlockReceiver());
		Add("smg", () => CreateSMG());
		Add("shotgun", () => CreateShotgun());
		Add("double_barrel_shotgun", () => CreateDoubleBarrelShotgun());
		Add("decker_smg", () => CreateDeckerSmg());
		Add("stinger_smg", () => CreateStingerSmg());
		Add("revolver", () => CreateRevolver());
		Add("stun_gun", () => CreateStunGun());
		Add("small_pistol_ammo", () => SmallPistolRound());
		Add("small_pistol_ammo_p", () => SmallPistolRoundPenetration());
		Add("small_pistol_ammo_nl", () => SmallPistolRoundNonLethal());
		Add("heavy_pistol_ammo", () => HeavyPistolRound());
		Add("heavy_pistol_ammo_p", () => HeavyPistolRoundPenetration());
		Add("heavy_pistol_ammo_nl", () => HeavyPistolRoundNonLethal());
		Add("shotgun_ammo", () => ShotgunShell());
		Add("shotgun_ammo_p", () => ShotgunShellPenetration());
		Add("shotgun_ammo_nl", () => ShotgunShellNonLethal());
		Add("grenade_ammo", () => LauncherGrenade());
		Add("grenade_ammo_p", () => LauncherGrenadePenetration());
		Add("grenade_ammo_nl", () => LauncherGrenadeNonLethal());
		Add("grenade_ammo_s", () => LauncherGrenadeAirburst());
		Add("lou_etched_round", () => LouOperativeHelper.InitEtchedRound(HeavyPistolRound()));
		Add("tazer", () => Tazer());
		Add("handmade_pistol_frame", () => CreateHandmadePistolFrame());
		Add("heavy_handmade_pistol_frame", () => CreateHeavyHandmadePistolFrame());
		Add("stinger_smg_frame", () => CreateStingerSmgFrame());
		Add("decker_smg_frame", () => CreateDeckerSmgFrame());
	}

	private GameItem CreateHandmadePistolFrame()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_weapons_ranged_energy", "handmade_pistol_frame");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_handmade_pistol_frame_name", "Nestfire Compact Frame");
		gameItem.EnableManufacturer("spacer");
		gameItem.SetValue(70L);
		GunFrameHelper.InitFrame(gameItem, "handmade_pistol", 1);
		return gameItem;
	}

	private GameItem CreateHeavyHandmadePistolFrame()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_weapons_ranged_energy", "heavy_handmade_pistol_frame");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_heavy_handmade_pistol_frame_name", "Ironcraft 10 Frame");
		gameItem.EnableManufacturer("spacer");
		gameItem.SetValue(100L);
		GunFrameHelper.InitFrame(gameItem, "heavy_handmade_pistol", 2);
		return gameItem;
	}

	private GameItem CreateStingerSmgFrame()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_weapons_ranged_antique", "handmade_light_smg_frame");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_stinger_smg_frame_name", "Stinger SMG Frame");
		gameItem.EnableManufacturer("spacer");
		gameItem.SetValue(110L);
		GunFrameHelper.InitFrame(gameItem, "stinger_smg", 2);
		return gameItem;
	}

	private GameItem CreateDeckerSmgFrame()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_weapons_ranged_antique", "handmade_heavy_smg_frame");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_decker_smg_frame_name", "Decker Heavy SMG Frame");
		gameItem.EnableManufacturer("spacer");
		gameItem.SetValue(130L);
		GunFrameHelper.InitFrame(gameItem, "decker_smg", 3);
		return gameItem;
	}

	private GameItem PrintedGun()
	{
		(PixelWindow, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory) tuple = GunModHelper.CreateGunModWindow();
		PixelWindow item = tuple.Item1;
		GameSlotInventory item2 = tuple.Item2;
		GameSlotInventory item3 = tuple.Item3;
		GameSlotInventory item4 = tuple.Item4;
		GameSlotInventory item5 = tuple.Item5;
		GameSlotInventory item6 = tuple.Item6;
		GameSlotInventory item7 = tuple.Item7;
		GameSlotInventory item8 = tuple.Rest.Item1;
		GameSlotInventory item9 = tuple.Rest.Item2;
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_weapons_ranged_energy", "printed_gun").SetContentWindow(item);
		gameItem.name = LocHelper.GetLocalizedItem("item_printed_gun_name");
		gameItem.shortDescription = LocHelper.GetLocalizedItem("item_printed_gun_desc");
		gameItem.flavorText = LocHelper.GetLocalizedItem("item_printed_gun_flavor");
		gameItem.EnableManufacturer("spacer");
		gameItem.SetGameItemType("WEAPON");
		gameItem.SetGameItemType("FIREARM");
		gameItem.SetGameItemType("MAKESHIFT");
		gameItem.SetValue(40L);
		ContrabandHelper.InitContrabandItem(gameItem, 1);
		GunHelper.InitGun(gameItem, 15, 5, 15, 55, 40, 15, 22, 100);
		GunModHelper.EnableStockSlot(item2);
		GunModHelper.EnableRailSlot(item3);
		GunModHelper.EnableBarrelSlot(item6);
		GunModHelper.EnableMagazineSlot(item4, "pistol_reload_light");
		GunModHelper.EnableUnderbarrelSlot(item5);
		GunModHelper.EnableSpecialSlot(item7);
		GunModHelper.EnableSpecialSlot(item8);
		GunModHelper.EnableSpecialSlot(item9);
		AudioHelper.InitPistol(gameItem);
		GunHelper.SetEquipmentCondition(gameItem, ItemFeatureList.EquipmentCondition.New);
		return gameItem;
	}

	private GameItem CreateHandmadePistol()
	{
		(PixelWindow, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory) tuple = GunModHelper.CreateGunModWindow();
		PixelWindow item = tuple.Item1;
		GameSlotInventory item2 = tuple.Item2;
		GameSlotInventory item3 = tuple.Item3;
		GameSlotInventory item4 = tuple.Item4;
		GameSlotInventory item5 = tuple.Item5;
		GameSlotInventory item6 = tuple.Item6;
		GameSlotInventory item7 = tuple.Item7;
		GameSlotInventory item8 = tuple.Rest.Item1;
		GameSlotInventory item9 = tuple.Rest.Item2;
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_weapons_ranged_energy", "handmade_pistol").SetContentWindow(item);
		gameItem.name = LocHelper.GetLocalizedItem("item_handmade_pistol_name");
		gameItem.shortDescription = LocHelper.GetLocalizedItem("item_handmade_pistol_desc");
		gameItem.flavorText = LocHelper.GetLocalizedItem("item_handmade_pistol_flavor");
		gameItem.EnableManufacturer("spacer");
		gameItem.SetGameItemType("WEAPON");
		gameItem.SetGameItemType("FIREARM");
		gameItem.SetGameItemType("LOWTECH");
		gameItem.SetValue(120L);
		ContrabandHelper.InitContrabandItem(gameItem, 1);
		AudioHelper.InitPistol(gameItem);
		GunHelper.InitGun(gameItem, 20, 15, 30, 65, 50, 30, 22, 100);
		GunModHelper.EnableStockSlot(item2);
		GunModHelper.EnableRailSlot(item3);
		GunModHelper.EnableBarrelSlot(item6);
		GunModHelper.EnableMagazineSlot(item4, "pistol_reload_light");
		GunModHelper.EnableUnderbarrelSlot(item5);
		GunModHelper.EnableSpecialSlot(item7);
		GunModHelper.EnableSpecialSlot(item8);
		GunModHelper.EnableSpecialSlot(item9);
		GunHelper.SetEquipmentCondition(gameItem, ItemFeatureList.EquipmentCondition.Good);
		return gameItem;
	}

	private GameItem CreateHeavyHandmadePistol()
	{
		(PixelWindow, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory) tuple = GunModHelper.CreateGunModWindow();
		PixelWindow item = tuple.Item1;
		GameSlotInventory item2 = tuple.Item2;
		GameSlotInventory item3 = tuple.Item3;
		GameSlotInventory item4 = tuple.Item4;
		GameSlotInventory item5 = tuple.Item5;
		GameSlotInventory item6 = tuple.Item6;
		GameSlotInventory item7 = tuple.Item7;
		GameSlotInventory item8 = tuple.Rest.Item1;
		GameSlotInventory item9 = tuple.Rest.Item2;
		GameItem gameItem = Empty().SetContentWindow(item).SetSpriteAndShape("Items/items_weapons_ranged_energy", "heavy_handmade_pistol");
		gameItem.name = LocHelper.GetLocalizedItem("item_heavy_handmade_pistol_name");
		gameItem.shortDescription = LocHelper.GetLocalizedItem("item_heavy_handmade_pistol_desc");
		gameItem.flavorText = LocHelper.GetLocalizedItem("item_heavy_handmade_pistol_flavor");
		gameItem.EnableManufacturer("spacer");
		gameItem.SetGameItemType("WEAPON");
		gameItem.SetGameItemType("FIREARM");
		gameItem.SetGameItemType("LOWTECH");
		AudioHelper.InitGun(gameItem);
		GunHelper.InitGun(gameItem, 30, 30, 34, 30, 40, 40, 10, 80);
		GunModHelper.EnableStockSlot(item2);
		GunModHelper.EnableRailSlot(item3);
		GunModHelper.EnableBarrelSlot(item6);
		GunModHelper.EnableMagazineSlot(item4, "pistol_reload");
		GunModHelper.EnableUnderbarrelSlot(item5);
		GunModHelper.EnableSpecialSlot(item7);
		GunModHelper.EnableSpecialSlot(item8);
		GunModHelper.EnableSpecialSlot(item9);
		gameItem.SetValue(160L);
		ContrabandHelper.InitContrabandItem(gameItem, 2);
		GunHelper.SetEquipmentCondition(gameItem, ItemFeatureList.EquipmentCondition.Good);
		return gameItem;
	}

	private GameItem CreateGlockReceiver()
	{
		(PixelWindow, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory) tuple = GunModHelper.CreateGunModWindow();
		PixelWindow item = tuple.Item1;
		GameSlotInventory item2 = tuple.Item2;
		GameSlotInventory item3 = tuple.Item3;
		GameSlotInventory item4 = tuple.Item4;
		GameSlotInventory item5 = tuple.Item5;
		GameSlotInventory item6 = tuple.Item6;
		GameSlotInventory item7 = tuple.Item7;
		GameSlotInventory item8 = tuple.Rest.Item1;
		GameSlotInventory item9 = tuple.Rest.Item2;
		GameItem gameItem = Empty().SetContentWindow(item).SetSpriteAndShape("Items/items_weapons_ranged_energy", "glock_receiver");
		gameItem.name = LocHelper.GetLocalizedItem("item_glock_receiver_name");
		gameItem.EnableManufacturer("meridian");
		gameItem.shortDescription = LocHelper.GetLocalizedItem("item_glock_receiver_desc");
		gameItem.unitValue = 200L;
		ContrabandHelper.InitContrabandItem(gameItem, 2);
		AudioHelper.InitGun(gameItem);
		GunHelper.InitGun(gameItem, 30, 40, 42, 35, 50, 45, 10, 65);
		GunModHelper.EnableStockSlot(item2);
		GunModHelper.EnableRailSlot(item3);
		GunModHelper.EnableBarrelSlot(item6);
		GunModHelper.EnableMagazineSlot(item4, "pistol_reload");
		GunModHelper.EnableUnderbarrelSlot(item5);
		GunModHelper.EnableSpecialSlot(item7);
		GunModHelper.EnableSpecialSlot(item8);
		GunModHelper.EnableSpecialSlot(item9);
		gameItem.SetGameItemType("WEAPON");
		gameItem.SetGameItemType("FIREARM");
		gameItem.SetGameItemType("MIDLINE");
		GunHelper.SetEquipmentCondition(gameItem, ItemFeatureList.EquipmentCondition.Good);
		return gameItem;
	}

	private GameItem CreateSMG()
	{
		(PixelWindow, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory) tuple = GunModHelper.CreateGunModWindow();
		PixelWindow item = tuple.Item1;
		GameSlotInventory item2 = tuple.Item2;
		GameSlotInventory item3 = tuple.Item3;
		GameSlotInventory item4 = tuple.Item4;
		GameSlotInventory item5 = tuple.Item5;
		GameSlotInventory item6 = tuple.Item6;
		GameSlotInventory item7 = tuple.Item7;
		GameSlotInventory item8 = tuple.Rest.Item1;
		GameSlotInventory item9 = tuple.Rest.Item2;
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_weapons_ranged_antique", "heavy_smg").SetContentWindow(item);
		gameItem.name = LocHelper.GetLocalizedItem("item_smg_name");
		gameItem.EnableManufacturer("meridian");
		gameItem.shortDescription = LocHelper.GetLocalizedItem("item_smg_desc");
		gameItem.unitValue = 280L;
		ContrabandHelper.InitContrabandItem(gameItem, 3);
		AudioHelper.InitHeavyGun(gameItem);
		gameItem.SetGameItemType("WEAPON");
		gameItem.SetGameItemType("FIREARM");
		gameItem.SetGameItemType("MIDLINE");
		GunHelper.InitGun(gameItem, 65, 55, 65, 25, 60, 50, 10, 40);
		GunModHelper.EnableStockSlot(item2);
		GunModHelper.EnableRailSlot(item3);
		GunModHelper.EnableBarrelSlot(item6);
		GunModHelper.EnableMagazineSlot(item4, "smg_reload");
		GunModHelper.EnableUnderbarrelSlot(item5);
		GunModHelper.EnableSpecialSlot(item7);
		GunModHelper.EnableSpecialSlot(item8);
		GunModHelper.EnableSpecialSlot(item9);
		GunHelper.SetEquipmentCondition(gameItem, ItemFeatureList.EquipmentCondition.Good);
		return gameItem;
	}

	private GameItem CreateShotgun()
	{
		(PixelWindow, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory) tuple = GunModHelper.CreateGunModWindow();
		PixelWindow item = tuple.Item1;
		GameSlotInventory item2 = tuple.Item2;
		GameSlotInventory item3 = tuple.Item3;
		GameSlotInventory item4 = tuple.Item4;
		GameSlotInventory item5 = tuple.Item5;
		GameSlotInventory item6 = tuple.Item6;
		GameSlotInventory item7 = tuple.Item7;
		GameSlotInventory item8 = tuple.Rest.Item1;
		GameSlotInventory item9 = tuple.Rest.Item2;
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_weapons_ranged_antique", "shotgun").SetContentWindow(item);
		gameItem.name = LocHelper.GetLocalizedItem("item_shotgun_name");
		gameItem.shortDescription = LocHelper.GetLocalizedItem("item_shotgun_desc");
		gameItem.EnableManufacturer("meridian");
		gameItem.SetGameItemType("WEAPON");
		gameItem.SetGameItemType("FIREARM");
		gameItem.SetGameItemType("MIDLINE");
		gameItem.SetValue(310L);
		ContrabandHelper.InitContrabandItem(gameItem, 3);
		AudioHelper.InitHeavyGun(gameItem);
		GunHelper.InitGun(gameItem, 85, 75, 75, 30, 45, 50, 12, 35);
		GunModHelper.EnableStockSlot(item2);
		GunModHelper.EnableRailSlot(item3);
		GunModHelper.EnableBarrelSlot(item6);
		GunModHelper.EnableMagazineSlot(item4);
		GunModHelper.EnableUnderbarrelSlot(item5);
		GunModHelper.EnableSpecialSlot(item7);
		GunModHelper.EnableSpecialSlot(item8);
		GunModHelper.EnableSpecialSlot(item9);
		AudioHelper.InitUMP(gameItem);
		GunHelper.SetEquipmentCondition(gameItem, ItemFeatureList.EquipmentCondition.Good);
		return gameItem;
	}

	private GameItem CreateDoubleBarrelShotgun()
	{
		(PixelWindow, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory) tuple = GunModHelper.CreateGunModWindow();
		PixelWindow item = tuple.Item1;
		GameSlotInventory item2 = tuple.Item2;
		GameSlotInventory item3 = tuple.Item3;
		GameSlotInventory item4 = tuple.Item4;
		GameSlotInventory item5 = tuple.Item5;
		GameSlotInventory item6 = tuple.Item6;
		GameSlotInventory item7 = tuple.Item7;
		GameSlotInventory item8 = tuple.Rest.Item1;
		GameSlotInventory item9 = tuple.Rest.Item2;
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_weapons_ranged_antique", "double_barrel").SetContentWindow(item);
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_double_barrel_shotgun_name", "Double Barrel Shotgun");
		gameItem.flavorText = LocHelper.GetLocalizedOrDefault("Item", "item_double_barrel_shotgun_flavor", "A trusty double barrel. Its simplicity makes it timeless. A favorite of every shopkeeper in the Lower Levels.");
		gameItem.EnableManufacturer("spacer");
		gameItem.SetGameItemType("WEAPON");
		gameItem.SetGameItemType("FIREARM");
		gameItem.SetGameItemType("LOWTECH");
		gameItem.SetValue(100L);
		ContrabandHelper.InitContrabandItem(gameItem, 2);
		AudioHelper.InitHeavyGun(gameItem);
		GunHelper.InitGun(gameItem, 28, 35, 60, 0, 0, 20, 12, 85);
		GunModHelper.EnableStockSlot(item2);
		GunModHelper.EnableRailSlot(item3);
		GunModHelper.EnableBarrelSlot(item6);
		GunModHelper.EnableMagazineSlot(item4);
		GunModHelper.EnableUnderbarrelSlot(item5);
		GunModHelper.EnableSpecialSlot(item7);
		GunModHelper.EnableSpecialSlot(item8);
		GunModHelper.EnableSpecialSlot(item9);
		AudioHelper.InitUMP(gameItem);
		GunHelper.SetEquipmentCondition(gameItem, ItemFeatureList.EquipmentCondition.Good);
		return gameItem;
	}

	private GameItem CreateDeckerSmg()
	{
		(PixelWindow, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory) tuple = GunModHelper.CreateGunModWindow();
		PixelWindow item = tuple.Item1;
		GameSlotInventory item2 = tuple.Item2;
		GameSlotInventory item3 = tuple.Item3;
		GameSlotInventory item4 = tuple.Item4;
		GameSlotInventory item5 = tuple.Item5;
		GameSlotInventory item6 = tuple.Item6;
		GameSlotInventory item7 = tuple.Item7;
		GameSlotInventory item8 = tuple.Rest.Item1;
		GameSlotInventory item9 = tuple.Rest.Item2;
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_weapons_ranged_antique", "handmade_heavy_smg").SetContentWindow(item);
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_decker_smg_name", "Decker Heavy SMG");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_decker_smg_desc", "A respectable SMG chambered in 10mm. It is very similar to the Peacemaker Heavy SMG, with slightly lower performance, but it is a cheaper, lighter and more compact choice.");
		gameItem.EnableManufacturer("spacer");
		gameItem.unitValue = 200L;
		ContrabandHelper.InitContrabandItem(gameItem, 3);
		AudioHelper.InitHeavyGun(gameItem);
		gameItem.SetGameItemType("WEAPON");
		gameItem.SetGameItemType("FIREARM");
		gameItem.SetGameItemType("LOWTECH");
		GunHelper.InitGun(gameItem, 60, 40, 40, 18, 50, 45, 10, 70);
		GunModHelper.EnableStockSlot(item2);
		GunModHelper.EnableRailSlot(item3);
		GunModHelper.EnableBarrelSlot(item6);
		GunModHelper.EnableMagazineSlot(item4, "smg_reload");
		GunModHelper.EnableUnderbarrelSlot(item5);
		GunModHelper.EnableSpecialSlot(item7);
		GunModHelper.EnableSpecialSlot(item8);
		GunModHelper.EnableSpecialSlot(item9);
		GunHelper.SetEquipmentCondition(gameItem, ItemFeatureList.EquipmentCondition.Good);
		return gameItem;
	}

	private GameItem CreateStingerSmg()
	{
		(PixelWindow, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory, GameSlotInventory) tuple = GunModHelper.CreateGunModWindow();
		PixelWindow item = tuple.Item1;
		GameSlotInventory item2 = tuple.Item2;
		GameSlotInventory item3 = tuple.Item3;
		GameSlotInventory item4 = tuple.Item4;
		GameSlotInventory item5 = tuple.Item5;
		GameSlotInventory item6 = tuple.Item6;
		GameSlotInventory item7 = tuple.Item7;
		GameSlotInventory item8 = tuple.Rest.Item1;
		GameSlotInventory item9 = tuple.Rest.Item2;
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_weapons_ranged_antique", "handmade_light_smg").SetContentWindow(item);
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_stinger_smg_name", "Stinger SMG");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_stinger_smg_desc", "A budget SMG chambered in .22 SR with a very high rate of fire. It is a weapon of choice for spray and pray, but it has limited penetration against armored opponents. Its reliability issues make potential buyers think twice before choosing it.");
		gameItem.EnableManufacturer("spacer");
		gameItem.unitValue = 170L;
		ContrabandHelper.InitContrabandItem(gameItem, 2);
		AudioHelper.InitGun(gameItem);
		gameItem.SetGameItemType("WEAPON");
		gameItem.SetGameItemType("FIREARM");
		gameItem.SetGameItemType("LOWTECH");
		GunHelper.InitGun(gameItem, 30, 32, 36, 55, 48, 35, 22, 75);
		GunModHelper.EnableStockSlot(item2);
		GunModHelper.EnableRailSlot(item3);
		GunModHelper.EnableBarrelSlot(item6);
		GunModHelper.EnableMagazineSlot(item4, "smg_reload");
		GunModHelper.EnableUnderbarrelSlot(item5);
		GunModHelper.EnableSpecialSlot(item7);
		GunModHelper.EnableSpecialSlot(item8);
		GunModHelper.EnableSpecialSlot(item9);
		GunHelper.SetEquipmentCondition(gameItem, ItemFeatureList.EquipmentCondition.Good);
		return gameItem;
	}

	private GameItem CreateStunGun()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_weapons_ranged_energy", "stun_gun");
		gameItem.name = LocHelper.GetLocalizedItem("item_stun_gun_name");
		gameItem.flavorText = LocHelper.GetLocalizedItem("item_stun_gun_flavor");
		gameItem.EnableManufacturer("republic_navy");
		AudioHelper.InitGun(gameItem);
		gameItem.SetGameItemType("WEAPON");
		gameItem.SetGameItemType("MIDLINE");
		gameItem.SetValue(250L);
		return gameItem;
	}

	private GameItem CreateRevolver()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_weapons_ranged_energy", "revolver");
		gameItem.name = LocHelper.GetLocalizedItem("item_revolver_name");
		gameItem.shortDescription = LocHelper.GetLocalizedItem("item_revolver_desc");
		gameItem.flavorText = LocHelper.GetLocalizedItem("item_revolver_flavor");
		gameItem.EnableManufacturer("frontier");
		gameItem.SetGameItemType("WEAPON");
		gameItem.SetGameItemType("FIREARM");
		gameItem.SetGameItemType("MIDLINE");
		AudioHelper.InitGun(gameItem);
		gameItem.SetValue(240L);
		ContrabandHelper.InitContrabandItem(gameItem, 2);
		GunHelper.InitGun(gameItem, 36, 50, 50, 38, 55, 52, 45, 60, moddable: false);
		GunHelper.SetEquipmentCondition(gameItem, ItemFeatureList.EquipmentCondition.Good);
		return gameItem;
	}

	private GameItem SmallPistolRound()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_sec", "light_pistol_ammo");
		gameItem.name = LocHelper.GetLocalizedItem("item_small_pistol_ammo_name");
		gameItem.flavorText = LocHelper.GetLocalizedItem("item_small_pistol_ammo_flavor");
		gameItem.EnableManufacturer("spacer");
		gameItem.SetValue(20L);
		ContrabandHelper.InitContrabandItem(gameItem, 1);
		gameItem.SetGameItemType("AMMUNITION");
		gameItem.ModifyTag("GUN_CALIBER_TAG", delegate(TagState state)
		{
			state.Enable().SetInt(22);
		});
		gameItem.ModifyTag("AMMO_TYPE_TAG", delegate(TagState state)
		{
			state.Enable().SetString("NORMAL_AMMO");
		});
		return gameItem;
	}

	private GameItem SmallPistolRoundPenetration()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_sec", "light_pistol_ammo_p");
		gameItem.name = LocHelper.GetLocalizedItem("item_small_pistol_ammo_p_name");
		gameItem.flavorText = LocHelper.GetLocalizedItem("item_small_pistol_ammo_p_flavor");
		gameItem.EnableManufacturer("spacer");
		gameItem.SetValue(26L);
		ContrabandHelper.InitContrabandItem(gameItem, 2);
		gameItem.SetGameItemType("AMMUNITION");
		gameItem.ModifyTag("GUN_CALIBER_TAG", delegate(TagState state)
		{
			state.Enable().SetInt(22);
		});
		gameItem.ModifyTag("AMMO_TYPE_TAG", delegate(TagState state)
		{
			state.Enable().SetString("ARMOR_PIERCING_AMMO");
		});
		return gameItem;
	}

	private GameItem SmallPistolRoundNonLethal()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_sec", "light_pistol_ammo_nl");
		gameItem.name = LocHelper.GetLocalizedItem("item_small_pistol_ammo_nl_name");
		gameItem.flavorText = LocHelper.GetLocalizedItem("item_small_pistol_ammo_nl_flavor");
		gameItem.EnableManufacturer("spacer");
		gameItem.SetValue(14L);
		gameItem.SetGameItemType("AMMUNITION");
		gameItem.ModifyTag("GUN_CALIBER_TAG", delegate(TagState state)
		{
			state.Enable().SetInt(22);
		});
		gameItem.ModifyTag("AMMO_TYPE_TAG", delegate(TagState state)
		{
			state.Enable().SetString("NON_LETHAL_AMMO");
		});
		return gameItem;
	}

	private GameItem HeavyPistolRound()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_sec", "heavy_pistol_ammo");
		gameItem.name = LocHelper.GetLocalizedItem("item_heavy_pistol_ammo_name");
		gameItem.flavorText = LocHelper.GetLocalizedItem("item_heavy_pistol_ammo_flavor");
		gameItem.EnableManufacturer("spacer");
		gameItem.SetValue(30L);
		ContrabandHelper.InitContrabandItem(gameItem, 1);
		gameItem.SetGameItemType("AMMUNITION");
		gameItem.ModifyTag("GUN_CALIBER_TAG", delegate(TagState state)
		{
			state.Enable().SetInt(10);
		});
		gameItem.ModifyTag("AMMO_TYPE_TAG", delegate(TagState state)
		{
			state.Enable().SetString("NORMAL_AMMO");
		});
		return gameItem;
	}

	private GameItem HeavyPistolRoundPenetration()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_sec", "heavy_pistol_ammo_p");
		gameItem.name = LocHelper.GetLocalizedItem("item_heavy_pistol_ammo_p_name");
		gameItem.flavorText = LocHelper.GetLocalizedItem("item_heavy_pistol_ammo_p_flavor");
		gameItem.EnableManufacturer("spacer");
		gameItem.SetValue(36L);
		ContrabandHelper.InitContrabandItem(gameItem, 2);
		gameItem.SetGameItemType("AMMUNITION");
		gameItem.ModifyTag("GUN_CALIBER_TAG", delegate(TagState state)
		{
			state.Enable().SetInt(10);
		});
		gameItem.ModifyTag("AMMO_TYPE_TAG", delegate(TagState state)
		{
			state.Enable().SetString("ARMOR_PIERCING_AMMO");
		});
		return gameItem;
	}

	private GameItem HeavyPistolRoundNonLethal()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_sec", "heavy_pistol_ammo_nl");
		gameItem.name = LocHelper.GetLocalizedItem("item_heavy_pistol_ammo_nl_name");
		gameItem.flavorText = LocHelper.GetLocalizedItem("item_heavy_pistol_ammo_nl_flavor");
		gameItem.EnableManufacturer("spacer");
		gameItem.SetValue(24L);
		gameItem.SetGameItemType("AMMUNITION");
		gameItem.ModifyTag("GUN_CALIBER_TAG", delegate(TagState state)
		{
			state.Enable().SetInt(10);
		});
		gameItem.ModifyTag("AMMO_TYPE_TAG", delegate(TagState state)
		{
			state.Enable().SetString("NON_LETHAL_AMMO");
		});
		return gameItem;
	}

	private GameItem CreateAmmunition(string sprite, int value, int caliber, string ammoType, int contrabandLevel)
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_sec", sprite);
		gameItem.EnableManufacturer("spacer");
		gameItem.SetValue(value);
		if (contrabandLevel > 0)
		{
			ContrabandHelper.InitContrabandItem(gameItem, contrabandLevel);
		}
		gameItem.SetGameItemType("AMMUNITION");
		gameItem.ModifyTag("GUN_CALIBER_TAG", delegate(TagState state)
		{
			state.Enable().SetInt(caliber);
		});
		gameItem.ModifyTag("AMMO_TYPE_TAG", delegate(TagState state)
		{
			state.Enable().SetString(ammoType);
		});
		return gameItem;
	}

	private GameItem ShotgunShell()
	{
		GameItem gameItem = CreateAmmunition("shotgun_ammo", 40, 12, "NORMAL_AMMO", 1);
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_shotgun_ammo_name", "12 Gauge Ammunition");
		gameItem.flavorText = LocHelper.GetLocalizedOrDefault("Item", "item_shotgun_ammo_flavor", "A handful of 12 gauge shells. Loaded with buckshot, it is devastating at close range.");
		return gameItem;
	}

	private GameItem ShotgunShellPenetration()
	{
		GameItem gameItem = CreateAmmunition("shotgun_ammo_p", 46, 12, "ARMOR_PIERCING_AMMO", 2);
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_shotgun_ammo_p_name", "12 Gauge Ammunition (AP)");
		gameItem.flavorText = LocHelper.GetLocalizedOrDefault("Item", "item_shotgun_ammo_p_flavor", "A handful of 12 gauge Armor-Piercing shells. Each one fires a cluster of steel flechettes, capable of piercing body armor.");
		return gameItem;
	}

	private GameItem ShotgunShellNonLethal()
	{
		GameItem gameItem = CreateAmmunition("shotgun_ammo_nl", 34, 12, "NON_LETHAL_AMMO", 0);
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_shotgun_ammo_nl_name", "12 Gauge Ammunition (Non-Lethal)");
		gameItem.flavorText = LocHelper.GetLocalizedOrDefault("Item", "item_shotgun_ammo_nl_flavor", "A handful of 12 gauge Non-Lethal shells. Loaded with rubber shot, it is designed to incapacitate.");
		return gameItem;
	}

	private GameItem LauncherGrenade()
	{
		GameItem gameItem = CreateAmmunition("grenade_ammo", 80, 25, "NORMAL_AMMO", 2);
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_grenade_ammo_name", "25mm Grenade");
		gameItem.flavorText = LocHelper.GetLocalizedOrDefault("Item", "item_grenade_ammo_flavor", "A 25mm high-explosive grenade for a launcher. It clears a room, and most of what was in it.");
		return gameItem;
	}

	private GameItem LauncherGrenadePenetration()
	{
		GameItem gameItem = CreateAmmunition("grenade_ammo_p", 100, 25, "ARMOR_PIERCING_AMMO", 3);
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_grenade_ammo_p_name", "25mm Grenade (AP)");
		gameItem.flavorText = LocHelper.GetLocalizedOrDefault("Item", "item_grenade_ammo_p_flavor", "A 25mm Armor-Piercing grenade for a launcher. Its shaped charge is capable of piercing heavy armor.");
		return gameItem;
	}

	private GameItem LauncherGrenadeNonLethal()
	{
		GameItem gameItem = CreateAmmunition("grenade_ammo_nl", 60, 25, "NON_LETHAL_AMMO", 1);
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_grenade_ammo_nl_name", "25mm Grenade (Less-Than-Lethal)");
		gameItem.flavorText = LocHelper.GetLocalizedOrDefault("Item", "item_grenade_ammo_nl_flavor", "This was classed as non-lethal until Officer Jenkins shot a protester in the head with it. Damn it, Jenkins!");
		return gameItem;
	}

	private GameItem LauncherGrenadeAirburst()
	{
		GameItem gameItem = CreateAmmunition("grenade_ammo_s", 120, 25, "AIRBURST_AMMO", 3);
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_grenade_ammo_s_name", "25mm Grenade (High Explosive Airburst)");
		gameItem.flavorText = LocHelper.GetLocalizedOrDefault("Item", "item_grenade_ammo_s_flavor", "A 25mm programmable anti-personnel airburst grenade. Its sensor suite tracks the target and detonates at the optimal point of flight, bursting above anyone hunkered down behind hard cover.");
		return gameItem;
	}

	private GameItem Tazer()
	{
		GameItem gameItem = Empty().SetSpriteAndShape("Items/items_sec", "tazer");
		gameItem.name = LocHelper.GetLocalizedItem("item_tazer_name");
		gameItem.flavorText = LocHelper.GetLocalizedItem("item_tazer_flavor");
		gameItem.SetGameItemType("WEAPON");
		gameItem.SetGameItemType("MELEE_WEAPON");
		gameItem.SetValue(100L);
		gameItem.EnableManufacturer("blueshield");
		return gameItem;
	}
}
