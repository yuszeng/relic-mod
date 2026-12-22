using System;
using System.Collections.Generic;
using UnityEngine;

public class RuinedMachineHelper
{
	public class AutoStripStep
	{
		public string yieldId;

		public float yieldChance;

		public GameItem loot;
	}

	public struct LayoutParams
	{
		public int guards;

		public int trunkMin;

		public int trunkMax;

		public int feedMax;

		public int externalPlatingMin;

		public int externalPlatingMax;

		public int externalModuleChance;

		public int prizeModuleChance;

		public int platingChance;

		public int platingMax;

		public int electronicsMin;

		public int electronicsMax;

		public int salvageChance;

		public int screwPairsMax;

		public int chargePercentMin;

		public int chargePercentMax;

		public int extendedCellChance;

		public int cacheWidth;

		public int cacheChance;

		public int cacheSwiperChance;

		public int doubleFeedChance;

		public int powerBusChance;
	}

	private class Guard
	{
		public GameItem device;

		public GameItem prize;

		public GameItem battery;

		public bool doubleFeed;

		public bool onBus;

		public List<GameItem> trunk = new List<GameItem>();

		public List<GameItem> feedRun = new List<GameItem>();

		public List<GameItem> network = new List<GameItem>();
	}

	public const string RUINED_COMPONENT_TAG = "RUINED_COMPONENT_TAG";

	public const string RUINED_SCREW_TAG = "RUINED_SCREW_TAG";

	public const string RUINED_ACCESS_PANEL_TAG = "RUINED_ACCESS_PANEL_TAG";

	public const string RUINED_WIRE_TAG = "RUINED_WIRE_TAG";

	public const string RUINED_STRUCTURAL_PANEL_TAG = "RUINED_STRUCTURAL_PANEL_TAG";

	public const string RUINED_REINFORCED_PANEL_TAG = "RUINED_REINFORCED_PANEL_TAG";

	public const string RUINED_CLAMP_TAG = "RUINED_CLAMP_TAG";

	public const string RUINED_REVERSE_CLAMP_TAG = "RUINED_REVERSE_CLAMP_TAG";

	public const string RUINED_CARD_SWIPER_TAG = "RUINED_CARD_SWIPER_TAG";

	public const string RUINED_ANTI_TAMPER_TAG = "RUINED_ANTI_TAMPER_TAG";

	public const string RUINED_ANTI_TAMPER_POWERED_TAG = "RUINED_ANTI_TAMPER_POWERED_TAG";

	public const string RUINED_DISARMED_TAG = "RUINED_DISARMED_TAG";

	public const string RUINED_REMOVED_TAG = "RUINED_REMOVED_TAG";

	public const string COMPONENT_ATLAS = "Items/items_broken_machine";

	public const string SCREW_SPRITE = "rm_screw_set";

	public const string SCREW_BASE_SPRITE = "rm_screw_base";

	public const string ACCESS_PANEL_SPRITE = "rm_access_panel";

	public const string ACCESS_PANEL_BASE_SPRITE = "rm_access_panel_base";

	public const string ACCESS_PANEL_SMALL_SPRITE = "rm_access_panel_small";

	public const string ACCESS_PANEL_SMALL_BASE_SPRITE = "rm_access_panel_base_small";

	public const string CARD_SWIPER_SPRITE = "rm_card_swiper";

	public const string CARD_SWIPER_LOCKED_SPRITE = "rm_card_swiper_lock";

	public const string RUINED_BASE_SPRITE_STRING = "RUINED_BASE_SPRITE_STRING";

	public const string REINFORCED_PANEL_SPRITE = "rm_reinforced_panel";

	public const string ANTI_TAMPER_ARMED_SPRITE = "rm_anti_tamper_armed";

	public const string ANTI_TAMPER_DISARMED_SPRITE = "rm_anti_tamper_disarmed";

	public const string STRUCTURAL_PANEL_SPRITE = "rm_structural_panel";

	public const string FLOOR_SPRITE = "rm_component_background";

	public const string CELL_BACKDROP_SPRITE = "rm_background";

	public const string RUINED_BACKDROP_CELLS_STRING = "RUINED_BACKDROP_CELLS_STRING";

	public const string WIRE_SPRITE_VERTICAL = "rm_wire_vertical";

	public const string WIRE_SPRITE_HORIZONTAL = "rm_wire_horizontal";

	public const string WIRE_SPRITE_STUB_UP = "rm_wire_vertical_upper";

	public const string WIRE_SPRITE_STUB_DOWN = "rm_wire_vertical_lower";

	public const string WIRE_SPRITE_STUB_LEFT = "rm_wire_horizontal_left";

	public const string WIRE_SPRITE_STUB_RIGHT = "rm_wire_horizontal_right";

	public const string WIRE_SPRITE_CORNER_LEFT_DOWN = "rm_wire_left_lower";

	public const string WIRE_SPRITE_CORNER_RIGHT_DOWN = "rm_wire_right_lower";

	public const string WIRE_SPRITE_CORNER_LEFT_UP = "rm_wire_left_upper";

	public const string WIRE_SPRITE_CORNER_RIGHT_UP = "rm_wire_right_upper";

	public const string WIRE_DEFAULT_SPRITE = "rm_wire_horizontal";

	public const string RUINED_WIRE_LINKS_INT = "RUINED_WIRE_LINKS_INT";

	public const int WIRE_LINK_UP = 1;

	public const int WIRE_LINK_DOWN = 2;

	public const int WIRE_LINK_LEFT = 4;

	public const int WIRE_LINK_RIGHT = 8;

	public const string RUINED_MACHINE_V2_TAG = "RUINED_MACHINE_V2_TAG";

	public const string RUINED_MACHINE_TIER_INT = "RUINED_MACHINE_TIER_INT";

	public const string RUINED_MACHINE_POPULATED_TAG = "RUINED_MACHINE_POPULATED_TAG";

	public const string RUINED_MACHINE_REVEALED_TAG = "RUINED_MACHINE_REVEALED_TAG";

	public const string RUINED_MACHINE_TAMPERED_TAG = "RUINED_MACHINE_TAMPERED_TAG";

	public const int HANDCRAFTED_LAYOUT_CHANCE = 20;

	public const string RUINED_LAYOUT_EXTERNAL_STRING = "RUINED_LAYOUT_EXTERNAL_STRING";

	public const string RUINED_LAYOUT_INTERNAL_STRING = "RUINED_LAYOUT_INTERNAL_STRING";

	public const string LAYOUT_GENERATED = "generated";

	public const string RUINED_INTRO_STEP_INT = "RUINED_INTRO_STEP_INT";

	public const int INTRO_STEP_NONE = -1;

	public const int TIER_ELEMENTARY = 0;

	public const int TIER_SIMPLE = 1;

	public const int TIER_STANDARD = 2;

	public const int TIER_COMPLEX = 3;

	public const int SIZE_SMALL = 0;

	public const int SIZE_MEDIUM = 1;

	public const int SIZE_LARGE = 2;

	public const string RUINED_MACHINE_SIZE_INT = "RUINED_MACHINE_SIZE_INT";

	public const int SMALL_GRID_WIDTH = 9;

	public const int SMALL_GRID_HEIGHT = 7;

	private static readonly string[][] MACHINE_SPRITES = new string[3][]
	{
		new string[1] { "ruined_machine_small" },
		new string[2] { "ruined_machine_medium1", "ruined_machine_medium2" },
		new string[1] { "ruined_machine_large" }
	};

	private static readonly int[] MACHINE_VALUES = new int[3] { 150, 300, 500 };

	public const int SCREW_METAL_SCREW_CHANCE = 25;

	public const int WIRE_SALVAGE_CHANCE = 35;

	public const int MODULE_STUCK_CHANCE = 75;

	public const string EXTERNAL_GRID_ID = "rm_external_grid";

	public const string INTERNAL_GRID_ID = "rm_internal_grid";

	public const string CACHE_GRID_ID = "rm_cache_grid";

	public const int CACHE_COLUMN = 2;

	public const string RUINED_CACHE_REVEALED_TAG = "RUINED_CACHE_REVEALED_TAG";

	public const string RUINED_SHAPE_STRING_PREFIX = "RUINED_SHAPE_";

	public const string RUINED_CACHE_LOCK_STRING = "RUINED_CACHE_LOCK_STRING";

	public const int CACHE_SCORE_LOCK_NONE = 0;

	public const int CACHE_SCORE_LOCK_SERVICE = 1;

	public const int CACHE_SCORE_LOCK_ENGINEERING = 2;

	public const int CACHE_SCORE_LOCK_MEDICAL = 2;

	public const int CACHE_SCORE_LOCK_SECURITY = 3;

	public const int CACHE_SCORE_LOCK_COMMAND = 4;

	public static readonly (string lockId, int weight)[] CACHE_LOCKS = new(string, int)[5]
	{
		("LOCK_ID_SER", 33),
		("LOCK_ID_ENG", 21),
		("LOCK_ID_MED", 21),
		("LOCK_ID_SEC", 15),
		("LOCK_ID_COMMAND", 10)
	};

	private static bool isResolvingTamper = false;

	private static readonly string[] noWireOverlays = new string[0];

	public const int DISMANTLE_CONFIRM_VALUE = 50;

	public static readonly (string id, int count)[] DISMANTLE_YIELD = new(string, int)[3]
	{
		("junk", 2),
		("scrap_metal", 1),
		("wire", 1)
	};

	private static bool isClearingStrays;

	private static string GetMachineDescription(int size)
	{
		return size switch
		{
			1 => LocHelper.GetLocalizedOrDefault("Item", "item_ruined_machine_medium_desc", "A medium wrecked machine. More to strip out of it, and more guarding it."), 
			2 => LocHelper.GetLocalizedOrDefault("Item", "item_ruined_machine_large_desc", "A large wrecked machine. Two live circuits inside; strip it slowly."), 
			_ => LocHelper.GetLocalizedOrDefault("Item", "item_ruined_machine_small_desc", "A small wrecked machine. Open it up and strip it for parts, carefully."), 
		};
	}

	public static string RollCacheLockId()
	{
		int num = 0;
		(string, int)[] cACHE_LOCKS = CACHE_LOCKS;
		for (int i = 0; i < cACHE_LOCKS.Length; i++)
		{
			int item = cACHE_LOCKS[i].Item2;
			num += item;
		}
		int num2 = RNG.GetRandomInt(0, num - 1);
		cACHE_LOCKS = CACHE_LOCKS;
		for (int i = 0; i < cACHE_LOCKS.Length; i++)
		{
			var (result, num3) = cACHE_LOCKS[i];
			if (num2 < num3)
			{
				return result;
			}
			num2 -= num3;
		}
		return CACHE_LOCKS[0].lockId;
	}

	private static void InitFixedComponent(GameItem item)
	{
		item.EnableTag("RUINED_COMPONENT_TAG");
		item.mayInventoryRemoveItemFunc = (GameItem _, GameInventory _) => false;
	}

	public static void InitScrewSet(GameItem item)
	{
		InitFixedComponent(item);
		item.EnableTag("RUINED_SCREW_TAG");
		InitTwoStateComponent(item, "rm_screw_base");
	}

	public static void InitAccessPanel(GameItem item, string baseSprite = "rm_access_panel_base")
	{
		InitFixedComponent(item);
		item.EnableTag("RUINED_ACCESS_PANEL_TAG");
		item.mayActivateSlotItemFunc = (GameItem i, GameInventory _, SlotMarker _) => GeneralHelper.IsItemOwned(i);
		item.canActivateSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => true;
		item.onActivateSlotItemFunc = delegate(GameItem i, GameInventory _, SlotMarker _)
		{
			OnAccessPanelActivated(i);
		};
		InitTwoStateComponent(item, baseSprite);
	}

	private static void InitTwoStateComponent(GameItem item, string baseSprite)
	{
		item.ModifyTag("RUINED_BASE_SPRITE_STRING", delegate(TagState state)
		{
			state.Enable().SetString(baseSprite);
		});
		item.onLoaded = (Action<GameItem>)Delegate.Combine(item.onLoaded, (Action<GameItem>)delegate(GameItem loaded)
		{
			LoadRemovedState(loaded);
		});
	}

	public static void InitCardSwiper(GameItem item, string lockId)
	{
		InitFixedComponent(item);
		item.EnableTag("RUINED_CARD_SWIPER_TAG");
		item.EnableTag("LOCKED_CONTAINER_TAG");
		item.ModifyTag("LOCK_STATUS", delegate(TagState state)
		{
			state.Enable().SetBool(val: true);
		});
		SetCardSwiperLock(item, lockId);
		item.mayActivateSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => false;
		item.onUnlockedFunc = delegate(GameItem unlocked)
		{
			OnCardSwiperUnlocked(unlocked);
		};
		item.onLoaded = (Action<GameItem>)Delegate.Combine(item.onLoaded, (Action<GameItem>)delegate(GameItem loaded)
		{
			ApplyCardSwiperSprite(loaded);
		});
	}

	public static void SetCardSwiperLock(GameItem swiper, string lockId)
	{
		swiper.ModifyTag("LOCK_ID", delegate(TagState state)
		{
			state.Enable().SetString(lockId);
		});
	}

	public static bool IsLockedSwiper(GameItem item)
	{
		if (item.IsTag("RUINED_CARD_SWIPER_TAG"))
		{
			return item.GetTagReadonly("LOCK_STATUS").GetBool();
		}
		return false;
	}

	private static void OnCardSwiperUnlocked(GameItem swiper)
	{
		MarkTampered(swiper);
		swiper.DisableTag("IMPORTANT_TAG");
		ApplyCardSwiperSprite(swiper);
		swiper.parentInventory?.Validate();
	}

	private static void ApplyCardSwiperSprite(GameItem swiper)
	{
		swiper.SetSpriteQuick("Items/items_broken_machine", IsLockedSwiper(swiper) ? "rm_card_swiper_lock" : "rm_card_swiper");
	}

	public static bool IsRemoved(GameItem item)
	{
		return item.IsTag("RUINED_REMOVED_TAG");
	}

	public static bool IsInstalledScrew(GameItem item)
	{
		if (item.IsTag("RUINED_SCREW_TAG"))
		{
			return !IsRemoved(item);
		}
		return false;
	}

	public static bool IsScrewdriverTarget(GameItem target)
	{
		if (!IsInstalledScrew(target))
		{
			return target.IsTag("RUINED_ANTI_TAMPER_TAG");
		}
		return true;
	}

	public static void MarkRemoved(GameItem component)
	{
		component.EnableTag("RUINED_REMOVED_TAG");
		ApplyRemovedState(component);
	}

	private static void LoadRemovedState(GameItem component)
	{
		if (IsRemoved(component))
		{
			ApplyRemovedState(component);
		}
	}

	private static void ApplyRemovedState(GameItem component)
	{
		component.EnableTag("IS_TOOLTIP_DISABLED_TAG");
		string @string = component.GetTagReadonly("RUINED_BASE_SPRITE_STRING").GetString();
		if (!string.IsNullOrEmpty(@string))
		{
			component.SetSpriteQuick("Items/items_broken_machine", @string);
		}
		component.mayActivateSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => false;
		component.canActivateSlotItemFunc = null;
		component.onActivateSlotItemFunc = null;
		component.maySelectSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => false;
		component.mayStackItemFunc = (GameItem _, GameItem _) => false;
		component.mayItemTargetItemFunc = (GameItem _, GameItem _) => false;
	}

	public static void InitWireSet(GameItem item)
	{
		InitFixedComponent(item);
		item.EnableTag("RUINED_WIRE_TAG");
		item.ModifyTag("RUINED_WIRE_LINKS_INT", delegate(TagState state)
		{
			state.Enable().SetInt(0);
		});
		item.getItemSpriteModifierForItemFunc = (GameItem wire) => GetWireOverlays(wire);
		item.onLoaded = (Action<GameItem>)Delegate.Combine(item.onLoaded, (Action<GameItem>)delegate(GameItem loaded)
		{
			ApplyWireSprite(loaded);
		});
	}

	public static void InitStructuralPanel(GameItem item)
	{
		InitFixedComponent(item);
		item.EnableTag("RUINED_STRUCTURAL_PANEL_TAG");
	}

	public static void InitClamp(GameItem item, bool isReverse)
	{
		InitFixedComponent(item);
		item.EnableTag(isReverse ? "RUINED_REVERSE_CLAMP_TAG" : "RUINED_CLAMP_TAG");
	}

	public static void InitReinforcedPanel(GameItem item)
	{
		InitFixedComponent(item);
		item.EnableTag("RUINED_REINFORCED_PANEL_TAG");
		item.mayActivateSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => false;
		item.maySelectSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => false;
		item.mayStackItemFunc = (GameItem _, GameItem _) => false;
		item.mayItemTargetItemFunc = (GameItem _, GameItem _) => false;
	}

	public static void InitAntiTamper(GameItem item)
	{
		InitFixedComponent(item);
		item.EnableTag("RUINED_ANTI_TAMPER_TAG");
		item.EnableTag("RUINED_ANTI_TAMPER_POWERED_TAG");
	}

	public static int GetWireLinks(GameItem wire)
	{
		return wire.GetTagReadonly("RUINED_WIRE_LINKS_INT").GetInt();
	}

	public static bool IsWireLinkable(GameItem item)
	{
		if (IsRemoved(item))
		{
			return false;
		}
		if (item.IsTag("RUINED_REINFORCED_PANEL_TAG"))
		{
			return false;
		}
		return true;
	}

	public static bool HasCellBackdrop(GameItem item)
	{
		if (!item.IsTag("RUINED_WIRE_TAG") && !item.IsTag("RUINED_SCREW_TAG") && !item.IsTag("RUINED_ACCESS_PANEL_TAG") && !item.IsTag("RUINED_STRUCTURAL_PANEL_TAG"))
		{
			return item.IsTag("RUINED_CARD_SWIPER_TAG");
		}
		return true;
	}

	private static void OnPuzzleItemPlaced(GameItem placed)
	{
		if (!IsWireLinkable(placed))
		{
			return;
		}
		LatchComponentBackdrop(placed);
		bool flag = placed.IsTag("RUINED_WIRE_TAG");
		foreach (GameItem item in placed.FindAdjacentType<GameItem>())
		{
			if (item != placed && IsWireLinkable(item))
			{
				if (flag)
				{
					LinkWireTowards(placed, item);
				}
				if (item.IsTag("RUINED_WIRE_TAG"))
				{
					LinkWireTowards(item, placed);
				}
			}
		}
	}

	private static void LatchComponentBackdrop(GameItem placed)
	{
		if (!HasCellBackdrop(placed) || !(placed.parentInventory is GameGridInventory gameGridInventory))
		{
			return;
		}
		GameItem machine = GraphUtils.FindParentType<GameItem>(gameGridInventory);
		GridShape modifiedShape = placed.modifiedShape;
		for (int i = modifiedShape.minY; i <= modifiedShape.maxY; i++)
		{
			for (int j = modifiedShape.minX; j <= modifiedShape.maxX; j++)
			{
				if (modifiedShape.Get(j, i) == 1)
				{
					StampBackdropCell(gameGridInventory, machine, j, i);
				}
			}
		}
	}

	private static void StampBackdropCell(GameGridInventory grid, GameItem machine, int x, int y)
	{
		if (!grid.HasCellBackdrop(x, y))
		{
			grid.SetCellBackdrop(x, y, RenderHandler.LoadFromAtlas("Items/items_broken_machine", "rm_background"));
			if (machine != null)
			{
				RecordBackdropCell(machine, grid.identifier, x, y);
			}
		}
	}

	private static void RecordBackdropCell(GameItem machine, string gridId, int x, int y)
	{
		string text = gridId + ":" + x + "," + y;
		string @string = machine.GetTagReadonly("RUINED_BACKDROP_CELLS_STRING").GetString();
		string updated = (string.IsNullOrEmpty(@string) ? text : (@string + ";" + text));
		machine.ModifyTag("RUINED_BACKDROP_CELLS_STRING", delegate(TagState state)
		{
			state.Enable().SetString(updated);
		});
	}

	private static void LoadBackdropCells(GameItem machine)
	{
		string @string = machine.GetTagReadonly("RUINED_BACKDROP_CELLS_STRING").GetString();
		if (string.IsNullOrEmpty(@string))
		{
			return;
		}
		Sprite sprite = RenderHandler.LoadFromAtlas("Items/items_broken_machine", "rm_background");
		string[] array = @string.Split(';');
		foreach (string text in array)
		{
			int num = text.IndexOf(':');
			if (num >= 0)
			{
				string[] array2 = text.Substring(num + 1).Split(',');
				if (array2.Length == 2 && int.TryParse(array2[0], out var result) && int.TryParse(array2[1], out var result2))
				{
					FindGrid(machine, text.Substring(0, num))?.SetCellBackdrop(result, result2, sprite);
				}
			}
		}
	}

	private static int GetTouchingSides(GameItem wire, GameItem neighbor)
	{
		return GetTouchingSides(wire.modifiedShape, neighbor.modifiedShape);
	}

	private static int GetTouchingSides(GridShape mine, GridShape other)
	{
		int num = 0;
		for (int i = mine.minY; i <= mine.maxY; i++)
		{
			for (int j = mine.minX; j <= mine.maxX; j++)
			{
				if (mine.Get(j, i) == 1)
				{
					if (IsSolidCell(other, j, i - 1))
					{
						num |= 1;
					}
					if (IsSolidCell(other, j, i + 1))
					{
						num |= 2;
					}
					if (IsSolidCell(other, j - 1, i))
					{
						num |= 4;
					}
					if (IsSolidCell(other, j + 1, i))
					{
						num |= 8;
					}
				}
			}
		}
		return num;
	}

	private static bool IsSolidCell(GridShape shape, int x, int y)
	{
		if (x < shape.minX || x > shape.maxX || y < shape.minY || y > shape.maxY)
		{
			return false;
		}
		return shape.Get(x, y) == 1;
	}

	private static void LinkWireTowards(GameItem wire, GameItem neighbor)
	{
		LatchWireLinks(wire, GetTouchingSides(wire, neighbor));
	}

	private static void LatchWireLinks(GameItem wire, int sides)
	{
		if (sides == 0)
		{
			return;
		}
		int links = GetWireLinks(wire);
		if ((links | sides) != links)
		{
			wire.ModifyTag("RUINED_WIRE_LINKS_INT", delegate(TagState state)
			{
				state.Enable().SetInt(links | sides);
			});
			ApplyWireSprite(wire);
		}
	}

	private static int GetSidesTowardCell(GameItem wire, int cellX, int cellY)
	{
		GridShape modifiedShape = wire.modifiedShape;
		int num = 0;
		for (int i = modifiedShape.minY; i <= modifiedShape.maxY; i++)
		{
			for (int j = modifiedShape.minX; j <= modifiedShape.maxX; j++)
			{
				if (modifiedShape.Get(j, i) == 1)
				{
					if (cellX == j && cellY == i - 1)
					{
						num |= 1;
					}
					if (cellX == j && cellY == i + 1)
					{
						num |= 2;
					}
					if (cellX == j - 1 && cellY == i)
					{
						num |= 4;
					}
					if (cellX == j + 1 && cellY == i)
					{
						num |= 8;
					}
				}
			}
		}
		return num;
	}

	public static void ApplyWireSprite(GameItem wire)
	{
		string item = GetWireSprites(GetWireLinks(wire)).baseSprite;
		wire.SetSpriteQuick("Items/items_broken_machine", item);
		wire.Validate();
	}

	private static List<ItemSpriteModifier> GetWireOverlays(GameItem wire)
	{
		string[] item = GetWireSprites(GetWireLinks(wire)).overlays;
		if (item.Length == 0)
		{
			return null;
		}
		List<ItemSpriteModifier> list = new List<ItemSpriteModifier>();
		string[] array = item;
		foreach (string name in array)
		{
			list.Add(new ItemSpriteModifier(RenderHandler.LoadFromAtlas("Items/items_broken_machine", name), Vector2.zero, 0, isFlipped: false, 0, haveMask: false, Color.white));
		}
		return list;
	}

	private static (string baseSprite, string[] overlays) GetWireSprites(int links)
	{
		return links switch
		{
			1 => (baseSprite: "rm_wire_vertical_upper", overlays: noWireOverlays), 
			2 => (baseSprite: "rm_wire_vertical_lower", overlays: noWireOverlays), 
			4 => (baseSprite: "rm_wire_horizontal_left", overlays: noWireOverlays), 
			8 => (baseSprite: "rm_wire_horizontal_right", overlays: noWireOverlays), 
			3 => (baseSprite: "rm_wire_vertical", overlays: noWireOverlays), 
			12 => (baseSprite: "rm_wire_horizontal", overlays: noWireOverlays), 
			6 => (baseSprite: "rm_wire_left_lower", overlays: noWireOverlays), 
			10 => (baseSprite: "rm_wire_right_lower", overlays: noWireOverlays), 
			5 => (baseSprite: "rm_wire_left_upper", overlays: noWireOverlays), 
			9 => (baseSprite: "rm_wire_right_upper", overlays: noWireOverlays), 
			7 => (baseSprite: "rm_wire_vertical", overlays: new string[1] { "rm_wire_horizontal_left" }), 
			11 => (baseSprite: "rm_wire_vertical", overlays: new string[1] { "rm_wire_horizontal_right" }), 
			13 => (baseSprite: "rm_wire_horizontal", overlays: new string[1] { "rm_wire_vertical_upper" }), 
			14 => (baseSprite: "rm_wire_horizontal", overlays: new string[1] { "rm_wire_vertical_lower" }), 
			15 => (baseSprite: "rm_wire_vertical", overlays: new string[2] { "rm_wire_horizontal_left", "rm_wire_horizontal_right" }), 
			_ => (baseSprite: "rm_wire_horizontal", overlays: noWireOverlays), 
		};
	}

	public static HashSet<GameItem> GetConnectedComponents(GameItem start)
	{
		HashSet<GameItem> hashSet = new HashSet<GameItem> { start };
		Queue<GameItem> queue = new Queue<GameItem>();
		queue.Enqueue(start);
		while (queue.Count > 0)
		{
			GameItem gameItem = queue.Dequeue();
			if (gameItem != start && !gameItem.IsTag("RUINED_WIRE_TAG"))
			{
				continue;
			}
			foreach (GameItem item in gameItem.FindAdjacentType<GameItem>())
			{
				if (hashSet.Add(item))
				{
					queue.Enqueue(item);
				}
			}
		}
		hashSet.Remove(start);
		return hashSet;
	}

	public static bool IsReceivingPower(GameItem component)
	{
		foreach (GameItem connectedComponent in GetConnectedComponents(component))
		{
			if (connectedComponent.IsTag("power_source_item") && connectedComponent.GetTagReadonly("power_source_item_energy").GetInt() > 0)
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsAntiTamperPowered(GameItem device)
	{
		return IsReceivingPower(device);
	}

	public static bool IsClampEngaged(GameItem clamp)
	{
		if (clamp.IsTag("RUINED_DISARMED_TAG"))
		{
			return false;
		}
		if (clamp.parentInventory == null)
		{
			return false;
		}
		if (clamp.IsTag("RUINED_CLAMP_TAG"))
		{
			return IsReceivingPower(clamp);
		}
		if (clamp.IsTag("RUINED_REVERSE_CLAMP_TAG"))
		{
			return !IsReceivingPower(clamp);
		}
		return false;
	}

	public static bool IsAntiTamperArmed(GameItem device)
	{
		if (!device.IsTag("RUINED_ANTI_TAMPER_TAG"))
		{
			return false;
		}
		if (device.IsTag("RUINED_DISARMED_TAG"))
		{
			return false;
		}
		if (device.parentInventory == null)
		{
			return false;
		}
		return IsAntiTamperPowered(device);
	}

	public static void SendDisarmSignal(GameItem source)
	{
		foreach (GameItem connectedComponent in GetConnectedComponents(source))
		{
			connectedComponent.EnableTag("RUINED_DISARMED_TAG");
			ApplyAntiTamperSprite(connectedComponent);
		}
	}

	public static void ApplyAntiTamperSprite(GameItem device)
	{
		if (device != null && device.IsTag("RUINED_ANTI_TAMPER_TAG") && (!(device is GameItemElement gameItemElement) || !gameItemElement.IsDestroyed()))
		{
			string text = (IsAntiTamperArmed(device) ? "rm_anti_tamper_armed" : "rm_anti_tamper_disarmed");
			if (!text.Equals(device.spritePath) || !"Items/items_broken_machine".Equals(device.spriteAtlasPath))
			{
				device.SetSpriteQuick("Items/items_broken_machine", text);
			}
		}
	}

	public static void RefreshAntiTamperSprites(GameInventory grid, GameItem moved = null)
	{
		ApplyAntiTamperSprite(moved);
		if (grid == null)
		{
			return;
		}
		foreach (GameItem item in new List<GameItem>(grid.childItems))
		{
			if (item != moved)
			{
				ApplyAntiTamperSprite(item);
			}
		}
	}

	public static List<GameItem> GetTriggeredAntiTampers(GameItem component)
	{
		List<GameItem> list = new List<GameItem>();
		if (isResolvingTamper)
		{
			return list;
		}
		if (component.parentInventory == null)
		{
			return list;
		}
		foreach (GameItem item in new List<GameItem>(component.parentInventory.childItems))
		{
			if (item != component && IsAntiTamperArmed(item) && GetConnectedComponents(item).Contains(component))
			{
				list.Add(item);
			}
		}
		return list;
	}

	public static bool FireAntiTampers(List<GameItem> devices)
	{
		if (devices == null || devices.Count == 0)
		{
			return false;
		}
		if (isResolvingTamper)
		{
			return false;
		}
		HashSet<GameItem> hashSet = new HashSet<GameItem>();
		foreach (GameItem device in devices)
		{
			if (!IsAntiTamperArmed(device))
			{
				continue;
			}
			foreach (GameItem connectedComponent in GetConnectedComponents(device))
			{
				if (!connectedComponent.IsTag("RUINED_REINFORCED_PANEL_TAG") && !IsRemoved(connectedComponent))
				{
					hashSet.Add(connectedComponent);
				}
			}
			hashSet.Add(device);
		}
		if (hashSet.Count == 0)
		{
			return false;
		}
		isResolvingTamper = true;
		try
		{
			foreach (GameItem item in hashSet)
			{
				item.Destroy();
			}
		}
		finally
		{
			isResolvingTamper = false;
		}
		return true;
	}

	public static bool TryTamper(GameItem component)
	{
		return FireAntiTampers(GetTriggeredAntiTampers(component));
	}

	public static string DescribeFreeze(GameItem item)
	{
		bool flag = false;
		bool flag2 = false;
		foreach (GameItem item2 in item.FindAdjacentType<GameItem>())
		{
			if (IsInstalledScrew(item2))
			{
				flag = true;
			}
			if (IsLockedSwiper(item2))
			{
				flag2 = true;
			}
		}
		if (flag && flag2)
		{
			return LocHelper.GetLocalizedMechanicOrDefault("mech_rm_freeze_both", "a screw and a locked card swiper");
		}
		if (flag2)
		{
			return LocHelper.GetLocalizedMechanicOrDefault("mech_rm_freeze_swiper", "a locked card swiper");
		}
		return LocHelper.GetLocalizedMechanicOrDefault("mech_rm_freeze_screw", "a screw");
	}

	public static bool IsFrozenInPlace(GameItem item)
	{
		foreach (GameItem item2 in item.FindAdjacentType<GameItem>())
		{
			if (IsInstalledScrew(item2))
			{
				return true;
			}
			if (IsLockedSwiper(item2))
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsPinnedInPlace(GameItem item)
	{
		if (IsFrozenInPlace(item))
		{
			return true;
		}
		foreach (GameItem item2 in item.FindAdjacentType<GameItem>())
		{
			if (IsClampEngaged(item2))
			{
				return true;
			}
		}
		return false;
	}

	public static void SetupPuzzleGrid(GameGridInventory grid)
	{
		grid.mayInventoryRemoveItemFunc = (GameItem item, GameInventory _) => !IsPinnedInPlace(item);
		grid.mayInventoryAddItemFunc = (GameItem item, GameInventory inv) => !item.IsTag("RUINED_MACHINE_V2_TAG") && ContainerHelper.CanContainerStoredItem(item, inv);
		grid.canActivateSlotItemFunc = (GameItem item, GameInventory _, SlotMarker _) => !IsFrozenInPlace(item);
		grid.onSlotAddItemEndFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(grid.onSlotAddItemEndFunc, (Action<GameItem, GameInventory, SlotMarker>)delegate(GameItem item, GameInventory _, SlotMarker _)
		{
			OnPuzzleItemPlaced(item);
		});
		grid.onSlotAddItemEndFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(grid.onSlotAddItemEndFunc, (Action<GameItem, GameInventory, SlotMarker>)delegate(GameItem item, GameInventory inv, SlotMarker _)
		{
			RefreshAntiTamperSprites(inv, item);
		});
		List<GameItem> pendingTamper = null;
		grid.onSlotRemoveItemFunc = delegate(GameItem item, GameInventory _, SlotMarker _)
		{
			MarkTampered(item);
			pendingTamper = GetTriggeredAntiTampers(item);
		};
		grid.onSlotRemoveItemLateFunc = delegate(GameItem item, GameInventory inv, SlotMarker _)
		{
			List<GameItem> devices = pendingTamper;
			pendingTamper = null;
			FireAntiTampers(devices);
			RefreshAntiTamperSprites(inv, item);
		};
	}

	public static void MarkTampered(GameItem component)
	{
		if (!isClearingStrays && component.parentInventory != null)
		{
			GameItem gameItem = GraphUtils.FindParentType<GameItem>(component);
			if (gameItem != null && gameItem.IsTag("RUINED_MACHINE_V2_TAG") && gameItem.EnableTag("RUINED_MACHINE_TAMPERED_TAG"))
			{
				gameItem.unitValue = 0L;
			}
		}
	}

	public static GameInventory GetYieldInventory(GameItem component)
	{
		GameItem gameItem = GraphUtils.FindParentType<GameItem>(component);
		if (gameItem != null && gameItem.IsTag("RUINED_MACHINE_V2_TAG") && gameItem.parentInventory != null)
		{
			return gameItem.parentInventory;
		}
		return component.parentInventory;
	}

	public static void OnScrewdriverUsed(GameItem target, GameItem tool)
	{
		if (target.IsTag("RUINED_ANTI_TAMPER_TAG"))
		{
			ExtractAntiTamper(target, tool);
		}
		else
		{
			if (!IsInstalledScrew(target))
			{
				return;
			}
			MarkTampered(target);
			if (!TryTamper(target))
			{
				GameInventory yieldInventory = GetYieldInventory(target);
				MarkRemoved(target);
				if (yieldInventory != null && RNG.Roll(25))
				{
					GiveYield(tool, yieldInventory, "nuts_metal");
				}
				EmporiumAudioPlayer.Instance.ratchet.Play();
			}
		}
	}

	public static void OnAntiTamperExtracted(GameItem device)
	{
		ExtractAntiTamper(device, null);
	}

	private static void ExtractAntiTamper(GameItem device, GameItem tool)
	{
		MarkTampered(device);
		List<GameItem> triggeredAntiTampers = GetTriggeredAntiTampers(device);
		if (IsAntiTamperArmed(device))
		{
			triggeredAntiTampers.Add(device);
		}
		if (!FireAntiTampers(triggeredAntiTampers))
		{
			GameInventory yieldInventory = GetYieldInventory(device);
			device.Destroy();
			if (yieldInventory != null)
			{
				GiveYield(tool, yieldInventory, "common_electronic");
			}
			EmporiumAudioPlayer.Instance.ratchet.Play();
		}
	}

	public static void OnWireCutterUsed(GameItem wire, GameItem tool)
	{
		if (!wire.IsTag("RUINED_WIRE_TAG"))
		{
			return;
		}
		MarkTampered(wire);
		List<GameItem> triggeredAntiTampers = GetTriggeredAntiTampers(wire);
		GameInventory yieldInventory = GetYieldInventory(wire);
		wire.Destroy();
		bool flag = FireAntiTampers(triggeredAntiTampers);
		foreach (GameItem item in triggeredAntiTampers)
		{
			if (item.parentInventory == null)
			{
				flag = true;
			}
		}
		if (!flag)
		{
			if (yieldInventory != null && RNG.Roll(35))
			{
				GiveYield(tool, yieldInventory, "wire");
			}
			EmporiumAudioPlayer.Instance.wirecutter.Play();
		}
	}

	public static void OnWireSpoolerUsed(GameItem wire, GameItem tool)
	{
		if (!wire.IsTag("RUINED_WIRE_TAG"))
		{
			return;
		}
		MarkTampered(wire);
		List<GameItem> run = GetWireRun(wire);
		List<GameItem> triggeredAntiTampers = GetTriggeredAntiTampers(wire);
		GameInventory yieldInventory = GetYieldInventory(wire);
		RunWithoutTamper(delegate
		{
			foreach (GameItem item in run)
			{
				item.Destroy();
			}
		});
		if (FireAntiTampers(triggeredAntiTampers))
		{
			return;
		}
		if (yieldInventory != null)
		{
			for (int i = 0; i < run.Count; i++)
			{
				if (RNG.Roll(35))
				{
					GiveYield(tool, yieldInventory, "wire");
				}
			}
		}
		EmporiumAudioPlayer.Instance.wirecutter.Play();
	}

	public static List<GameItem> GetWireRun(GameItem start)
	{
		List<GameItem> list = new List<GameItem> { start };
		if (start.parentInventory == null)
		{
			return list;
		}
		for (int i = 0; i < list.Count; i++)
		{
			foreach (GameItem item in list[i].FindAdjacentType<GameItem>())
			{
				if (item.IsTag("RUINED_WIRE_TAG") && !list.Contains(item))
				{
					list.Add(item);
				}
			}
		}
		return list;
	}

	public static void OnWelderUsed(GameItem panel, GameItem tool)
	{
		if (!panel.IsTag("RUINED_STRUCTURAL_PANEL_TAG"))
		{
			return;
		}
		MarkTampered(panel);
		if (!TryTamper(panel))
		{
			GameInventory yieldInventory = GetYieldInventory(panel);
			panel.Destroy();
			if (yieldInventory != null)
			{
				GiveYield(tool, yieldInventory, "scrap_metal");
			}
			EmporiumAudioPlayer.Instance.welder.Play();
		}
	}

	private static void GiveYield(GameItem tool, GameInventory yieldInventory, string identifier)
	{
		GameItem gameItem = DirectoryMaster.Item(identifier);
		if (!MaterialCompactorHelper.TryAbsorb(tool, gameItem))
		{
			GraphUtils.EmporiumTryAdd(yieldInventory, gameItem);
		}
	}

	public static List<(string id, int count)> GetDismantleYield(GameItem machine)
	{
		int num = 1 + Mathf.Clamp(GetSize(machine), 0, 2);
		List<(string, int)> list = new List<(string, int)>();
		(string, int)[] dISMANTLE_YIELD = DISMANTLE_YIELD;
		for (int i = 0; i < dISMANTLE_YIELD.Length; i++)
		{
			var (item, num2) = dISMANTLE_YIELD[i];
			list.Add((item, num2 * num));
		}
		return list;
	}

	public static bool CanDismantleWith(GameItem tool, GameItem machine)
	{
		if (tool == null || machine == null || !machine.IsTag("RUINED_MACHINE_V2_TAG"))
		{
			return false;
		}
		if (!tool.IsID("welder") && !tool.IsID("scrap_compactor"))
		{
			return false;
		}
		if (machine.parentInventory == null || !GeneralHelper.IsItemOwned(tool, machine))
		{
			return false;
		}
		for (GameItem gameItem = GraphUtils.FindParentType<GameItem>(tool); gameItem != null; gameItem = GraphUtils.FindParentType<GameItem>(gameItem))
		{
			if (gameItem == machine)
			{
				return false;
			}
		}
		return true;
	}

	public static bool HasUnopenedSection(GameItem machine)
	{
		if (!machine.IsTag("RUINED_MACHINE_POPULATED_TAG"))
		{
			return true;
		}
		if (!machine.IsTag("RUINED_MACHINE_REVEALED_TAG"))
		{
			return true;
		}
		if (machine.IsTag("RUINED_CACHE_REVEALED_TAG"))
		{
			return false;
		}
		GameGridInventory gameGridInventory = FindGrid(machine, "rm_internal_grid");
		if (gameGridInventory == null)
		{
			return false;
		}
		foreach (GameItem childItem in gameGridInventory.childItems)
		{
			if (childItem.IsTag("RUINED_ACCESS_PANEL_TAG") && !IsRemoved(childItem))
			{
				return true;
			}
		}
		return false;
	}

	public static long GetLeftoverValue(GameItem machine)
	{
		long num = 0L;
		string[] array = new string[3] { "rm_external_grid", "rm_internal_grid", "rm_cache_grid" };
		foreach (string gridId in array)
		{
			GameGridInventory gameGridInventory = FindGrid(machine, gridId);
			if (gameGridInventory == null)
			{
				continue;
			}
			foreach (GameItem childItem in gameGridInventory.childItems)
			{
				if (!childItem.IsTag("RUINED_COMPONENT_TAG"))
				{
					num += childItem.GetBaseValue() * Math.Max(1, childItem.unitCount);
				}
			}
		}
		return num;
	}

	public static void RequestDismantle(GameItem machine, GameItem tool)
	{
		if (!CanDismantleWith(tool, machine))
		{
			return;
		}
		string text = null;
		long leftoverValue = GetLeftoverValue(machine);
		if (HasUnopenedSection(machine))
		{
			text = LocHelper.GetLocalizedMechanicOrDefault("mech_rm_dismantle_confirm_sealed", "A section of this Ruined Machine was never opened. If you dismantle it now, everything still inside will be destroyed with it. Are you sure you want to do that?");
		}
		else if (leftoverValue > 50)
		{
			text = LocHelper.GetLocalizedMechanicOrDefault("mech_rm_dismantle_confirm_value", "This Ruined Machine still holds items worth about {0} Credits. If you dismantle it, they will be destroyed with it. Are you sure you want to do that?", leftoverValue);
		}
		if (text == null)
		{
			Dismantle(machine, tool);
			return;
		}
		GenericConfirmationUIManager.Instance.OpenPanel(text, LocHelper.GetLocalizedMainMenu("yes"), LocHelper.GetLocalizedMainMenu("no"), delegate
		{
			GenericConfirmationUIManager.Instance.ClosePanel();
			Dismantle(machine, tool);
		}, delegate
		{
			GenericConfirmationUIManager.Instance.ClosePanel();
		});
	}

	public static void Dismantle(GameItem machine, GameItem tool)
	{
		if (!CanDismantleWith(tool, machine))
		{
			return;
		}
		GameInventory parentInventory = machine.parentInventory;
		List<(string id, int count)> dismantleYield = GetDismantleYield(machine);
		RunWithoutTamper(delegate
		{
			machine.Destroy();
		});
		foreach (var item3 in dismantleYield)
		{
			string item = item3.id;
			int item2 = item3.count;
			for (int i = 0; i < item2; i++)
			{
				GiveYield(tool, parentInventory, item);
			}
		}
		EmporiumAudioPlayer.Instance.welder.Play();
	}

	public static void RunWithoutTamper(Action action)
	{
		bool flag = isResolvingTamper;
		isResolvingTamper = true;
		try
		{
			action();
		}
		finally
		{
			isResolvingTamper = flag;
		}
	}

	public static bool HasPartsLeft(GameItem machine)
	{
		if (!machine.IsTag("RUINED_MACHINE_POPULATED_TAG"))
		{
			return true;
		}
		return FindNextAutoPart(machine) != null;
	}

	public static AutoStripStep StripNextPart(GameItem machine)
	{
		EnsurePopulatedForAutoStrip(machine);
		GameItem part = FindNextAutoPart(machine);
		if (part == null)
		{
			return null;
		}
		MarkTampered(part);
		AutoStripStep step = new AutoStripStep();
		RunWithoutTamper(delegate
		{
			StripAutoPart(machine, part, step);
		});
		return step;
	}

	private static void StripAutoPart(GameItem machine, GameItem part, AutoStripStep step)
	{
		if (!part.IsTag("RUINED_COMPONENT_TAG"))
		{
			step.loot = part;
		}
		else if (IsInstalledScrew(part))
		{
			MarkRemoved(part);
			step.yieldId = "nuts_metal";
			step.yieldChance = 25f;
		}
		else if (part.IsTag("RUINED_STRUCTURAL_PANEL_TAG"))
		{
			part.Destroy();
			step.yieldId = "scrap_metal";
			step.yieldChance = 100f;
		}
		else if (part.IsTag("RUINED_WIRE_TAG"))
		{
			part.Destroy();
			step.yieldId = "wire";
			step.yieldChance = 35f;
		}
		else if (part.IsTag("RUINED_ANTI_TAMPER_TAG"))
		{
			part.Destroy();
			step.yieldId = "common_electronic";
			step.yieldChance = 100f;
		}
		else if (IsLockedSwiper(part))
		{
			LockHelper.UnlockContainer(part);
		}
		else if (part.IsTag("RUINED_ACCESS_PANEL_TAG"))
		{
			bool num = part.parentInventory != null && "rm_internal_grid".Equals(part.parentInventory.identifier);
			MarkRemoved(part);
			step.yieldId = "scrap_metal";
			step.yieldChance = 100f;
			if (num)
			{
				RevealCache(machine);
			}
			else
			{
				RevealInternal(machine);
			}
		}
		else
		{
			part.Destroy();
		}
	}

	private static void EnsurePopulatedForAutoStrip(GameItem machine)
	{
		if (machine.IsTag("RUINED_MACHINE_POPULATED_TAG"))
		{
			return;
		}
		if (machine.GetTagReadonly("RUINED_INTRO_STEP_INT").GetInt() == 0)
		{
			machine.ModifyTag("RUINED_INTRO_STEP_INT", delegate(TagState state)
			{
				state.Enable().SetInt(-1);
			});
		}
		machine.EnableTag("RUINED_MACHINE_POPULATED_TAG");
		GameGridInventory gameGridInventory = FindGrid(machine, "rm_external_grid");
		if (gameGridInventory != null)
		{
			PopulateSection(machine, gameGridInventory, GetSize(machine), isInternal: false);
		}
	}

	private static GameItem FindNextAutoPart(GameItem machine)
	{
		GameItem gameItem = FindNextAutoPart(FindGrid(machine, "rm_external_grid"));
		if (gameItem == null && machine.IsTag("RUINED_MACHINE_REVEALED_TAG"))
		{
			gameItem = FindNextAutoPart(FindGrid(machine, "rm_internal_grid"));
		}
		if (gameItem == null && machine.IsTag("RUINED_CACHE_REVEALED_TAG"))
		{
			gameItem = FindNextAutoPart(FindGrid(machine, "rm_cache_grid"));
		}
		return gameItem;
	}

	private static GameItem FindNextAutoPart(GameGridInventory grid)
	{
		if (grid == null)
		{
			return null;
		}
		GameItem gameItem = null;
		int num = int.MaxValue;
		foreach (GameItem childItem in grid.childItems)
		{
			int autoPartRank = GetAutoPartRank(childItem);
			if (autoPartRank >= 0 && (gameItem == null || autoPartRank < num || (autoPartRank == num && (childItem.modifiedShape.minY < gameItem.modifiedShape.minY || (childItem.modifiedShape.minY == gameItem.modifiedShape.minY && childItem.modifiedShape.minX < gameItem.modifiedShape.minX)))))
			{
				gameItem = childItem;
				num = autoPartRank;
			}
		}
		return gameItem;
	}

	private static int GetAutoPartRank(GameItem item)
	{
		if (!item.IsTag("RUINED_COMPONENT_TAG"))
		{
			return 5;
		}
		if (IsRemoved(item))
		{
			return -1;
		}
		if (item.IsTag("RUINED_REINFORCED_PANEL_TAG"))
		{
			return -1;
		}
		if (item.IsTag("RUINED_SCREW_TAG"))
		{
			return 0;
		}
		if (item.IsTag("RUINED_STRUCTURAL_PANEL_TAG"))
		{
			return 1;
		}
		if (item.IsTag("RUINED_WIRE_TAG"))
		{
			return 2;
		}
		if (item.IsTag("RUINED_ANTI_TAMPER_TAG"))
		{
			return 3;
		}
		if (item.IsTag("RUINED_CARD_SWIPER_TAG"))
		{
			if (!IsLockedSwiper(item))
			{
				return -1;
			}
			return 4;
		}
		if (item.IsTag("RUINED_ACCESS_PANEL_TAG"))
		{
			return 7;
		}
		return 6;
	}

	public static void OnAccessPanelActivated(GameItem panel)
	{
		PryAccessPanel(panel, null);
	}

	public static void PryAccessPanel(GameItem panel, GameItem tool)
	{
		if (IsRemoved(panel))
		{
			return;
		}
		MarkTampered(panel);
		if (TryTamper(panel))
		{
			return;
		}
		GameInventory yieldInventory = GetYieldInventory(panel);
		GameItem gameItem = GraphUtils.FindParentType<GameItem>(panel);
		MarkRemoved(panel);
		if (yieldInventory != null)
		{
			GiveYield(tool, yieldInventory, "scrap_metal");
		}
		EmporiumAudioPlayer.Instance.ratchet2.Play();
		if (gameItem != null && gameItem.IsTag("RUINED_MACHINE_V2_TAG"))
		{
			if (panel.parentInventory != null && "rm_internal_grid".Equals(panel.parentInventory.identifier))
			{
				RevealCache(gameItem);
			}
			else
			{
				RevealInternal(gameItem);
			}
		}
	}

	public static void RevealInternal(GameItem machine)
	{
		if (!machine.IsTag("RUINED_MACHINE_REVEALED_TAG"))
		{
			machine.EnableTag("RUINED_MACHINE_REVEALED_TAG");
			GameGridInventory gameGridInventory = FindGrid(machine, "rm_internal_grid");
			if (gameGridInventory != null)
			{
				ApplyInternalFloor(machine, gameGridInventory);
				PopulateSection(machine, gameGridInventory, GetSize(machine), isInternal: true);
			}
		}
	}

	private static void MoveStraysOut(GameItem machine, GameGridInventory grid)
	{
		if (machine == null || machine.parentInventory == null)
		{
			return;
		}
		List<GameItem> list = new List<GameItem>(grid.childItems);
		if (list.Count == 0)
		{
			return;
		}
		isClearingStrays = true;
		try
		{
			foreach (GameItem item in list)
			{
				GraphUtils.EmporiumTryAdd(machine.parentInventory, item);
			}
		}
		finally
		{
			isClearingStrays = false;
		}
	}

	public static void PopulateSection(GameItem machine, GameGridInventory grid, int size, bool isInternal)
	{
		if (!isInternal)
		{
			MoveStraysOut(machine, grid);
		}
		string tagName = (isInternal ? "RUINED_LAYOUT_INTERNAL_STRING" : "RUINED_LAYOUT_EXTERNAL_STRING");
		string text = (isInternal ? "internal" : "external");
		string @string = machine.GetTagReadonly(tagName).GetString();
		RuinedMachineLayout ruinedMachineLayout = null;
		if (!"generated".Equals(@string))
		{
			if (!string.IsNullOrEmpty(@string))
			{
				ruinedMachineLayout = RuinedMachineLayouts.Find(size, text, @string);
				if (ruinedMachineLayout == null)
				{
					Debug.LogWarning("[RuinedMachine] forced layout '" + @string + "' not found for " + GetSizeName(size) + " " + text + ", generating instead");
				}
			}
			else
			{
				ruinedMachineLayout = RuinedMachineLayouts.FindIntro(text, ClaimIntroStep(machine, size, isInternal));
				if (ruinedMachineLayout == null && RNG.Roll(20))
				{
					ruinedMachineLayout = RuinedMachineLayouts.PickRandom(size, text);
				}
			}
		}
		if (ruinedMachineLayout != null && !RuinedMachineLayouts.IsBuildable(ruinedMachineLayout))
		{
			ruinedMachineLayout = null;
		}
		if (ruinedMachineLayout != null)
		{
			RuinedMachineLayouts.Apply(grid, ruinedMachineLayout, size);
		}
		else if (isInternal)
		{
			PopulateInternalGrid(grid, size);
		}
		else
		{
			PopulateExternalGrid(grid, size);
		}
		string result = ((ruinedMachineLayout != null) ? ruinedMachineLayout.id : "generated");
		machine.ModifyTag(tagName, delegate(TagState state)
		{
			state.Enable().SetString(result);
		});
	}

	private static int ClaimIntroStep(GameItem machine, int size, bool isInternal)
	{
		int @int = machine.GetTagReadonly("RUINED_INTRO_STEP_INT").GetInt();
		if (@int != 0)
		{
			return @int;
		}
		if (isInternal || size != 0 || PlayerStore.Instance == null)
		{
			return 0;
		}
		int next = PlayerStore.Instance.ruinedMachineIntroOpened + 1;
		if (next > RuinedMachineLayouts.IntroStepCount())
		{
			return 0;
		}
		PlayerStore.Instance.ruinedMachineIntroOpened = next;
		machine.ModifyTag("RUINED_INTRO_STEP_INT", delegate(TagState state)
		{
			state.Enable().SetInt(next);
		});
		return next;
	}

	private static void ApplyInternalFloor(GameItem machine, GameGridInventory internalGrid)
	{
		bool flag = machine.IsTag("RUINED_MACHINE_REVEALED_TAG");
		internalGrid.SetBackgroundSprite("Items/items_broken_machine", flag ? "rm_component_background" : "rm_reinforced_panel");
	}

	public static void RevealCache(GameItem machine)
	{
		if (!machine.IsTag("RUINED_CACHE_REVEALED_TAG"))
		{
			machine.EnableTag("RUINED_CACHE_REVEALED_TAG");
			ApplyCacheVisibility(machine);
			GameGridInventory gameGridInventory = FindGrid(machine, "rm_cache_grid");
			if (gameGridInventory != null)
			{
				PopulateCache(gameGridInventory, GetCacheScore(machine), GetSize(machine));
			}
		}
	}

	public static int GetCacheScore(GameItem machine)
	{
		return 1 + GetSize(machine) + GetCacheLockScore(machine.GetTagReadonly("RUINED_CACHE_LOCK_STRING").GetString());
	}

	public static int GetCacheLockScore(string lockId)
	{
		return lockId switch
		{
			"LOCK_ID_SER" => 1, 
			"LOCK_ID_ENG" => 2, 
			"LOCK_ID_MED" => 2, 
			"LOCK_ID_SEC" => 3, 
			"LOCK_ID_COMMAND" => 4, 
			_ => 0, 
		};
	}

	private static void ApplyCacheVisibility(GameItem machine)
	{
		if (!(machine.contentWindow?.childElement is MachineryPanelRow machineryPanelRow) || machineryPanelRow.GetPanel(2) == null)
		{
			Debug.LogWarning("[RuinedMachine] cache panel not found on " + machine.identifier + ": the window layout is not the expected row");
			return;
		}
		bool flag = machine.IsTag("RUINED_CACHE_REVEALED_TAG");
		machineryPanelRow.GetPanel(2).SetHidden(!flag);
		machine.contentWindow.Validate();
	}

	public static List<GameItem> RollCacheLoot(int score, int size)
	{
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		if (RNG.Roll(0.1f * (float)score))
		{
			list.Add("system_capped_neural_core");
		}
		if (RNG.Roll(0.2f * (float)score))
		{
			list.Add("module_extractor_advanced");
		}
		if (RNG.Roll(0.2f * (float)score))
		{
			list.Add("turbo_booster_adv");
		}
		if (RNG.Roll(0.2f * (float)score))
		{
			list.Add("module_programmer");
		}
		if (RNG.Roll(1f * (float)score))
		{
			list.Add("energy_credit_breeder");
		}
		if (RNG.Roll(1f * (float)score))
		{
			list.Add("module_bay_expansion_kit");
		}
		if (RNG.Roll(2f * (float)score))
		{
			list.Add("energy_credit_ext");
		}
		if (RNG.Roll(5 * score))
		{
			list.Add("module_extractor");
		}
		if (RNG.Roll(2.5f * (float)score))
		{
			list.Add(ModuleHelper.GetRandomModuleId());
		}
		if (RNG.Roll(5 * score))
		{
			list.Add("random_node");
		}
		list2.Add("turbo_booster");
		list2.Add("turbo_booster");
		list2.Add("turbo_booster");
		list2.Add("common_electronic");
		list2.Add("common_electronic");
		list2.Add("common_electronic");
		List<GameItem> list3 = new List<GameItem>();
		int num = 2 + 2 * size;
		List<string> list4 = new List<string>();
		foreach (string item in list)
		{
			if (list4.Count >= num)
			{
				break;
			}
			list4.Add(item);
		}
		for (int num2 = list2.Count - 1; num2 > 0; num2--)
		{
			int randomInt = RNG.GetRandomInt(0, num2);
			int index = num2;
			List<string> list5 = list2;
			int index2 = randomInt;
			string text = list2[randomInt];
			string text2 = list2[num2];
			string text4 = (list2[index] = text);
			text4 = (list5[index2] = text2);
		}
		int num3 = 0;
		while (list4.Count < num && num3 < list2.Count)
		{
			list4.Add(list2[num3]);
			num3++;
		}
		foreach (string item2 in list4)
		{
			GameItem gameItem = ItemSpawner.Spawn(item2);
			if (gameItem == null)
			{
				Debug.LogWarning("[RuinedMachine] cache loot id not found: " + item2);
			}
			else
			{
				list3.Add(gameItem);
			}
		}
		return list3;
	}

	public static void PopulateCache(GameGridInventory cacheGrid, int score, int size)
	{
		foreach (GameItem item in RollCacheLoot(score, size))
		{
			if (item == null)
			{
				Debug.LogWarning("[RuinedMachine] cache loot spawned null");
				continue;
			}
			PlaceAtRandomPosition(cacheGrid, item);
			if (item.parentInventory != cacheGrid)
			{
				Debug.LogWarning("[RuinedMachine] cache " + cacheGrid.inventoryShape.width + "x" + cacheGrid.inventoryShape.height + " could not fit " + item.identifier + " (" + item.modifiedShape.width + "x" + item.modifiedShape.height + ")");
				item.Destroy();
			}
		}
	}

	private static GameGridInventory FindGrid(GameItem machine, string gridId)
	{
		foreach (GameGridInventory item in GraphUtils.FindAllChildrenType<GameGridInventory>(machine))
		{
			if (gridId.Equals(item.identifier))
			{
				return item;
			}
		}
		return null;
	}

	public static GameItem CreateSmallRuinedMachine()
	{
		return CreateRuinedMachine(0);
	}

	public static GameItem CreateMediumRuinedMachine()
	{
		return CreateRuinedMachine(1);
	}

	public static GameItem CreateLargeRuinedMachine()
	{
		return CreateRuinedMachine(2);
	}

	public static int GetSize(GameItem machine)
	{
		return machine.GetTagReadonly("RUINED_MACHINE_SIZE_INT").GetInt();
	}

	public static int GetMachinePrice(int size)
	{
		return MACHINE_VALUES[Mathf.Clamp(size, 0, MACHINE_VALUES.Length - 1)];
	}

	public static (int width, int height) GetGridSize(int size)
	{
		return (width: 9 + size, height: 7 + size);
	}

	public static string GetSizeName(int size)
	{
		return size switch
		{
			0 => LocHelper.GetLocalizedMechanicOrDefault("mech_rm_size_small", "Small"), 
			1 => LocHelper.GetLocalizedMechanicOrDefault("mech_rm_size_medium", "Medium"), 
			2 => LocHelper.GetLocalizedMechanicOrDefault("mech_rm_size_large", "Large"), 
			_ => size.ToString(), 
		};
	}

	private static GameItem CreateRuinedMachine(int size)
	{
		(PixelWindow, GameGridInventory, GameGridInventory, GameGridInventory) tuple = CreateRuinedMachineWindow(9 + size, 7 + size, GetLayoutParams(size).cacheWidth);
		PixelWindow item2 = tuple.Item1;
		GameGridInventory externalGrid = tuple.Item2;
		GameGridInventory internalGrid = tuple.Item3;
		GameGridInventory cacheGrid = tuple.Item4;
		string[] array = MACHINE_SPRITES[size];
		GameItem machine = ItemDirectory.CreateEmptyItem().SetContentWindow(item2).SetSpriteAndShape("Items/items_broken_machine", array[RNG.GetRandomInt(0, array.Length - 1)]);
		machine.name = LocHelper.GetLocalizedOrDefault("Item", "item_ruined_machine_name", "Ruined Machine ({0})", GetSizeName(size));
		machine.shortDescription = GetMachineDescription(size);
		machine.unitValue = MACHINE_VALUES[size];
		machine.EnableTag("CONTAINER_TAG");
		machine.EnableTag("NESTABLE_DEVICE_TAG");
		machine.EnableTag("RUINED_MACHINE_V2_TAG");
		machine.EnableTag("IS_UNLOAD_DISABLED_TAG");
		GameItem gameItem = machine;
		gameItem.onLoaded = (Action<GameItem>)Delegate.Combine(gameItem.onLoaded, (Action<GameItem>)delegate(GameItem loaded)
		{
			loaded.RemoveGameItemType("MACHINE");
			loaded.EnableTag("NESTABLE_DEVICE_TAG");
			LoadGridShapes(loaded);
			LoadBackdropCells(loaded);
			ApplyInternalFloor(loaded, internalGrid);
			ApplyCacheVisibility(loaded);
		});
		machine.ModifyTag("RUINED_MACHINE_SIZE_INT", delegate(TagState state)
		{
			state.Enable().SetInt(size);
		});
		machine.ModifyTag("RUINED_MACHINE_TIER_INT", delegate(TagState state)
		{
			state.Enable().SetInt(1 + size);
		});
		AudioHelper.InitMetalMachine(machine);
		SetupPuzzleGrid(externalGrid);
		SetupPuzzleGrid(internalGrid);
		Func<GameItem, GameInventory, bool> internalMayRemove = internalGrid.mayInventoryRemoveItemFunc;
		Func<GameItem, GameInventory, bool> internalMayAdd = internalGrid.mayInventoryAddItemFunc;
		internalGrid.mayInventoryRemoveItemFunc = (GameItem item, GameInventory inv) => machine.IsTag("RUINED_MACHINE_REVEALED_TAG") && internalMayRemove(item, inv);
		Func<GameItem, bool> isAlreadyInside = (GameItem item) => !isClearingStrays && (item.parentInventory == externalGrid || item.parentInventory == internalGrid || item.parentInventory == cacheGrid);
		externalGrid.EnableTag("NO_HOPPER_INVENTORY_TAG");
		internalGrid.EnableTag("NO_HOPPER_INVENTORY_TAG");
		cacheGrid.EnableTag("NO_HOPPER_INVENTORY_TAG");
		internalGrid.mayInventoryAddItemFunc = (GameItem item, GameInventory inv) => machine.IsTag("RUINED_MACHINE_REVEALED_TAG") && isAlreadyInside(item) && internalMayAdd(item, inv);
		Func<GameItem, GameInventory, bool> externalMayAdd = externalGrid.mayInventoryAddItemFunc;
		externalGrid.mayInventoryAddItemFunc = (GameItem item, GameInventory inv) => isAlreadyInside(item) && externalMayAdd(item, inv);
		cacheGrid.mayInventoryRemoveItemFunc = (GameItem _, GameInventory _) => machine.IsTag("RUINED_CACHE_REVEALED_TAG");
		cacheGrid.mayInventoryAddItemFunc = (GameItem item, GameInventory inv) => machine.IsTag("RUINED_CACHE_REVEALED_TAG") && isAlreadyInside(item) && !item.IsTag("RUINED_MACHINE_V2_TAG") && ContainerHelper.CanContainerStoredItem(item, inv);
		machine.mayActivateSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => false;
		item2.openCallback = (Action)Delegate.Combine(item2.openCallback, (Action)delegate
		{
			if (!machine.IsTag("RUINED_MACHINE_POPULATED_TAG") && GeneralHelper.IsItemOwned(machine))
			{
				machine.EnableTag("RUINED_MACHINE_POPULATED_TAG");
				PopulateSection(machine, externalGrid, size, isInternal: false);
			}
		});
		return machine;
	}

	private static (PixelWindow, GameGridInventory, GameGridInventory, GameGridInventory) CreateRuinedMachineWindow(int gridWidth, int gridHeight, int cacheWidth)
	{
		GameGridInventory gameGridInventory = new GameGridInventory(gridWidth, gridHeight);
		GameGridInventory gameGridInventory2 = new GameGridInventory(gridWidth, gridHeight);
		GameGridInventory gameGridInventory3 = new GameGridInventory(cacheWidth, gridHeight);
		gameGridInventory.identifier = "rm_external_grid";
		gameGridInventory2.identifier = "rm_internal_grid";
		gameGridInventory3.identifier = "rm_cache_grid";
		gameGridInventory.SetBackgroundSprite("Items/items_broken_machine", "rm_component_background");
		gameGridInventory2.SetBackgroundSprite("Items/items_broken_machine", "rm_reinforced_panel");
		gameGridInventory3.SetBackgroundSprite("Items/items_broken_machine", "rm_background");
		gameGridInventory.SetSolidSprite("Items/items_broken_machine", "rm_reinforced_panel");
		gameGridInventory2.SetSolidSprite("Items/items_broken_machine", "rm_reinforced_panel");
		PixelWindow pixelWindow = MachineHelper.CreateMachineryWindow(true, MachineHelper.Panel(LocHelper.GetLocalizedUIOrDefault("ui_rm_section_external", "External"), gameGridInventory, "external", styleInventories: false), MachineHelper.Panel(LocHelper.GetLocalizedUIOrDefault("ui_rm_section_internal", "Internal"), gameGridInventory2, "internal", styleInventories: false), MachineHelper.Panel(LocHelper.GetLocalizedUIOrDefault("ui_rm_section_cache", "Cache"), gameGridInventory3, "cache", styleInventories: false));
		((MachineryPanelRow)pixelWindow.childElement).GetPanel(2).SetHidden(hidden: true);
		return (pixelWindow, gameGridInventory, gameGridInventory2, gameGridInventory3);
	}

	public static LayoutParams GetLayoutParams(int size)
	{
		switch (size)
		{
		case 2:
		{
			LayoutParams result = default(LayoutParams);
			result.guards = 2;
			result.trunkMin = 2;
			result.trunkMax = 4;
			result.feedMax = 4;
			result.externalPlatingMin = 4;
			result.externalPlatingMax = 6;
			result.externalModuleChance = 32;
			result.prizeModuleChance = 35;
			result.platingChance = 100;
			result.platingMax = 3;
			result.electronicsMin = 3;
			result.electronicsMax = 4;
			result.salvageChance = 33;
			result.screwPairsMax = 5;
			result.chargePercentMin = 25;
			result.chargePercentMax = 38;
			result.extendedCellChance = 100;
			result.cacheWidth = 4;
			result.cacheChance = 100;
			result.cacheSwiperChance = 66;
			result.doubleFeedChance = 66;
			result.powerBusChance = 50;
			return result;
		}
		case 1:
		{
			LayoutParams result = default(LayoutParams);
			result.guards = 1;
			result.trunkMin = 2;
			result.trunkMax = 4;
			result.feedMax = 4;
			result.externalPlatingMin = 3;
			result.externalPlatingMax = 5;
			result.externalModuleChance = 20;
			result.prizeModuleChance = 42;
			result.platingChance = 75;
			result.platingMax = 2;
			result.electronicsMin = 2;
			result.electronicsMax = 2;
			result.salvageChance = 33;
			result.screwPairsMax = 4;
			result.chargePercentMin = 23;
			result.chargePercentMax = 46;
			result.extendedCellChance = 50;
			result.cacheWidth = 3;
			result.cacheChance = 50;
			result.cacheSwiperChance = 33;
			result.doubleFeedChance = 33;
			result.powerBusChance = 0;
			return result;
		}
		default:
		{
			LayoutParams result = default(LayoutParams);
			result.guards = 1;
			result.trunkMin = 1;
			result.trunkMax = 3;
			result.feedMax = 3;
			result.externalPlatingMin = 2;
			result.externalPlatingMax = 4;
			result.externalModuleChance = 12;
			result.prizeModuleChance = 38;
			result.platingChance = 50;
			result.platingMax = 2;
			result.electronicsMin = 1;
			result.electronicsMax = 1;
			result.salvageChance = 16;
			result.screwPairsMax = 3;
			result.chargePercentMin = 4;
			result.chargePercentMax = 21;
			result.extendedCellChance = 0;
			result.cacheWidth = 2;
			result.cacheChance = 25;
			result.cacheSwiperChance = 0;
			result.doubleFeedChance = 0;
			result.powerBusChance = 0;
			return result;
		}
		}
	}

	public static void PopulateExternalGrid(GameGridInventory grid, int size)
	{
		LayoutParams layoutParams = GetLayoutParams(size);
		int width = grid.inventoryShape.width;
		int height = grid.inventoryShape.height;
		GameItem gameItem = DirectoryMaster.Item("rm_access_panel");
		int width2 = gameItem.modifiedShape.width;
		int height2 = gameItem.modifiedShape.height;
		int num = (width - width2) / 2;
		int num2 = (height - height2) / 2;
		if (!TryPlaceAt(grid, gameItem, num, num2))
		{
			TryPlacePacked(grid, gameItem);
		}
		(int, int)[] array = new(int, int)[4]
		{
			(num - 1, num2 + (height2 - 1) / 2),
			(num + width2, num2 + (height2 - 1) / 2),
			(num + (width2 - 1) / 2, num2 - 1),
			(num + (width2 - 1) / 2, num2 + height2)
		};
		for (int i = 0; i < array.Length; i++)
		{
			(int, int) tuple = array[i];
			int item = tuple.Item1;
			int item2 = tuple.Item2;
			GameItem gameItem2 = DirectoryMaster.Item("rm_screw_set");
			if (!TryPlaceAt(grid, gameItem2, item, item2))
			{
				gameItem2.Destroy();
			}
		}
		int randomInt = RNG.GetRandomInt(layoutParams.externalPlatingMin, layoutParams.externalPlatingMax);
		for (int j = 0; j < randomInt; j++)
		{
			PlaceAtRandomPosition(grid, DirectoryMaster.Item("rm_structural_panel"));
		}
		if (RNG.Roll(layoutParams.externalModuleChance))
		{
			PlaceAtRandomPosition(grid, ItemSpawner.Spawn(ModuleHelper.GetRandomModuleId()));
		}
		SealEmptyCells(grid);
	}

	private static List<GameItem> BuildWireRun(GameGridInventory grid, GameItem start, int length, List<(int, int)> reservedCells = null, List<GameItem> avoid = null)
	{
		List<GameItem> list = new List<GameItem>();
		GameItem target = start;
		for (int i = 0; i < length; i++)
		{
			GameItem gameItem = DirectoryMaster.Item("rm_wire_set");
			if (!TryPlaceAdjacentTo(grid, gameItem, target, reservedCells, avoid))
			{
				gameItem.Destroy();
				break;
			}
			list.Add(gameItem);
			target = gameItem;
		}
		return list;
	}

	private static GameItem RunTail(GameItem start, List<GameItem> run)
	{
		if (run.Count <= 0)
		{
			return start;
		}
		return run[run.Count - 1];
	}

	private static List<GameItem> AllDevices(List<Guard> guards)
	{
		List<GameItem> list = new List<GameItem>();
		foreach (Guard guard in guards)
		{
			list.Add(guard.device);
		}
		return list;
	}

	private static List<GameItem> AllNetworks(List<Guard> guards, Guard except = null)
	{
		List<GameItem> list = new List<GameItem>();
		foreach (Guard guard in guards)
		{
			if (guard != except)
			{
				list.AddRange(guard.network);
			}
		}
		return list;
	}

	private static bool TryPlaceAgainstTrunk(GameGridInventory grid, GameItem item, List<GameItem> trunk, List<GameItem> avoidDevices, List<(int, int)> reservedCells, bool preferTail = false)
	{
		List<GameItem> list = new List<GameItem>(trunk);
		if (preferTail && list.Count > 0)
		{
			GameItem gameItem = list[list.Count - 1];
			if (TryPlaceAdjacentTo(grid, item, gameItem, reservedCells, avoidDevices))
			{
				return true;
			}
			list.Remove(gameItem);
		}
		while (list.Count > 0)
		{
			GameItem randomElement = RNG.GetRandomElement(list);
			list.Remove(randomElement);
			if (TryPlaceAdjacentTo(grid, item, randomElement, reservedCells, avoidDevices))
			{
				return true;
			}
		}
		return false;
	}

	private static void PlaceReward(GameGridInventory grid, GameItem reward, Guard guard, List<GameItem> avoidDevices, List<(int, int)> reservedCells)
	{
		if ((!RNG.Roll(75) || !TryPlaceAgainstTrunk(grid, reward, guard.trunk, avoidDevices, reservedCells)) && (guard.prize == null || !TryPlaceAdjacentTo(grid, reward, guard.prize, reservedCells, avoidDevices)))
		{
			PlaceAtRandomPosition(grid, reward, reservedCells, avoidDevices);
			if (reward.parentInventory != grid)
			{
				reward.Destroy();
			}
		}
	}

	public static bool TryPlaceAt(GameGridInventory grid, GameItem item, int x, int y, int orientation = 0, bool flipped = false)
	{
		return TryPlaceShape(grid, item, TransformedShape(item, x, y, orientation, flipped));
	}

	private static bool TryPlaceShape(GameGridInventory grid, GameItem item, GridShape moved)
	{
		if (moved.minX < 0 || moved.minY < 0)
		{
			return false;
		}
		if (moved.maxX >= grid.inventoryShape.width)
		{
			return false;
		}
		if (moved.maxY >= grid.inventoryShape.height)
		{
			return false;
		}
		foreach (GameItem childItem in grid.childItems)
		{
			if (childItem.modifiedShape.Intersects(moved))
			{
				return false;
			}
		}
		item.modifiedShape = moved;
		grid.UncheckedAccept(item);
		return true;
	}

	private static GridShape TransformedShape(GameItem item, int x, int y, int orientation, bool flipped)
	{
		return new GridShapeBuilder(item.modifiedShape).SetTransform(x, y, flipped, orientation).Build();
	}

	private static List<(int orientation, bool flipped)> GetPlacementTransforms(GameItem item)
	{
		List<(int, bool)> list = new List<(int, bool)> { (0, false) };
		if (item.modifiedShape.width == 1 && item.modifiedShape.height == 1)
		{
			return list;
		}
		List<(int, bool)> list2 = new List<(int, bool)>();
		for (int i = 0; i < 4; i++)
		{
			list2.Add((i, false));
			list2.Add((i, true));
		}
		list2.Remove((0, false));
		while (list2.Count > 0)
		{
			(int, bool) randomElement = RNG.GetRandomElement(list2);
			list2.Remove(randomElement);
			list.Add(randomElement);
		}
		return list;
	}

	private static List<(int x, int y)> GetSolidOffsets(GridShape shape)
	{
		List<(int, int)> list = new List<(int, int)>();
		for (int i = shape.minY; i <= shape.maxY; i++)
		{
			for (int j = shape.minX; j <= shape.maxX; j++)
			{
				if (shape.Get(j, i) == 1)
				{
					list.Add((j - shape.minX, i - shape.minY));
				}
			}
		}
		for (int num = list.Count - 1; num > 0; num--)
		{
			int randomInt = RNG.GetRandomInt(0, num);
			List<(int, int)> list2 = list;
			int index = num;
			List<(int, int)> list3 = list;
			int index2 = randomInt;
			(int, int) tuple = list[randomInt];
			(int, int) tuple2 = list[num];
			(int, int) tuple4 = (list2[index] = tuple);
			tuple4 = (list3[index2] = tuple2);
		}
		return list;
	}

	public static void PopulateInternalGrid(GameGridInventory grid, int size)
	{
		LayoutParams layoutParams = GetLayoutParams(size);
		List<(int, int)> reservedCells = new List<(int, int)>();
		List<Guard> list = new List<Guard>();
		bool flag = layoutParams.guards >= 2 && RNG.Roll(layoutParams.powerBusChance);
		List<GameItem> list2 = new List<GameItem>();
		for (int i = 0; i < layoutParams.guards; i++)
		{
			Guard guard = new Guard();
			List<GameItem> list3 = AllNetworks(list);
			List<GameItem> list4 = new List<GameItem>(list3);
			foreach (Guard item2 in list)
			{
				list4.Add(item2.prize);
			}
			guard.device = DirectoryMaster.Item("rm_anti_tamper_powered");
			if (flag && i == 1)
			{
				list2 = BuildWireRun(grid, list[0].device, 1 + RNG.GetRandomInt(0, 1), reservedCells);
				List<GameItem> avoid = new List<GameItem>
				{
					list[0].device,
					list[0].prize
				};
				if (list2.Count == 0 || !TryPlaceAdjacentTo(grid, guard.device, RunTail(list[0].device, list2), reservedCells, avoid))
				{
					list[0].trunk.AddRange(list2);
					list[0].network.AddRange(list2);
					list2.Clear();
					flag = false;
					GiveOwnFeed(grid, list[0], layoutParams, reservedCells);
					PlaceAtRandomPosition(grid, guard.device, reservedCells, list4);
				}
			}
			else
			{
				PlaceAtRandomPosition(grid, guard.device, reservedCells, list4);
			}
			if (guard.device.parentInventory != grid)
			{
				guard.device.Destroy();
				break;
			}
			guard.network.Add(guard.device);
			guard.trunk = BuildWireRun(grid, guard.device, RNG.GetRandomInt(layoutParams.trunkMin, layoutParams.trunkMax), reservedCells, list3);
			guard.network.AddRange(guard.trunk);
			List<GameItem> list5 = AllDevices(list);
			list5.Add(guard.device);
			guard.prize = SpawnPrize(layoutParams);
			if (!TryPlaceAgainstTrunk(grid, guard.prize, guard.trunk, list5, reservedCells, preferTail: true) && !TryPlaceAdjacentTo(grid, guard.prize, guard.device, reservedCells, list3))
			{
				PlaceAtRandomPosition(grid, guard.prize, reservedCells, list5);
			}
			if (RNG.Roll(75))
			{
				ModuleHelper.SetModuleStuck(guard.prize);
			}
			if (flag)
			{
				guard.onBus = true;
				list.Add(guard);
				continue;
			}
			guard.doubleFeed = RNG.Roll(layoutParams.doubleFeedChance);
			if (guard.doubleFeed)
			{
				guard.feedRun = BuildWireRun(grid, guard.device, 1, reservedCells, list3);
				if (guard.feedRun.Count == 0)
				{
					guard.doubleFeed = false;
				}
				else if (RNG.Roll(50))
				{
					List<GameItem> list6 = new List<GameItem>(list3) { guard.device };
					list6.AddRange(guard.trunk);
					guard.feedRun.AddRange(BuildWireRun(grid, guard.feedRun[0], 1, reservedCells, list6));
				}
			}
			else
			{
				guard.feedRun = BuildWireRun(grid, guard.device, RollWireRunLength(layoutParams.feedMax), reservedCells, list3);
			}
			guard.network.AddRange(guard.feedRun);
			list.Add(guard);
		}
		if (list.Count == 0)
		{
			return;
		}
		if (flag && list.Count < 2)
		{
			flag = false;
			list[0].trunk.AddRange(list2);
			list[0].network.AddRange(list2);
			list2.Clear();
			GiveOwnFeed(grid, list[0], layoutParams, reservedCells);
		}
		if (flag)
		{
			foreach (Guard item3 in list)
			{
				item3.network.AddRange(list2);
			}
		}
		List<GameItem> collection = AllDevices(list);
		if (flag)
		{
			PlacePowerBus(grid, list, list2, layoutParams, reservedCells);
		}
		foreach (Guard item4 in list)
		{
			if (item4.onBus)
			{
				continue;
			}
			List<GameItem> list7 = AllNetworks(list, item4);
			if (item4.doubleFeed)
			{
				PlaceDoubleFeed(grid, item4, layoutParams, list7, reservedCells);
				continue;
			}
			GameItem gameItem = RunTail(item4.device, item4.feedRun);
			GameItem gameItem2 = SpawnPowerCell(layoutParams);
			bool flag2 = TryPlaceAdjacentTo(grid, gameItem2, gameItem, reservedCells, list7);
			if (!flag2 && gameItem != item4.device)
			{
				flag2 = TryPlaceAdjacentTo(grid, gameItem2, item4.device, reservedCells, list7);
			}
			if (flag2)
			{
				item4.battery = gameItem2;
				item4.network.Add(gameItem2);
			}
			else
			{
				gameItem2.Destroy();
			}
		}
		FeedDarkGuards(grid, list, layoutParams, reservedCells);
		foreach (Guard item5 in list)
		{
			if (!RNG.Roll(layoutParams.platingChance))
			{
				continue;
			}
			int randomInt = RNG.GetRandomInt(1, layoutParams.platingMax);
			for (int j = 0; j < randomInt; j++)
			{
				GameItem gameItem3 = DirectoryMaster.Item("rm_structural_panel");
				if (!TryPlaceAdjacentTo(grid, gameItem3, item5.prize, reservedCells))
				{
					gameItem3.Destroy();
				}
			}
		}
		List<GameItem> list8 = new List<GameItem>();
		if (RNG.Roll(layoutParams.cacheChance))
		{
			List<GameItem> list9 = AllNetworks(list);
			GameItem gameItem4 = DirectoryMaster.Item("rm_access_panel_small");
			PlaceAtRandomPosition(grid, gameItem4, reservedCells, list9);
			if (gameItem4.parentInventory == grid)
			{
				list8.Add(gameItem4);
				if (RNG.Roll(layoutParams.cacheSwiperChance))
				{
					List<GameItem> list10 = new List<GameItem>(list9);
					foreach (Guard item6 in list)
					{
						list10.Add(item6.prize);
					}
					string lockId = RollCacheLockId();
					GameItem gameItem5 = DirectoryMaster.Item("rm_card_swiper");
					SetCardSwiperLock(gameItem5, lockId);
					if (TryPlaceAdjacentTo(grid, gameItem5, gameItem4, reservedCells, list10))
					{
						list8.Add(gameItem5);
						GraphUtils.FindParentType<GameItem>(grid)?.ModifyTag("RUINED_CACHE_LOCK_STRING", delegate(TagState state)
						{
							state.Enable().SetString(lockId);
						});
					}
					else
					{
						gameItem5.Destroy();
					}
				}
			}
			else
			{
				gameItem4.Destroy();
			}
		}
		List<GameItem> list11 = new List<GameItem>(collection);
		list11.AddRange(list8);
		int randomInt2 = RNG.GetRandomInt(layoutParams.electronicsMin, layoutParams.electronicsMax);
		for (int k = 0; k < randomInt2; k++)
		{
			string identifier = (RNG.Roll(20) ? "turbo_booster" : "common_electronic");
			PlaceReward(grid, DirectoryMaster.Item(identifier), RNG.GetRandomElement(list), list11, reservedCells);
		}
		if (RNG.Roll(layoutParams.salvageChance))
		{
			PlaceRewardModule(grid, DirectoryMaster.Item("system_module_corrupt"), RNG.GetRandomElement(list), list11, reservedCells);
		}
		if (RNG.Roll(layoutParams.salvageChance))
		{
			PlaceRewardModule(grid, DirectoryMaster.Item("system_module_ruined"), RNG.GetRandomElement(list), list11, reservedCells);
		}
		int num = RNG.GetRandomInt(0, layoutParams.screwPairsMax) * 2;
		for (int l = 0; l < num; l++)
		{
			Guard randomElement = RNG.GetRandomElement(list);
			GameItem gameItem6 = ((RNG.Roll(50) && randomElement.battery != null) ? randomElement.battery : randomElement.prize);
			List<GameItem> list12 = AllNetworks(list);
			list12.Remove(gameItem6);
			GameItem item = DirectoryMaster.Item("rm_screw_set");
			if (!TryPlaceAdjacentTo(grid, item, gameItem6, reservedCells, list12))
			{
				PlaceAtRandomPosition(grid, item, reservedCells, list12);
			}
		}
		SealEmptyCells(grid, reservedCells);
	}

	private static GameItem SpawnPrize(LayoutParams layout)
	{
		if (RNG.Roll(layout.prizeModuleChance))
		{
			return ItemSpawner.Spawn(ModuleHelper.GetRandomModuleId());
		}
		return DirectoryMaster.Item(RNG.Roll(50) ? "system_module_corrupt" : "system_module_ruined");
	}

	private static void GiveOwnFeed(GameGridInventory grid, Guard guard, LayoutParams layout, List<(int, int)> reservedCells)
	{
		guard.onBus = false;
		guard.doubleFeed = false;
		guard.feedRun = BuildWireRun(grid, guard.device, RollWireRunLength(layout.feedMax), reservedCells);
		guard.network.AddRange(guard.feedRun);
	}

	private static void PlacePowerBus(GameGridInventory grid, List<Guard> guards, List<GameItem> hub, LayoutParams layout, List<(int, int)> reservedCells)
	{
		List<GameItem> list = new List<GameItem>();
		foreach (Guard guard in guards)
		{
			list.Add(guard.device);
			list.AddRange(guard.trunk);
		}
		List<GameItem> list2 = new List<GameItem>(list);
		list2.AddRange(hub);
		GameItem gameItem = DirectoryMaster.Item("rm_wire_set");
		if (!TryPlaceAdjacentTo(grid, gameItem, RNG.GetRandomElement(hub), reservedCells, list))
		{
			gameItem.Destroy();
			return;
		}
		List<GameItem> list3 = new List<GameItem> { gameItem };
		if (RNG.Roll(50))
		{
			list3.AddRange(BuildWireRun(grid, gameItem, 1, reservedCells, list2));
		}
		GameItem start = list3[list3.Count - 1];
		int num = 2 + RNG.GetRandomInt(0, 1);
		for (int i = 0; i < num; i++)
		{
			List<GameItem> list4 = BuildWireRun(grid, start, RNG.GetRandomInt(0, 1), reservedCells, list2);
			list3.AddRange(list4);
			GameItem gameItem2 = SpawnPowerCell(layout);
			if (TryPlaceAdjacentTo(grid, gameItem2, RunTail(start, list4), reservedCells, list2))
			{
				list3.Add(gameItem2);
				foreach (Guard guard2 in guards)
				{
					if (guard2.battery == null)
					{
						guard2.battery = gameItem2;
					}
				}
			}
			else
			{
				gameItem2.Destroy();
			}
		}
		foreach (Guard guard3 in guards)
		{
			guard3.network.AddRange(list3);
		}
	}

	private static void PlaceDoubleFeed(GameGridInventory grid, Guard guard, LayoutParams layout, List<GameItem> otherNetworks, List<(int, int)> reservedCells)
	{
		List<GameItem> list = new List<GameItem>(otherNetworks) { guard.device };
		list.AddRange(guard.trunk);
		GameItem start = RunTail(guard.device, guard.feedRun);
		int num = 0;
		for (int i = 0; i < 2; i++)
		{
			List<GameItem> list2 = BuildWireRun(grid, start, RNG.GetRandomInt(0, 1), reservedCells, list);
			guard.network.AddRange(list2);
			GameItem gameItem = SpawnPowerCell(layout);
			if (TryPlaceAdjacentTo(grid, gameItem, RunTail(start, list2), reservedCells, list))
			{
				guard.network.Add(gameItem);
				if (guard.battery == null)
				{
					guard.battery = gameItem;
				}
				num++;
			}
			else
			{
				gameItem.Destroy();
			}
		}
		guard.doubleFeed = num == 2;
	}

	private static void FeedDarkGuards(GameGridInventory grid, List<Guard> guards, LayoutParams layout, List<(int, int)> reservedCells)
	{
		foreach (Guard guard in guards)
		{
			if (IsReceivingPower(guard.device))
			{
				continue;
			}
			if (guard.onBus)
			{
				List<GameItem> list = new List<GameItem>();
				for (int num = guard.network.Count - 1; num >= 0; num--)
				{
					GameItem gameItem = guard.network[num];
					if (gameItem.IsTag("RUINED_WIRE_TAG") && !guard.trunk.Contains(gameItem))
					{
						list.Add(gameItem);
					}
				}
				List<GameItem> list2 = new List<GameItem>();
				foreach (Guard guard2 in guards)
				{
					if (!guard2.onBus)
					{
						list2.AddRange(guard2.network);
					}
				}
				GameItem gameItem2 = PlaceCellOnAny(grid, list, list2, layout, reservedCells);
				if (gameItem2 != null)
				{
					foreach (Guard guard3 in guards)
					{
						if (guard3.onBus)
						{
							guard3.network.Add(gameItem2);
							if (guard3.battery == null)
							{
								guard3.battery = gameItem2;
							}
						}
					}
					continue;
				}
			}
			List<GameItem> list3 = new List<GameItem>();
			for (int num2 = guard.feedRun.Count - 1; num2 >= 0; num2--)
			{
				list3.Add(guard.feedRun[num2]);
			}
			list3.Add(guard.device);
			for (int num3 = guard.trunk.Count - 1; num3 >= 0; num3--)
			{
				list3.Add(guard.trunk[num3]);
			}
			GameItem gameItem3 = PlaceCellOnAny(grid, list3, AllNetworks(guards, guard), layout, reservedCells);
			if (gameItem3 != null)
			{
				guard.network.Add(gameItem3);
				if (guard.battery == null)
				{
					guard.battery = gameItem3;
				}
				guard.doubleFeed = false;
			}
		}
	}

	private static GameItem PlaceCellOnAny(GameGridInventory grid, List<GameItem> targets, List<GameItem> avoid, LayoutParams layout, List<(int, int)> reservedCells)
	{
		if (targets.Count == 0)
		{
			return null;
		}
		GameItem gameItem = SpawnPowerCell(layout);
		foreach (GameItem target in targets)
		{
			if (TryPlaceAdjacentTo(grid, gameItem, target, reservedCells, avoid))
			{
				return gameItem;
			}
		}
		gameItem.Destroy();
		return null;
	}

	public static int CountPowerSources(GameItem device)
	{
		int num = 0;
		foreach (GameItem connectedComponent in GetConnectedComponents(device))
		{
			if (connectedComponent.IsTag("power_source_item") && connectedComponent.GetTagReadonly("power_source_item_energy").GetInt() > 0)
			{
				num++;
			}
		}
		return num;
	}

	private static GameItem SpawnPowerCell(LayoutParams layout)
	{
		GameItem gameItem = DirectoryMaster.Item(RNG.Roll(layout.extendedCellChance) ? "energy_credit_ext" : "energy_credit");
		SetCellChargePercent(gameItem, RNG.GetRandomInt(layout.chargePercentMin, layout.chargePercentMax));
		return gameItem;
	}

	public static void SetCellChargePercent(GameItem cell, int percent)
	{
		int @int = cell.GetTagReadonly("power_source_item_max_energy").GetInt();
		PowerHelper.SetPowerSourceAt(cell, Math.Max(1, @int * percent / 100));
	}

	public static void RollCellCharge(GameItem cell, int size)
	{
		LayoutParams layoutParams = GetLayoutParams(size);
		SetCellChargePercent(cell, RNG.GetRandomInt(layoutParams.chargePercentMin, layoutParams.chargePercentMax));
	}

	public static void RebuildGridArt(GameGridInventory grid)
	{
		List<GameItem> childItems = grid.childItems;
		grid.ClearCellBackdrops();
		Sprite sprite = RenderHandler.LoadFromAtlas("Items/items_broken_machine", "rm_background");
		foreach (GameItem item in childItems)
		{
			if (!HasCellBackdrop(item))
			{
				continue;
			}
			GridShape modifiedShape = item.modifiedShape;
			for (int i = modifiedShape.minY; i <= modifiedShape.maxY; i++)
			{
				for (int j = modifiedShape.minX; j <= modifiedShape.maxX; j++)
				{
					if (modifiedShape.Get(j, i) == 1)
					{
						grid.SetCellBackdrop(j, i, sprite);
					}
				}
			}
		}
		foreach (GameItem item2 in childItems)
		{
			if (!item2.IsTag("RUINED_WIRE_TAG"))
			{
				continue;
			}
			int num = 0;
			foreach (GameItem item3 in childItems)
			{
				if (item3 != item2 && IsWireLinkable(item3))
				{
					num |= GetTouchingSides(item2, item3);
				}
			}
			if (num != GetWireLinks(item2))
			{
				int links = num;
				item2.ModifyTag("RUINED_WIRE_LINKS_INT", delegate(TagState state)
				{
					state.Enable().SetInt(links);
				});
				ApplyWireSprite(item2);
			}
		}
	}

	private static int RollWireRunLength(int max)
	{
		int[] array = new int[5] { 35, 30, 20, 15, 10 };
		if (max > array.Length - 1)
		{
			max = array.Length - 1;
		}
		int num = 0;
		for (int i = 0; i <= max; i++)
		{
			num += array[i];
		}
		int num2 = RNG.GetRandomInt(0, num - 1);
		for (int j = 0; j <= max; j++)
		{
			if (num2 < array[j])
			{
				return j;
			}
			num2 -= array[j];
		}
		return max;
	}

	private static void PlaceAtRandomPosition(GameGridInventory grid, GameItem item, List<(int, int)> reservedCells = null, List<GameItem> avoid = null)
	{
		List<(int, bool)> placementTransforms = GetPlacementTransforms(item);
		for (int i = 0; i < 40; i++)
		{
			(int, bool) randomElement = RNG.GetRandomElement(placementTransforms);
			int item2 = randomElement.Item1;
			bool item3 = randomElement.Item2;
			GridShape gridShape = TransformedShape(item, 0, 0, item2, item3);
			int num = grid.inventoryShape.width - gridShape.globalWidth;
			int num2 = grid.inventoryShape.height - gridShape.globalHeight;
			if (num >= 0 && num2 >= 0)
			{
				GridShape gridShape2 = TransformedShape(item, RNG.GetRandomInt(0, num), RNG.GetRandomInt(0, num2), item2, item3);
				if (!CoversReservedCell(gridShape2, reservedCells) && !WouldTouch(gridShape2, avoid) && TryPlaceShape(grid, item, gridShape2))
				{
					return;
				}
			}
		}
		TryPlacePacked(grid, item, reservedCells);
	}

	private static bool TryPlacePacked(GameGridInventory grid, GameItem item, List<(int, int)> reservedCells = null)
	{
		foreach (var placementTransform in GetPlacementTransforms(item))
		{
			int item2 = placementTransform.orientation;
			bool item3 = placementTransform.flipped;
			GridShape gridShape = TransformedShape(item, 0, 0, item2, item3);
			int num = grid.inventoryShape.width - gridShape.globalWidth;
			int num2 = grid.inventoryShape.height - gridShape.globalHeight;
			for (int i = 0; i <= num2; i++)
			{
				for (int j = 0; j <= num; j++)
				{
					GridShape gridShape2 = TransformedShape(item, j, i, item2, item3);
					if (!CoversReservedCell(gridShape2, reservedCells) && TryPlaceShape(grid, item, gridShape2))
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	private static void PlaceRewardModule(GameGridInventory grid, GameItem rewardModule, Guard guard, List<GameItem> avoidDevices, List<(int, int)> reservedCells)
	{
		PlaceReward(grid, rewardModule, guard, avoidDevices, reservedCells);
		if (RNG.Roll(75))
		{
			ModuleHelper.SetModuleStuck(rewardModule);
		}
	}

	private static bool TryPlaceAdjacentTo(GameGridInventory grid, GameItem item, GameItem target, List<(int, int)> reservedCells = null, List<GameItem> avoid = null)
	{
		List<(int, bool)> placementTransforms = GetPlacementTransforms(item);
		List<(int, int)> freeAdjacentCells = GetFreeAdjacentCells(grid, target);
		while (freeAdjacentCells.Count > 0)
		{
			var (num, num2) = RNG.GetRandomElement(freeAdjacentCells);
			freeAdjacentCells.Remove((num, num2));
			foreach (var (orientation, flipped) in placementTransforms)
			{
				foreach (var solidOffset in GetSolidOffsets(TransformedShape(item, 0, 0, orientation, flipped)))
				{
					int item2 = solidOffset.x;
					int item3 = solidOffset.y;
					GridShape gridShape = TransformedShape(item, num - item2, num2 - item3, orientation, flipped);
					if (!CoversReservedCell(gridShape, reservedCells) && !WouldTouch(gridShape, avoid) && TryPlaceShape(grid, item, gridShape))
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	private static bool WouldTouch(GridShape shape, List<GameItem> others)
	{
		if (others == null || others.Count == 0)
		{
			return false;
		}
		foreach (GameItem other in others)
		{
			if (other.parentInventory != null && GetTouchingSides(shape, other.modifiedShape) != 0)
			{
				return true;
			}
		}
		return false;
	}

	private static bool CellTouchesAny(int x, int y, List<GameItem> items)
	{
		foreach (GameItem item in items)
		{
			if (item.parentInventory != null)
			{
				GridShape modifiedShape = item.modifiedShape;
				if (IsSolidCell(modifiedShape, x - 1, y) || IsSolidCell(modifiedShape, x + 1, y) || IsSolidCell(modifiedShape, x, y - 1) || IsSolidCell(modifiedShape, x, y + 1))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool IsFreeCell(GameGridInventory grid, int x, int y, List<(int, int)> reservedCells)
	{
		if (x < 0 || y < 0 || x >= grid.inventoryShape.width || y >= grid.inventoryShape.height)
		{
			return false;
		}
		if (reservedCells != null && reservedCells.Contains((x, y)))
		{
			return false;
		}
		return !IsCellOccupied(grid, x, y);
	}

	private static List<(int, int)> FindBatteryPocket(GameGridInventory grid, GameItem anchor, List<GameItem> network, List<(int, int)> reservedCells)
	{
		(int, int)[] array = new(int, int)[4]
		{
			(0, 1),
			(0, -1),
			(1, 0),
			(-1, 0)
		};
		List<((int, int), (int, int))> list = new List<((int, int), (int, int))>();
		foreach (var (num, num2) in GetFreeAdjacentCells(grid, anchor))
		{
			if (!IsFreeCell(grid, num, num2, reservedCells) || CellTouchesAny(num, num2, network))
			{
				continue;
			}
			(int, int)[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				(int, int) tuple2 = array2[i];
				int item = tuple2.Item1;
				int item2 = tuple2.Item2;
				int num3 = num + item;
				int num4 = num2 + item2;
				if (IsFreeCell(grid, num3, num4, reservedCells) && !CellTouchesAny(num3, num4, network))
				{
					list.Add(((num, num2), (num3, num4)));
				}
			}
		}
		if (list.Count == 0)
		{
			return null;
		}
		var (item3, item4) = RNG.GetRandomElement(list);
		return new List<(int, int)> { item3, item4 };
	}

	private static void WireSocket(GameItem feedWire, List<(int, int)> socket)
	{
		int num = 0;
		foreach (var item3 in socket)
		{
			int item = item3.Item1;
			int item2 = item3.Item2;
			num |= GetSidesTowardCell(feedWire, item, item2);
		}
		LatchWireLinks(feedWire, num);
	}

	private static bool CoversReservedCell(GridShape shape, List<(int, int)> reservedCells)
	{
		if (reservedCells == null)
		{
			return false;
		}
		foreach (var (x, y) in reservedCells)
		{
			if (IsSolidCell(shape, x, y))
			{
				return true;
			}
		}
		return false;
	}

	private static List<(int, int)> GetFreeAdjacentCells(GameGridInventory grid, GameItem item)
	{
		List<(int, int)> list = new List<(int, int)>();
		if (item.parentInventory != grid)
		{
			return list;
		}
		GridShape modifiedShape = item.modifiedShape;
		for (int i = modifiedShape.minY - 1; i <= modifiedShape.maxY + 1; i++)
		{
			for (int j = modifiedShape.minX - 1; j <= modifiedShape.maxX + 1; j++)
			{
				if (!IsSolidCell(modifiedShape, j, i) && (IsSolidCell(modifiedShape, j - 1, i) || IsSolidCell(modifiedShape, j + 1, i) || IsSolidCell(modifiedShape, j, i - 1) || IsSolidCell(modifiedShape, j, i + 1)) && j >= 0 && i >= 0 && j < grid.inventoryShape.width && i < grid.inventoryShape.height && !IsCellOccupied(grid, j, i))
				{
					list.Add((j, i));
				}
			}
		}
		return list;
	}

	private static bool IsCellOccupied(GameGridInventory grid, int x, int y)
	{
		foreach (GameItem childItem in grid.childItems)
		{
			if (childItem.modifiedShape.Intersects(x, y))
			{
				return true;
			}
		}
		return false;
	}

	public static void SealEmptyCells(GameGridInventory grid, List<(int, int)> reservedCells = null)
	{
		int width = grid.inventoryShape.width;
		int height = grid.inventoryShape.height;
		char[] array = new char[width * height];
		for (int i = 0; i < height; i++)
		{
			for (int j = 0; j < width; j++)
			{
				bool flag = IsCellOccupied(grid, j, i) || (reservedCells?.Contains((j, i)) ?? false);
				array[i * width + j] = (flag ? '0' : '1');
			}
		}
		string shapeString = new string(array);
		grid.SetShape(shapeString, width);
		GraphUtils.FindParentType<GameItem>(grid)?.ModifyTag("RUINED_SHAPE_" + grid.identifier, delegate(TagState state)
		{
			state.Enable().SetString(shapeString);
		});
	}

	private static void LoadGridShapes(GameItem machine)
	{
		foreach (GameGridInventory item in GraphUtils.FindAllChildrenType<GameGridInventory>(machine))
		{
			string @string = machine.GetTagReadonly("RUINED_SHAPE_" + item.identifier).GetString();
			if (!string.IsNullOrEmpty(@string) && @string.Length == item.inventoryShape.width * item.inventoryShape.height)
			{
				item.SetShape(@string, item.inventoryShape.width);
			}
		}
	}

	public static string GetKeycardName(string lockId)
	{
		return lockId switch
		{
			"LOCK_ID_SEC" => LocHelper.GetLocalizedItem("item_sec_keycard_name"), 
			"LOCK_ID_SCI" => LocHelper.GetLocalizedItem("item_sci_keycard_name"), 
			"LOCK_ID_COMMAND" => LocHelper.GetLocalizedItem("item_cmd_keycard_name"), 
			"LOCK_ID_MED" => LocHelper.GetLocalizedItem("item_med_keycard_name"), 
			"LOCK_ID_ENG" => LocHelper.GetLocalizedItem("item_eng_keycard_name"), 
			"LOCK_ID_SER" => LocHelper.GetLocalizedItem("item_ser_keycard_name"), 
			"LOCK_ID_SUP" => LocHelper.GetLocalizedItem("item_sup_keycard_name"), 
			_ => LocHelper.GetLocalizedMechanicOrDefault("mech_rm_keycard_generic", "keycard"), 
		};
	}

	public static void CreateRuinedMachineTooltip(RichTextBuilder builder, GameItem item)
	{
		if (item.IsTag("RUINED_MACHINE_V2_TAG"))
		{
			if (!item.IsTag("RUINED_MACHINE_REVEALED_TAG"))
			{
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_internal_sealed", "The internal section is sealed behind an access panel."), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
			}
			item.IsTag("RUINED_MACHINE_TAMPERED_TAG");
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_dismantle_hint", "You can dismantle it with a {0} for scrap. Anything left inside will be destroyed.", LocHelper.GetLocalizedItem("item_welder_name")), ignoreEmpty: true, RenderHandler.ColorPalette.LightOrange);
			builder.AddEmptyLine(14);
		}
		else
		{
			if (!item.IsTag("RUINED_COMPONENT_TAG") || IsRemoved(item))
			{
				return;
			}
			if (item.IsTag("RUINED_SCREW_TAG"))
			{
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_screw_info", "Pins every touching item in place: nothing next to it can be moved or activated."), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_screw_remove", "Remove with a {0}. Small chance to yield screws.", LocHelper.GetLocalizedItem("item_screwdriver_name")), ignoreEmpty: true, RenderHandler.ColorPalette.LightOrange);
			}
			else if (item.IsTag("RUINED_ACCESS_PANEL_TAG"))
			{
				bool flag = item.parentInventory != null && "rm_internal_grid".Equals(item.parentInventory.identifier);
				builder.AddLine(flag ? LocHelper.GetLocalizedMechanicOrDefault("mech_rm_panel_cache", "Seals off a loot cache.") : LocHelper.GetLocalizedMechanicOrDefault("mech_rm_panel_internal", "Seals off the internal section."), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_panel_pry", "Double-click to pry it off. Its frame stays behind."), ignoreEmpty: true, RenderHandler.ColorPalette.LightOrange);
				if (item.parentInventory != null && IsFrozenInPlace(item))
				{
					builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_panel_held", "Held shut by {0}. Clear that first.", DescribeFreeze(item)), ignoreEmpty: true, RenderHandler.ColorPalette.Red);
				}
			}
			else if (item.IsTag("RUINED_WIRE_TAG"))
			{
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_wire_info", "Carries power along its run to everything it touches."), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_wire_cut", "Cut with a {0}. Chance to yield wire.", LocHelper.GetLocalizedItem("item_wire_cutter_name")), ignoreEmpty: true, RenderHandler.ColorPalette.LightOrange);
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_wire_warning", "Cutting a live circuit sets off its anti-tamper unless the cut is what kills its power."), ignoreEmpty: true, RenderHandler.ColorPalette.Red);
			}
			else if (item.IsTag("RUINED_STRUCTURAL_PANEL_TAG"))
			{
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_plating_info", "Welded plating."), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_plating_remove", "Remove with a {0}. Yields scrap metal.", LocHelper.GetLocalizedItem("item_welder_name")), ignoreEmpty: true, RenderHandler.ColorPalette.LightOrange);
			}
			else if (item.IsTag("RUINED_REINFORCED_PANEL_TAG"))
			{
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_filler_info", "Reinforced filler. Cannot be removed."), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
			}
			else if (item.IsTag("RUINED_CARD_SWIPER_TAG"))
			{
				if (IsLockedSwiper(item))
				{
					builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_swiper_locked", "LOCKED. Items touching it cannot be moved or activated."), ignoreEmpty: true, RenderHandler.ColorPalette.Red, bold: true);
					builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_swiper_open_hint", "Swipe a {0} on it to open it. The card is used up.", GetKeycardName(item.GetTagReadonly("LOCK_ID").GetString())), ignoreEmpty: true, RenderHandler.ColorPalette.LightOrange);
				}
				else
				{
					builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_swiper_open", "OPEN. Items touching it move freely."), ignoreEmpty: true, RenderHandler.ColorPalette.LightTurquoise, bold: true);
				}
			}
			else if (item.IsTag("RUINED_CLAMP_TAG") || item.IsTag("RUINED_REVERSE_CLAMP_TAG"))
			{
				if (IsClampEngaged(item))
				{
					builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_clamp_engaged", "ENGAGED. Items touching it cannot be moved."), ignoreEmpty: true, RenderHandler.ColorPalette.Red, bold: true);
				}
				else
				{
					builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_clamp_released", "RELEASED. Items touching it can move freely."), ignoreEmpty: true, RenderHandler.ColorPalette.LightTurquoise, bold: true);
				}
				if (item.IsTag("RUINED_CLAMP_TAG"))
				{
					builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_clamp_electromagnetic", "Electromagnetic: grips while it receives power. Cut its power to release it."), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
				}
				else
				{
					builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_clamp_spring", "Spring loaded: grips until power forces it open. Feed it power to release it."), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
				}
			}
			else if (item.IsTag("RUINED_ANTI_TAMPER_TAG"))
			{
				if (item.IsTag("RUINED_DISARMED_TAG"))
				{
					builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_anti_tamper_disarmed", "DISARMED. Completely safe."), ignoreEmpty: true, RenderHandler.ColorPalette.LightTurquoise, bold: true);
				}
				else if (IsAntiTamperArmed(item))
				{
					builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_anti_tamper_armed", "ARMED. Touching anything on its circuit destroys the whole circuit."), ignoreEmpty: true, RenderHandler.ColorPalette.Red, bold: true);
				}
				else
				{
					builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_anti_tamper_offline", "OFFLINE. No connected power, but restoring power rearms it."), ignoreEmpty: true, RenderHandler.ColorPalette.LightOrange, bold: true);
				}
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_anti_tamper_external", "Externally powered: runs off a connected battery."), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
				int num = ((item.parentInventory != null) ? CountPowerSources(item) : 0);
				if (num >= 2)
				{
					builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_anti_tamper_double_feed", "Fed by {0} cells: pulling one leaves it live. Only a cut that isolates it is safe.", num), ignoreEmpty: true, RenderHandler.ColorPalette.Red);
				}
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_anti_tamper_extract", "Extract with a {0}. It fires unless it is disarmed or powered down; a dead one yields an electronic part.", LocHelper.GetLocalizedItem("item_screwdriver_name")), ignoreEmpty: true, RenderHandler.ColorPalette.LightOrange);
			}
			builder.AddEmptyLine(14);
		}
	}
}
