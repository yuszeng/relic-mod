using System;
using System.Collections.Generic;
using UnityEngine;

public class StoreClientListGun
{
	public class DeliveryFollowUp
	{
		public int tier;

		public bool wantsAmmo;

		public bool wantsMelee;

		public bool wantsMunition;

		public int caliber;

		public List<int> modCalibers = new List<int>();

		public int budget;
	}

	[ES3NonSerializable]
	private static readonly LocalizedLines CustomGunOrderMessages = LocalizedLines.Dialogue("dialog_gun_order_1", "dialog_gun_order_2", "dialog_gun_order_3", "dialog_gun_order_4", "dialog_gun_order_5");

	private static readonly LocalizedLines SellGunDialogMessages = LocalizedLines.Dialogue("dialog_gun_sell_1", "dialog_gun_sell_2", "dialog_gun_sell_3", "dialog_gun_sell_4", "dialog_gun_sell_5", "dialog_gun_sell_6");

	private static readonly string[] ORDER_FACTIONS = new string[3] { "FACTION_BLACK_MARKET", "FACTION_REVOLUTION", "FACTION_SECURITY" };

	public const int FOLLOW_UP_AMMO_BASE_CHANCE = 50;

	public const int FOLLOW_UP_MELEE_BASE_CHANCE = 40;

	public const int FOLLOW_UP_MUNITION_BASE_CHANCE = 30;

	public const int FOLLOW_UP_CHANCE_PER_BONUS = 5;

	private static readonly int[] MUNITION_BUDGET = new int[4] { 0, 0, 150, 350 };

	public const int AMMO_BUDGET_PERCENT_OF_GUN_VALUE = 33;

	private static readonly int[] MELEE_BUDGET = new int[4] { 0, 60, 120, 250 };

	public const int GUN_SELLER_SECOND_GUN_CHANCE = 50;

	public const int GUN_SELLER_THIRD_GUN_CHANCE = 25;

	public const int GUN_SELLER_PRIMER_CHANCE = 15;

	public const int GUN_SELLER_GUN_POWDER_CHANCE = 15;

	public const int GUN_SELLER_GUN_POWDER_ROLLS = 2;

	public const int GUN_SELLER_USED_CASING_CHANCE = 20;

	public const int MERC_SELLER_REVOLVER_CHANCE = 25;

	public const int MERC_SELLER_STINGER_CHANCE = 25;

	public const int UL_SELLER_DECKER_CHANCE = 35;

	public const int DOUBLE_BARREL_MOD_CHANCE = 30;

	public const int DOUBLE_BARREL_GUN_CHANCE = 25;

	public static string GetRandomCustomGunOrderMessage()
	{
		int randomIntExculsive = RNG.GetRandomIntExculsive(0, CustomGunOrderMessages.Length);
		return CustomGunOrderMessages[randomIntExculsive];
	}

	public static string GetRandomSellGunDialogMessage()
	{
		int randomIntExculsive = RNG.GetRandomIntExculsive(0, SellGunDialogMessages.Length);
		return SellGunDialogMessages[randomIntExculsive];
	}

	public static StoreClient CreateLLGunBuyer()
	{
		GunOrderData randomBasicOrder = GetRandomBasicOrder();
		string text = RollOrderFaction();
		if (text != null)
		{
			return CreateFactionGunBuyer("ll_gun_buyer", randomBasicOrder, text);
		}
		return CreateLLGunBuyer(RollItemReward(randomBasicOrder, 1));
	}

	private static void BuildOrderGreeting(StoreClient storeClient)
	{
		GunOrderData gunOrderData = storeClient.gunOrderData;
		Dialogue dialogue = storeClient.mainDialogue.SetText(storeClient.displayName, GetRandomCustomGunOrderMessage()).NextDialogue().SetText(storeClient.displayName, gunOrderData.dialogText);
		if (gunOrderData.isItemReward)
		{
			dialogue = dialogue.NextDialogue().SetText(storeClient.displayName, LocHelper.GetLocalizedOrDefault("Dialogue", "dialog_gun_order_item_reward_offer", "How about I pay for the gun with goods?"));
		}
		dialogue.SetEndAction(delegate
		{
			OnOrderGreetingEnd(storeClient);
		});
	}

	public static GunOrderData RollItemReward(GunOrderData order, int tier)
	{
		if (!RNG.Roll(15))
		{
			return order;
		}
		return GunOrderData.AsItemReward(order.isServiceOrder ? GetRandomOrderWithoutService(tier) : order);
	}

	public static GunOrderData GetRandomOrderWithoutService(int tier)
	{
		for (int i = 0; i < 30; i++)
		{
			GunOrderData gunOrderData = ((tier <= 1) ? GetRandomBasicOrder() : ((tier == 2) ? GetRandomMidOrder() : GetRandomHighOrder()));
			if (!gunOrderData.isServiceOrder)
			{
				return gunOrderData;
			}
		}
		if (tier > 1)
		{
			if (tier != 2)
			{
				return GunOrderData.CreateHighOrderGeneral();
			}
			return GunOrderData.CreateMidOrderGeneral();
		}
		return GunOrderData.CreateBasicOrderGeneral();
	}

	public static StoreClient CreateLLGunBuyer(GunOrderData order)
	{
		StoreClient storeClient = new StoreClient();
		storeClient.identifier = "ll_gun_buyer";
		storeClient.displayName = LocHelper.GetLocalizedClientName("name_lower_level_citizen");
		StoreClientFactionSetup.InitLowerLevelCitizen(storeClient);
		storeClient.spriteName = SpriteDict.GetRandomScavSpriteName();
		storeClient.clientIntent = StoreClient.ClientIntent.GUNSMITH;
		storeClient.gunOrderData = order;
		storeClient.isBargainAvailable = false;
		BuildOrderGreeting(storeClient);
		storeClient.tryInterceptDismiss = () => TryStayForMeleeWeapon(storeClient);
		storeClient.AddBasicDialog();
		storeClient.CompleteClientCreation();
		return storeClient;
	}

	public static StoreClient CreateMercGunBuyer()
	{
		GunOrderData randomMidOrder = GetRandomMidOrder();
		string text = RollOrderFaction();
		if (text != null)
		{
			return CreateFactionGunBuyer("merc_gun_buyer", randomMidOrder, text);
		}
		return CreateMercGunBuyer(RollItemReward(randomMidOrder, 2));
	}

	public static StoreClient CreateMercGunBuyer(GunOrderData order)
	{
		StoreClient storeClient = new StoreClient();
		storeClient.identifier = "merc_gun_buyer";
		storeClient.displayName = LocHelper.GetLocalizedClientName("name_mercenary");
		StoreClientFactionSetup.InitLowerLevelCitizen(storeClient);
		storeClient.spriteName = SpriteDict.GetRandomMercSpriteName();
		storeClient.clientIntent = StoreClient.ClientIntent.GUNSMITH;
		storeClient.gunOrderData = order;
		storeClient.isBargainAvailable = false;
		BuildOrderGreeting(storeClient);
		storeClient.tryInterceptDismiss = () => TryStayForMeleeWeapon(storeClient);
		storeClient.AddBasicDialog();
		storeClient.CompleteClientCreation();
		return storeClient;
	}

	public static StoreClient CreateULBuyer()
	{
		GunOrderData randomHighOrder = GetRandomHighOrder();
		string text = RollOrderFaction();
		if (text != null)
		{
			return CreateFactionGunBuyer("ul_gun_buyer", randomHighOrder, text);
		}
		return CreateULBuyer(RollItemReward(randomHighOrder, 3));
	}

	public static StoreClient CreateULBuyer(GunOrderData order)
	{
		StoreClient storeClient = new StoreClient();
		storeClient.identifier = "ul_gun_buyer";
		storeClient.displayName = LocHelper.GetLocalizedClientName("name_upper_level_citizen");
		StoreClientFactionSetup.InitUpperLevelCitizen(storeClient);
		storeClient.spriteName = SpriteDict.GetRandomUpperSpriteName();
		storeClient.clientIntent = StoreClient.ClientIntent.GUNSMITH;
		storeClient.gunOrderData = order;
		storeClient.isBargainAvailable = false;
		BuildOrderGreeting(storeClient);
		storeClient.tryInterceptDismiss = () => TryStayForMeleeWeapon(storeClient);
		storeClient.AddBasicDialog();
		storeClient.CompleteClientCreation();
		return storeClient;
	}

	public static StoreClient CreateStoryGunBuyer()
	{
		StoreClient storeClient = CreateULBuyer(GetRandomHighOrder());
		storeClient.displayName = LocHelper.GetLocalizedClientName("name_revolutionary_fighter");
		StoreClientFactionSetup.InitRev(storeClient);
		storeClient.spriteName = "trailer_rev1";
		return storeClient;
	}

	public static string RollOrderFaction()
	{
		if (!RNG.Roll(15))
		{
			return null;
		}
		List<string> list = new List<string>();
		string[] oRDER_FACTIONS = ORDER_FACTIONS;
		foreach (string text in oRDER_FACTIONS)
		{
			if (StoreReputation.IsFactionValid(text))
			{
				list.Add(text);
			}
		}
		if (list.Count == 0)
		{
			return null;
		}
		return list[RNG.GetRandomIntExculsive(0, list.Count)];
	}

	public static StoreClient CreateFactionGunBuyer(string identifier, GunOrderData order, string factionId)
	{
		StoreClient storeClient = new StoreClient();
		storeClient.identifier = identifier;
		SetupOrderFaction(storeClient, factionId);
		storeClient.clientIntent = StoreClient.ClientIntent.GUNSMITH;
		if (order.isItemReward)
		{
			UnityEngine.Debug.LogWarning("[GunOrder] A faction order cannot be paid in goods: '" + identifier + "' pays credits.");
			order.isItemReward = false;
		}
		order.factionId = factionId;
		storeClient.gunOrderData = order;
		storeClient.isBargainAvailable = false;
		string displayName = storeClient.displayName;
		string factionNameByID = StoreReputation.GetFactionNameByID(factionId);
		storeClient.mainDialogue.SetText(displayName, GetRandomCustomGunOrderMessage()).NextDialogue().SetText(displayName, order.dialogText)
			.NextDialogue()
			.SetText(displayName, LocHelper.GetLocalizedOrDefault("Dialogue", "dialog_gun_order_faction_offer_1", "If you take {0}% off the price.", 25))
			.NextDialogue()
			.SetText(displayName, LocHelper.GetLocalizedOrDefault("Dialogue", "dialog_gun_order_faction_offer_2", "I will make sure {0} hears how well you treated one of theirs.", factionNameByID))
			.SetEndAction(delegate
			{
				OnOrderGreetingEnd(storeClient);
			});
		storeClient.tryInterceptDismiss = () => TryStayForMeleeWeapon(storeClient);
		storeClient.AddBasicDialog();
		storeClient.CompleteClientCreation();
		return storeClient;
	}

	private static void SetupOrderFaction(StoreClient storeClient, string factionId)
	{
		if (factionId == "FACTION_SECURITY")
		{
			storeClient.displayName = LocHelper.GetLocalizedClientName("name_security_officer");
			storeClient.spriteName = SpriteDict.GetRandomSecSpriteName();
			storeClient.clientFaction = "FACTION_SECURITY";
			storeClient.AddTag("SECURITY");
			storeClient.bubbleColor = "sec";
		}
		else if (factionId == "FACTION_REVOLUTION")
		{
			storeClient.displayName = LocHelper.GetLocalizedClientName("name_revolutionary_fighter");
			storeClient.spriteName = SpriteDict.GetRandomRevSpriteName();
			StoreClientFactionSetup.InitRev(storeClient);
		}
		else
		{
			storeClient.displayName = LocHelper.GetLocalizedClientName("name_black_market_thug");
			storeClient.spriteName = SpriteDict.GetRandomShadySpriteName();
			StoreClientFactionSetup.InitBlackMarket(storeClient);
		}
	}

	private static void OnOrderGreetingEnd(StoreClient storeClient)
	{
		GameItem gameItem = storeClient.gunOrderData?.CreateServiceGun();
		if (gameItem != null)
		{
			StoreClient storeClient2 = storeClient;
			storeClient2.OnDismiss = (Action)Delegate.Combine(storeClient2.OnDismiss, (Action)delegate
			{
				storeClient.gunOrderData?.ReleaseServiceGun(anywhere: true);
			});
			GeneralHelper.SetItemOwned(gameItem, own: false);
			if (GraphUtils.TryAcceptAllMid(EmporiumEntry.Instance.frontInvinvElement, gameItem) <= 0)
			{
				PlayerStore.Instance.AddDirectToWeightedTable(gameItem);
			}
		}
		GunOrderItemReward.LayOutStock(storeClient);
		NegociationUIManager.Instance.OpenUI();
	}

	public static GunOrderData GetRandomBasicOrder()
	{
		if (GunOrderData.ShouldFavorServiceOrder(1))
		{
			return GunOrderData.CreateServiceOrder(1);
		}
		return RNG.GetRandomIntExculsive(0, 9) switch
		{
			8 => GunOrderData.CreateServiceOrder(1), 
			0 => GunOrderData.CreateBasicOrder(), 
			1 => GunOrderData.CreateBasicOrderSuppressed(), 
			2 => GunOrderData.CreateBasicOrderBig(), 
			3 => GunOrderData.CreateBasicOrderFirepower(), 
			4 => GunOrderData.CreateBasicOrderStylish(), 
			5 => GunOrderData.CreateBasicOrderGeneral(), 
			6 => GunOrderData.CreateBasicOrderHandling(), 
			_ => GunOrderData.CreateBestOrder(1, 22), 
		};
	}

	public static GunOrderData GetRandomMidOrder()
	{
		if (GunOrderData.ShouldFavorServiceOrder(2))
		{
			return GunOrderData.CreateServiceOrder(2);
		}
		return RNG.GetRandomIntExculsive(0, 8) switch
		{
			7 => GunOrderData.CreateServiceOrder(2), 
			0 => GunOrderData.CreateMidOrderBig(), 
			1 => GunOrderData.CreateMidOrderSuppressed(), 
			2 => GunOrderData.CreateMidOrderStylish(), 
			3 => GunOrderData.CreateMidOrderFirepower(), 
			4 => GunOrderData.CreateMidOrderGeneral(), 
			5 => GunOrderData.CreateMidOrderHandling(), 
			_ => GunOrderData.CreateBestOrder(2, 10), 
		};
	}

	public static GunOrderData GetRandomHighOrder()
	{
		if (GunOrderData.ShouldFavorServiceOrder(3))
		{
			return GunOrderData.CreateServiceOrder(3);
		}
		return RNG.GetRandomIntExculsive(0, 8) switch
		{
			7 => GunOrderData.CreateServiceOrder(3), 
			0 => GunOrderData.CreateHighOrderBig(), 
			1 => GunOrderData.CreateHighOrderFirepower(), 
			2 => GunOrderData.CreateHighOrderReliability(), 
			3 => GunOrderData.CreateHighOrderStyle(), 
			4 => GunOrderData.CreateHighOrderGeneral(), 
			5 => GunOrderData.CreateHighOrderHandling(), 
			_ => GunOrderData.CreateBestOrder(3, 10), 
		};
	}

	public static int GetMunitionBudget(int tier)
	{
		return MUNITION_BUDGET[Mathf.Clamp(tier, 1, MUNITION_BUDGET.Length - 1)];
	}

	public static int GetAmmoBudget(GameItem deliveredGun)
	{
		if (deliveredGun == null)
		{
			return 0;
		}
		return Mathf.RoundToInt((float)(deliveredGun.GetCurrentValue(useRetailMarkup: false, withChild: true, includeEvents: true, forceMarkup: false, 0L) * 33) / 100f);
	}

	public static int GetMeleeBudget(int tier)
	{
		return MELEE_BUDGET[Mathf.Clamp(tier, 1, MELEE_BUDGET.Length - 1)];
	}

	public static Dialogue CreateDeliveryFollowUp(StoreClient storeClient, GameItem gun)
	{
		DeliveryFollowUp deliveryFollowUp = RollDeliveryFollowUp(storeClient, gun);
		if (deliveryFollowUp == null)
		{
			return null;
		}
		return ApplyDeliveryFollowUp(storeClient, deliveryFollowUp);
	}

	public static DeliveryFollowUp RollDeliveryFollowUp(StoreClient storeClient, GameItem gun)
	{
		if (storeClient == null || gun == null)
		{
			return null;
		}
		int num = ((storeClient.gunOrderData == null) ? 1 : storeClient.gunOrderData.tier);
		int num2 = ((storeClient.gunOrderData != null) ? storeClient.gunOrderData.CountBonusMet(gun) : 0) * 5;
		bool flag = RNG.Roll(50 + num2);
		bool flag2 = RNG.Roll(40 + num2);
		bool flag3 = num >= 2 && RNG.Roll(30 + num2);
		int num3 = (gun.IsTag("GUN_CALIBER_TAG") ? gun.GetTagReadonly("GUN_CALIBER_TAG").GetInt() : 0);
		if (num3 == 0)
		{
			flag = false;
		}
		List<int> modCalibers = (flag ? GunHelper.GetModCalibers(gun) : new List<int>());
		if (!flag && !flag2 && !flag3)
		{
			return null;
		}
		return new DeliveryFollowUp
		{
			tier = num,
			wantsAmmo = flag,
			wantsMelee = flag2,
			wantsMunition = flag3,
			caliber = num3,
			modCalibers = modCalibers,
			budget = (flag ? GetAmmoBudget(gun) : 0) + (flag2 ? GetMeleeBudget(num) : 0) + (flag3 ? GetMunitionBudget(num) : 0)
		};
	}

	public static Dialogue ApplyDeliveryFollowUp(StoreClient storeClient, DeliveryFollowUp followUp)
	{
		if (storeClient == null || followUp == null)
		{
			return null;
		}
		int tier = followUp.tier;
		bool wantsAmmo = followUp.wantsAmmo;
		bool wantsMelee = followUp.wantsMelee;
		bool wantsMunition = followUp.wantsMunition;
		int caliber = followUp.caliber;
		List<int> modCalibers = followUp.modCalibers ?? new List<int>();
		ConvertToBuyer(storeClient, tier, followUp.budget, wantsAmmo ? caliber : 0, wantsMelee, wantsMunition);
		if (modCalibers.Count > 0)
		{
			storeClient.willAcceptItem = (GameItem item) => GunHelper.IsAmmunitionOfCaliber(item, caliber) || modCalibers.Exists((int modCaliber) => GunHelper.IsAmmunitionOfCaliber(item, modCaliber));
			NegociationUIManager.Instance.RefreshUI();
		}
		List<string> list = new List<string>();
		list.Add(LocHelper.GetLocalizedDialogue("dialog_water_scavenger_right_item"));
		if (wantsAmmo)
		{
			list.Add(LocHelper.GetLocalizedOrDefault("Dialogue", "dialog_gun_order_followup_want_ammo", "Got {0} ammo for it?", GunHelper.GetCaliberName(caliber)));
			foreach (int item in modCalibers)
			{
				list.Add(LocHelper.GetLocalizedOrDefault("Dialogue", "dialog_gun_order_followup_want_launcher_ammo", "I need {0} ammo for the launcher too.", GunHelper.GetCaliberName(item)));
			}
		}
		if (wantsMelee)
		{
			list.Add(LocHelper.GetLocalizedOrDefault("Dialogue", "dialog_gun_order_followup_want_melee", "I also want a backup for close quarters."));
		}
		if (wantsMunition)
		{
			list.Add(LocHelper.GetLocalizedOrDefault("Dialogue", "dialog_gun_order_followup_want_munition", "Got any {0} or explosive?", TypeHelper.GetTypeDisplayName("MUNITION")));
		}
		list.Add(LocHelper.GetLocalizedOrDefault("Dialogue", "dialog_gun_order_followup_budget", "I can spend {0} more.", storeClient.GetBudget()));
		string text = string.Join(" ", list);
		Dialogue dialogue = new Dialogue().SetText(storeClient.displayName, StoreClientDialogList.GetRandomDialogAcceptedString());
		dialogue.priority = 4;
		dialogue.NextDialogue().SetText(storeClient.displayName, text);
		return dialogue;
	}

	public static bool TryStayForMeleeWeapon(StoreClient storeClient)
	{
		if (storeClient == null || storeClient.clientIntent != StoreClient.ClientIntent.GUNSMITH || storeClient.isBusinessComplete)
		{
			return false;
		}
		int tier = ((storeClient.gunOrderData == null) ? 1 : storeClient.gunOrderData.tier);
		storeClient.gunOrderData?.ReleaseServiceGun();
		if (storeClient.gunOrderData != null && storeClient.gunOrderData.isItemReward)
		{
			GunOrderItemReward.RemoveStock();
		}
		ConvertToBuyer(storeClient, tier, GetMeleeBudget(tier), 0, wantsMelee: true, wantsMunition: false);
		Dialogue dialogue = new Dialogue().SetText(storeClient.displayName, LocHelper.GetLocalizedOrDefault("Dialogue", "dialog_gun_order_stay_melee", "Hold on. Got a melee weapon? I can spend {0}.", storeClient.GetBudget()));
		dialogue.priority = 4;
		DialogUIManager.Instance.StartDialogue(dialogue, forcedStart: true);
		return true;
	}

	private static void ConvertToBuyer(StoreClient storeClient, int tier, int budget, int ammoCaliber, bool wantsMelee, bool wantsMunition)
	{
		storeClient.tryInterceptDismiss = null;
		storeClient.clientIntent = StoreClient.ClientIntent.BUY;
		storeClient.isBargainAvailable = true;
		storeClient.SetBudget(budget);
		storeClient.noAcceptingContraband = false;
		storeClient.clientBuyingTagList.Clear();
		if (wantsMunition)
		{
			storeClient.clientBuyingTagList.Add("MUNITION");
		}
		if (wantsMelee)
		{
			storeClient.clientBuyingTagList.Add("MELEE_WEAPON");
			if (tier >= 2 && !storeClient.clientBlackTagList.Contains("JUNK"))
			{
				storeClient.clientBlackTagList.Add("JUNK");
			}
			if (tier >= 3)
			{
				if (!storeClient.clientBlackTagList.Contains("TOOL"))
				{
					storeClient.clientBlackTagList.Add("TOOL");
				}
				if (!storeClient.clientBlackTagList.Contains("HOUSEHOLD_GOOD"))
				{
					storeClient.clientBlackTagList.Add("HOUSEHOLD_GOOD");
				}
			}
		}
		if (ammoCaliber != 0)
		{
			storeClient.willAcceptItem = (GameItem item) => GunHelper.IsAmmunitionOfCaliber(item, ammoCaliber);
		}
		else
		{
			storeClient.willAcceptItem = null;
		}
		NegociationUIManager.Instance.RefreshUI();
	}

	public static int GetExtraGunChance(int baseChance)
	{
		return Mathf.Clamp(baseChance + StoreReputation.GetLLReputation() / 2, (baseChance + 1) / 2, 100);
	}

	private static void AddSellerReloadingSupplies(string usedCasingId)
	{
		if (RNG.Roll(20))
		{
			PlayerStore.Instance.AddDirectSellingItemToTable(usedCasingId);
		}
		if (RNG.Roll(20))
		{
			PlayerStore.Instance.AddDirectSellingItemToTable(usedCasingId);
		}
		if (!NetworkUpgrade.IsAmmoReloadingUnlocked())
		{
			return;
		}
		if (RNG.Roll(15))
		{
			PlayerStore.Instance.AddDirectSellingItemToTable("primer");
		}
		for (int i = 0; i < 2; i++)
		{
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("gun_powder");
			}
		}
	}

	private static void AddLLSellerGun()
	{
		if (RNG.Roll(50))
		{
			PlayerStore.Instance.AddDirectSellingItemToTable(PreBuiltItemHelper.CreateHandmadeGun(ItemFeatureList.EquipmentCondition.Poor));
		}
		else
		{
			PlayerStore.Instance.AddDirectSellingItemToTable(PreBuiltItemHelper.CreateHandmadeGun(ItemFeatureList.EquipmentCondition.Fair));
		}
	}

	private static void AddMercSellerGun()
	{
		ItemFeatureList.EquipmentCondition equipmentCondition = (RNG.Roll(50) ? ItemFeatureList.EquipmentCondition.Poor : ItemFeatureList.EquipmentCondition.Fair);
		int randomIntExculsive = RNG.GetRandomIntExculsive(0, 100);
		if (randomIntExculsive < 25)
		{
			PlayerStore.Instance.AddDirectSellingItemToTable(PreBuiltItemHelper.CreateRevolver(equipmentCondition));
		}
		else if (randomIntExculsive < 50)
		{
			PlayerStore.Instance.AddDirectSellingItemToTable(PreBuiltItemHelper.CreateStingerSmg(equipmentCondition));
		}
		else
		{
			PlayerStore.Instance.AddDirectSellingItemToTable(PreBuiltItemHelper.CreateHeavyHandmadeGun(equipmentCondition));
		}
	}

	private static void AddDoubleBarrelGun()
	{
		if (PermitHelper.IsGunPermitII() && RNG.Roll(25))
		{
			ItemFeatureList.EquipmentCondition equipmentCondition = (RNG.Roll(50) ? ItemFeatureList.EquipmentCondition.Poor : ItemFeatureList.EquipmentCondition.Fair);
			PlayerStore.Instance.AddDirectSellingItemToTable(PreBuiltItemHelper.CreateDoubleBarrelShotgun(equipmentCondition));
		}
	}

	private static void AddDoubleBarrelMods()
	{
		if (PermitHelper.IsGunPermitII())
		{
			if (RNG.Roll(30))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("double_barrel_stock");
			}
			if (RNG.Roll(30))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("double_barrel_pistol_grip");
			}
		}
	}

	public static StoreClient CreateLLGunSeller()
	{
		StoreClient storeClient = new StoreClient();
		storeClient.identifier = "ll_gun_seller";
		storeClient.displayName = LocHelper.GetLocalizedClientName("name_lower_level_citizen");
		StoreClientFactionSetup.InitLowerLevelCitizen(storeClient);
		storeClient.spriteName = SpriteDict.GetRandomScavSpriteName();
		storeClient.clientIntent = StoreClient.ClientIntent.SELL;
		storeClient.gunOrderData = GetRandomBasicOrder();
		storeClient.clientItemFeatureBuying.Add("discountedBuy20");
		storeClient.mainDialogue.SetText(storeClient.displayName, GetRandomSellGunDialogMessage()).SetEndAction(delegate
		{
			AddLLSellerGun();
			if (RNG.Roll(GetExtraGunChance(50)))
			{
				AddLLSellerGun();
			}
			if (RNG.Roll(GetExtraGunChance(25)))
			{
				AddLLSellerGun();
			}
			AddDoubleBarrelGun();
			if (RNG.Roll(40))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("mag_22");
			}
			if (RNG.Roll(30))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("mag_22_high");
			}
			if (RNG.Roll(20))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("mag_22_ext");
			}
			if (RNG.Roll(20))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("laser");
			}
			if (RNG.Roll(30))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("laser_toy");
			}
			if (RNG.Roll(20))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("rds");
			}
			if (RNG.Roll(30))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("rds_makeshift");
			}
			if (RNG.Roll(20))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("silencer");
			}
			if (RNG.Roll(20))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("barrel");
			}
			if (RNG.Roll(30))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("silencer_makeshift");
			}
			if (RNG.Roll(12))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("pistol_switch");
			}
			if (RNG.Roll(12))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("internal_springs");
			}
			if (RNG.Roll(25))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("internal_springs_improved");
			}
			if (RNG.Roll(12))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("trigger_group");
			}
			AddDoubleBarrelMods();
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("small_pistol_ammo_nl");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("small_pistol_ammo_nl");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("small_pistol_ammo_nl");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("small_pistol_ammo_nl");
			}
			if (RNG.Roll(12))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("small_pistol_ammo");
			}
			if (RNG.Roll(12))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("small_pistol_ammo");
			}
			if (RNG.Roll(12))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("small_pistol_ammo");
			}
			if (RNG.Roll(12))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("small_pistol_ammo");
			}
			if (RNG.Roll(10))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("small_pistol_ammo_p");
			}
			if (RNG.Roll(10))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("small_pistol_ammo_p");
			}
			if (RNG.Roll(10))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("small_pistol_ammo_p");
			}
			if (RNG.Roll(10))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("small_pistol_ammo_p");
			}
			AddSellerReloadingSupplies("used_casing_22");
		});
		storeClient.AddBasicDialog();
		storeClient.CompleteClientCreation();
		return storeClient;
	}

	public static StoreClient CreateMercGunSeller()
	{
		StoreClient storeClient = new StoreClient();
		storeClient.identifier = "merc_gun_seller";
		storeClient.displayName = LocHelper.GetLocalizedClientName("name_mercenary");
		StoreClientFactionSetup.InitLowerLevelCitizen(storeClient);
		storeClient.spriteName = SpriteDict.GetRandomMercSpriteName();
		storeClient.clientIntent = StoreClient.ClientIntent.SELL;
		storeClient.gunOrderData = GetRandomBasicOrder();
		storeClient.clientItemFeatureBuying.Add("discountedBuy20");
		storeClient.mainDialogue.SetText(storeClient.displayName, GetRandomSellGunDialogMessage()).SetEndAction(delegate
		{
			AddMercSellerGun();
			if (RNG.Roll(GetExtraGunChance(50)))
			{
				AddMercSellerGun();
			}
			if (RNG.Roll(GetExtraGunChance(25)))
			{
				AddMercSellerGun();
			}
			AddDoubleBarrelGun();
			if (RNG.Roll(40))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("mag_10mm");
			}
			if (RNG.Roll(30))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("mag_10mm_high");
			}
			if (RNG.Roll(20))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("mag_10mm_ext");
			}
			if (RNG.Roll(30))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("laser");
			}
			if (RNG.Roll(30))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("rds");
			}
			if (RNG.Roll(30))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("silencer");
			}
			if (RNG.Roll(30))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("barrel");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("internal_springs");
			}
			if (RNG.Roll(30))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("internal_springs_improved");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("trigger_group");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("match_barrel");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("pistol_switch");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("ammo_display");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("grip_gel");
			}
			if (RNG.Roll(20))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("scope_compact");
			}
			AddDoubleBarrelMods();
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo_nl");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo_nl");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo_nl");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo_nl");
			}
			if (RNG.Roll(12))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo");
			}
			if (RNG.Roll(12))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo");
			}
			if (RNG.Roll(12))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo");
			}
			if (RNG.Roll(12))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo");
			}
			if (RNG.Roll(10))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo_p");
			}
			if (RNG.Roll(10))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo_p");
			}
			if (RNG.Roll(10))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo_p");
			}
			if (RNG.Roll(10))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo_p");
			}
			if (RNG.Roll(12))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("shotgun_ammo_nl");
			}
			if (RNG.Roll(12))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("shotgun_ammo_nl");
			}
			if (RNG.Roll(10))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("shotgun_ammo");
			}
			if (RNG.Roll(10))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("shotgun_ammo");
			}
			if (RNG.Roll(8))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("shotgun_ammo_p");
			}
			if (RNG.Roll(8))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("shotgun_ammo_p");
			}
			if (RNG.Roll(8))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("grenade_ammo_nl");
			}
			if (RNG.Roll(8))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("grenade_ammo_nl");
			}
			if (RNG.Roll(8))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("grenade_ammo");
			}
			if (RNG.Roll(8))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("grenade_ammo");
			}
			if (RNG.Roll(5))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("grenade_ammo_p");
			}
			if (RNG.Roll(5))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("grenade_ammo_p");
			}
			if (RNG.Roll(5))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("grenade_ammo_s");
			}
			if (RNG.Roll(5))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("grenade_ammo_s");
			}
			AddSellerReloadingSupplies("used_casing_10");
		});
		storeClient.AddBasicDialog();
		storeClient.CompleteClientCreation();
		return storeClient;
	}

	public static StoreClient CreateULGunSeller()
	{
		StoreClient storeClient = new StoreClient();
		storeClient.identifier = "ul_gun_seller";
		storeClient.displayName = LocHelper.GetLocalizedClientName("name_upper_level_citizen");
		StoreClientFactionSetup.InitUpperLevelCitizen(storeClient);
		storeClient.spriteName = SpriteDict.GetRandomMercSpriteName();
		storeClient.clientIntent = StoreClient.ClientIntent.SELL;
		storeClient.gunOrderData = GetRandomBasicOrder();
		storeClient.clientItemFeatureBuying.Add("discountedBuy20");
		storeClient.mainDialogue.SetText(storeClient.displayName, GetRandomSellGunDialogMessage()).SetEndAction(delegate
		{
			if (RNG.Roll(75))
			{
				if (RNG.Roll(50))
				{
					PlayerStore.Instance.AddDirectSellingItemToTable(PreBuiltItemHelper.CreatePoliceHandgun(ItemFeatureList.EquipmentCondition.Poor));
				}
				else
				{
					PlayerStore.Instance.AddDirectSellingItemToTable(PreBuiltItemHelper.CreatePoliceHandgun(ItemFeatureList.EquipmentCondition.Fair));
				}
			}
			else
			{
				ItemFeatureList.EquipmentCondition equipmentCondition = (RNG.Roll(50) ? ItemFeatureList.EquipmentCondition.Poor : ItemFeatureList.EquipmentCondition.Fair);
				GameItem gameItem = (RNG.Roll(35) ? PreBuiltItemHelper.CreateDeckerSmg(equipmentCondition) : PreBuiltItemHelper.CreatePoliceSMG(equipmentCondition));
				if (RNG.Roll(30))
				{
					PreBuiltItemHelper.FitGunMod(gameItem, "bipod");
				}
				if (RNG.Roll(20))
				{
					PreBuiltItemHelper.FitGunMod(gameItem, "mag_10mm_smg_box");
				}
				PlayerStore.Instance.AddDirectSellingItemToTable(gameItem);
			}
			if (RNG.Roll(40))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("mag_10mm");
			}
			if (RNG.Roll(30))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("mag_10mm_high");
			}
			if (RNG.Roll(18))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("mag_10mm_ext");
			}
			if (RNG.Roll(40))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("mag_10mm_smg");
			}
			if (RNG.Roll(30))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("mag_10mm_smg_high");
			}
			if (RNG.Roll(30))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("laser");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("laser2");
			}
			if (RNG.Roll(30))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("rds");
			}
			if (RNG.Roll(30))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("silencer");
			}
			if (RNG.Roll(30))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("barrel");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("silencer2");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("compensator");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("internal_springs");
			}
			if (RNG.Roll(30))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("internal_springs_improved");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("trigger_group");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("match_barrel");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("pistol_switch");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("ammo_display");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("grip_gel");
			}
			if (RNG.Roll(20))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("scope_compact");
			}
			if (RNG.Roll(12))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("scope_variable");
			}
			if (RNG.Roll(10))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("sight_ar_reflex");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo");
			}
			if (RNG.Roll(13))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo_p");
			}
			if (RNG.Roll(13))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo_p");
			}
			if (RNG.Roll(13))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo_p");
			}
			if (RNG.Roll(13))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("heavy_pistol_ammo_p");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("shotgun_ammo");
			}
			if (RNG.Roll(15))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("shotgun_ammo");
			}
			if (RNG.Roll(13))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("shotgun_ammo_p");
			}
			if (RNG.Roll(13))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("shotgun_ammo_p");
			}
			if (RNG.Roll(10))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("grenade_ammo");
			}
			if (RNG.Roll(10))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("grenade_ammo");
			}
			if (RNG.Roll(8))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("grenade_ammo_p");
			}
			if (RNG.Roll(8))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("grenade_ammo_p");
			}
			if (RNG.Roll(8))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("grenade_ammo_s");
			}
			if (RNG.Roll(8))
			{
				PlayerStore.Instance.AddDirectSellingItemToTable("grenade_ammo_s");
			}
			AddSellerReloadingSupplies("used_casing_10");
		});
		storeClient.AddBasicDialog();
		storeClient.CompleteClientCreation();
		return storeClient;
	}
}
