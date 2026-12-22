using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

public static class RuinedMachineLayouts
{
	public const string FOLDER_NAME = "RuinedMachineLayouts";

	public const string RESOURCES_PATH = "RuinedMachineLayouts";

	public const string SECTION_EXTERNAL = "external";

	public const string SECTION_INTERNAL = "internal";

	private static readonly string[] SIZE_FOLDERS = new string[3] { "small", "medium", "large" };

	public const string SLOT_RANDOM_MODULE = "@random_module";

	public const string OPT_DEFAULT = "";

	public const string OPT_STUCK = "stuck";

	public const string OPT_FREE = "free";

	public const string EDIT_ID_STRING = "RM_EDIT_ID_STRING";

	public const string EDIT_OPT_STRING = "RM_EDIT_OPT_STRING";

	private static List<RuinedMachineLayout> cache;

	public const int INTRO_SIZE = 0;

	private const int SHAPE_ROLLS = 80;

	public const int MIRROR_CHANCE = 50;

	public static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "Resources", "RuinedMachineLayouts"));

	public static List<RuinedMachineLayout> All
	{
		get
		{
			if (cache == null)
			{
				LoadAll();
			}
			return cache;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		cache = null;
	}

	public static string SizeFolder(int size)
	{
		return SIZE_FOLDERS[Mathf.Clamp(size, 0, SIZE_FOLDERS.Length - 1)];
	}

	public static bool IsInternal(string section)
	{
		return "internal".Equals(section);
	}

	public static void LoadAll()
	{
		cache = new List<RuinedMachineLayout>();
		TextAsset[] array = Resources.LoadAll<TextAsset>("RuinedMachineLayouts");
		foreach (TextAsset textAsset in array)
		{
			AddLayout(textAsset.text, "RuinedMachineLayouts/" + textAsset.name);
		}
	}

	private static void AddLayout(string json, string source)
	{
		try
		{
			RuinedMachineLayout ruinedMachineLayout = new RuinedMachineLayout();
			JsonUtility.FromJsonOverwrite(json, ruinedMachineLayout);
			if (string.IsNullOrEmpty(ruinedMachineLayout.id))
			{
				Debug.LogWarning("[RuinedMachine] layout file without an id skipped: " + source);
				return;
			}
			if (ruinedMachineLayout.items == null)
			{
				ruinedMachineLayout.items = new List<RuinedMachineLayoutEntry>();
			}
			ruinedMachineLayout.path = source;
			cache.Add(ruinedMachineLayout);
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[RuinedMachine] could not read layout " + source + ": " + ex.Message);
		}
	}

	public static string PathOf(int size, string section, string id)
	{
		return Path.Combine(Folder, SizeFolder(size), section, id + ".json");
	}

	public static string SanitizeId(string raw)
	{
		if (string.IsNullOrEmpty(raw))
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder();
		string text = raw.Trim().ToLowerInvariant();
		foreach (char c in text)
		{
			stringBuilder.Append((char.IsLetterOrDigit(c) || c == '_' || c == '-') ? c : '_');
		}
		return stringBuilder.ToString();
	}

	public static List<RuinedMachineLayout> Pool(int size, string section, bool enabledOnly)
	{
		List<RuinedMachineLayout> list = new List<RuinedMachineLayout>();
		foreach (RuinedMachineLayout item in All)
		{
			if (item.size == size && !(item.section != section) && (!enabledOnly || (item.enabled && item.weight > 0)))
			{
				list.Add(item);
			}
		}
		list.Sort((RuinedMachineLayout a, RuinedMachineLayout b) => string.CompareOrdinal(a.id, b.id));
		return list;
	}

	public static RuinedMachineLayout Find(int size, string section, string id)
	{
		foreach (RuinedMachineLayout item in All)
		{
			if (item.size == size && item.section == section && item.id == id)
			{
				return item;
			}
		}
		return null;
	}

	public static List<RuinedMachineLayout> RandomPool(int size, string section)
	{
		List<RuinedMachineLayout> list = Pool(size, section, enabledOnly: true);
		list.RemoveAll((RuinedMachineLayout layout) => layout.intro > 0);
		return list;
	}

	public static RuinedMachineLayout FindIntro(string section, int step)
	{
		if (step <= 0)
		{
			return null;
		}
		foreach (RuinedMachineLayout item in Pool(0, section, enabledOnly: true))
		{
			if (item.intro == step)
			{
				return item;
			}
		}
		return null;
	}

	public static int IntroStepCount()
	{
		int num = 0;
		foreach (RuinedMachineLayout item in All)
		{
			if (item.size == 0 && item.enabled && item.intro > num)
			{
				num = item.intro;
			}
		}
		return num;
	}

	public static RuinedMachineLayout PickRandom(int size, string section)
	{
		List<RuinedMachineLayout> list = RandomPool(size, section);
		if (list.Count == 0)
		{
			return null;
		}
		int num = 0;
		foreach (RuinedMachineLayout item in list)
		{
			num += item.weight;
		}
		int num2 = RNG.GetRandomInt(0, num - 1);
		foreach (RuinedMachineLayout item2 in list)
		{
			if (num2 < item2.weight)
			{
				return item2;
			}
			num2 -= item2.weight;
		}
		return list[list.Count - 1];
	}

	public static bool IsModule(GameItem item)
	{
		return item.IsTag("MODULE_TAG");
	}

	public static bool IsCell(GameItem item)
	{
		return item.IsTag("power_source_item");
	}

	public static bool IsSwiper(GameItem item)
	{
		return item.IsTag("RUINED_CARD_SWIPER_TAG");
	}

	public static string ShapeKey(GameItem item)
	{
		GridShape modifiedShape = item.modifiedShape;
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(modifiedShape.width).Append('x').Append(modifiedShape.height)
			.Append(':');
		for (int i = 0; i < modifiedShape.height; i++)
		{
			for (int j = 0; j < modifiedShape.width; j++)
			{
				stringBuilder.Append((modifiedShape.GetLocal(j, i) == 1) ? '1' : '0');
			}
		}
		return stringBuilder.ToString();
	}

	public static GameItem SpawnRaw(string entryId)
	{
		return ItemSpawner.Spawn("@random_module".Equals(entryId) ? ModuleHelper.GetRandomModuleId() : entryId);
	}

	private static GameItem SpawnWithShape(RuinedMachineLayoutEntry entry)
	{
		GameItem gameItem = null;
		for (int i = 0; i < 80; i++)
		{
			gameItem?.Destroy();
			gameItem = SpawnRaw(entry.id);
			if (gameItem == null)
			{
				return null;
			}
			if (string.IsNullOrEmpty(gameItem.name) && "unknown".Equals(gameItem.spritePath))
			{
				Debug.LogWarning("[RuinedMachine] layout item id not found: " + entry.id);
				gameItem.Destroy();
				return null;
			}
			if (string.IsNullOrEmpty(entry.shape) || entry.shape.Equals(ShapeKey(gameItem)))
			{
				return gameItem;
			}
		}
		Debug.LogWarning("[RuinedMachine] no " + entry.id + " with footprint " + entry.shape + " after " + 80 + " rolls, using " + ShapeKey(gameItem));
		return gameItem;
	}

	public static GameItem CreateItem(RuinedMachineLayoutEntry entry, int size, bool isInternal, bool resolve)
	{
		if (entry == null || string.IsNullOrEmpty(entry.id))
		{
			return null;
		}
		GameItem gameItem = SpawnWithShape(entry);
		if (gameItem == null)
		{
			return null;
		}
		string opt = entry.opt ?? "";
		if (!resolve)
		{
			gameItem.ModifyTag("RM_EDIT_ID_STRING", delegate(TagState state)
			{
				state.Enable().SetString(entry.id);
			});
			gameItem.ModifyTag("RM_EDIT_OPT_STRING", delegate(TagState state)
			{
				state.Enable().SetString(opt);
			});
			if (IsSwiper(gameItem) && opt.Length > 0)
			{
				RuinedMachineHelper.SetCardSwiperLock(gameItem, opt);
			}
			if (IsCell(gameItem) && int.TryParse(opt, out var result))
			{
				RuinedMachineHelper.SetCellChargePercent(gameItem, Mathf.Clamp(result, 1, 100));
			}
			return gameItem;
		}
		if (IsModule(gameItem))
		{
			if ("stuck".Equals(opt) || (opt.Length == 0 && isInternal && RNG.Roll(75)))
			{
				ModuleHelper.SetModuleStuck(gameItem);
			}
		}
		else if (IsCell(gameItem))
		{
			if (int.TryParse(opt, out var result2))
			{
				RuinedMachineHelper.SetCellChargePercent(gameItem, Mathf.Clamp(result2, 1, 100));
			}
			else
			{
				RuinedMachineHelper.RollCellCharge(gameItem, size);
			}
		}
		else if (IsSwiper(gameItem))
		{
			RuinedMachineHelper.SetCardSwiperLock(gameItem, (opt.Length > 0) ? opt : RuinedMachineHelper.RollCacheLockId());
		}
		return gameItem;
	}

	public static int Apply(GameGridInventory grid, RuinedMachineLayout layout, int size, bool resolve = true, bool seal = true)
	{
		bool mirrorX = resolve && RNG.Roll(50);
		bool mirrorY = resolve && RNG.Roll(50);
		return Apply(grid, layout, size, resolve, seal, mirrorX, mirrorY);
	}

	public static int Apply(GameGridInventory grid, RuinedMachineLayout layout, int size, bool resolve, bool seal, bool mirrorX, bool mirrorY)
	{
		bool flag = IsInternal(layout.section);
		int num = 0;
		foreach (RuinedMachineLayoutEntry item in layout.items)
		{
			GameItem gameItem = CreateItem(item, size, flag, resolve);
			if (gameItem == null)
			{
				num++;
				continue;
			}
			var (x, y, orientation, flipped) = MirroredPlacement(grid, gameItem, item, mirrorX, mirrorY);
			if (!RuinedMachineHelper.TryPlaceAt(grid, gameItem, x, y, orientation, flipped))
			{
				Debug.LogWarning("[RuinedMachine] layout '" + layout.id + "': " + item.id + " does not fit at " + item.x + "," + item.y);
				gameItem.Destroy();
				num++;
			}
		}
		if (resolve && flag)
		{
			foreach (GameItem childItem in grid.childItems)
			{
				if (IsSwiper(childItem) && TouchesCachePanel(childItem))
				{
					string lockId = childItem.GetTagReadonly("LOCK_ID").GetString();
					GraphUtils.FindParentType<GameItem>(grid)?.ModifyTag("RUINED_CACHE_LOCK_STRING", delegate(TagState state)
					{
						state.Enable().SetString(lockId);
					});
					break;
				}
			}
		}
		if (seal)
		{
			RuinedMachineHelper.SealEmptyCells(grid);
		}
		return num;
	}

	private static bool TouchesCachePanel(GameItem swiper)
	{
		foreach (GameItem item in swiper.FindAdjacentType<GameItem>())
		{
			if (item.IsTag("RUINED_ACCESS_PANEL_TAG"))
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsBuildable(RuinedMachineLayout layout)
	{
		if (layout.buildCheck == 0)
		{
			GameGridInventory gameGridInventory = RuinedMachineLayoutAnalysis.CreateScratchGrid(layout.size, IsInternal(layout.section));
			int num = Apply(gameGridInventory, layout, layout.size, resolve: false, seal: false, mirrorX: false, mirrorY: false);
			foreach (GameItem item in new List<GameItem>(gameGridInventory.childItems))
			{
				item.Destroy();
			}
			UnityEngine.Object.Destroy(gameGridInventory.handler.gameObject);
			layout.buildCheck = ((num == 0) ? 1 : (-1));
			if (num > 0)
			{
				Debug.LogWarning("[RuinedMachine] layout '" + layout.id + "' has " + num + " part(s) that no longer spawn or fit: it is left out until its file is fixed (open it in the layout editor)");
			}
		}
		return layout.buildCheck > 0;
	}

	private static HashSet<(int x, int y)> CellsOf(GridShape shape)
	{
		HashSet<(int, int)> hashSet = new HashSet<(int, int)>();
		for (int i = shape.minY; i <= shape.maxY; i++)
		{
			for (int j = shape.minX; j <= shape.maxX; j++)
			{
				if (shape.Get(j, i) == 1)
				{
					hashSet.Add((j, i));
				}
			}
		}
		return hashSet;
	}

	private static GridShape Transformed(GameItem item, int x, int y, int orientation, bool flipped)
	{
		return new GridShapeBuilder(item.modifiedShape).SetTransform(x, y, flipped, orientation).Build();
	}

	private static (int x, int y, int orientation, bool flipped) MirroredPlacement(GameGridInventory grid, GameItem item, RuinedMachineLayoutEntry entry, bool mirrorX, bool mirrorY)
	{
		if (!mirrorX && !mirrorY)
		{
			return (x: entry.x, y: entry.y, orientation: entry.o, flipped: entry.f);
		}
		int width = grid.inventoryShape.width;
		int height = grid.inventoryShape.height;
		HashSet<(int, int)> hashSet = new HashSet<(int, int)>();
		int num = int.MaxValue;
		int num2 = int.MaxValue;
		foreach (var item4 in CellsOf(Transformed(item, entry.x, entry.y, entry.o, entry.f)))
		{
			int item2 = item4.x;
			int item3 = item4.y;
			int num3 = (mirrorX ? (width - 1 - item2) : item2);
			int num4 = (mirrorY ? (height - 1 - item3) : item3);
			hashSet.Add((num3, num4));
			num = Math.Min(num, num3);
			num2 = Math.Min(num2, num4);
		}
		if (hashSet.Count == 0)
		{
			return (x: entry.x, y: entry.y, orientation: entry.o, flipped: entry.f);
		}
		List<(int, bool)> list = new List<(int, bool)> { (entry.o, entry.f) };
		for (int i = 0; i < 4; i++)
		{
			list.Add((i, false));
			list.Add((i, true));
		}
		foreach (var (num5, flag) in list)
		{
			if (hashSet.SetEquals(CellsOf(Transformed(item, num, num2, num5, flag))))
			{
				return (x: num, y: num2, orientation: num5, flipped: flag);
			}
		}
		Debug.LogWarning("[RuinedMachine] no mirrored transform for " + entry.id + ", placed as drawn");
		return (x: entry.x, y: entry.y, orientation: entry.o, flipped: entry.f);
	}

	public static List<RuinedMachineLayoutEntry> Capture(GameGridInventory grid)
	{
		List<RuinedMachineLayoutEntry> list = new List<RuinedMachineLayoutEntry>();
		foreach (GameItem childItem in grid.childItems)
		{
			GridShape modifiedShape = childItem.modifiedShape;
			bool flag = modifiedShape.width == 1 && modifiedShape.height == 1;
			string @string = childItem.GetTagReadonly("RM_EDIT_ID_STRING").GetString();
			list.Add(new RuinedMachineLayoutEntry
			{
				id = (string.IsNullOrEmpty(@string) ? childItem.identifier : @string),
				x = modifiedShape.minX,
				y = modifiedShape.minY,
				o = ((!flag) ? ((modifiedShape.orientation % 4 + 4) % 4) : 0),
				f = (!flag && modifiedShape.flipped),
				opt = (childItem.GetTagReadonly("RM_EDIT_OPT_STRING").GetString() ?? ""),
				shape = ShapeKey(childItem)
			});
		}
		list.Sort((RuinedMachineLayoutEntry a, RuinedMachineLayoutEntry b) => (a.y == b.y) ? ((a.x == b.x) ? string.CompareOrdinal(a.id, b.id) : a.x.CompareTo(b.x)) : a.y.CompareTo(b.y));
		return list;
	}
}
