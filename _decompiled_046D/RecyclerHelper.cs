using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class RecyclerHelper
{
	public class Recipe
	{
		public string id;

		public Func<GameItem, bool> accepts;

		public (string outputId, int progress, int maxProgress)[] yields;

		public Func<GameItem, (int part, int whole)> portion;
	}

	private class Supply
	{
		public string id;

		public string kind;

		public int caliber;

		public string ammoId;

		public bool needsPrimer;

		public int powderUses;

		public double valuePerUse;
	}

	public const string IDENTIFIER = "recycler";

	public const string RECYCLER_TAG = "RECYCLER_TAG";

	public const string GLASS_CULLET_ID = "glass_cullet";

	public const string GLASS_SHIV_ID = "glass_shard_shiv";

	public const int VALUE = 225;

	public const int BASE_POWER = 6;

	public const int BASE_ITEMS_PER_NIGHT = 4;

	public const int MIN_ITEMS_PER_NIGHT = 1;

	public const int PROGRESS_PER_OUTPUT = 100;

	public const int MIN_YIELD_PERCENT = 25;

	public const int GRID_WIDTH = 7;

	public const int GRID_HEIGHT = 5;

	public const int GLASS_CULLET_VALUE = 15;

	public const string LAST_NIGHT_COUNT_INT = "RECYCLER_LAST_NIGHT_COUNT_INT";

	public const string PROGRESS_INT_PREFIX = "RECYCLER_PROGRESS_X100_INT_";

	public static readonly List<Recipe> Recipes = new List<Recipe>
	{
		new Recipe
		{
			id = "glass_shard",
			accepts = (GameItem item) => item.IsID("glass_shard") || item.IsID("glass_shard_shiv"),
			yields = new(string, int, int)[1] { ("glass_cullet", 10, 15) }
		},
		new Recipe
		{
			id = "junk",
			accepts = (GameItem item) => item.IsID("junk"),
			yields = new(string, int, int)[3]
			{
				("scrap_metal", 26, 78),
				("printer_plastic", 18, 54),
				("glass_cullet", 8, 24)
			}
		}
	};

	public const string SCRAP_METAL_ID = "scrap_metal";

	public const string PRINTER_PLASTIC_ID = "printer_plastic";

	public const string ELECTRONIC_ID = "common_electronic";

	public static readonly Dictionary<string, Func<string>> OutputNames = new Dictionary<string, Func<string>>
	{
		{ "glass_cullet", GlassCulletName },
		{
			"scrap_metal",
			() => LocHelper.GetLocalizedItem("item_scrap_metal_name")
		},
		{
			"printer_plastic",
			() => LocHelper.GetLocalizedItem("item_printer_plastic_name")
		},
		{
			"common_electronic",
			() => LocHelper.GetLocalizedItem("item_common_electronic_name")
		}
	};

	public const int STOCK_RECOVERY_PERCENT = 60;

	public static readonly Dictionary<string, (string outputId, int progress)> MaterialRecovery = new Dictionary<string, (string, int)>
	{
		{
			"scrap_metal",
			("scrap_metal", 100)
		},
		{
			"printer_plastic",
			("printer_plastic", 100)
		},
		{
			"glass_cullet",
			("glass_cullet", 100)
		},
		{
			"common_electronic",
			("common_electronic", 100)
		}
	};

	public const string METAL_INGOT_ID = "metal_ingot";

	public const int INGOT_SCRAP_PROGRESS = 150;

	public static readonly Dictionary<string, (string outputId, int progress)> ReloadMaterialRecovery = new Dictionary<string, (string, int)> { 
	{
		"metal_ingot",
		("scrap_metal", 150)
	} };

	public const string PRINTER_CHIP_ID_MARKER = "printer_chip";

	public static readonly List<string> ExtraPrinterChipIds = new List<string>();

	public static readonly Dictionary<string, Func<GameItem, bool>> ExtraConditions = new Dictionary<string, Func<GameItem, bool>> { { "wine_bottle", IsEmptyWineBottle } };

	public static readonly Dictionary<string, Func<GameItem, (int part, int whole)>> Portions = CreateComponentPortions();

	public static readonly List<string> UsedCasingIds = new List<string> { "used_casing_22", "used_casing_10" };

	private static Dictionary<string, Recipe> printedRecipes;

	public static readonly List<string> ExtraSupplyIds = new List<string>();

	private static List<string> supplyOutputs = new List<string>();

	private static readonly Dictionary<string, string> supplyNames = new Dictionary<string, string>();

	private static string supplyNamesLocale;

	private static Dictionary<string, Recipe> packedRecipes;

	public const int CHEMICAL_BOTTLE_PROGRESS_PER_CELL = 8;

	public const int CHEMICAL_BOTTLE_MAX_PROGRESS_PER_CELL = 12;

	public static readonly List<string> ChemicalBottleIds = new List<string> { "med_bottle_red", "med_bottle_blue", "med_bottle_small_pink", "med_bottle_sulfur", "med_bottle_catalytic_culture", "med_bottle_violet", "med_bottle_orange", "med_bottle_saltpeter" };

	public const string PRINTED_BOTTLE_ID = "small_bottled_water";

	public static readonly List<string> WaterBottleIds = new List<string> { "mini_bottle", "bottled_water", "large_bottled_water", "water_jug" };

	private static readonly Dictionary<string, Recipe> bottleRecipes = new Dictionary<string, Recipe>();

	private static (int stock, int max, int cells)? printedBottleRate;

	public const int PROGRESS_SCALE = 100;

	private static bool isProducing;

	public static Dictionary<string, Recipe> PrintedRecipes
	{
		get
		{
			if (printedRecipes == null)
			{
				printedRecipes = BuildPrintedRecipes();
			}
			return printedRecipes;
		}
	}

	public static IReadOnlyList<string> SupplyOutputs
	{
		get
		{
			_ = PrintedRecipes;
			return supplyOutputs;
		}
	}

	public static bool IsProducing => isProducing;

	public static string ProgressTag(string outputId)
	{
		return "RECYCLER_PROGRESS_X100_INT_" + outputId;
	}

	public static string GlassCulletName()
	{
		return LocHelper.GetLocalizedOrDefault("Item", "item_glass_cullet_name", "Glass Cullet");
	}

	private static Dictionary<string, Func<GameItem, (int part, int whole)>> CreateComponentPortions()
	{
		Dictionary<string, Func<GameItem, (int, int)>> dictionary = new Dictionary<string, Func<GameItem, (int, int)>>();
		string[] array = new string[18]
		{
			"projectile_22", "projectile_22_ap", "projectile_22_nl", "projectile_10", "projectile_10_ap", "projectile_10_nl", "projectile_12", "projectile_12_ap", "projectile_12_nl", "casing_box_22",
			"casing_box_10", "casing_box_12", "primer", "casing_box_25", "projectile_25_nl", "projectile_25", "projectile_25_ap", "projectile_25_ab"
		};
		foreach (string key in array)
		{
			dictionary[key] = AmmoPressHelper.GetUsesPortion;
		}
		return dictionary;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetPrintedRecipes()
	{
		printedRecipes = null;
		packedRecipes = null;
		bottleRecipes.Clear();
		printedBottleRate = null;
		supplyOutputs = new List<string>();
		supplyNames.Clear();
		supplyNamesLocale = null;
	}

	private static Dictionary<string, Recipe> BuildPrintedRecipes()
	{
		Dictionary<string, Dictionary<string, (long, int)>> dictionary = new Dictionary<string, Dictionary<string, (long, int)>>();
		HashSet<string> reloadPrinted = new HashSet<string>();
		List<string> list = DirectoryMaster.GetIdentifierList<GameItem>().FindAll((string id) => id.Contains("printer_chip"));
		list.AddRange(ExtraPrinterChipIds);
		foreach (string item5 in list.Distinct())
		{
			GameItem gameItem = DirectoryMaster.Create<GameItem>(item5);
			if (gameItem != null)
			{
				try
				{
					ReadChip(gameItem, dictionary, reloadPrinted);
				}
				finally
				{
					gameItem.Destroy();
				}
			}
		}
		Dictionary<string, Recipe> dictionary2 = new Dictionary<string, Recipe>();
		foreach (KeyValuePair<string, Dictionary<string, (long, int)>> item6 in dictionary)
		{
			List<(string, int, int)> list2 = new List<(string, int, int)>();
			foreach (KeyValuePair<string, (long, int)> item7 in item6.Value)
			{
				(long, int) value = item7.Value;
				long item2 = value.Item1;
				int item3 = value.Item2;
				int num = (int)Math.Max(1L, item2 * 60 / ((long)item3 * 100L));
				int item4 = (int)Math.Max(num, (item2 + item3 - 1) / item3 - 1);
				list2.Add((item7.Key, num, item4));
			}
			if (list2.Count != 0)
			{
				string printedId = item6.Key;
				ExtraConditions.TryGetValue(printedId, out var extraCondition);
				Portions.TryGetValue(printedId, out Func<GameItem, (int, int)> value2);
				dictionary2[printedId] = new Recipe
				{
					id = printedId,
					accepts = (GameItem item) => item.IsID(printedId) && IsBare(item) && (extraCondition == null || extraCondition(item)),
					yields = list2.ToArray(),
					portion = value2
				};
			}
		}
		AddUsedCasingRecipes(dictionary2);
		AddAmmoRecipes(dictionary2, reloadPrinted);
		return dictionary2;
	}

	private static void AddAmmoRecipes(Dictionary<string, Recipe> recipes, HashSet<string> reloadPrinted)
	{
		supplyOutputs = new List<string>();
		List<string> list = DirectoryMaster.GetIdentifierList<GameItem>("ReloadDirectory").FindAll((string id) => !id.Contains("printer_chip"));
		list.AddRange(reloadPrinted);
		list.AddRange(ExtraSupplyIds);
		List<Supply> supplies = new List<Supply>();
		foreach (string item in list.Distinct())
		{
			GameItem gameItem = (string.IsNullOrEmpty(item) ? null : DirectoryMaster.Create<GameItem>(item));
			if (gameItem == null)
			{
				continue;
			}
			try
			{
				if (gameItem.IsTag("RELOAD_COMPONENT_TAG"))
				{
					int num = (AmmoPressHelper.IsSingleComponent(gameItem) ? 1 : Math.Max(1, gameItem.GetTagReadonly("MAX_USE_COUNT_INT").GetInt()));
					supplies.Add(new Supply
					{
						id = item,
						kind = gameItem.ReadTagString("RELOAD_COMPONENT_KIND_STRING"),
						caliber = AmmoPressHelper.GetCaliber(gameItem),
						ammoId = gameItem.ReadTagString("RELOAD_PROJECTILE_AMMO_ID_STRING"),
						needsPrimer = !gameItem.IsTag("RELOAD_PROJECTILE_NO_PRIMER_TAG"),
						powderUses = AmmoPressHelper.GetPowderUses(gameItem),
						valuePerUse = (double)gameItem.GetTagReadonly("RELOAD_COMPONENT_FULL_VALUE_INT").GetInt() / (double)num
					});
				}
			}
			finally
			{
				gameItem.Destroy();
			}
		}
		foreach (Supply item2 in supplies)
		{
			if (!"projectile".Equals(item2.kind))
			{
				continue;
			}
			string roundId = item2.ammoId;
			List<(string, int, int)> yields;
			if (!string.IsNullOrEmpty(roundId) && DirectoryMaster.Has<GameItem>(roundId) && !recipes.ContainsKey(roundId))
			{
				yields = new List<(string, int, int)>();
				Add(item2, 1);
				Add(Cheapest("casing", item2.caliber), 1);
				Add(Cheapest("powder", -1), item2.powderUses);
				if (item2.needsPrimer)
				{
					Add(Cheapest("primer", -1), 1);
				}
				recipes[roundId] = new Recipe
				{
					id = roundId,
					accepts = (GameItem item) => item.IsID(roundId) && IsBare(item),
					yields = yields.ToArray()
				};
			}
			void Add(Supply supply, int uses)
			{
				if (supply != null && uses > 0)
				{
					yields.Add((supply.id, 60 * uses, 100 * uses - 1));
					if (!supplyOutputs.Contains(supply.id))
					{
						supplyOutputs.Add(supply.id);
					}
				}
			}
		}
		Supply Cheapest(string kind, int caliber)
		{
			Supply supply2 = null;
			foreach (Supply item3 in supplies)
			{
				if (kind.Equals(item3.kind) && (caliber < 0 || item3.caliber == caliber) && (supply2 == null || item3.valuePerUse < supply2.valuePerUse))
				{
					supply2 = item3;
				}
			}
			return supply2;
		}
	}

	private static void PlaceSupplyUse(GameInventory outputGrid, string supplyId)
	{
		if (!DirectoryMaster.Has<GameItem>(supplyId))
		{
			return;
		}
		foreach (GameItem childItem in outputGrid.childItems)
		{
			if (childItem.IsID(supplyId) && GeneralHelper.IsItemOwned(childItem) && !AmmoPressHelper.IsSingleComponent(childItem))
			{
				int usesLeft = AmmoPressHelper.GetUsesLeft(childItem);
				if (usesLeft < childItem.GetTagReadonly("MAX_USE_COUNT_INT").GetInt())
				{
					UseCountHelper.SetCurrentUseCount(childItem, usesLeft + 1);
					AmmoPressHelper.RefreshComponentValue(childItem);
					childItem.Validate();
					return;
				}
			}
		}
		GameItem gameItem = DirectoryMaster.Item(supplyId);
		if (!AmmoPressHelper.IsSingleComponent(gameItem) && gameItem.GetTagReadonly("MAX_USE_COUNT_INT").GetInt() > 0)
		{
			UseCountHelper.SetCurrentUseCount(gameItem, 1);
			AmmoPressHelper.RefreshComponentValue(gameItem);
		}
		PlaceMade(outputGrid, gameItem);
	}

	private static string GetSupplyName(string supplyId)
	{
		string currentLocaleCode = LocHelper.GetCurrentLocaleCode();
		if (currentLocaleCode != supplyNamesLocale)
		{
			supplyNames.Clear();
			supplyNamesLocale = currentLocaleCode;
		}
		if (supplyNames.TryGetValue(supplyId, out var value))
		{
			return value;
		}
		GameItem gameItem = DirectoryMaster.Create<GameItem>(supplyId);
		value = ((gameItem != null) ? gameItem.GetDisplayName() : supplyId);
		gameItem?.Destroy();
		supplyNames[supplyId] = value;
		return value;
	}

	private static void AddUsedCasingRecipes(Dictionary<string, Recipe> recipes)
	{
		foreach (string item6 in UsedCasingIds.Distinct())
		{
			string cleanCasingId = AmmoPressHelper.GetCleanCasingId(item6);
			if (!string.IsNullOrEmpty(cleanCasingId) && recipes.TryGetValue(cleanCasingId, out var value))
			{
				int maxCleanedUses = AmmoPressHelper.GetMaxCleanedUses(AmmoPressHelper.GetComponentCapacity(item6));
				int num = Math.Max(1, AmmoPressHelper.GetComponentCapacity(cleanCasingId));
				List<(string, int, int)> list = new List<(string, int, int)>();
				(string, int, int)[] yields = value.yields;
				for (int i = 0; i < yields.Length; i++)
				{
					(string, int, int) tuple = yields[i];
					string item2 = tuple.Item1;
					int item3 = tuple.Item2;
					int item4 = tuple.Item3;
					int num2 = (int)Math.Max(1L, (long)item3 * (long)maxCleanedUses / num);
					int item5 = (int)Math.Max(num2, (long)item4 * (long)maxCleanedUses / num);
					list.Add((item2, num2, item5));
				}
				string usedId = item6;
				recipes[usedId] = new Recipe
				{
					id = usedId,
					accepts = (GameItem item) => item.IsID(usedId) && IsBare(item),
					yields = list.ToArray(),
					portion = AmmoPressHelper.GetUsesPortion
				};
			}
		}
	}

	private static void ReadChip(GameItem chip, Dictionary<string, Dictionary<string, (long amount, int count)>> shares, HashSet<string> reloadPrinted)
	{
		if (!chip.IsTag("PRINTER_CHIP_TAG") || !chip.IsTag("PROGRESS_ITEM_USE_ADDITIONAL_ITEMS"))
		{
			return;
		}
		string @string = chip.GetTagReadonly("PROGRESS_ITEM_TARGET_ITEM_ID_TAG").GetString();
		int num = chip.GetTagReadonly("PROGRESS_ITEM_TARGET_ITEM_COUNT_TAG").GetInt();
		if (string.IsNullOrEmpty(@string) || num <= 0)
		{
			return;
		}
		if (chip.IsTag("PRINTER_GUN_PART_CHIP_TAG"))
		{
			num = Math.Max(num, 5);
		}
		int num2 = 1;
		bool flag = AmmoPressHelper.IsPrinterChip(chip);
		if (flag)
		{
			reloadPrinted.Add(@string);
			num = AmmoPressHelper.GetChipUnits(chip);
			if (chip.IsTag("RELOAD_CHIP_INGOT_SCALED_TAG"))
			{
				num = Math.Max(num, AmmoPressHelper.GetChipUnitsForPurity(chip, "INGOT_PURITY_PERFECT"));
			}
			num2 = AmmoPressHelper.GetComponentCapacity(@string);
		}
		Dictionary<string, long> dictionary = new Dictionary<string, long>();
		int @int = chip.GetTagReadonly("REQUIRED_ITEM_TYPE_COUNT_TAG").GetInt();
		for (int i = 0; i < @int; i++)
		{
			string string2 = chip.GetTagReadonly("REQUIRED_ITEM_ID_" + i).GetString();
			int int2 = chip.GetTagReadonly("REQUIRED_ITEM_COUNT_" + i).GetInt();
			if (!string.IsNullOrEmpty(string2) && int2 > 0 && (MaterialRecovery.TryGetValue(string2, out (string, int) value) || (flag && ReloadMaterialRecovery.TryGetValue(string2, out value))))
			{
				dictionary.TryGetValue(value.Item1, out var value2);
				dictionary[value.Item1] = value2 + (long)int2 * (long)value.Item2 * num2;
			}
		}
		if (!shares.TryGetValue(@string, out Dictionary<string, (long, int)> value3))
		{
			value3 = new Dictionary<string, (long, int)>();
			foreach (KeyValuePair<string, long> item in dictionary)
			{
				value3[item.Key] = (item.Value, num);
			}
			shares[@string] = value3;
			return;
		}
		foreach (string item2 in value3.Keys.ToList())
		{
			if (!dictionary.TryGetValue(item2, out var value4))
			{
				value3.Remove(item2);
				continue;
			}
			var (num3, num4) = value3[item2];
			if (value4 * num4 < num3 * num)
			{
				value3[item2] = (value4, num);
			}
		}
	}

	public static bool IsBare(GameItem item)
	{
		if (item == null)
		{
			return false;
		}
		return GraphUtils.FindAllChildrenType<GameItem>(item).Count == 0;
	}

	public static bool IsEmptyWineBottle(GameItem item)
	{
		if (item == null || !item.IsID("wine_bottle"))
		{
			return false;
		}
		if (item.GetTagReadonly("WINE_CONTAINER_STATE").GetInt() == 0)
		{
			return IsBare(item);
		}
		return false;
	}

	private static Recipe FindPackedRecipe(GameItem packed)
	{
		MaterialCompactorHelper.Kind kind = MaterialCompactorHelper.KindOfCompacted(packed);
		if (kind == null)
		{
			return null;
		}
		if (packedRecipes == null)
		{
			packedRecipes = new Dictionary<string, Recipe>();
		}
		if (packedRecipes.TryGetValue(kind.materialId, out var value))
		{
			return value;
		}
		Recipe recipe = null;
		GameItem gameItem = DirectoryMaster.Create<GameItem>(kind.materialId);
		if (gameItem != null)
		{
			try
			{
				recipe = FindRecipe(gameItem);
			}
			finally
			{
				gameItem.Destroy();
			}
		}
		packedRecipes[kind.materialId] = recipe;
		return recipe;
	}

	private static (int stock, int max, int cells) GetPrintedBottleRate()
	{
		if (printedBottleRate.HasValue)
		{
			return printedBottleRate.Value;
		}
		(int, int, int) tuple = (0, 0, 0);
		if (PrintedRecipes.TryGetValue("small_bottled_water", out var value))
		{
			(string, int, int)[] yields = value.yields;
			for (int i = 0; i < yields.Length; i++)
			{
				var (value2, item, item2) = yields[i];
				if ("printer_plastic".Equals(value2))
				{
					tuple = (item, item2, 0);
				}
			}
			GameItem gameItem = ((tuple.Item1 > 0) ? DirectoryMaster.Create<GameItem>("small_bottled_water") : null);
			if (gameItem != null)
			{
				tuple.Item3 = CountCells(gameItem);
				gameItem.Destroy();
			}
		}
		printedBottleRate = tuple;
		return tuple;
	}

	private static bool IsListedBottle(GameItem item, List<string> ids)
	{
		if (item == null || item.identifier == null || !ids.Contains(item.identifier))
		{
			return false;
		}
		if (PrintedRecipes.ContainsKey(item.identifier))
		{
			return false;
		}
		return IsBare(item);
	}

	public static bool IsRecyclableBottle(GameItem item)
	{
		if (!IsListedBottle(item, ChemicalBottleIds))
		{
			return IsListedBottle(item, WaterBottleIds);
		}
		return true;
	}

	public static int CountCells(GameItem item)
	{
		GridShape gridShape = item?.shape ?? item?.modifiedShape;
		if (gridShape == null)
		{
			return 0;
		}
		int num = 0;
		for (int i = 0; i < gridShape.height; i++)
		{
			for (int j = 0; j < gridShape.width; j++)
			{
				if (gridShape.GetLocal(j, i) != 0)
				{
					num++;
				}
			}
		}
		return num;
	}

	private static Recipe FindBottleRecipe(GameItem item)
	{
		bool isChemical = IsListedBottle(item, ChemicalBottleIds);
		if (!isChemical && !IsListedBottle(item, WaterBottleIds))
		{
			return null;
		}
		int cells = CountCells(item);
		if (cells <= 0)
		{
			return null;
		}
		string text = (isChemical ? "chemical_bottle_" : "water_bottle_") + cells;
		if (bottleRecipes.TryGetValue(text, out var value))
		{
			return value;
		}
		int num;
		int item2;
		if (isChemical)
		{
			num = 8 * cells;
			item2 = 12 * cells;
		}
		else
		{
			var (num2, num3, num4) = GetPrintedBottleRate();
			if (num4 <= 0)
			{
				return null;
			}
			num = Math.Max(1, num2 * cells / num4);
			item2 = Math.Max(num, num3 * cells / num4);
		}
		List<string> ids = (isChemical ? ChemicalBottleIds : WaterBottleIds);
		Recipe recipe = new Recipe();
		recipe.id = text;
		recipe.accepts = (GameItem other) => IsListedBottle(other, ids) && CountCells(other) == cells && (isChemical || !IsListedBottle(other, ChemicalBottleIds));
		recipe.yields = new(string, int, int)[1] { ("printer_plastic", num, item2) };
		Recipe recipe2 = recipe;
		bottleRecipes[text] = recipe2;
		return recipe2;
	}

	public static Recipe FindRecipe(GameItem item)
	{
		if (item == null)
		{
			return null;
		}
		foreach (Recipe recipe in Recipes)
		{
			if (recipe.accepts(item))
			{
				return recipe;
			}
		}
		if (MaterialCompactorHelper.KindOfCompacted(item) != null)
		{
			return FindPackedRecipe(item);
		}
		if (item.identifier != null && PrintedRecipes.TryGetValue(item.identifier, out var value) && value.accepts(item))
		{
			return value;
		}
		return FindBottleRecipe(item);
	}

	private static IEnumerable<Recipe> AllRecipes()
	{
		foreach (Recipe recipe in Recipes)
		{
			yield return recipe;
		}
		foreach (Recipe value in PrintedRecipes.Values)
		{
			yield return value;
		}
		foreach (Recipe value2 in bottleRecipes.Values)
		{
			yield return value2;
		}
	}

	public static bool IsRecycler(GameItem item)
	{
		return item?.IsTag("RECYCLER_TAG") ?? false;
	}

	public static int GetItemsPerNight(GameItem machine)
	{
		int currentPerformanceBonus = MachineryHelper.GetCurrentPerformanceBonus(machine);
		int val = (int)Math.Round((double)(4 * (100 + currentPerformanceBonus)) / 100.0, MidpointRounding.AwayFromZero);
		return Math.Max(1, val);
	}

	public static int GetYieldPercent(GameItem machine)
	{
		return Math.Max(25, 100 + MachineryHelper.GetCurrentQualityBonus(machine));
	}

	public static int GetGain(int progress, int maxProgress, int yieldPercent)
	{
		return Math.Min(maxProgress * 100, Math.Max(1, progress * yieldPercent));
	}

	public static (int part, int whole) GetPortion(Recipe recipe, GameItem item)
	{
		if (recipe != null && recipe.portion != null)
		{
			return recipe.portion(item);
		}
		if (item != null && item.IsTag("RELOAD_COMPONENT_TAG"))
		{
			return AmmoPressHelper.GetUsesPortion(item);
		}
		return (part: 1, whole: 1);
	}

	public static int ScaleGain(int gain, (int part, int whole) portion)
	{
		if (portion.whole <= 0 || portion.part >= portion.whole)
		{
			return gain;
		}
		if (portion.part <= 0)
		{
			return 0;
		}
		return (int)((long)gain * (long)portion.part / portion.whole);
	}

	public static int GetHighestUsefulYieldPercent()
	{
		int num = 100;
		foreach (Recipe item3 in AllRecipes())
		{
			(string, int, int)[] yields = item3.yields;
			for (int i = 0; i < yields.Length; i++)
			{
				(string, int, int) tuple = yields[i];
				int item = tuple.Item2;
				int item2 = tuple.Item3;
				if (item > 0)
				{
					num = Math.Max(num, (item2 * 100 + item - 1) / item);
				}
			}
		}
		return num;
	}

	public static int GetProgress(GameItem machine, string outputId)
	{
		return machine.GetTagReadonly(ProgressTag(outputId)).GetInt();
	}

	public static float GetProgressRatio(GameItem machine, string outputId)
	{
		return Mathf.Clamp01((float)GetProgress(machine, outputId) / 10000f);
	}

	private static void SetProgress(GameItem machine, string outputId, int progress)
	{
		machine.ModifyTag(ProgressTag(outputId), delegate(TagState state)
		{
			state.Enable().SetInt(progress);
		});
	}

	public static bool MayEnterInput(GameItem item, GameInventory inventory)
	{
		if (GeneralHelper.IsItemOwned(item))
		{
			return FindRecipe(item) != null;
		}
		return false;
	}

	public static void RunNight(GameItem machine, GameSlotInventory batterySlot, GameInventory moduleGrid, GameInventory inputGrid, GameInventory outputGrid)
	{
		machine.ModifyTag("RECYCLER_LAST_NIGHT_COUNT_INT", delegate(TagState state)
		{
			state.Enable().SetInt(0);
		});
		int itemsPerNight = GetItemsPerNight(machine);
		int yieldPercent = GetYieldPercent(machine);
		int recycled = 0;
		bool flag = false;
		foreach (GameItem item in inputGrid.childItems.ToList())
		{
			Recipe recipe = FindRecipe(item);
			if (recipe == null)
			{
				continue;
			}
			bool flag2 = MaterialCompactorHelper.KindOfCompacted(item) != null;
			int num = (flag2 ? MaterialCompactorHelper.GetCount(item) : Math.Max(1, item.unitCount));
			for (int i = 0; i < num; i++)
			{
				if (recycled >= itemsPerNight)
				{
					flag = true;
					break;
				}
				if (recycled == 0 && !MachineHelper.TryDrawCyclePower(machine, batterySlot))
				{
					flag = true;
					break;
				}
				(int, int) portion = (flag2 ? (1, 1) : GetPortion(recipe, item));
				if (flag2)
				{
					MaterialCompactorHelper.ConsumeUnit(item);
				}
				else
				{
					GraphUtils.TryDestroyAll(new List<GameItem> { item }, 1);
				}
				(string, int, int)[] yields = recipe.yields;
				for (int j = 0; j < yields.Length; j++)
				{
					var (outputId, progress, maxProgress) = yields[j];
					SetProgress(machine, outputId, GetProgress(machine, outputId) + ScaleGain(GetGain(progress, maxProgress, yieldPercent), portion));
				}
				recycled++;
				FlushOutputs(machine, outputGrid);
			}
			if (flag)
			{
				break;
			}
		}
		if (recycled > 0)
		{
			machine.ModifyTag("RECYCLER_LAST_NIGHT_COUNT_INT", delegate(TagState state)
			{
				state.Enable().SetInt(recycled);
			});
			MachineHelper.OnMachineActioned(machine, moduleGrid);
		}
	}

	private static void FlushOutputs(GameItem machine, GameInventory outputGrid)
	{
		foreach (string key in OutputNames.Keys)
		{
			while (GetProgress(machine, key) >= 10000)
			{
				SetProgress(machine, key, GetProgress(machine, key) - 10000);
				PlaceOutput(outputGrid, key);
			}
		}
		foreach (string supplyOutput in SupplyOutputs)
		{
			while (GetProgress(machine, supplyOutput) >= 10000)
			{
				SetProgress(machine, supplyOutput, GetProgress(machine, supplyOutput) - 10000);
				PlaceSupplyUse(outputGrid, supplyOutput);
			}
		}
	}

	private static void PlaceOutput(GameInventory outputGrid, string outputId)
	{
		PlaceMade(outputGrid, DirectoryMaster.Item(outputId));
	}

	private static void PlaceMade(GameInventory outputGrid, GameItem made)
	{
		isProducing = true;
		try
		{
			if (GraphUtils.CanAccept(outputGrid, made) && GraphUtils.TryAcceptAll(outputGrid, made) <= 0)
			{
				if (made.parentInventory == null)
				{
					GraphUtils.DestroyIfUnplaced(made, "recycler output");
				}
				return;
			}
		}
		finally
		{
			isProducing = false;
		}
		GraphUtils.EmporiumTryAdd(outputGrid, made);
	}

	public static void CreateTooltip(RichTextBuilder builder, GameItem item)
	{
		if (!IsRecycler(item) || item.IsTag("BROKEN_MACHINE_TAG"))
		{
			return;
		}
		int itemsPerNight = GetItemsPerNight(item);
		builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_recycler_tooltip_capacity", "Recycling Capacity: {0} Items per night", itemsPerNight), ignoreEmpty: true, BonusColor(itemsPerNight, 4));
		int num = Math.Min(GetYieldPercent(item), GetHighestUsefulYieldPercent());
		int num2 = num - 100;
		string text = ((num2 >= 0) ? "+" : "-") + Math.Abs(num2);
		builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_recycler_tooltip_yield_bonus", "Yield Bonus: {0}%", text), ignoreEmpty: true, BonusColor(num, 100));
		int @int = item.GetTagReadonly("RECYCLER_LAST_NIGHT_COUNT_INT").GetInt();
		if (@int > 0)
		{
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_recycler_tooltip_last_night", "Items Recycled (Last Night): {0}", @int), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
		}
		foreach (KeyValuePair<string, Func<string>> outputName in OutputNames)
		{
			AddProgressLine(builder, item, outputName.Key, outputName.Value);
		}
		foreach (string supplyId in SupplyOutputs)
		{
			AddProgressLine(builder, item, supplyId, () => GetSupplyName(supplyId));
		}
	}

	private static void AddProgressLine(RichTextBuilder builder, GameItem machine, string outputId, Func<string> name)
	{
		if (GetProgress(machine, outputId) > 0)
		{
			float progressRatio = GetProgressRatio(machine, outputId);
			builder.Add(name() + ": ", RenderHandler.ColorPalette.LightCyan);
			builder.AddProgressBar(progressRatio, 10, RenderHandler.ColorPalette.LightCyan, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
			builder.AddLine(Mathf.FloorToInt(progressRatio * 100f) + "%", ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
		}
	}

	private static RenderHandler.ColorPalette BonusColor(int value, int stock)
	{
		if (value > stock)
		{
			return RenderHandler.ColorPalette.LightGreen;
		}
		if (value < stock)
		{
			return RenderHandler.ColorPalette.LightOrange;
		}
		return RenderHandler.ColorPalette.LightCyan;
	}
}
