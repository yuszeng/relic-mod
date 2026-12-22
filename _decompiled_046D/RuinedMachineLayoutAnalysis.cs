using System;
using System.Collections.Generic;
using UnityEngine;

public static class RuinedMachineLayoutAnalysis
{
	public enum Kind
	{
		Screw,
		AccessPanel,
		CachePanel,
		Swiper,
		Wire,
		Plating,
		Device,
		Cell,
		Module,
		Loot,
		Unsupported
	}

	public class Part
	{
		public GameItem item;

		public Kind kind;

		public List<(int x, int y)> cells = new List<(int, int)>();

		public HashSet<int> adjacent = new HashSet<int>();

		public string Where()
		{
			return "[" + (item.modifiedShape.minX + 1) + "," + (item.modifiedShape.minY + 1) + "]";
		}
	}

	public class Report
	{
		public int size;

		public bool isInternal;

		public Dictionary<string, int> counts = new Dictionary<string, int>();

		public double value;

		public double cacheValue;

		public bool solvable = true;

		public List<string> errors = new List<string>();

		public List<string> warnings = new List<string>();

		public List<string> solution = new List<string>();
	}

	public class Stats
	{
		public int samples;

		public int unsolvable;

		public double valueSum;

		public double valueMin = double.MaxValue;

		public double valueMax = double.MinValue;

		public Dictionary<string, (int min, int max, long sum)> metrics = new Dictionary<string, (int, int, long)>();

		public double ValueAverage
		{
			get
			{
				if (samples <= 0)
				{
					return 0.0;
				}
				return valueSum / (double)samples;
			}
		}

		public void Add(Report report)
		{
			samples++;
			if (!report.solvable)
			{
				unsolvable++;
			}
			valueSum += report.value;
			valueMin = Math.Min(valueMin, report.value);
			valueMax = Math.Max(valueMax, report.value);
			foreach (KeyValuePair<string, int> count in report.counts)
			{
				if (metrics.TryGetValue(count.Key, out (int, int, long) value))
				{
					metrics[count.Key] = (Math.Min(value.Item1, count.Value), Math.Max(value.Item2, count.Value), value.Item3 + count.Value);
				}
				else
				{
					metrics[count.Key] = (count.Value, count.Value, count.Value);
				}
			}
		}
	}

	public const string M_ACCESS_PANEL = "Access panel";

	public const string M_DEVICES = "Anti-tamper devices";

	public const string M_CELLS = "Power cells";

	public const string M_WIRES = "Wires";

	public const string M_SCREWS = "Screws";

	public const string M_PLATING = "Plating";

	public const string M_MODULES = "Modules";

	public const string M_LOOT = "Other loot";

	public const string M_CACHE = "Cache panel";

	public const string M_SWIPER = "Card swiper";

	public const string M_STEPS = "Solution steps";

	public const string M_CELLS_USED = "Cells used";

	private const int MODULE_SAMPLES = 150;

	private const int CELL_SAMPLES = 30;

	private const int CACHE_SAMPLES = 60;

	private static readonly Dictionary<string, double> randomModuleValuesByShape = new Dictionary<string, double>();

	private static readonly Dictionary<string, double> idValues = new Dictionary<string, double>();

	private static readonly Dictionary<(string id, int size), double> cellRollValues = new Dictionary<(string, int), double>();

	private static readonly Dictionary<(int score, int size), double> cacheValues = new Dictionary<(int, int), double>();

	private static double randomModuleValue = -1.0;

	public static string[] MetricNames(bool isInternal)
	{
		if (isInternal)
		{
			return new string[11]
			{
				"Anti-tamper devices", "Power cells", "Wires", "Screws", "Plating", "Modules", "Other loot", "Cache panel", "Card swiper", "Solution steps",
				"Cells used"
			};
		}
		return new string[6] { "Access panel", "Screws", "Plating", "Modules", "Other loot", "Cells used" };
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		idValues.Clear();
		cellRollValues.Clear();
		cacheValues.Clear();
		randomModuleValuesByShape.Clear();
		randomModuleValue = -1.0;
	}

	public static double ItemValue(GameItem item)
	{
		return (double)item.GetBaseValue() * (double)Math.Max(1, item.unitCount);
	}

	public static double IdValue(string id)
	{
		if (idValues.TryGetValue(id, out var value))
		{
			return value;
		}
		GameItem gameItem = ItemSpawner.Spawn(id);
		value = ((gameItem != null) ? ItemValue(gameItem) : 0.0);
		gameItem?.Destroy();
		idValues[id] = value;
		return value;
	}

	public static double RandomModuleValue(string shapeKey)
	{
		if (randomModuleValue < 0.0)
		{
			Dictionary<string, (double, int)> dictionary = new Dictionary<string, (double, int)>();
			double num = 0.0;
			int num2 = 0;
			for (int i = 0; i < 150; i++)
			{
				GameItem gameItem = ItemSpawner.Spawn(ModuleHelper.GetRandomModuleId());
				if (gameItem != null)
				{
					double num3 = ItemValue(gameItem);
					string key = RuinedMachineLayouts.ShapeKey(gameItem);
					dictionary.TryGetValue(key, out var value);
					dictionary[key] = (value.Item1 + num3, value.Item2 + 1);
					num += num3;
					num2++;
					gameItem.Destroy();
				}
			}
			randomModuleValue = ((num2 > 0) ? (num / (double)num2) : 0.0);
			foreach (KeyValuePair<string, (double, int)> item in dictionary)
			{
				randomModuleValuesByShape[item.Key] = item.Value.Item1 / (double)item.Value.Item2;
			}
		}
		if (shapeKey == null || !randomModuleValuesByShape.TryGetValue(shapeKey, out var value2))
		{
			return randomModuleValue;
		}
		return value2;
	}

	public static double CellRollValue(string id, int size)
	{
		if (cellRollValues.TryGetValue((id, size), out var value))
		{
			return value;
		}
		double num = 0.0;
		for (int i = 0; i < 30; i++)
		{
			GameItem gameItem = ItemSpawner.Spawn(id);
			if (gameItem != null)
			{
				RuinedMachineHelper.RollCellCharge(gameItem, size);
				num += ItemValue(gameItem);
				gameItem.Destroy();
			}
		}
		value = num / 30.0;
		cellRollValues[(id, size)] = value;
		return value;
	}

	public static double CacheValue(int score, int size)
	{
		if (cacheValues.TryGetValue((score, size), out var value))
		{
			return value;
		}
		double num = 0.0;
		for (int i = 0; i < 60; i++)
		{
			foreach (GameItem item in RuinedMachineHelper.RollCacheLoot(score, size))
			{
				if (item != null)
				{
					num += ItemValue(item);
					item.Destroy();
				}
			}
		}
		value = num / 60.0;
		cacheValues[(score, size)] = value;
		return value;
	}

	public static double CacheValueRandomLock(int size)
	{
		double num = 0.0;
		int num2 = 0;
		(string, int)[] cACHE_LOCKS = RuinedMachineHelper.CACHE_LOCKS;
		for (int i = 0; i < cACHE_LOCKS.Length; i++)
		{
			(string, int) tuple = cACHE_LOCKS[i];
			string item = tuple.Item1;
			int item2 = tuple.Item2;
			num += (double)item2 * CacheValue(1 + size + RuinedMachineHelper.GetCacheLockScore(item), size);
			num2 += item2;
		}
		if (num2 <= 0)
		{
			return 0.0;
		}
		return num / (double)num2;
	}

	private static Kind Classify(GameItem item, bool isInternal)
	{
		if (item.IsTag("RUINED_SCREW_TAG"))
		{
			return Kind.Screw;
		}
		if (item.IsTag("RUINED_ACCESS_PANEL_TAG"))
		{
			if (!isInternal)
			{
				return Kind.AccessPanel;
			}
			return Kind.CachePanel;
		}
		if (item.IsTag("RUINED_CARD_SWIPER_TAG"))
		{
			return Kind.Swiper;
		}
		if (item.IsTag("RUINED_WIRE_TAG"))
		{
			return Kind.Wire;
		}
		if (item.IsTag("RUINED_STRUCTURAL_PANEL_TAG"))
		{
			return Kind.Plating;
		}
		if (item.IsTag("RUINED_ANTI_TAMPER_TAG"))
		{
			return Kind.Device;
		}
		if (item.IsTag("RUINED_CLAMP_TAG") || item.IsTag("RUINED_REVERSE_CLAMP_TAG") || item.IsTag("RUINED_REINFORCED_PANEL_TAG"))
		{
			return Kind.Unsupported;
		}
		if (RuinedMachineLayouts.IsCell(item))
		{
			return Kind.Cell;
		}
		if (RuinedMachineLayouts.IsModule(item))
		{
			return Kind.Module;
		}
		return Kind.Loot;
	}

	public static List<Part> ReadParts(GameGridInventory grid, bool isInternal)
	{
		List<Part> list = new List<Part>();
		Dictionary<(int, int), int> dictionary = new Dictionary<(int, int), int>();
		foreach (GameItem childItem in grid.childItems)
		{
			Part part = new Part
			{
				item = childItem,
				kind = Classify(childItem, isInternal)
			};
			GridShape modifiedShape = childItem.modifiedShape;
			for (int i = modifiedShape.minY; i <= modifiedShape.maxY; i++)
			{
				for (int j = modifiedShape.minX; j <= modifiedShape.maxX; j++)
				{
					if (modifiedShape.Get(j, i) == 1)
					{
						part.cells.Add((j, i));
						dictionary[(j, i)] = list.Count;
					}
				}
			}
			list.Add(part);
		}
		(int, int)[] array = new(int, int)[4]
		{
			(1, 0),
			(-1, 0),
			(0, 1),
			(0, -1)
		};
		for (int k = 0; k < list.Count; k++)
		{
			foreach (var cell in list[k].cells)
			{
				int item = cell.x;
				int item2 = cell.y;
				(int, int)[] array2 = array;
				for (int l = 0; l < array2.Length; l++)
				{
					var (num, num2) = array2[l];
					if (dictionary.TryGetValue((item + num, item2 + num2), out var value) && value != k)
					{
						list[k].adjacent.Add(value);
					}
				}
			}
		}
		return list;
	}

	private static HashSet<int> Circuit(List<Part> parts, int start, bool[] removed)
	{
		HashSet<int> hashSet = new HashSet<int> { start };
		Queue<int> queue = new Queue<int>();
		queue.Enqueue(start);
		while (queue.Count > 0)
		{
			int num = queue.Dequeue();
			if (num != start && parts[num].kind != Kind.Wire)
			{
				continue;
			}
			foreach (int item in parts[num].adjacent)
			{
				if (!removed[item] && hashSet.Add(item))
				{
					queue.Enqueue(item);
				}
			}
		}
		hashSet.Remove(start);
		return hashSet;
	}

	private static bool IsArmed(List<Part> parts, int device, bool[] removed)
	{
		if (removed[device])
		{
			return false;
		}
		foreach (int item in Circuit(parts, device, removed))
		{
			if (parts[item].kind == Kind.Cell)
			{
				return true;
			}
		}
		return false;
	}

	private static List<int> ArmedDevicesOn(List<Part> parts, List<int> devices, int part, bool[] removed)
	{
		List<int> list = new List<int>();
		foreach (int device in devices)
		{
			if (device != part && IsArmed(parts, device, removed) && Circuit(parts, device, removed).Contains(part))
			{
				list.Add(device);
			}
		}
		return list;
	}

	private static bool TryRemove(List<Part> parts, List<int> devices, int part, bool[] removed)
	{
		List<int> list = ArmedDevicesOn(parts, devices, part, removed);
		removed[part] = true;
		foreach (int item in list)
		{
			if (IsArmed(parts, item, removed))
			{
				removed[part] = false;
				return false;
			}
		}
		return true;
	}

	private static bool IsPinned(List<Part> parts, int part, bool[] removed)
	{
		foreach (int item in parts[part].adjacent)
		{
			if (!removed[item] && (parts[item].kind == Kind.Screw || parts[item].kind == Kind.Swiper))
			{
				return true;
			}
		}
		return false;
	}

	private static void Solve(List<Part> parts, List<int> devices, Report report)
	{
		bool[] array = new bool[parts.Count];
		int num = parts.Count * 2 + 8;
		while (num-- > 0)
		{
			bool flag = false;
			foreach (int device in devices)
			{
				flag |= IsArmed(parts, device, array);
			}
			if (!flag)
			{
				break;
			}
			bool flag2 = false;
			for (int i = 0; i < parts.Count; i++)
			{
				if (flag2)
				{
					break;
				}
				if (!array[i] && parts[i].kind == Kind.Cell && !IsPinned(parts, i, array) && ArmedDevicesOn(parts, devices, i, array).Count != 0 && TryRemove(parts, devices, i, array))
				{
					report.solution.Add("Pull the cell at " + parts[i].Where());
					flag2 = true;
				}
			}
			if (flag2)
			{
				continue;
			}
			for (int j = 0; j < parts.Count; j++)
			{
				if (flag2)
				{
					break;
				}
				if (array[j] || parts[j].kind != 0)
				{
					continue;
				}
				bool flag3 = false;
				foreach (int item in parts[j].adjacent)
				{
					if (!array[item] && parts[item].kind == Kind.Cell && ArmedDevicesOn(parts, devices, item, array).Count > 0)
					{
						flag3 = true;
					}
				}
				if (flag3 && ArmedDevicesOn(parts, devices, j, array).Count <= 0)
				{
					array[j] = true;
					report.solution.Add("Unscrew " + parts[j].Where());
					flag2 = true;
				}
			}
			if (flag2)
			{
				continue;
			}
			for (int k = 0; k < parts.Count; k++)
			{
				if (flag2)
				{
					break;
				}
				if (!array[k] && parts[k].kind == Kind.Wire && ArmedDevicesOn(parts, devices, k, array).Count != 0 && TryRemove(parts, devices, k, array))
				{
					report.solution.Add("Cut the wire at " + parts[k].Where());
					flag2 = true;
				}
			}
			if (!flag2)
			{
				break;
			}
		}
		foreach (int device2 in devices)
		{
			if (!IsArmed(parts, device2, array))
			{
				continue;
			}
			report.solvable = false;
			int num2 = 0;
			foreach (int item2 in Circuit(parts, device2, array))
			{
				if (parts[item2].kind == Kind.Cell)
				{
					num2++;
				}
			}
			string text = ((num2 >= 2) ? (num2 + " cells feed it and no single wire sits between it and all of them. Put the cells behind one neck wire that touches nothing else of the circuit.") : "its cell is held by a screw that sits on the live circuit, and no wire cut isolates it. Move the screw off the wires and the device, or give the feed a wire.");
			report.errors.Add("No clean solution: the anti-tamper device at " + parts[device2].Where() + " cannot be powered down without firing, " + text);
		}
	}

	public static Report Analyze(GameGridInventory grid, int size, bool isInternal, bool standIns)
	{
		Report report = new Report
		{
			size = size,
			isInternal = isInternal
		};
		List<Part> list = ReadParts(grid, isInternal);
		RuinedMachineHelper.LayoutParams layoutParams = RuinedMachineHelper.GetLayoutParams(size);
		string[] array = MetricNames(isInternal);
		foreach (string key in array)
		{
			report.counts[key] = 0;
		}
		List<int> list2 = new List<int>();
		List<int> list3 = new List<int>();
		List<int> list4 = new List<int>();
		int num = 0;
		for (int j = 0; j < list.Count; j++)
		{
			Part part = list[j];
			num += part.cells.Count;
			switch (part.kind)
			{
			case Kind.Screw:
				Count(report, "Screws");
				break;
			case Kind.AccessPanel:
				Count(report, "Access panel");
				break;
			case Kind.CachePanel:
				Count(report, "Cache panel");
				list3.Add(j);
				break;
			case Kind.Swiper:
				Count(report, "Card swiper");
				list4.Add(j);
				break;
			case Kind.Wire:
				Count(report, "Wires");
				break;
			case Kind.Plating:
				Count(report, "Plating");
				break;
			case Kind.Device:
				Count(report, "Anti-tamper devices");
				list2.Add(j);
				break;
			case Kind.Cell:
				Count(report, "Power cells");
				break;
			case Kind.Module:
				Count(report, "Modules");
				break;
			case Kind.Loot:
				Count(report, "Other loot");
				break;
			}
			report.value += PartValue(part, size, standIns);
		}
		report.counts["Cells used"] = num;
		if (isInternal)
		{
			Solve(list, list2, report);
			report.counts["Solution steps"] = report.solution.Count;
			CheckInternal(list, list2, list3, list4, layoutParams, size, report);
			if (list3.Count > 0)
			{
				report.cacheValue = ExpectedCacheValue(list, list4, size, standIns);
				report.value += report.cacheValue;
			}
		}
		else
		{
			CheckExternal(grid, list, report);
		}
		return report;
	}

	private static void Count(Report report, string metric)
	{
		if (report.counts.ContainsKey(metric))
		{
			report.counts[metric]++;
		}
	}

	private static double PartValue(Part part, int size, bool standIns)
	{
		switch (part.kind)
		{
		case Kind.Screw:
			return 0.25 * IdValue("nuts_metal");
		case Kind.Wire:
			return 0.35 * IdValue("wire");
		case Kind.AccessPanel:
		case Kind.CachePanel:
		case Kind.Plating:
			return IdValue("scrap_metal");
		case Kind.Device:
			return IdValue("common_electronic");
		case Kind.Swiper:
		case Kind.Unsupported:
			return 0.0;
		default:
			if (standIns)
			{
				string @string = part.item.GetTagReadonly("RM_EDIT_ID_STRING").GetString();
				string s = part.item.GetTagReadonly("RM_EDIT_OPT_STRING").GetString() ?? "";
				if ("@random_module".Equals(@string))
				{
					return RandomModuleValue(RuinedMachineLayouts.ShapeKey(part.item));
				}
				if (part.kind == Kind.Cell && !int.TryParse(s, out var _))
				{
					return CellRollValue(string.IsNullOrEmpty(@string) ? part.item.identifier : @string, size);
				}
			}
			return ItemValue(part.item);
		}
	}

	private static double ExpectedCacheValue(List<Part> parts, List<int> swipers, int size, bool standIns)
	{
		int num = swipers.FindIndex((int index) => Touches(parts, index, Kind.CachePanel));
		if (num < 0)
		{
			return CacheValue(1 + size, size);
		}
		GameItem item = parts[swipers[num]].item;
		if (standIns && string.IsNullOrEmpty(item.GetTagReadonly("RM_EDIT_OPT_STRING").GetString()))
		{
			return CacheValueRandomLock(size);
		}
		string @string = item.GetTagReadonly("LOCK_ID").GetString();
		return CacheValue(1 + size + RuinedMachineHelper.GetCacheLockScore(@string), size);
	}

	private static bool Touches(List<Part> parts, int part, params Kind[] kinds)
	{
		foreach (int item in parts[part].adjacent)
		{
			if (Array.IndexOf(kinds, parts[item].kind) >= 0)
			{
				return true;
			}
		}
		return false;
	}

	private static void CheckInternal(List<Part> parts, List<int> devices, List<int> cachePanels, List<int> swipers, RuinedMachineHelper.LayoutParams rules, int size, Report report)
	{
		bool[] removed = new bool[parts.Count];
		if (devices.Count == 0)
		{
			report.warnings.Add("No anti-tamper device: nothing guards this section. The generator always builds it around " + rules.guards + ".");
		}
		if (cachePanels.Count > 1)
		{
			report.errors.Add("More than one cache panel: a machine has one cache, the second panel would open nothing.");
		}
		if (swipers.Count > 1)
		{
			report.errors.Add("More than one card swiper: the cache score reads a single keycard.");
		}
		HashSet<int> hashSet = new HashSet<int>();
		bool flag = false;
		foreach (int device in devices)
		{
			HashSet<int> hashSet2 = Circuit(parts, device, removed);
			int num = 0;
			foreach (int item in hashSet2)
			{
				if (parts[item].kind == Kind.Cell)
				{
					num++;
					if (!hashSet.Add(item))
					{
						flag = true;
					}
				}
			}
			if (num == 0)
			{
				report.warnings.Add("The device at " + parts[device].Where() + " has no cell on its circuit: it is dead from the start and guards nothing.");
			}
			if (num >= 2 && !flag && rules.doubleFeedChance == 0)
			{
				report.warnings.Add("Double feed at " + parts[device].Where() + ": the generator never feeds a device from two cells on a " + RuinedMachineHelper.GetSizeName(size).ToLower() + " machine.");
			}
			foreach (int item2 in parts[device].adjacent)
			{
				if (parts[item2].kind == Kind.Module || parts[item2].kind == Kind.Loot)
				{
					report.warnings.Add("Loot at " + parts[item2].Where() + " sits straight against a device. The generator keeps every reward at least one wire away.");
				}
			}
		}
		if (flag && rules.powerBusChance == 0)
		{
			report.warnings.Add("Two devices share a cell (power bus): the generator only does this on large machines.");
		}
		for (int i = 0; i < parts.Count; i++)
		{
			Part part = parts[i];
			switch (part.kind)
			{
			case Kind.Screw:
				if (Touches(parts, i, Kind.Wire, Kind.Device))
				{
					report.warnings.Add("The screw at " + part.Where() + " touches a wire or a device: unscrewing it while that circuit is live fires it. The generator keeps screws off every circuit.");
				}
				break;
			case Kind.CachePanel:
				if (Touches(parts, i, Kind.Wire, Kind.Device))
				{
					report.warnings.Add("The cache panel at " + part.Where() + " touches a wire or a device: prying it becomes a tamper. The generator keeps it off every circuit.");
				}
				break;
			case Kind.Swiper:
				if (Touches(parts, i, Kind.Cell, Kind.Module, Kind.Loot))
				{
					report.errors.Add("The card swiper at " + part.Where() + " pins loot or a cell: the core puzzle would need a keycard the player may not have. It may only touch the cache panel.");
				}
				if (Touches(parts, i, Kind.Wire, Kind.Device))
				{
					report.warnings.Add("The card swiper at " + part.Where() + " touches a wire or a device. The generator keeps it off every circuit.");
				}
				if (!Touches(parts, i, Kind.CachePanel))
				{
					report.warnings.Add("The card swiper at " + part.Where() + " does not touch the cache panel: it locks nothing.");
				}
				if (rules.cacheSwiperChance == 0)
				{
					report.warnings.Add("Card swiper on a " + RuinedMachineHelper.GetSizeName(size).ToLower() + " machine: the generator never places one at this size.");
				}
				break;
			case Kind.Cell:
			{
				bool num2 = "energy_credit_ext".Equals(part.item.identifier);
				if (num2 && rules.extendedCellChance == 0)
				{
					report.warnings.Add("Extended cell at " + part.Where() + ": the generator only uses normal cells at this size.");
				}
				if (!num2 && rules.extendedCellChance >= 100)
				{
					report.warnings.Add("Normal cell at " + part.Where() + ": the generator only uses extended cells at this size.");
				}
				break;
			}
			case Kind.Unsupported:
				report.warnings.Add(part.item.name + " at " + part.Where() + ": the generator does not use this part.");
				break;
			}
		}
		if (swipers.Count > 0 && cachePanels.Count == 0)
		{
			report.warnings.Add("A card swiper without a cache panel locks nothing.");
		}
	}

	private static void CheckExternal(GameGridInventory grid, List<Part> parts, Report report)
	{
		List<int> list = new List<int>();
		for (int i = 0; i < parts.Count; i++)
		{
			Part part = parts[i];
			switch (part.kind)
			{
			case Kind.AccessPanel:
				list.Add(i);
				break;
			case Kind.Wire:
			case Kind.Device:
			case Kind.Cell:
				report.warnings.Add(part.item.name + " at " + part.Where() + ": the generator builds no circuit in the external section.");
				break;
			case Kind.Swiper:
			case Kind.Unsupported:
				report.warnings.Add(part.item.name + " at " + part.Where() + ": the generator does not use this part outside.");
				break;
			case Kind.Module:
			{
				string @string = part.item.GetTagReadonly("RM_EDIT_OPT_STRING").GetString();
				if ("stuck".Equals(@string))
				{
					report.warnings.Add("Stuck module at " + part.Where() + ": the loose module outside is never stuck in a generated machine.");
				}
				break;
			}
			}
		}
		if (list.Count == 0)
		{
			report.errors.Add("No access panel: the internal section could never be opened.");
			return;
		}
		if (list.Count > 1)
		{
			report.errors.Add("More than one access panel: the first one pried off opens the internal section, the others do nothing.");
		}
		Part part2 = parts[list[0]];
		if (!"rm_access_panel".Equals(part2.item.identifier))
		{
			report.warnings.Add("The generator uses the 3x3 access panel outside, not the small one.");
		}
		int num = 0;
		foreach (int item in part2.adjacent)
		{
			if (parts[item].kind == Kind.Screw)
			{
				num++;
			}
		}
		switch (num)
		{
		case 0:
			report.warnings.Add("No screw holds the access panel: it can be pried off at once. The generator pins it with one screw per side.");
			break;
		default:
			report.warnings.Add(num + " screw(s) hold the access panel. The generator pins it with four, one centered on each side.");
			break;
		case 4:
			break;
		}
		GridShape modifiedShape = part2.item.modifiedShape;
		int num2 = (grid.inventoryShape.width - modifiedShape.globalWidth) / 2;
		int num3 = (grid.inventoryShape.height - modifiedShape.globalHeight) / 2;
		if (modifiedShape.minX != num2 || modifiedShape.minY != num3)
		{
			report.warnings.Add("The access panel is off center. The generator puts it dead center, at [" + (num2 + 1) + "," + (num3 + 1) + "].");
		}
	}

	public static List<string> GeneratorRules(int size, bool isInternal)
	{
		RuinedMachineHelper.LayoutParams layoutParams = RuinedMachineHelper.GetLayoutParams(size);
		(int width, int height) gridSize = RuinedMachineHelper.GetGridSize(size);
		int item = gridSize.width;
		int item2 = gridSize.height;
		List<string> list = new List<string>();
		if (!isInternal)
		{
			list.Add("Grid " + item + "x" + item2 + ". Every empty cell is sealed as plating.");
			list.Add("One 3x3 access panel dead center, one screw centered on each of its four sides.");
			list.Add("Structural plating: " + layoutParams.externalPlatingMin + " to " + layoutParams.externalPlatingMax + " plates (3x2), anywhere.");
			list.Add("Loose module: " + layoutParams.externalModuleChance + "% chance, a random module, never stuck.");
			list.Add("No wires, devices or cells: nothing outside is on a circuit.");
			return list;
		}
		list.Add("Grid " + item + "x" + item2 + ". Every empty cell is sealed as plating.");
		list.Add("Anti-tamper devices: " + layoutParams.guards + ". Each has a trunk of " + layoutParams.trunkMin + " to " + layoutParams.trunkMax + " wires with a prize module at its end, never straight against a device.");
		list.Add("Prize: a random module " + layoutParams.prizeModuleChance + "% of the time, a salvage module (corrupt or ruined) otherwise.");
		list.Add("Feed: one cell on a run of 0 to " + layoutParams.feedMax + " wires out of the device (short runs likelier). No two circuits touch.");
		list.Add("Double feed (two cells behind one neck wire, only the neck cut is clean): " + layoutParams.doubleFeedChance + "% per device.");
		list.Add("Power bus (both devices on one hub, 2 to 3 cells behind one neck): " + layoutParams.powerBusChance + "%.");
		list.Add("Cells: " + layoutParams.extendedCellChance + "% extended, charged " + layoutParams.chargePercentMin + " to " + layoutParams.chargePercentMax + "% of capacity.");
		list.Add("Plating over a prize: " + layoutParams.platingChance + "% chance for 1 to " + layoutParams.platingMax + " plates.");
		list.Add("Small loot: " + ((layoutParams.electronicsMin == layoutParams.electronicsMax) ? layoutParams.electronicsMin.ToString() : (layoutParams.electronicsMin + " to " + layoutParams.electronicsMax)) + " (electronic part, one in five a turbo booster), mostly hanging off a trunk.");
		list.Add("Salvage modules (corrupt, ruined): " + layoutParams.salvageChance + "% each.");
		list.Add("Modules inside: " + 75 + "% stuck.");
		list.Add("Screws: 0 to " + layoutParams.screwPairsMax + " pairs, pinning a cell or a prize, never touching a wire or a device.");
		list.Add("Cache panel (2x2): " + layoutParams.cacheChance + "%, off every circuit. Card swiper on it: " + layoutParams.cacheSwiperChance + "%, touching only the panel.");
		list.Add("Always solvable: each device dies by pulling its only cell or by cutting the one wire between it and all its cells.");
		return list;
	}

	public static GameGridInventory CreateScratchGrid(int size, bool isInternal)
	{
		(int width, int height) gridSize = RuinedMachineHelper.GetGridSize(size);
		int item = gridSize.width;
		int item2 = gridSize.height;
		GameGridInventory gameGridInventory = new GameGridInventory(item, item2);
		gameGridInventory.identifier = (isInternal ? "rm_internal_grid" : "rm_external_grid");
		gameGridInventory.handler.gameObject.name = "Node RuinedMachineLayoutScratch";
		gameGridInventory.handler.gameObject.SetActive(value: false);
		return gameGridInventory;
	}

	public static void ClearGrid(GameGridInventory grid, int size)
	{
		foreach (GameItem childItem in grid.childItems)
		{
			childItem.Destroy();
		}
		var (width, height) = RuinedMachineHelper.GetGridSize(size);
		grid.SetShape(width, height);
	}

	public static Report SampleGenerated(GameGridInventory scratch, int size, bool isInternal)
	{
		if (isInternal)
		{
			RuinedMachineHelper.PopulateInternalGrid(scratch, size);
		}
		else
		{
			RuinedMachineHelper.PopulateExternalGrid(scratch, size);
		}
		Report result = Analyze(scratch, size, isInternal, standIns: false);
		ClearGrid(scratch, size);
		return result;
	}
}
