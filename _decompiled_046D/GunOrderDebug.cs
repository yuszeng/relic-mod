using QFSW.QC;

public static class GunOrderDebug
{
	[Command("gun-service-test", "Queues a custom gun order customer with a service order (they bring their own gun to be modded) as the next client: tier 1 Basic, 2 Mid, 3 High", Platform.AllPlatforms, MonoTargetType.Single)]
	public static string ServiceTest(int tier = 1)
	{
		if (tier < 1 || tier > 3)
		{
			return "Tier must be 1 (Basic), 2 (Mid) or 3 (High).";
		}
		GunOrderData gunOrderData = GunOrderData.CreateServiceOrder(tier);
		StoreClient storeClient = tier switch
		{
			2 => StoreClientListGun.CreateMercGunBuyer(gunOrderData), 
			1 => StoreClientListGun.CreateLLGunBuyer(gunOrderData), 
			_ => StoreClientListGun.CreateULBuyer(gunOrderData), 
		};
		PlayerStore.Instance.storeClientManager.AddNextClient(storeClient);
		return $"Queued '{storeClient.identifier}' with a service order (fee {gunOrderData.GetBaseReward()} credits). Their gun and its requirements appear when they reach the counter.";
	}

	[Command("gun-faction-test", "Queues a faction's custom gun order customer (they offer a discount in exchange for reputation) as the next client: tier 1 Basic, 2 Mid, 3 High; faction 1 Black Market, 2 Revolution, 3 Security", Platform.AllPlatforms, MonoTargetType.Single)]
	public static string FactionTest(int tier = 1, int faction = 1)
	{
		if (tier < 1 || tier > 3)
		{
			return "Tier must be 1 (Basic), 2 (Mid) or 3 (High).";
		}
		object obj;
		switch (faction)
		{
		default:
			return "Faction must be 1 (Black Market), 2 (Revolution) or 3 (Security).";
		case 3:
			obj = "FACTION_SECURITY";
			break;
		case 2:
			obj = "FACTION_REVOLUTION";
			break;
		case 1:
			obj = "FACTION_BLACK_MARKET";
			break;
		}
		string text = (string)obj;
		if (!StoreReputation.IsFactionValid(text))
		{
			return "This save has no '" + text + "' reputation.";
		}
		GunOrderData gunOrderData = tier switch
		{
			2 => StoreClientListGun.GetRandomMidOrder(), 
			1 => StoreClientListGun.GetRandomBasicOrder(), 
			_ => StoreClientListGun.GetRandomHighOrder(), 
		};
		StoreClient storeClient = StoreClientListGun.CreateFactionGunBuyer(tier switch
		{
			2 => "merc_gun_buyer", 
			1 => "ll_gun_buyer", 
			_ => "ul_gun_buyer", 
		}, gunOrderData, text);
		PlayerStore.Instance.storeClientManager.AddNextClient(storeClient);
		return $"Queued '{storeClient.identifier}' for {StoreReputation.GetFactionNameByID(text)} (base reward {gunOrderData.GetBaseReward()} credits before the deal). " + $"Accept their offer for {25}% off and {1}% of the full reward as reputation.";
	}

	[Command("gun-order-test", "Queues a custom gun order customer as the next client (tier 1 Basic, 2 Mid, 3 High) and starts a gun price event: mob justice (+33%), or the Black Market weapon shipment (-35%) when surplus is true", Platform.AllPlatforms, MonoTargetType.Single)]
	public static string Test(int tier = 1, bool surplus = false)
	{
		StoreClient storeClient;
		switch (tier)
		{
		case 1:
			storeClient = StoreClientListGun.CreateLLGunBuyer();
			break;
		case 2:
			storeClient = StoreClientListGun.CreateMercGunBuyer();
			break;
		case 3:
			storeClient = StoreClientListGun.CreateULBuyer();
			break;
		default:
			return "Tier must be 1 (Basic), 2 (Mid) or 3 (High).";
		}
		StoreEvent storeEvent = (surplus ? OperationListBM.IllegalWeaponShipment() : EventListNormal.CreateLowerLevelMobJustice());
		StoreEventManager storeEventManager = StoreStation.Instance.storeEventManager;
		string arg;
		if (storeEventManager.IsEventActive(storeEvent))
		{
			arg = "'" + storeEvent.identifier + "' was already running";
		}
		else
		{
			storeEventManager.ActivateEvent(storeEvent, debugLog: false, force: true);
			arg = $"started '{storeEvent.identifier}' for {storeEvent.duration} day(s)";
		}
		PlayerStore.Instance.storeClientManager.AddNextClient(storeClient);
		return $"Queued '{storeClient.identifier}' ({storeClient.gunOrderData?.tier} tier order) as the next client; {arg}. " + $"Gun market modifier now {GunOrderData.GetMarketModifierPercent():+0;-0;0}%, order base reward {storeClient.gunOrderData?.GetBaseReward()} credits.";
	}
}
