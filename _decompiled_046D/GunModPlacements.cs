using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;

public static class GunModPlacements
{
	public class Source
	{
		public readonly List<GunModPlacement> placements = new List<GunModPlacement>();

		public readonly List<GunModGunRule> guns = new List<GunModGunRule>();

		public bool dirty;

		public string id { get; internal set; }

		public string filePath { get; internal set; }

		public bool IsVanilla => string.IsNullOrEmpty(id);

		public bool IsFileBacked => !string.IsNullOrEmpty(filePath);

		public GunModPlacement Find(string gunId, string modId)
		{
			foreach (GunModPlacement placement in placements)
			{
				if (placement.gun == gunId && placement.mod == modId)
				{
					return placement;
				}
			}
			return null;
		}

		public GunModGunRule FindGun(string gunId)
		{
			foreach (GunModGunRule gun in guns)
			{
				if (gun.gun == gunId)
				{
					return gun;
				}
			}
			return null;
		}
	}

	private class BindState
	{
		public Func<GameItem, GameInventory, SlotMarker, GridShape, TagSystem, GameItem, List<ItemSpriteModifier>> sprites;

		public Func<GameItem, GameInventory, SlotMarker, GridShape, TagSystem, GameItem, GridShape> cells;

		public Func<GameItem, GameInventory, bool> fit;
	}

	public const string FOLDER = "GunMods";

	public const string DEFAULT_FILE_NAME = "placements.json";

	public const string DEFAULT_ATLAS = "Items/items_mod";

	public const string VANILLA_SOURCE = "";

	public const string VANILLA_RESOURCE = "Data/gun_mod_placements";

	private static readonly List<Source> sources = new List<Source>();

	private static readonly Dictionary<string, Dictionary<string, GunModPlacement>> effective = new Dictionary<string, Dictionary<string, GunModPlacement>>();

	private static readonly Dictionary<string, GunModGunRule> gunRules = new Dictionary<string, GunModGunRule>();

	private static readonly HashSet<string> warned = new HashSet<string>();

	private static readonly HashSet<string> modsWithSprite = new HashSet<string>();

	private static readonly HashSet<string> modsWithCells = new HashSet<string>();

	private static readonly ConditionalWeakTable<GameItem, BindState> bound = new ConditionalWeakTable<GameItem, BindState>();

	private static bool vanillaLoaded;

	private static bool stale = true;

	public static bool Bypass;

	public static IReadOnlyList<Source> Sources
	{
		get
		{
			EnsureCurrent();
			return sources;
		}
	}

	public static Source VanillaSource
	{
		get
		{
			EnsureCurrent();
			if (sources.Count <= 0 || !sources[0].IsVanilla)
			{
				return null;
			}
			return sources[0];
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		sources.Clear();
		effective.Clear();
		gunRules.Clear();
		warned.Clear();
		modsWithSprite.Clear();
		modsWithCells.Clear();
		vanillaLoaded = false;
		stale = true;
		Bypass = false;
	}

	private static string Key(string gunId, string modId)
	{
		return gunId + "|" + modId;
	}

	public static GunModPlacement Find(string gunId, string modId)
	{
		if (Bypass || gunId == null || modId == null)
		{
			return null;
		}
		EnsureCurrent();
		if (!effective.TryGetValue(gunId, out var value) || !value.TryGetValue(modId, out var value2))
		{
			return null;
		}
		return value2;
	}

	public static GunModPlacement Find(GameItem gun, GameItem mod)
	{
		if (gun == null || mod == null)
		{
			return null;
		}
		return Find(gun.identifier, mod.identifier);
	}

	public static bool IsListedOnly(string gunId)
	{
		if (Bypass || gunId == null)
		{
			return false;
		}
		EnsureCurrent();
		if (gunRules.TryGetValue(gunId, out var value))
		{
			return value.listedOnly;
		}
		return false;
	}

	public static GunModFit GetFit(string gunId, string modId)
	{
		GunModPlacement gunModPlacement = Find(gunId, modId);
		if (gunModPlacement != null)
		{
			if (!gunModPlacement.blocked)
			{
				return GunModFit.Yes;
			}
			return GunModFit.No;
		}
		if (!IsListedOnly(gunId))
		{
			return GunModFit.Unknown;
		}
		return GunModFit.No;
	}

	public static GunModFit GetFit(GameItem gun, GameItem mod)
	{
		if (gun == null || mod == null)
		{
			return GunModFit.Unknown;
		}
		return GetFit(gun.identifier, mod.identifier);
	}

	public static GameItem Bind(GameItem mod, string modId = null)
	{
		if (mod == null)
		{
			return null;
		}
		string text = (string.IsNullOrEmpty(modId) ? mod.identifier : modId);
		return BindHooks(mod, text, string.IsNullOrEmpty(text));
	}

	public static GameItem BindFully(GameItem mod)
	{
		if (mod != null)
		{
			return BindHooks(mod, mod.identifier, all: true);
		}
		return null;
	}

	private static GameItem BindHooks(GameItem mod, string id, bool all)
	{
		BindState orCreateValue = bound.GetOrCreateValue(mod);
		if (!all)
		{
			EnsureCurrent();
		}
		if ((orCreateValue.sprites == null || (object)mod.parentItemSpriteModifierForItemFunc != orCreateValue.sprites) && (all || mod.parentItemSpriteModifierForItemFunc != null || modsWithSprite.Contains(id)))
		{
			Func<GameItem, GameInventory, SlotMarker, GridShape, TagSystem, GameItem, List<ItemSpriteModifier>> codeSprites = mod.parentItemSpriteModifierForItemFunc;
			mod.parentItemSpriteModifierForItemFunc = delegate(GameItem item, GameInventory inventory, SlotMarker slot, GridShape shape, TagSystem state, GameItem parent)
			{
				GunModPlacement gunModPlacement2 = Find(parent, item);
				if (gunModPlacement2 == null)
				{
					return codeSprites?.Invoke(item, inventory, slot, shape, state, parent);
				}
				List<ItemSpriteModifier> list = new List<ItemSpriteModifier>();
				AddSprite(gunModPlacement2, list);
				return list;
			};
			orCreateValue.sprites = mod.parentItemSpriteModifierForItemFunc;
		}
		if ((orCreateValue.cells == null || (object)mod.parentItemShapeModifierForItemFunc != orCreateValue.cells) && (all || mod.parentItemShapeModifierForItemFunc != null || modsWithCells.Contains(id)))
		{
			Func<GameItem, GameInventory, SlotMarker, GridShape, TagSystem, GameItem, GridShape> codeShape = mod.parentItemShapeModifierForItemFunc;
			mod.parentItemShapeModifierForItemFunc = delegate(GameItem item, GameInventory inventory, SlotMarker slot, GridShape shape, TagSystem state, GameItem parent)
			{
				GunModPlacement gunModPlacement = Find(parent, item);
				return (gunModPlacement == null) ? codeShape?.Invoke(item, inventory, slot, shape, state, parent) : CreateFootprint(gunModPlacement);
			};
			orCreateValue.cells = mod.parentItemShapeModifierForItemFunc;
		}
		if (orCreateValue.fit == null || (object)mod.mayInventoryAddItemFunc != orCreateValue.fit)
		{
			Func<GameItem, GameInventory, bool> codeMayAdd = mod.mayInventoryAddItemFunc;
			mod.mayInventoryAddItemFunc = delegate(GameItem item, GameInventory inventory)
			{
				GameItem gameItem = inventory?.GetParentItem();
				if (gameItem != null && gameItem.IsTag("ADV_GUN_TAG"))
				{
					switch (GetFit(gameItem, item))
					{
					case GunModFit.Yes:
						return true;
					case GunModFit.No:
						return false;
					}
				}
				return codeMayAdd == null || codeMayAdd.InvokeAllReduce(item, inventory, InvokeFuncExtensions.BoolReduceOR);
			};
			orCreateValue.fit = mod.mayInventoryAddItemFunc;
		}
		return mod;
	}

	public static void AddSprite(GunModPlacement row, List<ItemSpriteModifier> list)
	{
		if (row != null && row.HasSprite)
		{
			Sprite sprite = ResolveSprite(row);
			if (!(sprite == null))
			{
				list.Add(new ItemSpriteModifier(sprite, new Vector2(row.x, row.y), row.orientation, row.flip).WithLayer(row.layer));
			}
		}
	}

	public static GridShape CreateFootprint(GunModPlacement row)
	{
		if (row == null || !row.HasFootprint)
		{
			return null;
		}
		return new GridShapeBuilder().SetDataFill(row.cellsW, row.cellsH, 1).SetTransform(row.cellsX, row.cellsY, flipped: false, 0);
	}

	public static Sprite ResolveSprite(GunModPlacement row)
	{
		if (row == null || !row.HasSprite)
		{
			return null;
		}
		if (row.resolveTried)
		{
			return row.resolved;
		}
		row.resolveTried = true;
		row.resolved = FindSprite(row.atlas, row.spriteMod, row.sprite);
		if (row.resolved == null)
		{
			WarnOnce("sprite:" + FormatSpriteKey(row), "[GunMods] Sprite '" + FormatSpriteKey(row) + "' of the placement " + row.gun + " / " + row.mod + " was not found.");
			row.resolved = RenderHandler.unknownSprite;
		}
		return row.resolved;
	}

	public static Sprite FindSprite(string atlas, string spriteMod, string sprite)
	{
		if (string.IsNullOrEmpty(sprite))
		{
			return null;
		}
		if (!string.IsNullOrEmpty(spriteMod))
		{
			LoadedMod loadedMod = ModLoader.Mods.Find((LoadedMod m) => m.Manifest.ID == spriteMod);
			if (loadedMod == null || !loadedMod.Sprites.TryGetValue(sprite, out var value))
			{
				return null;
			}
			return value;
		}
		return RenderHandler.TryLoadFromAtlas(string.IsNullOrEmpty(atlas) ? "Items/items_mod" : atlas, sprite);
	}

	public static void ParseSpriteKey(string key, out string atlas, out string spriteMod, out string sprite)
	{
		atlas = "";
		spriteMod = "";
		sprite = (key ?? "").Trim();
		int num = sprite.LastIndexOf(':');
		if (num >= 0)
		{
			string text = sprite.Substring(0, num).Trim();
			sprite = sprite.Substring(num + 1).Trim();
			if (text.Contains("/"))
			{
				atlas = ((text == "Items/items_mod") ? "" : text);
			}
			else
			{
				spriteMod = text;
			}
		}
	}

	public static string FormatSpriteKey(GunModPlacement row)
	{
		if (row == null || !row.HasSprite)
		{
			return "";
		}
		if (!string.IsNullOrEmpty(row.spriteMod))
		{
			return row.spriteMod + ":" + row.sprite;
		}
		if (!string.IsNullOrEmpty(row.atlas) && row.atlas != "Items/items_mod")
		{
			return row.atlas + ":" + row.sprite;
		}
		return row.sprite;
	}

	private static void EnsureCurrent()
	{
		if (!vanillaLoaded)
		{
			LoadVanilla();
		}
		if (stale)
		{
			Rebuild();
		}
	}

	private static void LoadVanilla()
	{
		vanillaLoaded = true;
		Source source = new Source
		{
			id = ""
		};
		string text = null;
		TextAsset textAsset = Resources.Load<TextAsset>("Data/gun_mod_placements");
		if (textAsset != null)
		{
			text = textAsset.text;
		}
		if (!string.IsNullOrEmpty(text))
		{
			Parse(text, source, "the vanilla table");
		}
		sources.Insert(0, source);
		stale = true;
	}

	private static bool Parse(string json, Source source, string label)
	{
		GunModPlacementFile gunModPlacementFile;
		try
		{
			gunModPlacementFile = JsonUtility.FromJson<GunModPlacementFile>(json);
		}
		catch (Exception ex)
		{
			Debug.LogError("[GunMods] " + label + ": invalid JSON, skipped: " + ex.Message);
			return false;
		}
		if (gunModPlacementFile == null)
		{
			return false;
		}
		GunModGunRule[] array = gunModPlacementFile.guns ?? Array.Empty<GunModGunRule>();
		foreach (GunModGunRule gunModGunRule in array)
		{
			if (gunModGunRule != null && !string.IsNullOrEmpty(gunModGunRule.gun))
			{
				gunModGunRule.source = source.id;
				source.guns.Add(gunModGunRule);
			}
		}
		GunModPlacement[] array2 = gunModPlacementFile.placements ?? Array.Empty<GunModPlacement>();
		foreach (GunModPlacement gunModPlacement in array2)
		{
			if (gunModPlacement == null || string.IsNullOrEmpty(gunModPlacement.gun) || string.IsNullOrEmpty(gunModPlacement.mod))
			{
				Debug.LogWarning("[GunMods] " + label + ": a placement without \"gun\" or \"mod\", skipped");
				continue;
			}
			gunModPlacement.source = source.id;
			source.placements.Add(gunModPlacement);
		}
		return true;
	}

	private static int SourceRank(Source source, List<LoadedMod> loaded)
	{
		if (source.IsVanilla)
		{
			return -1;
		}
		int num = loaded.FindIndex((LoadedMod m) => m.Manifest != null && m.Manifest.ID == source.id);
		if (num >= 0)
		{
			return num;
		}
		return int.MaxValue;
	}

	private static void Rebuild()
	{
		stale = false;
		effective.Clear();
		gunRules.Clear();
		List<LoadedMod> loaded = ModLoader.Mods;
		List<Source> collection = (from source in sources
			orderby SourceRank(source, loaded), (!source.IsFileBacked) ? 1 : 0
			select source).ToList();
		sources.Clear();
		sources.AddRange(collection);
		foreach (Source source in sources)
		{
			foreach (GunModGunRule gun in source.guns)
			{
				gunRules[gun.gun] = gun;
			}
			foreach (GunModPlacement placement in source.placements)
			{
				if (!effective.TryGetValue(placement.gun, out var value))
				{
					value = new Dictionary<string, GunModPlacement>();
					effective[placement.gun] = value;
				}
				if (value.TryGetValue(placement.mod, out var value2) && !string.IsNullOrEmpty(value2.source) && value2.source != source.id)
				{
					WarnOnce("clash:" + Key(placement.gun, placement.mod) + ":" + source.id, "[GunMods] " + source.id + " replaces the placement of " + value2.source + " for " + placement.gun + " / " + placement.mod + ".");
				}
				value[placement.mod] = placement;
			}
		}
		modsWithSprite.Clear();
		modsWithCells.Clear();
		foreach (Dictionary<string, GunModPlacement> value3 in effective.Values)
		{
			foreach (GunModPlacement value4 in value3.Values)
			{
				if (value4.HasSprite)
				{
					modsWithSprite.Add(value4.mod);
				}
				if (value4.HasFootprint)
				{
					modsWithCells.Add(value4.mod);
				}
			}
		}
	}

	private static void WarnOnce(string key, string message)
	{
		if (warned.Add(key))
		{
			Debug.LogWarning(message);
		}
	}

	public static void NotifyChanged()
	{
		stale = true;
		foreach (Source source in sources)
		{
			foreach (GunModPlacement placement in source.placements)
			{
				placement.resolved = null;
				placement.resolveTried = false;
			}
		}
	}

	public static void LoadMod(LoadedMod mod)
	{
		if (mod == null || mod.Manifest == null || string.IsNullOrEmpty(mod.Manifest.ID) || string.IsNullOrEmpty(mod.FolderPath))
		{
			return;
		}
		string modId = mod.Manifest.ID;
		sources.RemoveAll((Source s) => s.id == modId && s.IsFileBacked);
		stale = true;
		List<string> list = new List<string>();
		string[] array;
		foreach (string item in ModLoader.AssetFolders(mod, "GunMods"))
		{
			string[] files = System.IO.Directory.GetFiles(item, "*.json");
			Array.Sort(files, StringComparer.OrdinalIgnoreCase);
			array = files;
			foreach (string text in array)
			{
				if (!ModLoader.IsReplacedByBuild(mod, text, ".json"))
				{
					list.Add(text);
				}
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		string[] array2 = list.ToArray();
		int num = 0;
		array = array2;
		foreach (string text2 in array)
		{
			Source source = new Source
			{
				id = modId,
				filePath = Path.GetFullPath(text2)
			};
			try
			{
				Parse(File.ReadAllText(text2), source, Path.GetFileName(text2) + " (" + mod.Manifest.Name + ")");
			}
			catch (Exception ex)
			{
				Debug.LogError("[GunMods] Cannot read " + text2 + ": " + ex.Message);
				continue;
			}
			sources.Add(source);
			num += source.placements.Count;
		}
		if (array2.Length != 0)
		{
			UnityEngine.Debug.Log("[GunMods] " + mod.Manifest.Name + ": " + array2.Length + " file(s), " + num + " placement(s) loaded");
		}
	}

	private static Source CodeSource(string modId)
	{
		EnsureCurrent();
		Source source = sources.Find((Source s) => s.id == modId && !s.IsFileBacked);
		if (source == null)
		{
			source = new Source
			{
				id = modId
			};
			sources.Add(source);
		}
		return source;
	}

	public static GunModPlacement Register(string modId, GunModPlacement row)
	{
		if (string.IsNullOrEmpty(modId) || row == null || string.IsNullOrEmpty(row.gun) || string.IsNullOrEmpty(row.mod))
		{
			Debug.LogError("[GunMods] A placement needs a mod id, a gun id and a gun mod id");
			return null;
		}
		Source source = CodeSource(modId);
		source.placements.RemoveAll((GunModPlacement r) => r.gun == row.gun && r.mod == row.mod);
		row.source = modId;
		row.resolved = null;
		row.resolveTried = false;
		source.placements.Add(row);
		stale = true;
		return row;
	}

	public static void RegisterFit(string modId, string gunId, string gunModId, bool fits)
	{
		if (string.IsNullOrEmpty(modId) || string.IsNullOrEmpty(gunId) || string.IsNullOrEmpty(gunModId))
		{
			Debug.LogError("[GunMods] A compatibility rule needs a mod id, a gun id and a gun mod id");
			return;
		}
		Source source = CodeSource(modId);
		GunModPlacement gunModPlacement = source.Find(gunId, gunModId);
		if (gunModPlacement == null)
		{
			GunModPlacement gunModPlacement2 = Find(gunId, gunModId);
			gunModPlacement = ((gunModPlacement2 != null) ? gunModPlacement2.Clone() : new GunModPlacement
			{
				gun = gunId,
				mod = gunModId
			});
			gunModPlacement.source = modId;
			source.placements.Add(gunModPlacement);
		}
		gunModPlacement.blocked = !fits;
		stale = true;
	}

	public static void RegisterListedOnly(string modId, string gunId, bool listedOnly)
	{
		if (string.IsNullOrEmpty(modId) || string.IsNullOrEmpty(gunId))
		{
			Debug.LogError("[GunMods] A gun rule needs a mod id and a gun id");
			return;
		}
		Source source = CodeSource(modId);
		GunModGunRule gunModGunRule = source.FindGun(gunId);
		if (gunModGunRule == null)
		{
			gunModGunRule = new GunModGunRule
			{
				gun = gunId,
				source = modId
			};
			source.guns.Add(gunModGunRule);
		}
		gunModGunRule.listedOnly = listedOnly;
		stale = true;
	}

	public static int RemoveRegistered(string modId)
	{
		if (string.IsNullOrEmpty(modId))
		{
			return 0;
		}
		int num = 0;
		foreach (Source source in sources)
		{
			if (!(source.id != modId) && !source.IsFileBacked)
			{
				num += source.placements.Count + source.guns.Count;
			}
		}
		sources.RemoveAll((Source s) => s.id == modId && !s.IsFileBacked);
		if (num > 0)
		{
			stale = true;
		}
		return num;
	}

	public static Source EditableSource(LoadedMod mod)
	{
		if (mod == null || mod.Manifest == null || mod.Source != 0 || string.IsNullOrEmpty(mod.FolderPath))
		{
			return null;
		}
		EnsureCurrent();
		string path = Path.GetFullPath(Path.Combine(mod.FolderPath, "GunMods", "placements.json"));
		Source source = sources.Find((Source s) => s.id == mod.Manifest.ID && s.IsFileBacked && PathsEqual(s.filePath, path));
		if (source == null)
		{
			if (ModLoader.IsReplacedByBuild(mod, path, ".json"))
			{
				WarnOnce("build-file:" + mod.Manifest.ID, "[GunMods] " + mod.Manifest.Name + ": the build for game " + mod.Manifest.ActiveBuildKey + " ships its own GunMods/placements.json, so the Gun Mod Editor cannot edit this mod on this game version. Edit that build's file by hand, or run the editor on a game version that loads the mod's own file.");
				return null;
			}
			source = new Source
			{
				id = mod.Manifest.ID,
				filePath = path
			};
			sources.Add(source);
		}
		return source;
	}

	private static bool PathsEqual(string a, string b)
	{
		return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
	}

	private static bool IsUnder(string fullPath, string root)
	{
		if (string.IsNullOrEmpty(root))
		{
			return false;
		}
		string value = Path.GetFullPath(root).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
		return fullPath.StartsWith(value, StringComparison.OrdinalIgnoreCase);
	}

	private static bool IsInLocalModsFolder(string fullPath)
	{
		string text = Path.GetFullPath(ModLoader.ModsPath).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
		if (!fullPath.StartsWith(text, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		string[] array = fullPath.Substring(text.Length).Split('\\', '/');
		if (array.Length == 3 && array[0].Length > 0)
		{
			return string.Equals(array[1], "GunMods", StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	private static bool IsAllowedPath(Source source, out string fullPath)
	{
		fullPath = null;
		try
		{
			if (source == null || !source.IsFileBacked)
			{
				return false;
			}
			fullPath = Path.GetFullPath(source.filePath);
			if (!fullPath.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
			if (source.IsVanilla)
			{
				return false;
			}
			if (!IsInLocalModsFolder(fullPath))
			{
				return false;
			}
			LoadedMod loadedMod = ModLoader.Mods.Find((LoadedMod m) => m.Manifest.ID == source.id);
			if (loadedMod == null || loadedMod.Source != 0 || string.IsNullOrEmpty(loadedMod.FolderPath))
			{
				return false;
			}
			return IsUnder(fullPath, Path.Combine(loadedMod.FolderPath, "GunMods"));
		}
		catch
		{
			return false;
		}
	}

	public static bool CanSave(Source source)
	{
		string fullPath;
		return IsAllowedPath(source, out fullPath);
	}

	public static bool Save(Source source)
	{
		if (!IsAllowedPath(source, out var fullPath))
		{
			Debug.LogError("[GunMods] Refusing to write '" + source?.filePath + "': not the placement file of a local mod");
			return false;
		}
		try
		{
			string directoryName = Path.GetDirectoryName(fullPath);
			if (!string.IsNullOrEmpty(directoryName) && !System.IO.Directory.Exists(directoryName))
			{
				System.IO.Directory.CreateDirectory(directoryName);
			}
			File.WriteAllText(fullPath, Serialize(source));
			source.dirty = false;
			return true;
		}
		catch (Exception ex)
		{
			Debug.LogError("[GunMods] Cannot write " + fullPath + ": " + ex.Message);
			return false;
		}
	}

	public static bool Reload(Source source)
	{
		if (source == null || !source.IsFileBacked)
		{
			return false;
		}
		source.placements.Clear();
		source.guns.Clear();
		source.dirty = false;
		stale = true;
		try
		{
			if (!File.Exists(source.filePath))
			{
				return true;
			}
			return Parse(File.ReadAllText(source.filePath), source, Path.GetFileName(source.filePath));
		}
		catch (Exception ex)
		{
			Debug.LogError("[GunMods] Cannot read " + source.filePath + ": " + ex.Message);
			return false;
		}
	}

	public static string Serialize(Source source)
	{
		List<GunModGunRule> list = new List<GunModGunRule>(source.guns);
		list.RemoveAll((GunModGunRule rule) => !rule.listedOnly);
		list.Sort((GunModGunRule a, GunModGunRule b) => string.CompareOrdinal(a.gun, b.gun));
		List<GunModPlacement> list2 = new List<GunModPlacement>(source.placements);
		list2.Sort(delegate(GunModPlacement a, GunModPlacement b)
		{
			int num = string.CompareOrdinal(a.gun, b.gun);
			return (num == 0) ? string.CompareOrdinal(a.mod, b.mod) : num;
		});
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("{\n  \"guns\": [");
		for (int i = 0; i < list.Count; i++)
		{
			stringBuilder.Append((i == 0) ? "\n" : ",\n");
			stringBuilder.Append("    { \"gun\": ").Append(Quote(list[i].gun)).Append(", \"listedOnly\": true }");
		}
		stringBuilder.Append((list.Count > 0) ? "\n  ],\n" : "],\n");
		stringBuilder.Append("  \"placements\": [");
		for (int j = 0; j < list2.Count; j++)
		{
			GunModPlacement gunModPlacement = list2[j];
			stringBuilder.Append((j == 0) ? "\n" : ",\n");
			stringBuilder.Append("    { \"gun\": ").Append(Quote(gunModPlacement.gun)).Append(", \"mod\": ")
				.Append(Quote(gunModPlacement.mod));
			if (gunModPlacement.blocked)
			{
				stringBuilder.Append(", \"blocked\": true");
			}
			if (gunModPlacement.HasSprite)
			{
				stringBuilder.Append(", \"sprite\": ").Append(Quote(gunModPlacement.sprite));
				if (!string.IsNullOrEmpty(gunModPlacement.atlas) && gunModPlacement.atlas != "Items/items_mod")
				{
					stringBuilder.Append(", \"atlas\": ").Append(Quote(gunModPlacement.atlas));
				}
				if (!string.IsNullOrEmpty(gunModPlacement.spriteMod))
				{
					stringBuilder.Append(", \"spriteMod\": ").Append(Quote(gunModPlacement.spriteMod));
				}
				stringBuilder.Append(", \"x\": ").Append(gunModPlacement.x).Append(", \"y\": ")
					.Append(gunModPlacement.y);
				if (gunModPlacement.orientation != 0)
				{
					stringBuilder.Append(", \"orientation\": ").Append(gunModPlacement.orientation);
				}
				if (gunModPlacement.flip)
				{
					stringBuilder.Append(", \"flip\": true");
				}
				if (gunModPlacement.layer != 0)
				{
					stringBuilder.Append(", \"layer\": ").Append(gunModPlacement.layer);
				}
			}
			if (gunModPlacement.HasFootprint)
			{
				stringBuilder.Append(", \"cellsW\": ").Append(gunModPlacement.cellsW).Append(", \"cellsH\": ")
					.Append(gunModPlacement.cellsH);
				stringBuilder.Append(", \"cellsX\": ").Append(gunModPlacement.cellsX).Append(", \"cellsY\": ")
					.Append(gunModPlacement.cellsY);
			}
			stringBuilder.Append(" }");
		}
		stringBuilder.Append((list2.Count > 0) ? "\n  ]\n}\n" : "]\n}\n");
		return stringBuilder.ToString();
	}

	private static string Quote(string value)
	{
		return "\"" + (value ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
	}
}
