using System;
using System.Collections.Generic;
using UnityEngine;

public static class HiddenStashHelper
{
	public const string IDENTIFIER = "dumping_ground_stash";

	public const string INVENTORY_ID = "dumping_ground_stash";

	public const string STASH_TAG = "HIDDEN_STASH_TAG";

	public const string REPAIR_COUNT_INT = "HIDDEN_STASH_REPAIR_COUNT_INT";

	public const string LOOTED_TAG = "HIDDEN_STASH_LOOTED_TAG";

	public const int GRID_WIDTH = 8;

	public const int GRID_HEIGHT = 8;

	public const int REPAIR_SCRAP_NEEDED = 4;

	public const float DISCOVERY_CHANCE = 0.5f;

	public const float DISCOVERY_CHANCE_FENCE = 2.5f;

	public const float DISCOVERY_CHANCE_PER_DAY = 0.2f;

	public const float DISCOVERY_CHANCE_PER_FAILED_SEARCH = 0.1f;

	public const string LOOT_CELL_ID = "energy_credit";

	public const int LOOT_CELL_ENERGY = 24;

	public const string LOOT_FOOD_ID = "processed_meat";

	public const string LOOT_WATER_ID = "water_ration_small";

	private static GridShape savedGroundShape;

	private static bool savedWindowOpen;

	private static GameGridInventory Ground
	{
		get
		{
			if (!(EmporiumEntry.Instance != null))
			{
				return null;
			}
			return EmporiumEntry.Instance.afterhourInventory;
		}
	}

	private static GameGridInventory Holder
	{
		get
		{
			if (!(EmporiumEntry.Instance != null))
			{
				return null;
			}
			return EmporiumEntry.Instance.stashHolderElement;
		}
	}

	public static bool IsStash(GameItem item)
	{
		return item?.IsTag("HIDDEN_STASH_TAG") ?? false;
	}

	public static bool IsInStash(GameItem item)
	{
		if (item != null)
		{
			return item.GetParentWithIdentifier("dumping_ground_stash") != null;
		}
		return false;
	}

	public static int GetRepairs(GameItem stash)
	{
		return stash.GetTagReadonly("HIDDEN_STASH_REPAIR_COUNT_INT").GetInt();
	}

	public static bool IsRepaired(GameItem stash)
	{
		if (IsStash(stash))
		{
			return GetRepairs(stash) >= 4;
		}
		return false;
	}

	public static void InitStash(GameItem stash, PixelWindow window, GameInventory inventory)
	{
		stash.EnableTag("HIDDEN_STASH_TAG");
		stash.ModifyTag("HIDDEN_STASH_REPAIR_COUNT_INT", delegate(TagState state)
		{
			state.Enable().SetInt(0);
		});
		inventory.identifier = "dumping_ground_stash";
		stash.mayInventoryRemoveItemFunc = (GameItem _, GameInventory _) => false;
		Func<GameItem, GameInventory, bool> storageRule = inventory.mayInventoryAddItemFunc;
		inventory.mayInventoryAddItemFunc = (GameItem item, GameInventory inv) => IsRepaired(stash) && (storageRule == null || storageRule(item, inv));
		window.openCallback = (Action)Delegate.Combine(window.openCallback, (Action)delegate
		{
			OnOpened(stash);
		});
		GameItem gameItem = stash;
		gameItem.onLoaded = (Action<GameItem>)Delegate.Combine(gameItem.onLoaded, new Action<GameItem>(ApplyRepairState));
		ApplyRepairState(stash);
	}

	private static void ApplyRepairState(GameItem stash)
	{
		if (stash.contentWindow != null)
		{
			stash.contentWindow.isLocked = !IsRepaired(stash);
		}
	}

	private static GameInventory GetInventory(GameItem stash)
	{
		return stash.contentWindow?.child as GameInventory;
	}

	public static bool CanRepair(GameItem target)
	{
		if (IsStash(target) && GeneralHelper.IsItemOwned(target))
		{
			return GetRepairs(target) < 4;
		}
		return false;
	}

	public static void Repair(GameItem stash, GameItem material)
	{
		if (CanRepair(stash) && material != null && GeneralHelper.IsItemOwned(material))
		{
			int repairs = GetRepairs(stash) + 1;
			stash.ModifyTag("HIDDEN_STASH_REPAIR_COUNT_INT", delegate(TagState state)
			{
				state.Enable().SetInt(repairs);
			});
			stash.unitValue += material.unitValue;
			StartingPerkContent.ConsumeUpgradeMaterial(material);
			EmporiumAudioPlayer.Instance.ratchet.Play();
			ApplyRepairState(stash);
			stash.Validate();
		}
	}

	private static void OnOpened(GameItem stash)
	{
		if (IsRepaired(stash) && !stash.IsTag("HIDDEN_STASH_LOOTED_TAG"))
		{
			GameInventory inventory = GetInventory(stash);
			if (inventory != null)
			{
				stash.EnableTag("HIDDEN_STASH_LOOTED_TAG");
				GameItem item = DirectoryMaster.Item("energy_credit");
				PowerHelper.SetPowerSourceAt(item, 24);
				GraphUtils.TryAcceptAllOrDestroy(inventory, item, "hidden stash loot");
				GraphUtils.TryAcceptAllOrDestroy(inventory, ItemFeatureHelper.SetShabby(DirectoryMaster.Item("module_programmer")), "hidden stash loot");
				GraphUtils.TryAcceptAllOrDestroy(inventory, DirectoryMaster.Item("processed_meat"), "hidden stash loot");
				GraphUtils.TryAcceptAllOrDestroy(inventory, DirectoryMaster.Item("water_ration_small"), "hidden stash loot");
			}
		}
	}

	public static float GetDiscoveryChance()
	{
		PlayerStore instance = PlayerStore.Instance;
		float num = ((instance != null && (instance.IsFenceStart() || instance.IsJunkerStart())) ? 2.5f : 0.5f);
		int num2 = ((StoreStation.Instance != null) ? Mathf.Max(0, StoreStation.Instance.dayCounter - 1) : 0);
		num += (float)num2 * 0.2f;
		if (instance != null)
		{
			num += (float)instance.dumpingGroundStashFailedSearches * 0.1f;
		}
		return num * GetLuckMult();
	}

	public static float GetLuckMult()
	{
		return Mathf.Max(0f, 1f + (float)HealthData.GetLuck() / 100f);
	}

	public static void RollDiscovery()
	{
		PlayerStore instance = PlayerStore.Instance;
		if (instance != null && !instance.dumpingGroundStashFound)
		{
			if (!RNG.Roll(GetDiscoveryChance()))
			{
				instance.dumpingGroundStashFailedSearches++;
			}
			else
			{
				Discover();
			}
		}
	}

	public static bool Discover()
	{
		PlayerStore instance = PlayerStore.Instance;
		if (instance == null || instance.dumpingGroundStashFound || EmporiumEntry.Instance == null)
		{
			return false;
		}
		GameItem gameItem = DirectoryMaster.Item("dumping_ground_stash");
		if (IsAtDumpingGround())
		{
			if (!PlaceOnGround(gameItem, force: false))
			{
				gameItem.Destroy();
				return false;
			}
		}
		else
		{
			Holder.UncheckedAccept(gameItem);
		}
		instance.dumpingGroundStashFound = true;
		StoreUIManager.Instance.Notify(LocHelper.GetLocalizedMechanicOrDefault("mech_notify_hidden_stash_found", "You found a hidden stash!"));
		AudioManager.Instance.Play3("click_vintage");
		return true;
	}

	private static bool IsAtDumpingGround()
	{
		AfterhourLocation afterhourLocation = ((MapUIManager.Instance != null) ? MapUIManager.Instance.Current : null);
		if (afterhourLocation != null)
		{
			return afterhourLocation.Id == "dumping_ground";
		}
		return false;
	}

	private static GameItem FindIn(GameInventory inventory)
	{
		if (inventory == null)
		{
			return null;
		}
		foreach (GameItem childItem in inventory.childItems)
		{
			if (IsStash(childItem))
			{
				return childItem;
			}
		}
		return null;
	}

	public static bool HasLooseItemsOnGround()
	{
		GameGridInventory ground = Ground;
		if (ground == null)
		{
			return false;
		}
		foreach (GameItem childItem in ground.childItems)
		{
			if (!IsStash(childItem))
			{
				return true;
			}
		}
		return false;
	}

	public static void OnArriveDumpingGround()
	{
		PlayerStore instance = PlayerStore.Instance;
		if (instance != null && instance.dumpingGroundStashFound && Ground != null && FindIn(Ground) == null)
		{
			GameItem gameItem = FindIn(Holder);
			if (gameItem != null)
			{
				Holder.Expel(gameItem);
			}
			else
			{
				UnityEngine.Debug.LogWarning("[HiddenStash] Found flag set but no stash in the holder, a new one is given");
				gameItem = DirectoryMaster.Item("dumping_ground_stash");
			}
			PlaceOnGround(gameItem, force: true);
			PermitHelper.ReapplyPermits();
		}
	}

	public static void Park()
	{
		GameItem gameItem = FindIn(Ground);
		if (gameItem != null && Holder != null)
		{
			if (gameItem.contentWindow != null && gameItem.contentWindow.IsVisible())
			{
				gameItem.contentWindow.Hide();
			}
			Ground.Expel(gameItem);
			Holder.UncheckedAccept(gameItem);
		}
	}

	public static void ParkForSave()
	{
		savedGroundShape = null;
		savedWindowOpen = false;
		GameItem gameItem = FindIn(Ground);
		if (gameItem != null && Holder != null)
		{
			savedGroundShape = gameItem.modifiedShape.Clone();
			savedWindowOpen = gameItem.contentWindow != null && gameItem.contentWindow.IsVisible();
			Park();
		}
	}

	public static void RestoreAfterSave()
	{
		GridShape gridShape = savedGroundShape;
		bool flag = savedWindowOpen;
		savedGroundShape = null;
		savedWindowOpen = false;
		if (gridShape == null)
		{
			return;
		}
		GameItem gameItem = FindIn(Holder);
		if (gameItem != null && Ground != null)
		{
			Holder.Expel(gameItem);
			gameItem.modifiedShape = gridShape;
			Ground.UncheckedAccept(gameItem);
			if (flag && gameItem.contentWindow != null)
			{
				gameItem.contentWindow.Show();
			}
		}
	}

	public static List<GameItem> GetParkedItems()
	{
		GameGridInventory holder = Holder;
		if (holder == null || holder.childItems.Count == 0)
		{
			return new List<GameItem>();
		}
		return GraphUtils.FindAllChildrenType<GameItem>(holder);
	}

	private static GridShape CornerShape(GameGridInventory ground, GameItem stash)
	{
		GridShape modifiedShape = stash.modifiedShape;
		return new GridShapeBuilder(modifiedShape).SetTransform(ground.inventoryShape.width - modifiedShape.width, ground.inventoryShape.height - modifiedShape.height, flipped: false, 0).Build();
	}

	private static bool PlaceOnGround(GameItem stash, bool force)
	{
		GameGridInventory ground = Ground;
		if (ground == null)
		{
			return false;
		}
		GridShape gridShape = CornerShape(ground, stash);
		List<GameItem> list = new List<GameItem>();
		foreach (GameItem childItem in ground.childItems)
		{
			if (childItem != stash && childItem.modifiedShape.Intersects(gridShape))
			{
				list.Add(childItem);
			}
		}
		List<GridShape> list2 = new List<GridShape> { gridShape };
		List<(GameItem, GridShape)> list3 = new List<(GameItem, GridShape)>();
		foreach (GameItem item in list)
		{
			GridShape gridShape2 = FindFreePlace(ground, item, list, list2);
			if (gridShape2 == null)
			{
				if (!force)
				{
					return false;
				}
			}
			else
			{
				list2.Add(gridShape2);
				list3.Add((item, gridShape2));
			}
		}
		foreach (var (gameItem, modifiedShape) in list3)
		{
			ground.Expel(gameItem);
			gameItem.modifiedShape = modifiedShape;
			ground.UncheckedAccept(gameItem);
		}
		stash.modifiedShape = gridShape;
		ground.UncheckedAccept(stash);
		return true;
	}

	private static GridShape FindFreePlace(GameGridInventory ground, GameItem item, List<GameItem> moving, List<GridShape> taken)
	{
		for (int i = 0; i < ground.inventoryShape.height; i++)
		{
			for (int j = 0; j < ground.inventoryShape.width; j++)
			{
				GridShape gridShape = new GridShapeBuilder(item.modifiedShape).SetPosition(j, i).Build();
				if (!ground.CheckShapePlacement(item, gridShape, moving))
				{
					continue;
				}
				bool flag = true;
				foreach (GridShape item2 in taken)
				{
					if (item2.Intersects(gridShape))
					{
						flag = false;
						break;
					}
				}
				if (flag)
				{
					return gridShape;
				}
			}
		}
		return null;
	}

	public static void CreateTooltip(RichTextBuilder builder, GameItem item)
	{
		if (IsStash(item) && !IsRepaired(item))
		{
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_hidden_stash_tooltip_repair", "Jammed shut. Use {0} on it to repair it: {1}/{2}", LocHelper.GetLocalizedItem("item_scrap_metal_name"), GetRepairs(item), 4), ignoreEmpty: true, RenderHandler.ColorPalette.LightOrange);
		}
	}
}
