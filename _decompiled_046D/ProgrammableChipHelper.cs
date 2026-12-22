using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public static class ProgrammableChipHelper
{
	public const string IDENTIFIER = "programmable_printer_chip";

	public const string PROGRAMMABLE_CHIP_TAG = "PROGRAMMABLE_CHIP_TAG";

	public const string MEMORY_STRING = "PROGRAMMABLE_CHIP_MEMORY_STRING";

	public const string ACTIVE_STRING = "PROGRAMMABLE_CHIP_ACTIVE_STRING";

	public const string COPIED_TAGS_STRING = "PROGRAMMABLE_CHIP_COPIED_TAGS_STRING";

	public const int VALUE = 400;

	public const int JACKSON_STOCK_CHANCE = 8;

	public const int ENGINEERING_CRATE_CHANCE = 8;

	private const char MEMORY_SEPARATOR = ';';

	private const char COPIED_TAGS_SEPARATOR = '\n';

	public static readonly HashSet<string> UnscannableChipIds = new HashSet<string>();

	public static readonly HashSet<string> NeverCopiedTags = new HashSet<string> { "IS_OWNED_TAG", "LOCKED_TAG" };

	private static HashSet<string> ownTags;

	private static readonly Dictionary<string, string> recipeNames = new Dictionary<string, string>();

	private static string recipeNamesLocale;

	private const string WINDOW_ID = "programmable_printer_chip";

	private const float WINDOW_WIDTH = 640f;

	private const float WINDOW_HEIGHT = 375f;

	private const float LIST_MIN_HEIGHT = 190f;

	private static GameItem openChip;

	private static bool silentClose;

	private static RectTransform listContent;

	private static HashSet<string> OwnTags
	{
		get
		{
			if (ownTags != null)
			{
				return ownTags;
			}
			HashSet<string> hashSet = new HashSet<string> { "PRINTER_CHIP_TAG", "PROGRAMMABLE_CHIP_TAG", "PROGRAMMABLE_CHIP_MEMORY_STRING", "PROGRAMMABLE_CHIP_ACTIVE_STRING", "PROGRAMMABLE_CHIP_COPIED_TAGS_STRING" };
			GameItem gameItem = DirectoryMaster.Create<GameItem>("programmable_printer_chip");
			if (gameItem != null)
			{
				try
				{
					hashSet.UnionWith(gameItem.state.dict.Keys);
				}
				finally
				{
					gameItem.Destroy();
				}
			}
			ownTags = hashSet;
			return ownTags;
		}
	}

	public static bool IsProgrammableChip(GameItem item)
	{
		return item?.IsTag("PROGRAMMABLE_CHIP_TAG") ?? false;
	}

	public static GameItem Create()
	{
		GameItem gameItem = ItemDirectory.CreateEmptyItem().SetSpriteAndShape("Items/items_tool", "programmable_printer_chip");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_programmable_printer_chip_name", "Programmable 3D Printer Chip");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_programmable_printer_chip_desc", "A blank 3D Printer Chip with a memory. Use it on another 3D Printer Chip to scan its recipe, then activate this to select a recipe.");
		gameItem.unitValue = 400L;
		gameItem.EnableTag("PRINTER_CHIP_TAG");
		gameItem.EnableTag("PROGRAMMABLE_CHIP_TAG");
		gameItem.ModifyTag("PROGRAMMABLE_CHIP_MEMORY_STRING", delegate(TagState state)
		{
			state.Enable().SetString("");
		});
		gameItem.ModifyTag("PROGRAMMABLE_CHIP_ACTIVE_STRING", delegate(TagState state)
		{
			state.Enable().SetString("");
		});
		gameItem.ModifyTag("PROGRAMMABLE_CHIP_COPIED_TAGS_STRING", delegate(TagState state)
		{
			state.Enable().SetString("");
		});
		AudioHelper.InitSmallModule(gameItem);
		gameItem.mayActivateSlotItemFunc = (GameItem self, GameInventory _, SlotMarker _) => GeneralHelper.IsItemOwned(self);
		gameItem.canActivateSlotItemFunc = (GameItem self, GameInventory _, SlotMarker _) => GeneralHelper.IsItemOwned(self);
		gameItem.onActivateSlotItemFunc = delegate(GameItem self, GameInventory _, SlotMarker _)
		{
			OpenWindow(self);
		};
		gameItem.maySelectSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => true;
		gameItem.canSelectSlotItemFunc = (GameItem self, GameInventory _, SlotMarker _) => GeneralHelper.IsItemOwned(self);
		gameItem.mayThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(gameItem.mayThisTargetItemFunc, (Func<GameItem, GameItem, bool>)((GameItem self, GameItem target) => IsScanTarget(self, target)));
		gameItem.canThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(gameItem.canThisTargetItemFunc, (Func<GameItem, GameItem, bool>)((GameItem self, GameItem target) => CanScan(self, target)));
		gameItem.onThisTargetItemFunc = (Action<GameItem, GameItem>)Delegate.Combine(gameItem.onThisTargetItemFunc, (Action<GameItem, GameItem>)delegate(GameItem self, GameItem target)
		{
			if (Scan(self, target))
			{
				AudioManager.Instance?.Play3("scanner_activate");
				if (openChip == self)
				{
					Rebuild(self);
				}
			}
		});
		gameItem.onLoaded = (Action<GameItem>)Delegate.Combine(gameItem.onLoaded, (Action<GameItem>)delegate(GameItem loaded)
		{
			DropUnknownActiveRecipe(loaded);
		});
		return gameItem;
	}

	public static List<string> GetMemory(GameItem chip)
	{
		string text = chip?.ReadTagString("PROGRAMMABLE_CHIP_MEMORY_STRING");
		if (!string.IsNullOrEmpty(text))
		{
			return (from id in text.Split(';')
				where id.Length > 0
				select id).Distinct().ToList();
		}
		return new List<string>();
	}

	private static void SetMemory(GameItem chip, List<string> memory)
	{
		string joined = string.Join(';'.ToString(), memory);
		chip.ModifyTag("PROGRAMMABLE_CHIP_MEMORY_STRING", delegate(TagState state)
		{
			state.Enable().SetString(joined);
		});
	}

	public static string GetActiveId(GameItem chip)
	{
		if (chip == null)
		{
			return "";
		}
		return chip.ReadTagString("PROGRAMMABLE_CHIP_ACTIVE_STRING");
	}

	public static bool IsBusy(GameItem chip)
	{
		if (chip == null)
		{
			return false;
		}
		if (GeneralHelper.IsItemLocked(chip))
		{
			return true;
		}
		GameItem gameItem = GraphUtils.FindParentType<GameItem>(chip);
		if (gameItem != null && gameItem.IsTag("PROGRESS_TYPE_MACHINE_TAG"))
		{
			return MachineProgressHelper.GetMachineState(gameItem).Equals("STATE_WORKING");
		}
		return false;
	}

	private static bool IsRecipeChip(GameItem item)
	{
		if (item != null && item.IsTag("PRINTER_CHIP_TAG") && item.IsTag("PROGRESS_ITEM_TAG"))
		{
			return !IsProgrammableChip(item);
		}
		return false;
	}

	private static bool IsScanTarget(GameItem chip, GameItem target)
	{
		if (!IsProgrammableChip(chip) || target == null || target == chip)
		{
			return false;
		}
		if (!IsRecipeChip(target) && !IsProgrammableChip(target))
		{
			return false;
		}
		if (GeneralHelper.IsItemOwned(chip))
		{
			return GeneralHelper.IsItemEffectivelyOwned(target);
		}
		return false;
	}

	private static List<string> GetMissingRecipes(GameItem chip, GameItem other)
	{
		List<string> memory = GetMemory(chip);
		return (from id in GetMemory(other)
			where !memory.Contains(id) && !UnscannableChipIds.Contains(id)
			select id).ToList();
	}

	public static bool CanScan(GameItem chip, GameItem target)
	{
		if (!IsScanTarget(chip, target))
		{
			return false;
		}
		if (IsProgrammableChip(target))
		{
			return GetMissingRecipes(chip, target).Count > 0;
		}
		string identifier = target.identifier;
		if (string.IsNullOrEmpty(identifier) || identifier.IndexOf(';') >= 0)
		{
			return false;
		}
		if (UnscannableChipIds.Contains(identifier))
		{
			return false;
		}
		if (!DirectoryMaster.Has<GameItem>(identifier))
		{
			return false;
		}
		return !GetMemory(chip).Contains(identifier);
	}

	public static bool Scan(GameItem chip, GameItem target)
	{
		if (!CanScan(chip, target))
		{
			return false;
		}
		if (IsProgrammableChip(target))
		{
			return CopyMemory(chip, target) > 0;
		}
		string identifier = target.identifier;
		List<string> memory = GetMemory(chip);
		memory.Add(identifier);
		SetMemory(chip, memory);
		if (GetActiveId(chip).Length == 0 && !IsBusy(chip))
		{
			ApplyRecipe(chip, identifier);
		}
		return true;
	}

	private static int CopyMemory(GameItem chip, GameItem other)
	{
		List<string> missingRecipes = GetMissingRecipes(chip, other);
		if (missingRecipes.Count == 0)
		{
			return 0;
		}
		List<string> memory = GetMemory(chip);
		memory.AddRange(missingRecipes);
		SetMemory(chip, memory);
		if (GetActiveId(chip).Length == 0 && !IsBusy(chip))
		{
			string activeId = GetActiveId(other);
			if (activeId.Length == 0 || !ApplyRecipe(chip, activeId))
			{
				foreach (string item in missingRecipes)
				{
					if (ApplyRecipe(chip, item))
					{
						break;
					}
				}
			}
		}
		return missingRecipes.Count;
	}

	public static int ScanAllOwned(GameItem chip)
	{
		if (!IsProgrammableChip(chip) || EmporiumEntry.Instance == null)
		{
			return 0;
		}
		int num = 0;
		foreach (GameItem allOwnedItem in EmporiumEntry.Instance.GetAllOwnedItems())
		{
			if (IsProgrammableChip(allOwnedItem))
			{
				num += (CanScan(chip, allOwnedItem) ? CopyMemory(chip, allOwnedItem) : 0);
			}
			else if (Scan(chip, allOwnedItem))
			{
				num++;
			}
		}
		return num;
	}

	public static bool Activate(GameItem chip, string chipId)
	{
		if (!IsProgrammableChip(chip) || IsBusy(chip))
		{
			return false;
		}
		if (!GetMemory(chip).Contains(chipId))
		{
			return false;
		}
		return ApplyRecipe(chip, chipId);
	}

	public static bool Delete(GameItem chip, string chipId)
	{
		if (!IsProgrammableChip(chip))
		{
			return false;
		}
		List<string> memory = GetMemory(chip);
		if (!memory.Contains(chipId))
		{
			return false;
		}
		if (GetActiveId(chip) == chipId)
		{
			if (IsBusy(chip))
			{
				return false;
			}
			ClearRecipe(chip);
		}
		memory.Remove(chipId);
		SetMemory(chip, memory);
		return true;
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStatics()
	{
		ownTags = null;
		recipeNames.Clear();
		recipeNamesLocale = null;
		openChip = null;
		listContent = null;
		silentClose = false;
	}

	private static bool ApplyRecipe(GameItem chip, string chipId)
	{
		if (string.IsNullOrEmpty(chipId) || !DirectoryMaster.Has<GameItem>(chipId))
		{
			return false;
		}
		GameItem gameItem = DirectoryMaster.Create<GameItem>(chipId);
		if (gameItem == null)
		{
			return false;
		}
		try
		{
			if (!IsRecipeChip(gameItem))
			{
				return false;
			}
			ClearRecipe(chip);
			HashSet<string> hashSet = OwnTags;
			List<string> list = new List<string>();
			foreach (KeyValuePair<string, TagState> item in gameItem.state.dict)
			{
				if (item.Value != null && item.Value.IsEnabled() && !hashSet.Contains(item.Key) && !NeverCopiedTags.Contains(item.Key) && item.Key.IndexOf('\n') < 0)
				{
					TagState source = item.Value.Clone();
					chip.ModifyTag(item.Key, delegate(TagState state)
					{
						state.Enable().Set(source);
					}, skipValidate: true);
					list.Add(item.Key);
				}
			}
			string copiedNames = string.Join('\n'.ToString(), list);
			chip.ModifyTag("PROGRAMMABLE_CHIP_COPIED_TAGS_STRING", delegate(TagState state)
			{
				state.Enable().SetString(copiedNames);
			}, skipValidate: true);
			chip.ModifyTag("PROGRAMMABLE_CHIP_ACTIVE_STRING", delegate(TagState state)
			{
				state.Enable().SetString(chipId);
			}, skipValidate: true);
			chip.SyncModifiedState();
			return true;
		}
		finally
		{
			gameItem.Destroy();
		}
	}

	private static void ClearRecipe(GameItem chip)
	{
		string[] array = chip.ReadTagString("PROGRAMMABLE_CHIP_COPIED_TAGS_STRING").Split('\n');
		foreach (string text in array)
		{
			if (text.Length != 0)
			{
				chip.ModifyTag(text, delegate(TagState state)
				{
					state.Destroy();
				}, skipValidate: true);
			}
		}
		chip.ModifyTag("PROGRAMMABLE_CHIP_COPIED_TAGS_STRING", delegate(TagState state)
		{
			state.Enable().SetString("");
		}, skipValidate: true);
		chip.ModifyTag("PROGRAMMABLE_CHIP_ACTIVE_STRING", delegate(TagState state)
		{
			state.Enable().SetString("");
		}, skipValidate: true);
		chip.SyncModifiedState();
	}

	private static void DropUnknownActiveRecipe(GameItem chip)
	{
		string activeId = GetActiveId(chip);
		if (activeId.Length != 0 && !DirectoryMaster.Has<GameItem>(activeId))
		{
			ClearRecipe(chip);
		}
	}

	public static string GetRecipeName(string chipId)
	{
		if (string.IsNullOrEmpty(chipId))
		{
			return "";
		}
		string currentLocaleCode = LocHelper.GetCurrentLocaleCode();
		if (currentLocaleCode != recipeNamesLocale)
		{
			recipeNames.Clear();
			recipeNamesLocale = currentLocaleCode;
		}
		if (recipeNames.TryGetValue(chipId, out var value))
		{
			return value;
		}
		string text = null;
		if (DirectoryMaster.Has<GameItem>(chipId))
		{
			GameItem gameItem = DirectoryMaster.Create<GameItem>(chipId);
			if (gameItem != null)
			{
				try
				{
					text = gameItem.GetDisplayName();
				}
				finally
				{
					gameItem.Destroy();
				}
			}
		}
		if (text == null)
		{
			return LocHelper.GetLocalizedUIOrDefault("ui_programmable_chip_unknown_recipe", "Unknown recipe ({0})", chipId);
		}
		recipeNames[chipId] = text;
		return text;
	}

	public static void CreateTooltip(RichTextBuilder builder, GameItem item)
	{
		if (IsProgrammableChip(item))
		{
			string activeId = GetActiveId(item);
			if (activeId.Length > 0)
			{
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_programmable_chip_tooltip_active", "Active Recipe: {0}", GetRecipeName(activeId)), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
			}
			else
			{
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_programmable_chip_tooltip_blank", "No Active Recipe"), ignoreEmpty: true, RenderHandler.ColorPalette.LightOrange);
			}
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_programmable_chip_tooltip_memory", "Recipes in Memory: {0}", GetMemory(item).Count), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
		}
	}

	public static void OpenWindow(GameItem chip)
	{
		OpenWindow(chip, playSound: true);
	}

	private static void Rebuild(GameItem chip)
	{
		OpenWindow(chip, playSound: false);
	}

	private static void OpenWindow(GameItem chip, bool playSound)
	{
		if (CustomUIManager.Instance == null)
		{
			Debug.LogError("[ProgrammableChip] No CustomUIManager, cannot open the window");
			return;
		}
		CustomUIWindow window = CustomUIManager.Instance.GetWindow("programmable_printer_chip");
		bool flag = window?.IsAlive ?? false;
		if (playSound && flag && openChip == chip)
		{
			window.Close();
			return;
		}
		Vector2? vector = (flag ? new Vector2?(window.Rect.anchoredPosition) : null);
		Vector2? vector2 = ((flag && openChip == chip && listContent != null) ? new Vector2?(listContent.anchoredPosition) : null);
		silentClose = flag;
		CustomUIBuilder customUIBuilder;
		try
		{
			customUIBuilder = CustomUIManager.Instance.CreateWindow("programmable_printer_chip", chip.GetDisplayName(), "paper");
		}
		finally
		{
			silentClose = false;
		}
		customUIBuilder.SetSize(640f, 375f).SetDraggable(draggable: true).SetCloseOnEscape()
			.OnClose(OnWindowClosed);
		openChip = chip;
		List<string> memory = GetMemory(chip);
		string activeId = GetActiveId(chip);
		bool busy = IsBusy(chip);
		customUIBuilder.AddLabel("<b>" + LocHelper.GetLocalizedUIOrDefault("ui_programmable_chip_memory_title", "Recipes in Memory: {0}", memory.Count) + "</b>");
		customUIBuilder.BeginScrollFlexible(190f);
		listContent = customUIBuilder.CurrentContainer;
		foreach (string item in memory)
		{
			AddRow(customUIBuilder, chip, item, item == activeId, busy);
		}
		customUIBuilder.End();
		customUIBuilder.BeginRow(6f, TextAnchor.MiddleLeft);
		customUIBuilder.AddButton(LocHelper.GetLocalizedUIOrDefault("ui_programmable_chip_btn_scan_all", "Scan All Owned Chips"), delegate
		{
			OnScanAllClicked(chip);
		});
		customUIBuilder.End();
		if (vector.HasValue)
		{
			customUIBuilder.SetPosition(vector.Value);
		}
		else
		{
			customUIBuilder.Center();
		}
		customUIBuilder.Show();
		if (vector2.HasValue && listContent != null)
		{
			CustomUIManager.Instance.StartCoroutine(RestoreScrollPosition(listContent, vector2.Value));
		}
		if (playSound)
		{
			EmporiumAudioPlayer.Instance?.PlayMatched();
		}
	}

	private static void AddRow(CustomUIBuilder builder, GameItem chip, string chipId, bool isActive, bool busy)
	{
		bool flag = DirectoryMaster.Has<GameItem>(chipId);
		string recipeName = GetRecipeName(chipId);
		builder.BeginRow(6f, TextAnchor.MiddleLeft);
		builder.AddLabel(isActive ? ("<b>" + recipeName + "</b>") : recipeName);
		builder.AddFlexibleSpace();
		if (isActive)
		{
			builder.AddLabel("<b>" + LocHelper.GetLocalizedUIOrDefault("ui_programmable_chip_active", "Active") + "</b>");
		}
		else
		{
			builder.AddButton(LocHelper.GetLocalizedMechanic("handler_btn_activate"), delegate
			{
				OnActivateClicked(chip, chipId);
			});
			builder.Last?.SetInteractable(!busy && flag);
		}
		builder.AddButton(LocHelper.GetLocalizedUIOrDefault("ui_programmable_chip_btn_delete", "Delete"), delegate
		{
			OnDeleteClicked(chip, chipId);
		});
		builder.Last?.SetInteractable(!(isActive && busy));
		builder.End();
	}

	private static bool IsUsable(GameItem chip)
	{
		if (IsProgrammableChip(chip))
		{
			return GeneralHelper.IsItemOwned(chip);
		}
		return false;
	}

	private static void PlayClick()
	{
		AudioManager.Instance?.Play("interface_click");
	}

	private static void OnActivateClicked(GameItem chip, string chipId)
	{
		if (IsUsable(chip))
		{
			if (Activate(chip, chipId))
			{
				AudioManager.Instance?.Play3("module_insert");
			}
			else
			{
				PlayClick();
			}
			Rebuild(chip);
		}
	}

	private static void OnDeleteClicked(GameItem chip, string chipId)
	{
		if (IsUsable(chip))
		{
			if (Delete(chip, chipId))
			{
				AudioManager.Instance?.Play3("module_remove");
			}
			else
			{
				PlayClick();
			}
			Rebuild(chip);
		}
	}

	private static void OnScanAllClicked(GameItem chip)
	{
		if (IsUsable(chip))
		{
			if (ScanAllOwned(chip) > 0)
			{
				AudioManager.Instance?.Play3("scanner_activate");
			}
			else
			{
				PlayClick();
			}
			Rebuild(chip);
		}
	}

	private static void OnWindowClosed()
	{
		openChip = null;
		listContent = null;
		if (!silentClose)
		{
			EmporiumAudioPlayer.Instance?.PlayUnMatched();
		}
	}

	private static IEnumerator RestoreScrollPosition(RectTransform content, Vector2 position)
	{
		yield return new WaitForEndOfFrame();
		if (!(content == null))
		{
			content.anchoredPosition = position;
			ScrollRect componentInParent = content.GetComponentInParent<ScrollRect>();
			if (componentInParent != null)
			{
				componentInParent.velocity = Vector2.zero;
			}
		}
	}
}
