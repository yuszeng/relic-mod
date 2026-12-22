using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GunModEditor : MonoBehaviour
{
	private class GunInfo
	{
		public string id;

		public string name;
	}

	private class ModInfo
	{
		public string id;

		public string name;

		public string slot;
	}

	private class PairInfo
	{
		public bool fitsByCode = true;

		public GunModPlacement code = new GunModPlacement();

		public string note = "";
	}

	public const string WINDOW_ID = "gun_mod_editor";

	public const string MATRIX_WINDOW_ID = "gun_mod_editor_matrix";

	public const string PICKER_WINDOW_ID = "gun_mod_editor_sprites";

	public const string GAME_SCENE = "InventoryScene";

	private const float WIDTH = 1060f;

	private const float HEIGHT = 1010f;

	private const float STAGE_HEIGHT = 320f;

	private const float MOD_LIST_MIN_HEIGHT = 130f;

	private const float POLL_SECONDS = 0.25f;

	private const float AUTOSAVE_SECONDS = 0.8f;

	private const float KEY_REPEAT_DELAY = 0.35f;

	private const float KEY_REPEAT_RATE = 0.05f;

	private const int MODS_PER_ROW = 4;

	private const float MOD_SEARCH_WIDTH = 230f;

	private const string ALL_SLOTS = "";

	private const int MATRIX_MAX_GUNS = 10;

	private const int GRID_WIDTH = 18;

	private const int GRID_HEIGHT = 8;

	private const int GUN_X = 5;

	private const int GUN_Y = 3;

	private const string COLOR_OK = "#7a9d4a";

	private const string COLOR_WARN = "#b8855a";

	private const string COLOR_ERROR = "#be514c";

	private const string COLOR_DIM = "#8397bb";

	private static readonly string[] SOURCE_DIRECTORIES = new string[3] { "GunsItemDirectory", "GunModDirectory", "ModItemDirectory" };

	private static readonly (string tag, string name)[] SLOTS = new(string, string)[6]
	{
		("MOD_STOCK_TAG", "stock"),
		("MOD_RAIL_TAG", "rail"),
		("MOD_MAGAZINE_TAG", "magazine"),
		("MOD_UNDER_RAIL_TAG", "underbarrel"),
		("MOD_BARREL_TAG", "barrel"),
		("MOD_SPECIAL_TAG", "special")
	};

	public static bool openOnGameStart;

	private readonly List<GunInfo> guns = new List<GunInfo>();

	private readonly List<ModInfo> mods = new List<ModInfo>();

	private readonly Dictionary<string, PairInfo> pairs = new Dictionary<string, PairInfo>();

	private readonly List<string> extraIds = new List<string>();

	private readonly List<(string label, GunModPlacements.Source source)> targets = new List<(string, GunModPlacements.Source)>();

	private readonly Dictionary<KeyCode, float> keyTimers = new Dictionary<KeyCode, float>();

	private GunModPlacements.Source target;

	private string selectedGun;

	private string selectedMod;

	private bool autosave = true;

	private bool footprintMode;

	private bool showOutline = true;

	private string modSearch = "";

	private string modTab = "";

	private RectTransform modListContainer;

	private PixelWindow gunWindow;

	private GameGridInventory gunGrid;

	private GameItem stageGun;

	private GunModEditorStage stage;

	private bool ready;

	private bool rebuilding;

	private bool fitView = true;

	private int savedZoom = 4;

	private Vector2 savedPan;

	private string status = "";

	private string lastSignature = "";

	private string extraId = "";

	private float pollTimer;

	private float lastEdit;

	private Action deferred;

	private static readonly string[] EXTRA_SPRITE_ATLASES = new string[1] { "Items/items_mod2" };

	public static GunModEditor Instance { get; private set; }

	private bool IsWindowOpen
	{
		get
		{
			CustomUIWindow customUIWindow = ((CustomUIManager.Instance != null) ? CustomUIManager.Instance.GetWindow("gun_mod_editor") : null);
			if (customUIWindow != null && customUIWindow.IsAlive)
			{
				return customUIWindow.IsVisible;
			}
			return false;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		Instance = null;
		openOnGameStart = false;
	}

	public static void Open()
	{
		if (!SceneManager.GetSceneByName("InventoryScene").isLoaded)
		{
			UnityEngine.Debug.Log("[GunModEditor] Start or load a game first: the editor works on real items.");
		}
		else if (Instance == null)
		{
			new GameObject("GunModEditor").AddComponent<GunModEditor>();
		}
		else if (Instance.ready)
		{
			Instance.BuildWindow();
			Instance.ShowGunWindow();
		}
	}

	public static void Toggle()
	{
		if (Instance != null && Instance.ready && Instance.IsWindowOpen)
		{
			Instance.Close();
		}
		else
		{
			Open();
		}
	}

	private void Awake()
	{
		Instance = this;
	}

	private void OnDestroy()
	{
		if (Instance == this)
		{
			Instance = null;
		}
	}

	private IEnumerator Start()
	{
		while (EmporiumEntry.Instance == null || EmporiumEntry.Instance.invElement == null || PlayerStore.Instance == null || CustomUIManager.Instance == null || RenderHandler.current == null)
		{
			yield return null;
		}
		yield return null;
		yield return null;
		Discover();
		BuildTargets();
		if (guns.Count > 0)
		{
			selectedGun = guns[0].id;
		}
		BuildGunWindow();
		RebuildGun();
		ready = true;
		status = guns.Count + " gun(s), " + mods.Count + " gun mod(s) found.";
		BuildWindow();
		lastSignature = Signature();
	}

	private void Close()
	{
		SaveIfDirty();
		CustomUIManager instance = CustomUIManager.Instance;
		if (instance != null)
		{
			rebuilding = true;
			instance.CloseWindow("gun_mod_editor_matrix");
			instance.CloseWindow("gun_mod_editor_sprites");
			instance.CloseWindow("gun_mod_editor");
			rebuilding = false;
		}
		DestroyGun();
		gunWindow?.Destroy();
		gunWindow = null;
		gunGrid = null;
		UnityEngine.Object.Destroy(base.gameObject);
	}

	private static string PairKey(string gunId, string modId)
	{
		return gunId + "|" + modId;
	}

	private PairInfo Pair(string gunId, string modId)
	{
		if (gunId == null || modId == null || !pairs.TryGetValue(PairKey(gunId, modId), out var value))
		{
			return new PairInfo
			{
				note = "not read from the code (rescan)"
			};
		}
		return value;
	}

	private GunInfo Gun(string id)
	{
		return guns.Find((GunInfo g) => g.id == id);
	}

	private ModInfo Mod(string id)
	{
		return mods.Find((ModInfo m) => m.id == id);
	}

	private static string SlotOf(GameItem item)
	{
		(string, string)[] sLOTS = SLOTS;
		for (int i = 0; i < sLOTS.Length; i++)
		{
			(string, string) tuple = sLOTS[i];
			if (item.IsTag(tuple.Item1))
			{
				return tuple.Item2;
			}
		}
		return "other";
	}

	private static int SlotOrder(string slot)
	{
		for (int i = 0; i < SLOTS.Length; i++)
		{
			if (SLOTS[i].name == slot)
			{
				return i;
			}
		}
		return SLOTS.Length;
	}

	private void Discover()
	{
		guns.Clear();
		mods.Clear();
		pairs.Clear();
		List<string> candidates = new List<string>();
		HashSet<string> seen = new HashSet<string>();
		string[] sOURCE_DIRECTORIES = SOURCE_DIRECTORIES;
		for (int i = 0; i < sOURCE_DIRECTORIES.Length; i++)
		{
			foreach (string identifier in DirectoryMaster.GetIdentifierList<GameItem>(sOURCE_DIRECTORIES[i]))
			{
				Candidate(identifier);
			}
		}
		foreach (GunModPlacements.Source source in GunModPlacements.Sources)
		{
			foreach (GunModGunRule gun in source.guns)
			{
				Candidate(gun.gun);
			}
			foreach (GunModPlacement placement in source.placements)
			{
				Candidate(placement.gun);
				Candidate(placement.mod);
			}
		}
		foreach (string extraId in extraIds)
		{
			Candidate(extraId);
		}
		List<GameItem> list = new List<GameItem>();
		List<GameItem> list2 = new List<GameItem>();
		foreach (string item in candidates)
		{
			if (!DirectoryMaster.Has<GameItem>(item))
			{
				continue;
			}
			GameItem gameItem;
			try
			{
				gameItem = DirectoryMaster.Item(item);
			}
			catch (Exception ex)
			{
				UnityEngine.Debug.LogWarning("[GunModEditor] Could not create '" + item + "': " + ex.Message);
				continue;
			}
			if (gameItem != null)
			{
				if (gameItem.IsTag("WEAPON_MOD_TAG"))
				{
					mods.Add(new ModInfo
					{
						id = item,
						name = (gameItem.name ?? item),
						slot = SlotOf(gameItem)
					});
					list2.Add(gameItem);
				}
				else if (gameItem.IsTag("ADV_GUN_TAG") && gameItem.contentWindow != null)
				{
					guns.Add(new GunInfo
					{
						id = item,
						name = (gameItem.name ?? item)
					});
					list.Add(gameItem);
				}
				else
				{
					gameItem.Destroy();
				}
			}
		}
		GunModPlacements.Bypass = true;
		try
		{
			foreach (GameItem item2 in list)
			{
				foreach (GameItem item3 in list2)
				{
					pairs[PairKey(item2.identifier, item3.identifier)] = Probe(item2, item3);
				}
			}
		}
		finally
		{
			GunModPlacements.Bypass = false;
		}
		foreach (GameItem item4 in list2)
		{
			item4.Destroy();
		}
		foreach (GameItem item5 in list)
		{
			item5.Destroy();
		}
		void Candidate(string id)
		{
			if (!string.IsNullOrEmpty(id) && seen.Add(id))
			{
				candidates.Add(id);
			}
		}
	}

	private static PairInfo Probe(GameItem gun, GameItem mod)
	{
		PairInfo pairInfo = new PairInfo();
		pairInfo.code.gun = gun.identifier;
		pairInfo.code.mod = mod.identifier;
		try
		{
			pairInfo.fitsByCode = gun.TryFindOneValidInventorySlot(mod) != null;
			List<ItemSpriteModifier> list = mod.parentItemSpriteModifierForItemFunc?.Invoke(mod, null, null, mod.modifiedShape, mod.modifiedState, gun);
			if (list != null && list.Count > 0)
			{
				ItemSpriteModifier itemSpriteModifier = list[0];
				if (!IdentifySprite(itemSpriteModifier.sprite, out var atlas, out var spriteMod, out var sprite))
				{
					pairInfo.note = "the code's sprite is in no atlas the editor can name";
				}
				pairInfo.code.atlas = atlas;
				pairInfo.code.spriteMod = spriteMod;
				pairInfo.code.sprite = sprite;
				pairInfo.code.x = Mathf.RoundToInt(itemSpriteModifier.position.x);
				pairInfo.code.y = Mathf.RoundToInt(itemSpriteModifier.position.y);
				pairInfo.code.orientation = itemSpriteModifier.orientation;
				pairInfo.code.flip = itemSpriteModifier.isFlipped;
				pairInfo.code.layer = itemSpriteModifier.layer;
				if (list.Count > 1)
				{
					pairInfo.note = "the code draws " + list.Count + " sprites, a row holds one";
				}
			}
			GridShape gridShape = mod.parentItemShapeModifierForItemFunc?.Invoke(mod, null, null, mod.modifiedShape, mod.state, gun);
			if (gridShape != null)
			{
				pairInfo.code.cellsW = gridShape.width;
				pairInfo.code.cellsH = gridShape.height;
				pairInfo.code.cellsX = gridShape.minX;
				pairInfo.code.cellsY = gridShape.minY;
			}
		}
		catch (Exception ex)
		{
			pairInfo.note = "the code could not be read: " + ex.GetType().Name;
		}
		pairInfo.code.blocked = !pairInfo.fitsByCode;
		return pairInfo;
	}

	private static bool IdentifySprite(Sprite sprite, out string atlas, out string spriteMod, out string name)
	{
		atlas = "";
		spriteMod = "";
		name = ((sprite != null) ? sprite.name : "");
		if (sprite == null)
		{
			return false;
		}
		foreach (LoadedMod mod in ModLoader.Mods)
		{
			foreach (KeyValuePair<string, Sprite> sprite2 in mod.Sprites)
			{
				if (!(sprite2.Value != sprite))
				{
					spriteMod = mod.Manifest.ID;
					name = sprite2.Key;
					return true;
				}
			}
		}
		if (RenderHandler.TryLoadFromAtlas("Items/items_mod", sprite.name) == sprite)
		{
			return true;
		}
		string text = ((sprite.texture != null) ? ("Items/" + sprite.texture.name) : null);
		if (text != null && RenderHandler.TryLoadFromAtlas(text, sprite.name) == sprite)
		{
			atlas = text;
			return true;
		}
		return false;
	}

	private void BuildTargets()
	{
		targets.Clear();
		foreach (LoadedMod mod in ModLoader.Mods)
		{
			if (mod.IsEnabled)
			{
				GunModPlacements.Source source = GunModPlacements.EditableSource(mod);
				if (source != null)
				{
					targets.Add(("Mod: " + mod.Manifest.Name, source));
				}
			}
		}
		if (target == null || targets.FindIndex(((string label, GunModPlacements.Source source) t) => t.source == target) < 0)
		{
			target = ((targets.Count > 0) ? targets[0].source : null);
		}
	}

	private void SaveIfDirty()
	{
		foreach (var target in targets)
		{
			if (target.source.dirty)
			{
				GunModPlacements.Save(target.source);
			}
		}
	}

	private void SaveTarget()
	{
		if (target == null)
		{
			SetStatus(NoTargetText());
		}
		else
		{
			SetStatus(GunModPlacements.Save(target) ? ("Saved " + target.filePath) : Colored("Could not save, see the console.", "#be514c"));
		}
	}

	private void ReloadTarget()
	{
		if (target != null)
		{
			GunModPlacements.Reload(target);
			GunModPlacements.NotifyChanged();
			RevalidateGun();
			status = "Read " + target.filePath + " again.";
			BuildWindow();
		}
	}

	private static string NoTargetText()
	{
		return Colored("Nothing to write to: only a local mod (a folder under Mods/, active) can hold placements here.", "#b8855a");
	}

	private GunModPlacement TargetRow(bool create)
	{
		if (target == null || selectedGun == null || selectedMod == null)
		{
			return null;
		}
		GunModPlacement gunModPlacement = target.Find(selectedGun, selectedMod);
		if (gunModPlacement != null || !create)
		{
			return gunModPlacement;
		}
		GunModPlacement gunModPlacement2 = GunModPlacements.Find(selectedGun, selectedMod);
		gunModPlacement = ((gunModPlacement2 != null) ? gunModPlacement2.Clone() : Pair(selectedGun, selectedMod).code.Clone());
		gunModPlacement.gun = selectedGun;
		gunModPlacement.mod = selectedMod;
		gunModPlacement.source = target.id;
		target.placements.Add(gunModPlacement);
		return gunModPlacement;
	}

	private GunModPlacement ShownRow()
	{
		if (selectedGun == null || selectedMod == null)
		{
			return null;
		}
		return TargetRow(create: false) ?? GunModPlacements.Find(selectedGun, selectedMod) ?? Pair(selectedGun, selectedMod).code;
	}

	private bool Edit(Action<GunModPlacement> change)
	{
		if (selectedGun == null || selectedMod == null)
		{
			SetStatus("Pick a gun and a gun mod first.");
			return false;
		}
		GunModPlacement gunModPlacement = TargetRow(create: true);
		if (gunModPlacement == null)
		{
			SetStatus(NoTargetText());
			return false;
		}
		change(gunModPlacement);
		Touch();
		return true;
	}

	private void Touch()
	{
		if (target != null)
		{
			target.dirty = true;
		}
		lastEdit = Time.unscaledTime;
		GunModPlacements.NotifyChanged();
		RevalidateGun();
	}

	private int PairState(string gunId, string modId, out bool fromTable)
	{
		GunModPlacement gunModPlacement = GunModPlacements.Find(gunId, modId);
		fromTable = gunModPlacement != null;
		if (gunModPlacement != null)
		{
			if (!gunModPlacement.blocked)
			{
				if (!gunModPlacement.HasSprite)
				{
					return 1;
				}
				return 2;
			}
			return 0;
		}
		if (GunModPlacements.IsListedOnly(gunId))
		{
			fromTable = true;
			return 0;
		}
		PairInfo pairInfo = Pair(gunId, modId);
		if (pairInfo.fitsByCode)
		{
			if (!pairInfo.code.HasSprite)
			{
				return 1;
			}
			return 2;
		}
		return 0;
	}

	private static string StateTag(int state, bool fromTable)
	{
		string text = state switch
		{
			1 => "fit", 
			2 => "draw", 
			_ => "no", 
		};
		if (!fromTable)
		{
			return Colored(text, "#8397bb");
		}
		return Colored(text.ToUpperInvariant(), (state == 0) ? "#be514c" : "#7a9d4a");
	}

	private bool HasPlacement(string gunId, string modId)
	{
		GunModPlacement gunModPlacement = GunModPlacements.Find(gunId, modId) ?? Pair(gunId, modId).code;
		if (!gunModPlacement.HasSprite)
		{
			return gunModPlacement.HasFootprint;
		}
		return true;
	}

	private void BuildGunWindow()
	{
		gunGrid = new GameGridInventory(18, 8);
		gunGrid.mayInventoryAddItemFunc = (GameItem _, GameInventory _) => true;
		gunWindow = MachineHelper.CreateMachineryWindow(true, MachineHelper.Panel("Gun Mod Editor: the real gun", gunGrid, "gun_mod_editor", styleInventories: false));
		gunWindow.Validate();
		ShowGunWindow();
	}

	private void ShowGunWindow()
	{
		if (gunWindow != null)
		{
			gunWindow.Show();
			gunWindow.Center();
			gunWindow.rectTransform.anchoredPosition += new Vector2(-470f, 150f);
		}
	}

	private bool GunAlive()
	{
		if (stageGun != null)
		{
			return stageGun.parentInventory != null;
		}
		return false;
	}

	private void DestroyGun()
	{
		if (stageGun != null && (stageGun.parentInventory == null || stageGun.parentInventory == gunGrid))
		{
			stageGun.Destroy();
		}
		stageGun = null;
	}

	private void RebuildGun()
	{
		DestroyGun();
		if (selectedGun == null || gunGrid == null || !DirectoryMaster.Has<GameItem>(selectedGun))
		{
			return;
		}
		stageGun = DirectoryMaster.Item(selectedGun);
		stageGun.modifiedShape = new GridShapeBuilder(stageGun.modifiedShape).SetTransform(5, 3, flipped: false, 0);
		if (!gunGrid.UncheckedAccept(stageGun))
		{
			GraphUtils.TryAcceptAll(gunGrid, stageGun);
		}
		if (stageGun.parentInventory == null)
		{
			stageGun.Destroy();
			stageGun = null;
			status = Colored("The gun does not fit the editor's grid.", "#be514c");
			return;
		}
		fitView = true;
		if (selectedMod != null)
		{
			FitMod(selectedMod, quiet: true);
		}
	}

	private void RevalidateGun()
	{
		if (!GunAlive())
		{
			return;
		}
		try
		{
			stageGun.ValidateShapeState();
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogWarning("[GunModEditor] The gun could not be redrawn: " + ex.Message);
		}
	}

	private GameItem Fitted(string modId)
	{
		if (!GunAlive())
		{
			return null;
		}
		foreach (GameItem item in stageGun.FindAllChildItems())
		{
			if (item.identifier == modId)
			{
				return item;
			}
		}
		return null;
	}

	private bool FitMod(string modId, bool quiet = false)
	{
		if (!GunAlive())
		{
			RebuildGunOnly();
		}
		if (!GunAlive() || Fitted(modId) != null)
		{
			return GunAlive();
		}
		if (!DirectoryMaster.Has<GameItem>(modId))
		{
			return false;
		}
		GameItem gameItem = DirectoryMaster.Item(modId);
		GunModPlacements.BindFully(gameItem);
		SlotMarker slotMarker = stageGun.TryFindOneValidInventorySlot(gameItem);
		if (slotMarker == null)
		{
			string text = SlotOf(gameItem);
			foreach (GameItem item in stageGun.FindAllChildItems())
			{
				if (item.IsTag("WEAPON_MOD_TAG") && SlotOf(item) == text)
				{
					item.Destroy();
				}
			}
			slotMarker = stageGun.TryFindOneValidInventorySlot(gameItem);
		}
		if (slotMarker == null || slotMarker.TryAcceptOnce() <= 0)
		{
			gameItem.Destroy();
			if (!quiet)
			{
				SetStatus(Colored("That mod does not go on this gun. Press Fits to make it fit.", "#b8855a"));
			}
			return false;
		}
		RevalidateGun();
		return true;
	}

	private void RebuildGunOnly()
	{
		string text = selectedMod;
		selectedMod = null;
		RebuildGun();
		selectedMod = text;
	}

	private void Unfit(string modId)
	{
		GameItem gameItem = Fitted(modId);
		if (gameItem != null)
		{
			gameItem.Destroy();
			RevalidateGun();
		}
	}

	private void StripGun()
	{
		if (!GunAlive())
		{
			return;
		}
		foreach (GameItem item in stageGun.FindAllChildItems())
		{
			item.Destroy();
		}
		RevalidateGun();
	}

	private string Signature()
	{
		if (!GunAlive())
		{
			return "none";
		}
		StringBuilder stringBuilder = new StringBuilder(stageGun.identifier);
		foreach (GameItem item in stageGun.FindAllChildItems())
		{
			stringBuilder.Append('|').Append(item.identifier);
		}
		return stringBuilder.ToString();
	}

	private void RefreshStage()
	{
		if (!(stage == null))
		{
			if (!GunAlive())
			{
				stage.Clear();
				return;
			}
			List<GunModEditorStage.Cell> cells = new List<GunModEditorStage.Cell>();
			List<GunModEditorStage.Overlay> overlays = new List<GunModEditorStage.Overlay>();
			Sprite gunSprite = CollectPicture(cells, overlays);
			stage.Show(gunSprite, cells, overlays, selectedMod);
		}
	}

	private Sprite CollectPicture(List<GunModEditorStage.Cell> cells, List<GunModEditorStage.Overlay> overlays)
	{
		Sprite result = (stageGun as GameItemElement)?.ResolveSpriteByName(stageGun.spritePath);
		GridShape shape = stageGun.shape;
		for (int i = 0; i < shape.height; i++)
		{
			for (int j = 0; j < shape.width; j++)
			{
				if (shape.GetLocal(j, i) != 0)
				{
					cells.Add(new GunModEditorStage.Cell
					{
						x = j,
						y = i,
						kind = 0
					});
				}
			}
		}
		foreach (GameInventory item in GraphUtils.FindChildrenType<GameInventory>(stageGun))
		{
			foreach (GameItem childItem in item.childItems)
			{
				try
				{
					GunModPlacements.BindFully(childItem);
					SlotMarker incompleteItemInventorySlot = item.GetIncompleteItemInventorySlot(childItem);
					List<ItemSpriteModifier> list = childItem.parentItemSpriteModifierForItemFunc?.Invoke(childItem, item, incompleteItemInventorySlot, childItem.modifiedShape, childItem.modifiedState, stageGun);
					if (list != null)
					{
						List<ItemSpriteModifier> list2 = new List<ItemSpriteModifier>(list);
						list2.Sort((ItemSpriteModifier a, ItemSpriteModifier b) => a.priority.CompareTo(b.priority));
						foreach (ItemSpriteModifier item2 in list2)
						{
							overlays.Add(new GunModEditorStage.Overlay
							{
								modId = childItem.identifier,
								sprite = item2.sprite,
								position = item2.position,
								orientation = item2.orientation,
								flip = item2.isFlipped,
								layer = item2.layer
							});
						}
					}
					GridShape gridShape = childItem.parentItemShapeModifierForItemFunc?.Invoke(childItem, item, incompleteItemInventorySlot, childItem.modifiedShape, childItem.state, stageGun);
					if (gridShape == null)
					{
						continue;
					}
					for (int k = 0; k < gridShape.height; k++)
					{
						for (int l = 0; l < gridShape.width; l++)
						{
							if (gridShape.GetLocal(l, k) != 0)
							{
								cells.Add(new GunModEditorStage.Cell
								{
									x = gridShape.minX + l,
									y = gridShape.minY + k,
									kind = ((!(childItem.identifier == selectedMod)) ? 1 : 2)
								});
							}
						}
					}
				}
				catch (Exception ex)
				{
					UnityEngine.Debug.LogWarning("[GunModEditor] " + childItem.identifier + " could not be drawn: " + ex.Message);
				}
			}
		}
		return result;
	}

	private void OnStageMoveSprite(Vector2Int step)
	{
		if (Edit(delegate(GunModPlacement row)
		{
			row.x += step.x;
			row.y += step.y;
		}))
		{
			stage.NudgeSelected(step);
			UpdateFields();
		}
	}

	private void OnStageMoveCells(Vector2Int step)
	{
		GunModPlacement gunModPlacement = ShownRow();
		if (gunModPlacement == null || !gunModPlacement.HasFootprint)
		{
			SetStatus("This mod adds no cells: give the footprint a width and a height first.");
		}
		else if (Edit(delegate(GunModPlacement row)
		{
			row.cellsX += step.x;
			row.cellsY += step.y;
		}))
		{
			RefreshStage();
			UpdateFields();
		}
	}

	private void OnStageSetCells(RectInt block)
	{
		if (Edit(delegate(GunModPlacement row)
		{
			row.cellsX = block.x;
			row.cellsY = block.y;
			row.cellsW = block.width;
			row.cellsH = block.height;
		}))
		{
			if (Fitted(selectedMod) == null)
			{
				SetStatus(Colored("Cells set. Fit the mod on the gun to see them.", "#b8855a"));
			}
			RefreshStage();
			UpdateFields();
		}
	}

	private void OnStagePick(string modId)
	{
		Defer(delegate
		{
			SelectMod(modId, fit: false);
		});
	}

	private void Defer(Action action)
	{
		deferred = (Action)Delegate.Combine(deferred, action);
	}

	private void SelectGun(string gunId)
	{
		if (!(gunId == selectedGun))
		{
			selectedGun = gunId;
			RebuildGun();
			BuildWindow();
		}
	}

	private void SelectMod(string modId, bool fit)
	{
		selectedMod = modId;
		status = "";
		if (fit && modId != null)
		{
			if (PairState(selectedGun, modId, out var _) == 0)
			{
				status = Colored("Does not fit this gun. Press Fits to make it fit and place it.", "#b8855a");
			}
			else
			{
				FitMod(modId);
			}
		}
		BuildWindow();
	}

	private void SetFits(bool fits)
	{
		if (Edit(delegate(GunModPlacement row)
		{
			row.blocked = !fits;
		}))
		{
			if (fits)
			{
				FitMod(selectedMod);
			}
			else
			{
				Unfit(selectedMod);
			}
			BuildWindow();
		}
	}

	private void RemoveRow()
	{
		if (target != null && selectedGun != null && selectedMod != null)
		{
			if (target.placements.RemoveAll((GunModPlacement row) => row.gun == selectedGun && row.mod == selectedMod) == 0)
			{
				SetStatus("This file has no row for the pair.");
				return;
			}
			Touch();
			status = "Row removed from this file: the pair is back to what the other sources and the code give.";
			BuildWindow();
		}
	}

	private void CaptureFromCode()
	{
		PairInfo info = Pair(selectedGun, selectedMod);
		if (Edit(delegate(GunModPlacement row)
		{
			row.CopyPlacementFrom(info.code);
			row.blocked = !info.fitsByCode;
		}))
		{
			status = "Row set to what the code gives." + ((info.note.Length > 0) ? (" Note: " + info.note + ".") : "");
			BuildWindow();
		}
	}

	private void CopyFromGun(string otherGun)
	{
		GunModPlacement other = GunModPlacements.Find(otherGun, selectedMod) ?? Pair(otherGun, selectedMod).code;
		if (Edit(delegate(GunModPlacement row)
		{
			row.CopyPlacementFrom(other);
		}))
		{
			FitMod(selectedMod, quiet: true);
			status = "Placement copied from " + otherGun + ". Drag it into place.";
			BuildWindow();
		}
	}

	private void SetSpriteKey(string key)
	{
		GunModPlacements.ParseSpriteKey(key, out var atlas, out var spriteMod, out var sprite);
		if (sprite.Length > 0 && GunModPlacements.FindSprite(atlas, spriteMod, sprite) == null)
		{
			SetStatus(Colored("No sprite '" + key + "'. A bare name is a sprite of Items/items_mod, \"ModId:name\" a file of that mod's Textures/Items.", "#b8855a"));
			UpdateFields();
		}
		else if (Edit(delegate(GunModPlacement row)
		{
			row.atlas = atlas;
			row.spriteMod = spriteMod;
			row.sprite = sprite;
		}))
		{
			FitMod(selectedMod, quiet: true);
			RefreshStage();
			UpdateTexts();
		}
	}

	private void GuessSprite()
	{
		if (selectedMod == null || !DirectoryMaster.Has<GameItem>(selectedMod))
		{
			return;
		}
		GameItem gameItem = DirectoryMaster.Item(selectedMod);
		string spriteAtlasPath = gameItem.spriteAtlasPath;
		string text = gameItem.spritePath ?? "";
		bool useSpriteFromMod = gameItem.useSpriteFromMod;
		gameItem.Destroy();
		string atlas = ((useSpriteFromMod || spriteAtlasPath == "Items/items_mod") ? "" : (spriteAtlasPath ?? ""));
		string spriteMod = (useSpriteFromMod ? (spriteAtlasPath ?? "") : "");
		string text2 = (text.EndsWith("_item") ? text.Substring(0, text.Length - "_item".Length) : text);
		string sprite = null;
		string[] array = new string[3]
		{
			text2 + "_view",
			text2 + "_mod",
			text
		};
		foreach (string text3 in array)
		{
			if (!(GunModPlacements.FindSprite(atlas, spriteMod, text3) == null))
			{
				sprite = text3;
				break;
			}
		}
		if (sprite == null)
		{
			SetStatus(Colored("No sprite to guess from '" + text + "'. Type one or use Pick.", "#b8855a"));
		}
		else if (Edit(delegate(GunModPlacement row)
		{
			row.atlas = atlas;
			row.spriteMod = spriteMod;
			row.sprite = sprite;
		}))
		{
			FitMod(selectedMod, quiet: true);
			status = "Sprite set to " + sprite + ". Drag it into place.";
			BuildWindow();
		}
	}

	private void SetInt(string value, Action<GunModPlacement, int> change)
	{
		if (!int.TryParse((value ?? "").Trim(), out var number))
		{
			UpdateFields();
		}
		else if (Edit(delegate(GunModPlacement row)
		{
			change(row, number);
		}))
		{
			RefreshStage();
			UpdateTexts();
		}
	}

	private void Nudge(int dx, int dy)
	{
		if (footprintMode)
		{
			OnStageMoveCells(new Vector2Int(dx, -dy));
			return;
		}
		GunModPlacement gunModPlacement = ShownRow();
		if (gunModPlacement != null && gunModPlacement.HasSprite && Edit(delegate(GunModPlacement row)
		{
			row.x += dx;
			row.y += dy;
		}))
		{
			RefreshStage();
			UpdateTexts();
		}
	}

	private void SetListedOnly(bool listedOnly)
	{
		if (target == null || selectedGun == null)
		{
			SetStatus(NoTargetText());
			return;
		}
		GunModGunRule gunModGunRule = target.FindGun(selectedGun);
		if (gunModGunRule == null)
		{
			gunModGunRule = new GunModGunRule
			{
				gun = selectedGun,
				source = target.id
			};
			target.guns.Add(gunModGunRule);
		}
		gunModGunRule.listedOnly = listedOnly;
		Touch();
		status = (listedOnly ? "This gun now only takes the mods that have a row for it." : "This gun follows the usual rule again: a mod fits unless something says no.");
		BuildWindow();
	}

	private void CaptureAll()
	{
		if (target == null)
		{
			SetStatus(NoTargetText());
			return;
		}
		int num = 0;
		foreach (GunInfo gun in guns)
		{
			foreach (ModInfo mod in mods)
			{
				PairInfo pairInfo = Pair(gun.id, mod.id);
				if ((!pairInfo.fitsByCode || pairInfo.code.HasSprite || pairInfo.code.HasFootprint) && target.Find(gun.id, mod.id) == null)
				{
					GunModPlacement gunModPlacement = pairInfo.code.Clone();
					gunModPlacement.blocked = !pairInfo.fitsByCode;
					gunModPlacement.source = target.id;
					target.placements.Add(gunModPlacement);
					num++;
				}
			}
		}
		if (num > 0)
		{
			Touch();
		}
		status = num + " row(s) added from the code. Run the parity report to check them.";
		BuildWindow();
	}

	private void ParityReport()
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		StringBuilder stringBuilder = new StringBuilder("[GunModEditor] Table against code:");
		foreach (GunInfo gun in guns)
		{
			foreach (ModInfo mod in mods)
			{
				PairInfo pairInfo = Pair(gun.id, mod.id);
				GunModPlacement gunModPlacement = GunModPlacements.Find(gun.id, mod.id);
				bool flag = !pairInfo.fitsByCode || pairInfo.code.HasSprite || pairInfo.code.HasFootprint;
				if (gunModPlacement == null)
				{
					if (flag)
					{
						num3++;
					}
					continue;
				}
				string text = Difference(gunModPlacement, pairInfo);
				if (text == null)
				{
					num++;
					continue;
				}
				num2++;
				stringBuilder.Append("\n  ").Append(gun.id).Append(" / ")
					.Append(mod.id)
					.Append(": ")
					.Append(text);
			}
		}
		stringBuilder.Append("\n").Append(num).Append(" row(s) identical to the code, ")
			.Append(num2)
			.Append(" different, ")
			.Append(num3)
			.Append(" pair(s) only the code places.");
		UnityEngine.Debug.Log(stringBuilder.ToString());
		SetStatus(num + " row(s) identical to the code, " + num2 + " different (listed in the console), " + num3 + " pair(s) only the code places.");
	}

	private static string Difference(GunModPlacement row, PairInfo info)
	{
		GunModPlacement code = info.code;
		List<string> list = new List<string>();
		if (row.blocked != !info.fitsByCode)
		{
			list.Add(row.blocked ? "the table refuses it" : "the table lets it fit");
		}
		if (GunModPlacements.FormatSpriteKey(row) != GunModPlacements.FormatSpriteKey(code))
		{
			list.Add("sprite '" + GunModPlacements.FormatSpriteKey(row) + "' (code '" + GunModPlacements.FormatSpriteKey(code) + "')");
		}
		if (row.HasSprite && code.HasSprite)
		{
			if (row.x != code.x || row.y != code.y)
			{
				list.Add("position " + row.x + ", " + row.y + " (code " + code.x + ", " + code.y + ")");
			}
			if (row.orientation != code.orientation || row.flip != code.flip)
			{
				list.Add("rotation or flip");
			}
			if (row.layer != code.layer)
			{
				list.Add("layer " + row.layer);
			}
		}
		if (row.HasFootprint != code.HasFootprint || (row.HasFootprint && (row.cellsW != code.cellsW || row.cellsH != code.cellsH || row.cellsX != code.cellsX || row.cellsY != code.cellsY)))
		{
			list.Add("cells " + Cells(row) + " (code " + Cells(code) + ")");
		}
		if (list.Count != 0)
		{
			return string.Join("; ", list);
		}
		return null;
	}

	private static string Cells(GunModPlacement row)
	{
		if (!row.HasFootprint)
		{
			return "none";
		}
		return row.cellsW + "x" + row.cellsH + " at " + row.cellsX + ", " + row.cellsY;
	}

	private static string Colored(string text, string color)
	{
		return "<color=" + color + ">" + text + "</color>";
	}

	private string StatusLine()
	{
		string text = status ?? "";
		if (target != null && target.dirty)
		{
			text = Colored(autosave ? "Saving... " : "Unsaved changes. ", "#b8855a") + text;
		}
		if (text.Length != 0)
		{
			return text;
		}
		return " ";
	}

	private void SetStatus(string text)
	{
		status = text ?? "";
		UpdateTexts();
	}

	private string PairLine()
	{
		if (selectedGun == null)
		{
			return "No gun found.";
		}
		GunInfo gunInfo = Gun(selectedGun);
		string text = ((gunInfo != null) ? gunInfo.name : selectedGun) + " (" + selectedGun + ")";
		if (selectedMod == null)
		{
			return text + ". Click a gun mod above to fit it on the gun and edit it.";
		}
		ModInfo modInfo = Mod(selectedMod);
		string text2 = text + " + " + ((modInfo != null) ? (modInfo.name + " (" + selectedMod + "), " + modInfo.slot) : selectedMod) + ". ";
		bool fromTable;
		int num = PairState(selectedGun, selectedMod, out fromTable);
		text2 += num switch
		{
			1 => "Fits, nothing drawn", 
			2 => "Fits, drawn", 
			_ => "Does not fit", 
		};
		GunModPlacement gunModPlacement = GunModPlacements.Find(selectedGun, selectedMod);
		text2 = ((gunModPlacement != null) ? (text2 + " (row of " + (string.IsNullOrEmpty(gunModPlacement.source) ? "the vanilla table" : gunModPlacement.source) + ").") : ((!fromTable) ? (text2 + Colored(" (from the code, no row yet).", "#8397bb")) : (text2 + " (the gun takes listed mods only).")));
		GunModPlacement gunModPlacement2 = TargetRow(create: false);
		if (gunModPlacement2 != null && gunModPlacement != null && gunModPlacement2 != gunModPlacement)
		{
			text2 += Colored(" A later source replaces this file's row.", "#b8855a");
		}
		if (Fitted(selectedMod) == null && num != 0)
		{
			text2 += Colored(" Not on the gun right now.", "#8397bb");
		}
		string note = Pair(selectedGun, selectedMod).note;
		if (note.Length > 0)
		{
			text2 += Colored(" " + note + ".", "#8397bb");
		}
		return text2;
	}

	private string OrderLine()
	{
		if (!GunAlive())
		{
			return " ";
		}
		List<(string, int)> list = new List<(string, int)>();
		foreach (GameItem item in stageGun.FindAllChildItems())
		{
			GunModPlacement gunModPlacement = GunModPlacements.Find(selectedGun, item.identifier) ?? Pair(selectedGun, item.identifier).code;
			if (gunModPlacement.HasSprite)
			{
				int num = list.Count;
				while (num > 0 && list[num - 1].Item2 > gunModPlacement.layer)
				{
					num--;
				}
				list.Insert(num, (item.identifier, gunModPlacement.layer));
			}
		}
		StringBuilder stringBuilder = new StringBuilder("Draw order, back to front: ");
		bool flag = false;
		foreach (var item2 in list)
		{
			if (!flag && item2.Item2 >= 0)
			{
				stringBuilder.Append("GUN, ");
				flag = true;
			}
			stringBuilder.Append(item2.Item1).Append(" (").Append(item2.Item2)
				.Append("), ");
		}
		if (!flag)
		{
			stringBuilder.Append("GUN, ");
		}
		stringBuilder.Length -= 2;
		return Colored(stringBuilder.ToString(), "#8397bb");
	}

	private void UpdateTexts()
	{
		CustomUIWindow customUIWindow = ((CustomUIManager.Instance != null) ? CustomUIManager.Instance.GetWindow("gun_mod_editor") : null);
		if (customUIWindow != null)
		{
			customUIWindow.Get("status")?.SetText(StatusLine());
			customUIWindow.Get("pair")?.SetText(PairLine());
			customUIWindow.Get("order")?.SetText(OrderLine());
			UpdateFields();
		}
	}

	private void UpdateFields()
	{
		CustomUIWindow customUIWindow = ((CustomUIManager.Instance != null) ? CustomUIManager.Instance.GetWindow("gun_mod_editor") : null);
		GunModPlacement gunModPlacement = ShownRow();
		if (customUIWindow != null && gunModPlacement != null)
		{
			customUIWindow.Get("f_sprite")?.SetString(GunModPlacements.FormatSpriteKey(gunModPlacement));
			customUIWindow.Get("f_x")?.SetString(gunModPlacement.x.ToString());
			customUIWindow.Get("f_y")?.SetString(gunModPlacement.y.ToString());
			customUIWindow.Get("f_rot")?.SetString(gunModPlacement.orientation.ToString());
			customUIWindow.Get("f_layer")?.SetString(gunModPlacement.layer.ToString());
			customUIWindow.Get("f_flip")?.SetBool(gunModPlacement.flip);
			customUIWindow.Get("f_cw")?.SetString(gunModPlacement.cellsW.ToString());
			customUIWindow.Get("f_ch")?.SetString(gunModPlacement.cellsH.ToString());
			customUIWindow.Get("f_cx")?.SetString(gunModPlacement.cellsX.ToString());
			customUIWindow.Get("f_cy")?.SetString(gunModPlacement.cellsY.ToString());
		}
	}

	private static void Field(CustomUIBuilder b, string label, float labelWidth, string id, string value, Action<string> onChanged, float width = 52f)
	{
		b.AddLabel(label);
		b.Last.SetFixedWidth(labelWidth);
		b.AddInput("", value, onChanged, id);
		b.Last.SetFixedWidth(width);
	}

	private void AddModTab(CustomUIBuilder b, string slot, string title)
	{
		int num = ((slot == "") ? mods.Count : mods.FindAll((ModInfo mod) => mod.slot == slot).Count);
		b.AddButton(((modTab == slot) ? "> " : "") + title + " (" + num + ")", delegate
		{
			Defer(delegate
			{
				modTab = slot;
				BuildWindow();
			});
		});
		b.Last.SetFlexible(1f, -1f);
	}

	private bool ModShown(ModInfo mod)
	{
		if (modTab != "" && mod.slot != modTab)
		{
			return false;
		}
		if (modSearch.Length == 0)
		{
			return true;
		}
		if ((mod.name ?? "").IndexOf(modSearch, StringComparison.OrdinalIgnoreCase) < 0)
		{
			return (mod.id ?? "").IndexOf(modSearch, StringComparison.OrdinalIgnoreCase) >= 0;
		}
		return true;
	}

	private void FillModList(CustomUIBuilder b)
	{
		List<ModInfo> list = mods.FindAll(ModShown);
		list.Sort(delegate(ModInfo a, ModInfo c)
		{
			int num = SlotOrder(a.slot).CompareTo(SlotOrder(c.slot));
			return (num == 0) ? string.CompareOrdinal(a.id, c.id) : num;
		});
		if (list.Count == 0)
		{
			b.AddLabel(Colored((mods.Count == 0) ? "No gun mod found." : "No gun mod matches.", "#8397bb"));
			return;
		}
		for (int i = 0; i < list.Count; i += 4)
		{
			b.BeginRow();
			for (int j = i; j < i + 4; j++)
			{
				if (j >= list.Count)
				{
					b.AddLabel("");
					b.Last.SetFlexible(1f, -1f);
					continue;
				}
				ModInfo mod = list[j];
				bool fromTable;
				string text = StateTag(PairState(selectedGun, mod.id, out fromTable), fromTable) + " " + ((mod.id == selectedMod) ? "> " : "") + mod.name;
				b.AddButton(text, delegate
				{
					Defer(delegate
					{
						SelectMod(mod.id, fit: true);
					});
				}).WithTooltip(mod.id + ", " + mod.slot);
				b.Last.SetFlexible(1f, -1f);
			}
			b.End();
		}
	}

	private void RefillModList()
	{
		CustomUIManager instance = CustomUIManager.Instance;
		CustomUIWindow customUIWindow = ((instance != null) ? instance.GetWindow("gun_mod_editor") : null);
		if (customUIWindow != null && customUIWindow.IsAlive && !(modListContainer == null))
		{
			CustomUIBuilder.ClearContainer(modListContainer);
			FillModList(new CustomUIBuilder(instance, customUIWindow, modListContainer));
			CustomUIBuilder.RebuildLayout(modListContainer);
		}
	}

	private void BuildWindow()
	{
		CustomUIManager instance = CustomUIManager.Instance;
		if (instance == null)
		{
			return;
		}
		CustomUIWindow window = instance.GetWindow("gun_mod_editor");
		Vector2? vector = ((window != null && window.IsAlive) ? new Vector2?(window.Rect.anchoredPosition) : null);
		if (stage != null)
		{
			savedZoom = stage.Zoom;
			savedPan = stage.Pan;
		}
		rebuilding = true;
		CustomUIBuilder customUIBuilder = instance.CreateWindow("gun_mod_editor", "Gun Mod Editor", "rear").SetSize(1060f, 1010f).SetDraggable(draggable: true)
			.SetCloseOnEscape(value: false)
			.OnClose(delegate
			{
				if (!rebuilding)
				{
					SaveIfDirty();
					gunWindow?.Hide();
				}
			});
		rebuilding = false;
		customUIBuilder.AddLabel(StatusLine(), "status");
		customUIBuilder.BeginRow(4f, TextAnchor.MiddleLeft);
		customUIBuilder.AddLabel("Write to");
		customUIBuilder.Last.SetFixedWidth(62f);
		if (targets.Count == 0)
		{
			customUIBuilder.AddLabel(Colored("no local mod is active: the table is read only here", "#b8855a"));
			customUIBuilder.Last.SetFlexible(1f, -1f);
		}
		else
		{
			List<string> list = new List<string>();
			foreach (var target in targets)
			{
				list.Add(target.label);
			}
			customUIBuilder.AddDropdown(list, Mathf.Max(0, targets.FindIndex(((string label, GunModPlacements.Source source) t) => t.source == this.target)), delegate(int index)
			{
				Defer(delegate
				{
					if (autosave)
					{
						SaveIfDirty();
					}
					this.target = targets[index].source;
					BuildWindow();
				});
			});
			customUIBuilder.Last.SetFlexible(1f, -1f);
		}
		customUIBuilder.AddButton("Save", SaveTarget).WithTooltip("Ctrl+S. Writes " + ((this.target != null) ? this.target.filePath : "nothing"));
		customUIBuilder.AddButton("Reload", delegate
		{
			Defer(ReloadTarget);
		}).WithTooltip("Reads the file again and drops what was not saved");
		customUIBuilder.AddToggle("Autosave", autosave, delegate(bool value)
		{
			autosave = value;
		});
		customUIBuilder.End();
		customUIBuilder.BeginRow(4f, TextAnchor.MiddleLeft);
		customUIBuilder.AddLabel("Gun");
		customUIBuilder.Last.SetFixedWidth(62f);
		List<string> list2 = new List<string>();
		foreach (GunInfo gun in guns)
		{
			list2.Add(gun.name + " (" + gun.id + ")");
		}
		if (list2.Count == 0)
		{
			list2.Add("no moddable gun found");
		}
		customUIBuilder.AddDropdown(list2, Mathf.Max(0, guns.FindIndex((GunInfo g) => g.id == selectedGun)), delegate(int index)
		{
			Defer(delegate
			{
				if (index >= 0 && index < guns.Count)
				{
					SelectGun(guns[index].id);
				}
			});
		});
		customUIBuilder.Last.SetFlexible(1f, -1f);
		customUIBuilder.AddToggle("Listed mods only", selectedGun != null && GunModPlacements.IsListedOnly(selectedGun), delegate(bool value)
		{
			Defer(delegate
			{
				SetListedOnly(value);
			});
		}).WithTooltip("On: this gun only takes the gun mods that have a row for it. Off: a mod fits unless something says no");
		customUIBuilder.AddButton("Gun window", ShowGunWindow).WithTooltip("Shows the real gun again");
		customUIBuilder.AddButton("Strip", delegate
		{
			Defer(delegate
			{
				StripGun();
				BuildWindow();
			});
		}).WithTooltip("Takes every mod off the gun");
		customUIBuilder.End();
		customUIBuilder.AddHeader("Gun mods: click to fit on the gun and select. CAPS: a row says so, small: the code does");
		customUIBuilder.BeginRow(4f, TextAnchor.MiddleLeft);
		customUIBuilder.AddInput("search: name or id", modSearch, null, "mod_search", delegate(string value)
		{
			modSearch = (value ?? "").Trim();
			RefillModList();
		});
		customUIBuilder.Last.SetFixedWidth(230f);
		AddModTab(customUIBuilder, "", "All");
		(string, string)[] sLOTS = SLOTS;
		for (int i = 0; i < sLOTS.Length; i++)
		{
			(string, string) tuple = sLOTS[i];
			AddModTab(customUIBuilder, tuple.Item2, char.ToUpperInvariant(tuple.Item2[0]) + tuple.Item2.Substring(1));
		}
		if (mods.Exists((ModInfo mod) => mod.slot == "other"))
		{
			AddModTab(customUIBuilder, "other", "Other");
		}
		customUIBuilder.End();
		customUIBuilder.BeginScrollFlexible(130f);
		modListContainer = customUIBuilder.CurrentContainer;
		FillModList(customUIBuilder);
		customUIBuilder.End();
		stage = GunModEditorStage.Create(customUIBuilder.CurrentContainer, 320f);
		stage.footprintMode = footprintMode;
		stage.showOutline = showOutline;
		stage.onMoveSprite = OnStageMoveSprite;
		stage.onMoveCells = OnStageMoveCells;
		stage.onSetCells = OnStageSetCells;
		stage.onPickMod = OnStagePick;
		stage.onDragEnd = delegate
		{
			RefreshStage();
			UpdateTexts();
		};
		RefreshStage();
		if (fitView)
		{
			stage.FitNextFrame();
		}
		else
		{
			stage.SetView(savedZoom, savedPan);
		}
		fitView = false;
		customUIBuilder.AddLabel(PairLine(), "pair");
		customUIBuilder.AddLabel(OrderLine(), "order");
		GunModPlacement gunModPlacement = ShownRow();
		if (gunModPlacement != null)
		{
			customUIBuilder.BeginRow();
			customUIBuilder.AddButton("Fits", delegate
			{
				Defer(delegate
				{
					SetFits(fits: true);
				});
			}).WithTooltip("A row says this mod fits this gun, whatever its allow list says");
			customUIBuilder.AddButton("Does not fit", delegate
			{
				Defer(delegate
				{
					SetFits(fits: false);
				});
			}).WithTooltip("A row refuses this mod on this gun. A gun that already carries it in a save keeps it, drawn");
			customUIBuilder.AddButton("Remove row", delegate
			{
				Defer(RemoveRow);
			}).WithTooltip("Drops this file's row for the pair");
			customUIBuilder.AddButton("Row from code", delegate
			{
				Defer(CaptureFromCode);
			}).WithTooltip("Sets the row to what the code gives this pair");
			customUIBuilder.AddButton("Take off gun", delegate
			{
				Defer(delegate
				{
					Unfit(selectedMod);
					BuildWindow();
				});
			});
			customUIBuilder.End();
			customUIBuilder.BeginRow(4f, TextAnchor.MiddleLeft);
			customUIBuilder.AddLabel("Sprite");
			customUIBuilder.Last.SetFixedWidth(62f);
			customUIBuilder.AddInput("none: nothing is drawn", GunModPlacements.FormatSpriteKey(gunModPlacement), SetSpriteKey, "f_sprite");
			customUIBuilder.Last.SetFlexible(1f, -1f);
			customUIBuilder.AddButton("Pick", OpenSpritePicker);
			customUIBuilder.AddButton("Guess", delegate
			{
				Defer(GuessSprite);
			}).WithTooltip("The mod's item sprite with _item turned into _view");
			customUIBuilder.AddButton("None", delegate
			{
				Defer(delegate
				{
					if (Edit(delegate(GunModPlacement row)
					{
						row.sprite = "";
					}))
					{
						BuildWindow();
					}
				});
			});
			customUIBuilder.End();
			customUIBuilder.BeginRow(4f, TextAnchor.MiddleLeft);
			Field(customUIBuilder, "X", 16f, "f_x", gunModPlacement.x.ToString(), delegate(string value)
			{
				SetInt(value, delegate(GunModPlacement row, int n)
				{
					row.x = n;
				});
			});
			Field(customUIBuilder, "Y", 16f, "f_y", gunModPlacement.y.ToString(), delegate(string value)
			{
				SetInt(value, delegate(GunModPlacement row, int n)
				{
					row.y = n;
				});
			});
			Field(customUIBuilder, "Turn", 36f, "f_rot", gunModPlacement.orientation.ToString(), delegate(string value)
			{
				SetInt(value, delegate(GunModPlacement row, int n)
				{
					row.orientation = (n % 4 + 4) % 4;
				});
			}, 36f);
			customUIBuilder.AddToggle("Flip", gunModPlacement.flip, delegate(bool value)
			{
				if (Edit(delegate(GunModPlacement row)
				{
					row.flip = value;
				}))
				{
					RefreshStage();
				}
			}, "f_flip");
			Field(customUIBuilder, "Layer", 44f, "f_layer", gunModPlacement.layer.ToString(), delegate(string value)
			{
				SetInt(value, delegate(GunModPlacement row, int n)
				{
					row.layer = n;
				});
			}, 40f);
			customUIBuilder.AddButton("Under gun", delegate
			{
				SetInt("-1", delegate(GunModPlacement row, int n)
				{
					row.layer = n;
				});
			});
			customUIBuilder.AddButton("Over gun", delegate
			{
				SetInt("0", delegate(GunModPlacement row, int n)
				{
					row.layer = n;
				});
			});
			customUIBuilder.AddToggle("Outline", showOutline, delegate(bool value)
			{
				showOutline = value;
				if (stage != null)
				{
					stage.showOutline = value;
				}
				RefreshStage();
			}).WithTooltip("Off: the selected mod's sprite is drawn without the yellow rectangle around it, as the game shows it. It can still be dragged");
			customUIBuilder.End();
			customUIBuilder.BeginRow(4f, TextAnchor.MiddleLeft);
			customUIBuilder.AddLabel("Cells");
			customUIBuilder.Last.SetFixedWidth(62f);
			Field(customUIBuilder, "W", 18f, "f_cw", gunModPlacement.cellsW.ToString(), delegate(string value)
			{
				SetInt(value, delegate(GunModPlacement row, int n)
				{
					row.cellsW = Mathf.Max(0, n);
				});
			}, 40f);
			Field(customUIBuilder, "H", 16f, "f_ch", gunModPlacement.cellsH.ToString(), delegate(string value)
			{
				SetInt(value, delegate(GunModPlacement row, int n)
				{
					row.cellsH = Mathf.Max(0, n);
				});
			}, 40f);
			Field(customUIBuilder, "X", 16f, "f_cx", gunModPlacement.cellsX.ToString(), delegate(string value)
			{
				SetInt(value, delegate(GunModPlacement row, int n)
				{
					row.cellsX = n;
				});
			}, 40f);
			Field(customUIBuilder, "Y", 16f, "f_cy", gunModPlacement.cellsY.ToString(), delegate(string value)
			{
				SetInt(value, delegate(GunModPlacement row, int n)
				{
					row.cellsY = n;
				});
			}, 40f);
			customUIBuilder.AddButton("No cells", delegate
			{
				SetInt("0", delegate(GunModPlacement row, int n)
				{
					row.cellsW = 0;
					row.cellsH = 0;
				});
			});
			customUIBuilder.AddToggle("Edit cells with the mouse", footprintMode, delegate(bool value)
			{
				footprintMode = value;
				if (stage != null)
				{
					stage.footprintMode = value;
				}
				RefreshStage();
			}).WithTooltip("On: the picture shows the cell grid. Drag across cells to draw the block this mod adds (a click is one cell), drag the block itself to move it, the arrow keys move it too. Off: the mouse and the arrows move the sprite");
			customUIBuilder.End();
			List<string> list3 = new List<string> { "Copy the placement from another gun..." };
			List<string> copyGuns = new List<string>();
			foreach (GunInfo gun2 in guns)
			{
				if (!(gun2.id == selectedGun) && HasPlacement(gun2.id, selectedMod))
				{
					list3.Add(gun2.name + " (" + gun2.id + ")");
					copyGuns.Add(gun2.id);
				}
			}
			if (copyGuns.Count > 0)
			{
				customUIBuilder.AddDropdown(list3, 0, delegate(int index)
				{
					Defer(delegate
					{
						if (index > 0 && index <= copyGuns.Count)
						{
							CopyFromGun(copyGuns[index - 1]);
						}
					});
				});
			}
		}
		customUIBuilder.BeginRow(4f, TextAnchor.MiddleLeft);
		customUIBuilder.AddButton("Matrix", BuildMatrix).WithTooltip("Every gun against every gun mod");
		customUIBuilder.AddButton("Parity report", ParityReport).WithTooltip("Compares every row with what the code gives the pair");
		customUIBuilder.AddButton("Rows from code", delegate
		{
			Defer(CaptureAll);
		}).WithTooltip("Adds a row for every pair the code places or refuses and this file does not have");
		customUIBuilder.AddInput("item id to add", extraId, delegate(string value)
		{
			extraId = (value ?? "").Trim();
		});
		customUIBuilder.Last.SetFlexible(1f, -1f);
		customUIBuilder.AddButton("Rescan", delegate
		{
			Defer(delegate
			{
				if (extraId.Length > 0 && !extraIds.Contains(extraId))
				{
					extraIds.Add(extraId);
				}
				Discover();
				BuildTargets();
				status = guns.Count + " gun(s), " + mods.Count + " gun mod(s) found.";
				BuildWindow();
			});
		}).WithTooltip("Looks for guns and gun mods again, with the id typed on the left added");
		customUIBuilder.End();
		customUIBuilder.AddLabel(Colored("On the picture: drag the selected mod, click another to select it, drag the background to pan, scroll to zoom. With \"Edit cells with the mouse\" on: drag across cells to draw the block the mod adds, drag the block to move it (right button pans). With the cursor on it: arrows move by 1 (Shift: 16), R turns, F flips, PageUp and PageDown change the layer. Ctrl+S saves.", "#8397bb"));
		if (vector.HasValue)
		{
			customUIBuilder.SetPosition(vector.Value);
		}
		else
		{
			customUIBuilder.SetPosition(new Vector2(420f, 0f));
		}
		customUIBuilder.Show();
	}

	private void BuildMatrix()
	{
		CustomUIManager instance = CustomUIManager.Instance;
		if (instance == null)
		{
			return;
		}
		int num = Mathf.Min(guns.Count, 10);
		CustomUIBuilder customUIBuilder = instance.CreateWindow("gun_mod_editor_matrix", "Gun mods by gun", "rear").SetSize(230f + (float)num * 78f + 70f, 760f).SetDraggable(draggable: true)
			.SetCloseOnEscape(value: false);
		customUIBuilder.AddLabel(Colored("DRAW: fits and drawn. FIT: fits, nothing drawn. NO: does not fit. CAPS: a row says so, small: the code does. Click a cell to edit the pair.", "#8397bb"));
		if (guns.Count > num)
		{
			customUIBuilder.AddLabel(Colored("Showing the first " + num + " guns of " + guns.Count + ".", "#b8855a"));
		}
		customUIBuilder.BeginRow(4f, TextAnchor.MiddleLeft);
		customUIBuilder.AddLabel(" ");
		customUIBuilder.Last.SetFixedWidth(230f);
		for (int i = 0; i < num; i++)
		{
			customUIBuilder.AddLabel(guns[i].id);
			customUIBuilder.Last.SetFixedWidth(74f);
		}
		customUIBuilder.End();
		List<ModInfo> list = new List<ModInfo>(mods);
		list.Sort(delegate(ModInfo a, ModInfo c)
		{
			int num2 = SlotOrder(a.slot).CompareTo(SlotOrder(c.slot));
			return (num2 == 0) ? string.CompareOrdinal(a.id, c.id) : num2;
		});
		customUIBuilder.BeginScrollFlexible(200f);
		foreach (ModInfo item in list)
		{
			customUIBuilder.BeginRow(4f, TextAnchor.MiddleLeft);
			customUIBuilder.AddLabel(item.name + Colored("  " + item.slot, "#8397bb"));
			customUIBuilder.Last.SetFixedWidth(230f);
			for (int j = 0; j < num; j++)
			{
				string gunId = guns[j].id;
				string modId = item.id;
				bool fromTable;
				int state = PairState(gunId, modId, out fromTable);
				customUIBuilder.AddButton(StateTag(state, fromTable), delegate
				{
					Defer(delegate
					{
						if (gunId != selectedGun)
						{
							selectedGun = gunId;
							RebuildGun();
						}
						SelectMod(modId, fit: true);
						BuildMatrix();
					});
				});
				customUIBuilder.Last.SetFixedWidth(74f);
			}
			customUIBuilder.End();
		}
		customUIBuilder.End();
		customUIBuilder.SetPosition(new Vector2(-960f + (230f + (float)num * 78f + 70f) * 0.5f + 10f, -120f));
		customUIBuilder.Show();
	}

	private void OpenSpritePicker()
	{
		CustomUIManager instance = CustomUIManager.Instance;
		if (instance == null)
		{
			return;
		}
		List<(string, Sprite)> list = new List<(string, Sprite)>();
		Sprite[] array = Resources.LoadAll<Sprite>("Items/items_mod");
		Array.Sort(array, (Sprite a, Sprite c) => string.CompareOrdinal(a.name, c.name));
		Sprite[] array2 = array;
		foreach (Sprite sprite in array2)
		{
			list.Add((sprite.name, sprite));
		}
		string[] eXTRA_SPRITE_ATLASES = EXTRA_SPRITE_ATLASES;
		foreach (string text in eXTRA_SPRITE_ATLASES)
		{
			Sprite[] array3 = Resources.LoadAll<Sprite>(text);
			Array.Sort(array3, (Sprite a, Sprite c) => string.CompareOrdinal(a.name, c.name));
			array2 = array3;
			foreach (Sprite sprite2 in array2)
			{
				list.Add((text + ":" + sprite2.name, sprite2));
			}
		}
		foreach (LoadedMod mod in ModLoader.Mods)
		{
			if (!mod.IsEnabled)
			{
				continue;
			}
			List<string> list2 = new List<string>(mod.Sprites.Keys);
			list2.Sort(string.CompareOrdinal);
			foreach (string item in list2)
			{
				list.Add((mod.Manifest.ID + ":" + item, mod.Sprites[item]));
			}
		}
		CustomUIBuilder customUIBuilder = instance.CreateWindow("gun_mod_editor_sprites", "Sprites: the gun mod atlases, then the mods' Textures/Items", "rear").SetSize(520f, 720f).SetDraggable(draggable: true)
			.SetCloseOnEscape(value: false);
		customUIBuilder.BeginScrollFlexible(200f);
		foreach (var item2 in list)
		{
			string key = item2.Item1;
			float num = Mathf.Min(2f, 150f / Mathf.Max(1f, item2.Item2.rect.width), 44f / Mathf.Max(1f, item2.Item2.rect.height));
			customUIBuilder.BeginRow(6f, TextAnchor.MiddleLeft);
			customUIBuilder.AddImage(item2.Item2, item2.Item2.rect.width * num, item2.Item2.rect.height * num);
			customUIBuilder.AddButton(key, delegate
			{
				Defer(delegate
				{
					CustomUIManager.Instance?.CloseWindow("gun_mod_editor_sprites");
					SetSpriteKey(key);
					BuildWindow();
				});
			});
			customUIBuilder.End();
		}
		customUIBuilder.End();
		customUIBuilder.Show();
	}

	private bool Pressed(KeyCode key)
	{
		if (Input.GetKeyDown(key))
		{
			keyTimers[key] = Time.unscaledTime + 0.35f;
			return true;
		}
		if (!Input.GetKey(key) || !keyTimers.TryGetValue(key, out var value) || Time.unscaledTime < value)
		{
			return false;
		}
		keyTimers[key] = Time.unscaledTime + 0.05f;
		return true;
	}

	private void Update()
	{
		if (!ready)
		{
			return;
		}
		if (deferred != null)
		{
			Action action = deferred;
			deferred = null;
			action();
			lastSignature = Signature();
			return;
		}
		if (!StoreUIManager.IsTextFieldFocused() && IsWindowOpen)
		{
			if (Input.GetKeyDown(KeyCode.S) && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)))
			{
				SaveTarget();
			}
			if (stage != null && stage.Hovered && selectedMod != null)
			{
				int num = ((!Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift)) ? 1 : (footprintMode ? 1 : 16));
				if (Pressed(KeyCode.LeftArrow))
				{
					Nudge(-num, 0);
				}
				if (Pressed(KeyCode.RightArrow))
				{
					Nudge(num, 0);
				}
				if (Pressed(KeyCode.UpArrow))
				{
					Nudge(0, num);
				}
				if (Pressed(KeyCode.DownArrow))
				{
					Nudge(0, -num);
				}
				if (Input.GetKeyDown(KeyCode.R))
				{
					KeyEdit(delegate(GunModPlacement row)
					{
						row.orientation = (row.orientation + 1) % 4;
					});
				}
				if (Input.GetKeyDown(KeyCode.F))
				{
					KeyEdit(delegate(GunModPlacement row)
					{
						row.flip = !row.flip;
					});
				}
				if (Input.GetKeyDown(KeyCode.PageUp))
				{
					KeyEdit(delegate(GunModPlacement row)
					{
						row.layer++;
					});
				}
				if (Input.GetKeyDown(KeyCode.PageDown))
				{
					KeyEdit(delegate(GunModPlacement row)
					{
						row.layer--;
					});
				}
			}
		}
		if (autosave && target != null && target.dirty && Time.unscaledTime - lastEdit > 0.8f)
		{
			if (!GunModPlacements.Save(target))
			{
				autosave = false;
			}
			UpdateTexts();
		}
		pollTimer += Time.unscaledDeltaTime;
		if (!(pollTimer < 0.25f))
		{
			pollTimer = 0f;
			string text = Signature();
			if (!(text == lastSignature))
			{
				lastSignature = text;
				RefreshStage();
				UpdateTexts();
			}
		}
	}

	private void KeyEdit(Action<GunModPlacement> change)
	{
		GunModPlacement gunModPlacement = ShownRow();
		if (gunModPlacement != null && gunModPlacement.HasSprite && Edit(change))
		{
			RefreshStage();
			UpdateTexts();
		}
	}
}
