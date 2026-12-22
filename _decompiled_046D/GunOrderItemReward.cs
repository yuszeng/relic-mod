using System.Collections.Generic;
using UnityEngine;

public static class GunOrderItemReward
{
	private static readonly int[] TIER_GUN_VALUE = new int[4] { 0, 100, 220, 450 };

	public const int PRECISION_TOOL_CHANCE = 10;

	public const int PRECISION_TOOL_ADV_CHANCE = 4;

	public const int PRINTER_CHIP_CHANCE = 15;

	private const int MAX_ITEMS_PER_FILL = 150;

	public static readonly List<string> GunsmithChipIds = new List<string>
	{
		"printer_chip_pistol", "printer_chip_pistol_double", "printer_chip_22_mag", "printer_chip_22_mag_ext", "printer_chip_22_mag_high", "printer_chip_10_mag", "printer_chip_10_mag_ext", "printer_chip_10_mag_high", "printer_chip_handmade_pistol_frame", "printer_chip_heavy_handmade_pistol_frame",
		"printer_chip_gun_part", "printer_chip_rds", "printer_chip_laser_sight", "printer_chip_silencer", "printer_chip_double_barrel_stock", "printer_chip_double_barrel_pistol_grip", "printer_chip_grip_express", "printer_chip_scope_compact", "printer_chip_scope_variable", "printer_chip_sight_ar_reflex",
		"printer_chip_double_barrel_shotgun", "printer_chip_stinger_smg_frame", "printer_chip_decker_smg_frame", "printer_chip_barrel"
	};

	public static int GetGoodsValue(GameItem item)
	{
		if (item == null)
		{
			return 0;
		}
		return (int)item.GetCurrentValue(useRetailMarkup: false, withChild: true, includeEvents: false, forceMarkup: false, 0L);
	}

	private static GunOrderData ItemRewardOrder(StoreClient storeClient)
	{
		GunOrderData gunOrderData = storeClient?.gunOrderData;
		if (gunOrderData == null || !gunOrderData.isItemReward)
		{
			return null;
		}
		return gunOrderData;
	}

	private static List<(string id, int weight)> BulkGoods()
	{
		List<(string, int)> list = new List<(string, int)>
		{
			("scrap_metal", 24),
			("gun_part", 20),
			("used_casing_22", 16),
			("used_casing_10", 16),
			("printer_plastic", 14)
		};
		if (NetworkUpgrade.IsAmmoReloadingUnlocked())
		{
			list.Add(("primer", 10));
			list.Add(("gun_powder", 20));
		}
		return list;
	}

	public static string PickUnownedChip()
	{
		List<string> list = new List<string>(GunsmithChipIds);
		if (NetworkUpgrade.IsAmmoReloadingUnlocked())
		{
			list.AddRange(ReloadDirectory.CHIP_IDS);
		}
		HashSet<string> ownedIds = new HashSet<string>();
		foreach (GameItem allOwnedItem in EmporiumEntry.Instance.GetAllOwnedItems())
		{
			ownedIds.Add(allOwnedItem.identifier);
			if (ProgrammableChipHelper.IsProgrammableChip(allOwnedItem))
			{
				ownedIds.UnionWith(ProgrammableChipHelper.GetMemory(allOwnedItem));
			}
		}
		list.RemoveAll((string chipId) => ownedIds.Contains(chipId));
		if (list.Count == 0)
		{
			return null;
		}
		return list[RNG.GetRandomIntExculsive(0, list.Count)];
	}

	private static int Place(string identifier)
	{
		GameItem gameItem = (string.IsNullOrEmpty(identifier) ? null : DirectoryMaster.Item(identifier));
		if (gameItem == null)
		{
			return 0;
		}
		int goodsValue = GetGoodsValue(gameItem);
		if (!PlayerStore.Instance.TryAddDirectSellingItemToTable(gameItem, isOwend: false, isStolen: false, ignorePerk: true))
		{
			return 0;
		}
		return goodsValue;
	}

	private static void AddBulk(int value)
	{
		if (value <= 0)
		{
			return;
		}
		List<(string, int)> list = BulkGoods();
		List<int> list2 = new List<int>();
		foreach (var item in list)
		{
			list2.Add(item.Item2);
		}
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < 150; i++)
		{
			if (num >= value)
			{
				break;
			}
			if (num2 >= 5)
			{
				break;
			}
			int num3 = Place(list[RNG.GetOdd(list2)].Item1);
			if (num3 > 0)
			{
				num += num3;
			}
			else
			{
				num2++;
			}
		}
	}

	public static int GetStockValue(StoreClient storeClient)
	{
		int num = 0;
		foreach (GameItem item in EmporiumEntry.Instance.GetAllNonOwnedItem())
		{
			num += GetGoodsValue(item);
		}
		foreach (GameItem heldItem in StockPageHelper.GetHeldItems(storeClient))
		{
			num += GetGoodsValue(heldItem);
		}
		return num;
	}

	private static int GetBulkStockValue(StoreClient storeClient)
	{
		HashSet<string> hashSet = new HashSet<string>();
		foreach (var item in BulkGoods())
		{
			hashSet.Add(item.id);
		}
		int num = 0;
		foreach (GameItem item2 in EmporiumEntry.Instance.GetAllNonOwnedItem())
		{
			if (hashSet.Contains(item2.identifier))
			{
				num += GetGoodsValue(item2);
			}
		}
		foreach (GameItem heldItem in StockPageHelper.GetHeldItems(storeClient))
		{
			if (hashSet.Contains(heldItem.identifier))
			{
				num += GetGoodsValue(heldItem);
			}
		}
		return num;
	}

	public static void LayOutStock(StoreClient storeClient)
	{
		GunOrderData gunOrderData = ItemRewardOrder(storeClient);
		if (gunOrderData != null && !gunOrderData.isRewardStockPlaced)
		{
			gunOrderData.isRewardStockPlaced = true;
			if (RNG.Roll(4))
			{
				Place("precision_tool_adv");
			}
			else if (RNG.Roll(10))
			{
				Place("precision_tool");
			}
			if (RNG.Roll(15))
			{
				Place(PickUnownedChip());
			}
			int num = Mathf.Clamp(gunOrderData.tier, 1, 3);
			AddBulk((gunOrderData.isBestOrder ? (TIER_GUN_VALUE[num] * 150 / 100) : gunOrderData.GetBaseReward()) * 150 / 100);
		}
	}

	public static void RemoveStock()
	{
		PlayerStore.Instance.RemoveNotOwnedItemFromTable();
	}

	public static Dialogue BeginRewardPick(StoreClient storeClient, GameItem gun)
	{
		GunOrderData gunOrderData = ItemRewardOrder(storeClient);
		if (gunOrderData == null)
		{
			return null;
		}
		gunOrderData.rewardAllowance = gunOrderData.GetItemRewardAllowance(gun);
		gunOrderData.isRewardPickOpen = true;
		gunOrderData.pendingFollowUp = StoreClientListGun.RollDeliveryFollowUp(storeClient, gun);
		AddBulk(Mathf.RoundToInt((float)gunOrderData.rewardAllowance * 150f / 115f) - GetBulkStockValue(storeClient));
		storeClient.tryInterceptDismiss = () => OnDismissed(storeClient);
		Dialogue dialogue = new Dialogue().SetText(storeClient.displayName, LocHelper.GetLocalizedOrDefault("Dialogue", "dialog_gun_order_item_reward_pick", "That is the one. Take what you want from my goods, up to {0} Credits' worth.", gunOrderData.rewardAllowance));
		dialogue.priority = 4;
		return dialogue;
	}

	public static bool TakeItems(StoreClient storeClient, List<GameItem> items)
	{
		GunOrderData gunOrderData = ItemRewardOrder(storeClient);
		if (gunOrderData == null || !gunOrderData.isRewardPickOpen || items == null || items.Count == 0)
		{
			return false;
		}
		int num = 0;
		foreach (GameItem item in items)
		{
			num += GetGoodsValue(item);
		}
		if (num > gunOrderData.rewardAllowance)
		{
			return false;
		}
		for (int num2 = items.Count - 1; num2 >= 0; num2--)
		{
			Give(items[num2]);
		}
		gunOrderData.rewardAllowance -= num;
		StockPageHelper.OnPurchaseDone(storeClient);
		return true;
	}

	private static void Give(GameItem item)
	{
		item.DisableTag("ALREADY_CONFRONTED_TAG");
		GeneralHelper.TrackBuyPrice(item, GetGoodsValue(item));
		GeneralHelper.SetItemOwned(item);
		item.RemoveFeatureRelatedToEvent();
		item.RemoveFeatureTemporaryBuying();
		PlayerStore.Instance.MoveDealItemToInventory(item);
		if (item.IsRootedInBackInv() && (item.parentInventory == null || item.parentInventory.GetParentItem() == null))
		{
			item.RemoveFeatureRelatedToEvent();
			ItemFeatureList.RemovePerfumeFeatures(item);
			item.OnAddedToWeightedArea(ignoreOnItemAddedToWeighted: true);
		}
	}

	private static bool OnDismissed(StoreClient storeClient)
	{
		GunOrderData gunOrderData = ItemRewardOrder(storeClient);
		if (gunOrderData == null || !gunOrderData.isRewardPickOpen)
		{
			return false;
		}
		gunOrderData.isRewardPickOpen = false;
		gunOrderData.rewardAllowance = 0;
		RemoveStock();
		StoreClientListGun.DeliveryFollowUp pendingFollowUp = gunOrderData.pendingFollowUp;
		gunOrderData.pendingFollowUp = null;
		Dialogue dialogue = StoreClientListGun.ApplyDeliveryFollowUp(storeClient, pendingFollowUp);
		if (dialogue == null)
		{
			storeClient.CompleteBusiness();
			return false;
		}
		DialogUIManager.Instance.StartDialogue(dialogue, forcedStart: true);
		return true;
	}
}
