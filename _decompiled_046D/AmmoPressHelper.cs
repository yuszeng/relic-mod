using System;
using System.Collections.Generic;
using UnityEngine;

public static class AmmoPressHelper
{
	public struct Round
	{
		public GameItem projectile;

		public GameItem casing;

		public GameItem powder;

		public GameItem primer;

		public List<GameItem> powderUses;
	}

	public const string IDENTIFIER = "ammo_press";

	public const string AMMO_PRESS_TAG = "AMMO_PRESS_TAG";

	public const string SPRITE_ATLAS = "Items/items_reload";

	public const int VALUE = 150;

	public const int BASE_SPEED = 40;

	public const int BASE_POWER = 6;

	public const int MAX_SPEED_UPGRADES = 10;

	public const int SPEED_UPGRADE_STEP = 10;

	public const int SPEED_UPGRADE_POWER_INCREASE = 2;

	public const int MAX_POWER_UPGRADES = 12;

	public const int POWER_UPGRADE_REDUCTION = 2;

	public const int MIN_POWER_USE = 2;

	public const int PROJECTILE_GRID_WIDTH = 4;

	public const int PROJECTILE_GRID_HEIGHT = 4;

	public const int POWDER_GRID_WIDTH = 4;

	public const int POWDER_GRID_HEIGHT = 4;

	public const int CASING_GRID_WIDTH = 6;

	public const int CASING_GRID_HEIGHT = 4;

	public const int PRIMER_GRID_WIDTH = 6;

	public const int PRIMER_GRID_HEIGHT = 4;

	public const int OUTPUT_GRID_WIDTH = 6;

	public const int OUTPUT_GRID_HEIGHT = 4;

	public const int CLEAN_INPUT_GRID_WIDTH = 4;

	public const int CLEAN_INPUT_GRID_HEIGHT = 4;

	public const int CLEAN_OUTPUT_GRID_WIDTH = 8;

	public const int CLEAN_OUTPUT_GRID_HEIGHT = 3;

	public const int COMPONENT_USES = 20;

	public const int PRIMER_USES = 50;

	public const int GUN_POWDER_USES = 60;

	public const int PRIMER_VALUE = 50;

	public const int GUN_POWDER_VALUE = 90;

	public const int GUN_POWDER_USES_22 = 2;

	public const int GUN_POWDER_USES_10 = 3;

	public const int GUN_POWDER_USES_12 = 4;

	public const int CASING_22_VALUE = 80;

	public const int CASING_10_VALUE = 110;

	public const int PROJECTILE_22_NL_VALUE = 10;

	public const int PROJECTILE_22_VALUE = 40;

	public const int PROJECTILE_22_AP_VALUE = 100;

	public const int PROJECTILE_10_NL_VALUE = 20;

	public const int PROJECTILE_10_VALUE = 80;

	public const int PROJECTILE_10_AP_VALUE = 140;

	public const int CASING_12_VALUE = 120;

	public const int PROJECTILE_12_NL_VALUE = 30;

	public const int PROJECTILE_12_VALUE = 80;

	public const int PROJECTILE_12_AP_VALUE = 130;

	public const int GUN_POWDER_USES_25MM = 4;

	public const int CASING_25_VALUE = 13;

	public const int PROJECTILE_25_NL_VALUE = 13;

	public const int PROJECTILE_25_VALUE = 31;

	public const int PROJECTILE_25_AP_VALUE = 29;

	public const int PROJECTILE_25_AB_VALUE = 43;

	public const int USED_CASING_USES = 10;

	public const int CLEAN_UPGRADES_PER_BONUS = 2;

	public const int USED_CASING_22_VALUE = 16;

	public const int USED_CASING_10_VALUE = 22;

	public const int USED_CASING_22_WORK = 5;

	public const int USED_CASING_10_WORK = 8;

	public const string SPEED_UPGRADE_COUNT_INT = "AMMO_PRESS_SPEED_UPGRADE_COUNT_INT";

	public const string POWER_UPGRADE_COUNT_INT = "AMMO_PRESS_POWER_UPGRADE_COUNT_INT";

	public const string CURRENT_OUTPUT_ID_STRING = "AMMO_PRESS_CURRENT_OUTPUT_ID_STRING";

	public const string CLEAN_OUTPUT_ID_STRING = "AMMO_PRESS_CLEAN_OUTPUT_ID_STRING";

	public const string CLEAN_USES_INT = "AMMO_PRESS_CLEAN_USES_INT";

	public const string CLEAN_PROGRESS_INT = "AMMO_PRESS_CLEAN_PROGRESS_INT";

	public const string CLEAN_TARGET_INT = "AMMO_PRESS_CLEAN_TARGET_INT";

	public const string COMPONENT_TAG = "RELOAD_COMPONENT_TAG";

	public const string COMPONENT_KIND_STRING = "RELOAD_COMPONENT_KIND_STRING";

	public const string COMPONENT_FULL_VALUE_INT = "RELOAD_COMPONENT_FULL_VALUE_INT";

	public const string COMPONENT_CALIBER_INT = "RELOAD_COMPONENT_CALIBER_INT";

	public const string PROJECTILE_AMMO_ID_STRING = "RELOAD_PROJECTILE_AMMO_ID_STRING";

	public const string PROJECTILE_WORK_INT = "RELOAD_PROJECTILE_WORK_INT";

	public const string PROJECTILE_NO_PRIMER_TAG = "RELOAD_PROJECTILE_NO_PRIMER_TAG";

	public const string PROJECTILE_POWDER_USES_INT = "RELOAD_PROJECTILE_POWDER_USES_INT";

	public const string COMPONENT_SINGLE_TAG = "RELOAD_COMPONENT_SINGLE_TAG";

	public const string USED_CASING_CLEAN_ID_STRING = "RELOAD_USED_CASING_CLEAN_ID_STRING";

	public const string USED_CASING_WORK_INT = "RELOAD_USED_CASING_WORK_INT";

	public const string KIND_PROJECTILE = "projectile";

	public const string KIND_CASING = "casing";

	public const string KIND_POWDER = "powder";

	public const string KIND_PRIMER = "primer";

	public const string KIND_USED_CASING = "used_casing";

	public const string PRINTER_RELOAD_CHIP_TAG = "PRINTER_RELOAD_CHIP_TAG";

	public const string RELOAD_CHIP_UNITS_INT = "RELOAD_CHIP_UNITS_INT";

	public const string RELOAD_CHIP_INGOT_SCALED_TAG = "RELOAD_CHIP_INGOT_SCALED_TAG";

	public const string PRINTER_RELOAD_UNITS_INT = "PRINTER_RELOAD_UNITS_INT";

	public const int CHIP_PROGRESS = 24;

	public const int CHIP_PROGRESS_AP = 18;

	public const int CHIP_UNITS_PROJECTILE_22_NL = 80;

	public const int CHIP_UNITS_PROJECTILE_10_NL = 40;

	public const int CHIP_UNITS_PROJECTILE_22 = 30;

	public const int CHIP_UNITS_PROJECTILE_10 = 18;

	public const int CHIP_UNITS_PROJECTILE_22_AP = 20;

	public const int CHIP_UNITS_PROJECTILE_10_AP = 14;

	public const int CHIP_UNITS_CASING_22 = 15;

	public const int CHIP_UNITS_CASING_10 = 14;

	public const int CHIP_UNITS_PROJECTILE_12_NL = 28;

	public const int CHIP_UNITS_PROJECTILE_12 = 16;

	public const int CHIP_UNITS_PROJECTILE_12_AP = 16;

	public const int CHIP_UNITS_CASING_12 = 16;

	public const int CHIP_UNITS_CASING_25 = 6;

	public const int CHIP_UNITS_PROJECTILE_25_NL = 7;

	public const int CHIP_UNITS_PROJECTILE_25 = 4;

	public const int CHIP_UNITS_PROJECTILE_25_AP = 4;

	public const int CHIP_UNITS_PROJECTILE_25_AB = 4;

	public const int CHIP_UNITS_PRIMER = 100;

	public const int CHIP_PRIMER_GUN_POWDER_USES = 30;

	public const int CHIP_PROGRESS_PRIMER = 48;

	public static readonly Dictionary<string, int> INGOT_UNITS_PERCENT = new Dictionary<string, int>
	{
		{ "INGOT_PURITY_VERY_LOW", 70 },
		{ "INGOT_PURITY_LOW", 80 },
		{ "INGOT_PURITY_FAIR", 100 },
		{ "INGOT_PURITY_HIGH", 120 },
		{ "INGOT_PURITY_VERY_HIGH", 140 },
		{ "INGOT_PURITY_PERFECT", 225 }
	};

	private static bool isProducing;

	public static bool IsProducing => isProducing;

	public static void InitComponent(GameItem item, string kind, int fullValue, int caliber = 0, int uses = 20)
	{
		InitComponentOfType(item, kind, fullValue, caliber, uses, "SECURITY_SUPPLY");
	}

	public static void InitUsedCasing(GameItem item, int fullValue, int caliber, string cleanCasingId, int workPerUse, int uses = 10)
	{
		InitComponentOfType(item, "used_casing", fullValue, caliber, uses, "JUNK");
		int work = Mathf.Max(1, workPerUse);
		item.ModifyTag("RELOAD_USED_CASING_CLEAN_ID_STRING", delegate(TagState state)
		{
			state.Enable().SetString(cleanCasingId);
		});
		item.ModifyTag("RELOAD_USED_CASING_WORK_INT", delegate(TagState state)
		{
			state.Enable().SetInt(work);
		});
	}

	private static void InitComponentOfType(GameItem item, string kind, int fullValue, int caliber, int uses, string itemType)
	{
		item.EnableTag("RELOAD_COMPONENT_TAG");
		item.ModifyTag("RELOAD_COMPONENT_KIND_STRING", delegate(TagState state)
		{
			state.Enable().SetString(kind);
		});
		item.ModifyTag("RELOAD_COMPONENT_FULL_VALUE_INT", delegate(TagState state)
		{
			state.Enable().SetInt(fullValue);
		});
		item.ModifyTag("RELOAD_COMPONENT_CALIBER_INT", delegate(TagState state)
		{
			state.Enable().SetInt(caliber);
		});
		item.unitValue = fullValue;
		item.SetGameItemType(itemType);
		item.maySelectSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => true;
		item.canSelectSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => true;
		UseCountHelper.InitUseCountItem(item, Mathf.Max(1, uses));
		item.onThisTargetItemFunc = (Action<GameItem, GameItem>)Delegate.Combine(item.onThisTargetItemFunc, (Action<GameItem, GameItem>)delegate(GameItem source, GameItem target)
		{
			RefreshComponentValue(source);
			RefreshComponentValue(target);
		});
		item.onLoaded = (Action<GameItem>)Delegate.Combine(item.onLoaded, new Action<GameItem>(RefreshComponentValue));
	}

	public static void InitProjectile(GameItem item, int fullValue, int caliber, string ammoId, int work, int powderUses = 1)
	{
		InitComponent(item, "projectile", fullValue, caliber);
		item.ModifyTag("RELOAD_PROJECTILE_AMMO_ID_STRING", delegate(TagState state)
		{
			state.Enable().SetString(ammoId);
		});
		item.ModifyTag("RELOAD_PROJECTILE_WORK_INT", delegate(TagState state)
		{
			state.Enable().SetInt(work);
		});
		if (powderUses > 1)
		{
			item.ModifyTag("RELOAD_PROJECTILE_POWDER_USES_INT", delegate(TagState state)
			{
				state.Enable().SetInt(powderUses);
			});
		}
	}

	public static void InitSingleComponent(GameItem item, string kind, int value, int caliber = 0)
	{
		item.EnableTag("RELOAD_COMPONENT_TAG");
		item.EnableTag("RELOAD_COMPONENT_SINGLE_TAG");
		item.ModifyTag("RELOAD_COMPONENT_KIND_STRING", delegate(TagState state)
		{
			state.Enable().SetString(kind);
		});
		item.ModifyTag("RELOAD_COMPONENT_FULL_VALUE_INT", delegate(TagState state)
		{
			state.Enable().SetInt(value);
		});
		item.ModifyTag("RELOAD_COMPONENT_CALIBER_INT", delegate(TagState state)
		{
			state.Enable().SetInt(caliber);
		});
		item.unitValue = value;
		item.SetGameItemType("SECURITY_SUPPLY");
	}

	public static bool IsSingleComponent(GameItem item)
	{
		return item?.IsTag("RELOAD_COMPONENT_SINGLE_TAG") ?? false;
	}

	public static bool IsComponent(GameItem item, string kind)
	{
		if (item != null && item.IsTag("RELOAD_COMPONENT_TAG"))
		{
			return kind.Equals(item.ReadTagString("RELOAD_COMPONENT_KIND_STRING"));
		}
		return false;
	}

	public static int GetUsesLeft(GameItem component)
	{
		if (component.IsTag("RELOAD_COMPONENT_SINGLE_TAG"))
		{
			return 1;
		}
		return component.ReadTagInt("CURRENT_USE_COUNT_INT");
	}

	public static int GetCaliber(GameItem component)
	{
		return component.ReadTagInt("RELOAD_COMPONENT_CALIBER_INT");
	}

	public static float GetFillRatio(GameItem component)
	{
		int num = Mathf.Max(1, component.GetTagReadonly("MAX_USE_COUNT_INT").GetInt());
		return Mathf.Clamp01((float)GetUsesLeft(component) / (float)num);
	}

	public static void RefreshComponentValue(GameItem component)
	{
		if (component != null && component.IsTag("RELOAD_COMPONENT_TAG") && GetUsesLeft(component) > 0)
		{
			int @int = component.GetTagReadonly("RELOAD_COMPONENT_FULL_VALUE_INT").GetInt();
			component.unitValue = Mathf.Max(1, Mathf.RoundToInt((float)@int * GetFillRatio(component)));
		}
	}

	private static void ConsumeUse(GameItem component)
	{
		if (component.IsTag("RELOAD_COMPONENT_SINGLE_TAG"))
		{
			component.Destroy();
			return;
		}
		bool num = GetUsesLeft(component) <= 1;
		UseCountHelper.Use(component);
		if (!num)
		{
			RefreshComponentValue(component);
		}
	}

	public static List<ItemSpriteModifier> BuildCasingLayers(GameItem box, string labelSprite, string contentPrefix = "casing_content_")
	{
		List<ItemSpriteModifier> list = new List<ItemSpriteModifier>();
		float fillRatio = GetFillRatio(box);
		if (fillRatio > 0f)
		{
			string text = ((fillRatio > 0.75f) ? "100" : ((fillRatio > 0.5f) ? "75" : ((fillRatio > 0.25f) ? "50" : ((fillRatio > 0.1f) ? "25" : "10"))));
			list.Add(new ItemSpriteModifier(RenderHandler.LoadFromAtlas("Items/items_reload", contentPrefix + text), Vector2.zero));
		}
		list.Add(new ItemSpriteModifier(RenderHandler.LoadFromAtlas("Items/items_reload", labelSprite), Vector2.zero, 0, isFlipped: false, 1));
		return list;
	}

	public static void InitPrinterChip(GameItem chip, string componentId, int units, int progress, string materialId, int materialCount, bool scalesWithIngot = false, bool requiresMetalPrinting = false, bool requiresCnc = false, string secondMaterialId = null, int secondMaterialCount = 0)
	{
		chip.EnableTag("PRINTER_CHIP_TAG");
		chip.EnableTag("PRINTER_RELOAD_CHIP_TAG");
		chip.ModifyTag("RELOAD_CHIP_UNITS_INT", delegate(TagState state)
		{
			state.Enable().SetInt(units);
		});
		if (scalesWithIngot)
		{
			chip.EnableTag("RELOAD_CHIP_INGOT_SCALED_TAG");
		}
		if (!string.IsNullOrEmpty(secondMaterialId) && secondMaterialCount > 0)
		{
			MachineProgressHelper.SetDualAdditionalRequiredItem(chip, (itemID: materialId, count: materialCount), (itemID: secondMaterialId, count: secondMaterialCount));
		}
		else
		{
			MachineProgressHelper.SetSingleAdditionalRequiredItem(chip, materialId, materialCount);
		}
		int targetItemCount = Mathf.Max(1, (units + 20 - 1) / 20);
		MachineProgressHelper.InitProgressSourceItem(chip, progress, componentId, useDefaultTooltip: true, targetItemCount, requiresMetalPrinting ? "Metal Printing Module" : null);
		if (requiresCnc)
		{
			MachineProgressHelper.AddRequiredMachineTag(chip, "CNC Module");
		}
	}

	public static bool IsPrinterChip(GameItem chip)
	{
		return chip?.IsTag("PRINTER_RELOAD_CHIP_TAG") ?? false;
	}

	public static int GetChipUnits(GameItem chip)
	{
		return Mathf.Max(1, chip.GetTagReadonly("RELOAD_CHIP_UNITS_INT").GetInt());
	}

	public static int GetChipUnitsForPurity(GameItem chip, string purity)
	{
		int chipUnits = GetChipUnits(chip);
		if (purity == null || !INGOT_UNITS_PERCENT.TryGetValue(purity, out var value))
		{
			return chipUnits;
		}
		return Mathf.Max(1, Mathf.RoundToInt((float)(chipUnits * value) / 100f));
	}

	public static void CapturePrintUnits(GameItem printer, GameItem chip, List<GameItem> consumedInputs)
	{
		if (!IsPrinterChip(chip))
		{
			return;
		}
		int num = GetChipUnits(chip);
		if (chip.IsTag("RELOAD_CHIP_INGOT_SCALED_TAG") && consumedInputs != null)
		{
			foreach (GameItem consumedInput in consumedInputs)
			{
				if (consumedInput.IsTag("INGOT_PURITY_TAG"))
				{
					num = GetChipUnitsForPurity(chip, IngotPurityHelper.GetPurity(consumedInput));
					break;
				}
			}
		}
		int captured = num;
		printer.ModifyTag("PRINTER_RELOAD_UNITS_INT", delegate(TagState state)
		{
			state.Enable().SetInt(captured);
		});
	}

	public static List<GameItem> CreatePrintedComponents(GameItem chip, GameItem printer)
	{
		List<GameItem> list = new List<GameItem>();
		if (!IsPrinterChip(chip))
		{
			return list;
		}
		string @string = chip.GetTagReadonly("PROGRESS_ITEM_TARGET_ITEM_ID_TAG").GetString();
		int num = ((printer != null && printer.IsTag("PRINTER_RELOAD_UNITS_INT")) ? printer.GetTagReadonly("PRINTER_RELOAD_UNITS_INT").GetInt() : 0);
		if (num <= 0)
		{
			num = GetChipUnits(chip);
		}
		if (!DirectoryMaster.Has<GameItem>(@string))
		{
			return list;
		}
		while (num > 0)
		{
			GameItem gameItem = DirectoryMaster.Item(@string);
			int b = Mathf.Max(1, gameItem.GetTagReadonly("MAX_USE_COUNT_INT").GetInt());
			int num2 = Mathf.Min(num, b);
			UseCountHelper.SetCurrentUseCount(gameItem, num2);
			RefreshComponentValue(gameItem);
			list.Add(gameItem);
			num -= num2;
		}
		return list;
	}

	public static int GetComponentCapacity(string componentId)
	{
		GameItem gameItem = (string.IsNullOrEmpty(componentId) ? null : DirectoryMaster.Create<GameItem>(componentId));
		if (gameItem == null)
		{
			return 20;
		}
		try
		{
			if (gameItem.IsTag("RELOAD_COMPONENT_SINGLE_TAG"))
			{
				return 1;
			}
			int @int = gameItem.GetTagReadonly("MAX_USE_COUNT_INT").GetInt();
			return (@int > 0) ? @int : 20;
		}
		finally
		{
			gameItem.Destroy();
		}
	}

	public static string GetCleanCasingId(string usedCasingId)
	{
		GameItem gameItem = (string.IsNullOrEmpty(usedCasingId) ? null : DirectoryMaster.Create<GameItem>(usedCasingId));
		if (gameItem == null)
		{
			return null;
		}
		try
		{
			return IsComponent(gameItem, "used_casing") ? gameItem.GetTagReadonly("RELOAD_USED_CASING_CLEAN_ID_STRING").GetString() : null;
		}
		finally
		{
			gameItem.Destroy();
		}
	}

	public static (int part, int whole) GetUsesPortion(GameItem item)
	{
		if (item == null || !item.IsTag("RELOAD_COMPONENT_TAG"))
		{
			return (part: 1, whole: 1);
		}
		int num = Mathf.Max(1, item.GetTagReadonly("MAX_USE_COUNT_INT").GetInt());
		return (part: Mathf.Clamp(GetUsesLeft(item), 0, num), whole: num);
	}

	public static void CreateChipTooltip(RichTextBuilder builder, GameItem item)
	{
		if (IsPrinterChip(item) && item.IsTag("RELOAD_CHIP_INGOT_SCALED_TAG"))
		{
			int chipUnitsForPurity = GetChipUnitsForPurity(item, "INGOT_PURITY_VERY_LOW");
			int chipUnitsForPurity2 = GetChipUnitsForPurity(item, "INGOT_PURITY_PERFECT");
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_reload_chip_tooltip_ingot", "Prints {0} to {1}, depending on the purity of the Metal Ingot.", chipUnitsForPurity, chipUnitsForPurity2), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
		}
	}

	public static bool IsPress(GameItem item)
	{
		return item?.IsTag("AMMO_PRESS_TAG") ?? false;
	}

	public static int GetSpeedUpgrades(GameItem press)
	{
		return Mathf.Clamp(press.ReadTagInt("AMMO_PRESS_SPEED_UPGRADE_COUNT_INT"), 0, 10);
	}

	public static int GetPowerUpgrades(GameItem press)
	{
		return Mathf.Clamp(press.ReadTagInt("AMMO_PRESS_POWER_UPGRADE_COUNT_INT"), 0, 12);
	}

	public static int GetSpeed(GameItem press)
	{
		return 40 + GetSpeedUpgrades(press) * 10;
	}

	public static int GetPowerUse(GameItem press)
	{
		int b = 6 + GetSpeedUpgrades(press) * 2 - GetPowerUpgrades(press) * 2;
		return Mathf.Max(2, b);
	}

	public static void ApplyUpgrades(GameItem press)
	{
		int speed = GetSpeed(press);
		int powerUse = GetPowerUse(press);
		press.ModifyTag("CURRENT_PROCESSING_SPEED_TAG", delegate(TagState state)
		{
			state.Enable().SetInt(speed);
		});
		press.ModifyTag("machinery_drawn_power", delegate(TagState state)
		{
			state.Enable().SetInt(powerUse);
		});
	}

	public static bool CanUpgradeSpeed(GameItem press)
	{
		if (IsPress(press) && GeneralHelper.IsItemOwned(press))
		{
			return GetSpeedUpgrades(press) < 10;
		}
		return false;
	}

	public static bool CanUpgradeEfficiency(GameItem press)
	{
		if (IsPress(press) && GeneralHelper.IsItemOwned(press))
		{
			return GetPowerUpgrades(press) < 12;
		}
		return false;
	}

	public static void UpgradeSpeed(GameItem press, GameItem scrapMetal)
	{
		if (CanUpgradeSpeed(press))
		{
			int count = GetSpeedUpgrades(press) + 1;
			press.ModifyTag("AMMO_PRESS_SPEED_UPGRADE_COUNT_INT", delegate(TagState state)
			{
				state.Enable().SetInt(count);
			});
			FinishUpgrade(press, scrapMetal);
		}
	}

	public static void UpgradeEfficiency(GameItem press, GameItem electronicPart)
	{
		if (CanUpgradeEfficiency(press))
		{
			int count = GetPowerUpgrades(press) + 1;
			press.ModifyTag("AMMO_PRESS_POWER_UPGRADE_COUNT_INT", delegate(TagState state)
			{
				state.Enable().SetInt(count);
			});
			FinishUpgrade(press, electronicPart);
		}
	}

	private static void FinishUpgrade(GameItem press, GameItem material)
	{
		ApplyUpgrades(press);
		press.unitValue += material.unitValue;
		StartingPerkContent.ConsumeUpgradeMaterial(material);
		EmporiumAudioPlayer.Instance.ratchet.Play();
		press.Validate();
	}

	public static bool IsWorking(GameItem press)
	{
		return "STATE_WORKING".Equals(MachineProgressHelper.GetMachineState(press));
	}

	public static float GetProgressRatio(GameItem press)
	{
		if (!IsWorking(press))
		{
			return 0f;
		}
		var (num, num2) = MachineProgressHelper.GetProgress(press);
		if (num2 > 0)
		{
			return Mathf.Clamp01((float)num / (float)num2);
		}
		return 1f;
	}

	public static bool TryFindRound(GameInventory projectileGrid, GameInventory powderGrid, GameInventory casingGrid, GameInventory primerGrid, out Round round)
	{
		round = default(Round);
		GameItem gameItem = FindComponent(primerGrid, "primer");
		List<GameItem> list = new List<GameItem>();
		foreach (GameItem item in InGridOrder(powderGrid))
		{
			if (IsUsable(item, "powder"))
			{
				for (int num = GetUsesLeft(item); num > 0; num--)
				{
					list.Add(item);
				}
			}
		}
		if (list.Count == 0)
		{
			return false;
		}
		foreach (GameItem item2 in InGridOrder(projectileGrid))
		{
			if (!IsUsable(item2, "projectile"))
			{
				continue;
			}
			bool flag = !item2.IsTag("RELOAD_PROJECTILE_NO_PRIMER_TAG");
			if (flag && gameItem == null)
			{
				continue;
			}
			int powderUses = GetPowderUses(item2);
			if (list.Count < powderUses)
			{
				continue;
			}
			string text = item2.ReadTagString("RELOAD_PROJECTILE_AMMO_ID_STRING");
			if (text.Length != 0 && DirectoryMaster.Has<GameItem>(text))
			{
				GameItem gameItem2 = FindComponent(casingGrid, "casing", GetCaliber(item2));
				if (gameItem2 != null)
				{
					round = new Round
					{
						projectile = item2,
						casing = gameItem2,
						powder = list[0],
						primer = (flag ? gameItem : null),
						powderUses = list.GetRange(0, powderUses)
					};
					return true;
				}
			}
		}
		return false;
	}

	public static int GetPowderUses(GameItem projectile)
	{
		return Mathf.Max(1, projectile.ReadTagInt("RELOAD_PROJECTILE_POWDER_USES_INT"));
	}

	private static bool IsUsable(GameItem item, string kind)
	{
		if (IsComponent(item, kind) && GeneralHelper.IsItemOwned(item))
		{
			return GetUsesLeft(item) > 0;
		}
		return false;
	}

	private static GameItem FindComponent(GameInventory grid, string kind, int caliber = -1)
	{
		foreach (GameItem item in InGridOrder(grid))
		{
			if (IsUsable(item, kind) && (caliber < 0 || GetCaliber(item) == caliber))
			{
				return item;
			}
		}
		return null;
	}

	private static List<GameItem> InGridOrder(GameInventory grid)
	{
		List<GameItem> list = new List<GameItem>(grid.childItems);
		list.Sort(delegate(GameItem a, GameItem b)
		{
			GridShape modifiedShape = a.modifiedShape;
			GridShape modifiedShape2 = b.modifiedShape;
			if (modifiedShape == null || modifiedShape2 == null)
			{
				return 0;
			}
			int num = modifiedShape.minY.CompareTo(modifiedShape2.minY);
			return (num == 0) ? modifiedShape.minX.CompareTo(modifiedShape2.minX) : num;
		});
		return list;
	}

	public static bool MayEnterGrid(GameItem item, string kind)
	{
		if (GeneralHelper.IsItemOwned(item))
		{
			return IsComponent(item, kind);
		}
		return false;
	}

	public static void RunNight(GameItem press, GameSlotInventory batterySlot, GameInventory projectileGrid, GameInventory powderGrid, GameInventory casingGrid, GameInventory primerGrid, GameInventory outputGrid)
	{
		if (GeneralHelper.IsItemOwned(press))
		{
			RunPressing(press, batterySlot, projectileGrid, powderGrid, casingGrid, primerGrid, outputGrid);
			press.Validate();
		}
	}

	public static void RunNightWithCleaning(GameItem press, GameSlotInventory batterySlot, GameInventory projectileGrid, GameInventory powderGrid, GameInventory casingGrid, GameInventory primerGrid, GameInventory outputGrid, GameInventory cleanInputGrid, GameInventory cleanOutputGrid)
	{
		if (GeneralHelper.IsItemOwned(press))
		{
			bool powered = RunPressing(press, batterySlot, projectileGrid, powderGrid, casingGrid, primerGrid, outputGrid);
			RunCleaning(press, batterySlot, cleanInputGrid, cleanOutputGrid, powered);
			press.Validate();
		}
	}

	private static bool RunPressing(GameItem press, GameSlotInventory batterySlot, GameInventory projectileGrid, GameInventory powderGrid, GameInventory casingGrid, GameInventory primerGrid, GameInventory outputGrid)
	{
		int num = GetSpeed(press);
		bool flag = false;
		for (int i = 0; i < 1000; i++)
		{
			if (num <= 0)
			{
				break;
			}
			if (!IsWorking(press))
			{
				if (!TryFindRound(projectileGrid, powderGrid, casingGrid, primerGrid, out var round) || (!flag && !MachineHelper.TryDrawCyclePower(press, batterySlot)))
				{
					break;
				}
				flag = true;
				StartRound(press, round);
			}
			(int, int) progress2 = MachineProgressHelper.GetProgress(press);
			int num2 = progress2.Item1;
			int item = progress2.Item2;
			int num3 = Mathf.Min(num, item - num2);
			if (num3 > 0)
			{
				if (!flag && !MachineHelper.TryDrawCyclePower(press, batterySlot))
				{
					break;
				}
				flag = true;
				num2 += num3;
				num -= num3;
				int progress = num2;
				press.ModifyTag("MACHINE_PROGRESS_CURRENT_TAG", delegate(TagState state)
				{
					state.Enable().SetInt(progress);
				});
			}
			if (num2 < item)
			{
				break;
			}
			PlaceOutput(press, outputGrid);
			MachineProgressHelper.FinishProgressTypeMachine(press);
			press.ModifyTag("AMMO_PRESS_CURRENT_OUTPUT_ID_STRING", delegate(TagState state)
			{
				state.Enable().SetString("");
			});
		}
		return flag;
	}

	private static void StartRound(GameItem press, Round round)
	{
		string ammoId = round.projectile.GetTagReadonly("RELOAD_PROJECTILE_AMMO_ID_STRING").GetString();
		int targetAmount = Mathf.Max(1, round.projectile.GetTagReadonly("RELOAD_PROJECTILE_WORK_INT").GetInt());
		ConsumeUse(round.projectile);
		ConsumeUse(round.casing);
		if (round.powderUses != null)
		{
			foreach (GameItem powderUse in round.powderUses)
			{
				ConsumeUse(powderUse);
			}
		}
		else
		{
			ConsumeUse(round.powder);
		}
		if (round.primer != null)
		{
			ConsumeUse(round.primer);
		}
		press.ModifyTag("AMMO_PRESS_CURRENT_OUTPUT_ID_STRING", delegate(TagState state)
		{
			state.Enable().SetString(ammoId);
		});
		MachineProgressHelper.StartProgressTypeMachine(press, targetAmount);
	}

	private static void PlaceOutput(GameItem press, GameInventory outputGrid)
	{
		string @string = press.GetTagReadonly("AMMO_PRESS_CURRENT_OUTPUT_ID_STRING").GetString();
		if (!string.IsNullOrEmpty(@string) && DirectoryMaster.Has<GameItem>(@string))
		{
			PlaceOrSpill(outputGrid, DirectoryMaster.Item(@string), "ammo press output");
		}
	}

	private static void PlaceOrSpill(GameInventory grid, GameItem made, string reason)
	{
		isProducing = true;
		try
		{
			if (GraphUtils.CanAccept(grid, made) && GraphUtils.TryAcceptAll(grid, made) <= 0)
			{
				if (made.parentInventory == null)
				{
					GraphUtils.DestroyIfUnplaced(made, reason);
				}
				return;
			}
		}
		finally
		{
			isProducing = false;
		}
		GraphUtils.EmporiumTryAdd(grid, made);
	}

	public static bool IsCleaning(GameItem press)
	{
		return press.ReadTagString("AMMO_PRESS_CLEAN_OUTPUT_ID_STRING").Length > 0;
	}

	public static float GetCleaningRatio(GameItem press)
	{
		if (!IsCleaning(press))
		{
			return 0f;
		}
		int num = press.ReadTagInt("AMMO_PRESS_CLEAN_TARGET_INT");
		int num2 = press.ReadTagInt("AMMO_PRESS_CLEAN_PROGRESS_INT");
		if (num > 0)
		{
			return Mathf.Clamp01((float)num2 / (float)num);
		}
		return 1f;
	}

	public static int GetCleaningWork(GameItem usedCasing)
	{
		int num = Mathf.Max(1, usedCasing.GetTagReadonly("RELOAD_USED_CASING_WORK_INT").GetInt());
		return Mathf.Max(1, GetUsesLeft(usedCasing)) * num;
	}

	public static int GetCleanedUses(int usedUses, int speedUpgrades)
	{
		if (usedUses <= 0)
		{
			return 0;
		}
		int num = Mathf.Clamp(speedUpgrades, 0, 10) / 2;
		return usedUses + usedUses * num / 10;
	}

	public static int GetMaxCleanedUses(int usedUses)
	{
		return GetCleanedUses(usedUses, 10);
	}

	private static GameItem FindUsedCasing(GameInventory cleanInputGrid)
	{
		foreach (GameItem item in InGridOrder(cleanInputGrid))
		{
			if (IsUsable(item, "used_casing") && !string.IsNullOrEmpty(item.GetTagReadonly("RELOAD_USED_CASING_CLEAN_ID_STRING").GetString()))
			{
				return item;
			}
		}
		return null;
	}

	private static bool RunCleaning(GameItem press, GameSlotInventory batterySlot, GameInventory cleanInputGrid, GameInventory cleanOutputGrid, bool powered)
	{
		if (cleanInputGrid == null || cleanOutputGrid == null)
		{
			return powered;
		}
		int num = GetSpeed(press);
		for (int i = 0; i < 1000; i++)
		{
			if (num <= 0)
			{
				break;
			}
			if (!IsCleaning(press))
			{
				GameItem gameItem = FindUsedCasing(cleanInputGrid);
				if (gameItem == null || (!powered && !MachineHelper.TryDrawCyclePower(press, batterySlot)))
				{
					break;
				}
				powered = true;
				StartCleaning(press, gameItem);
			}
			int @int = press.GetTagReadonly("AMMO_PRESS_CLEAN_TARGET_INT").GetInt();
			int num2 = press.GetTagReadonly("AMMO_PRESS_CLEAN_PROGRESS_INT").GetInt();
			int num3 = Mathf.Min(num, @int - num2);
			if (num3 > 0)
			{
				if (!powered && !MachineHelper.TryDrawCyclePower(press, batterySlot))
				{
					break;
				}
				powered = true;
				num2 += num3;
				num -= num3;
				int progress = num2;
				press.ModifyTag("AMMO_PRESS_CLEAN_PROGRESS_INT", delegate(TagState state)
				{
					state.Enable().SetInt(progress);
				});
			}
			if (num2 < @int)
			{
				break;
			}
			PlaceCleaned(press, cleanOutputGrid);
			press.ModifyTag("AMMO_PRESS_CLEAN_OUTPUT_ID_STRING", delegate(TagState state)
			{
				state.Enable().SetString("");
			});
			press.ModifyTag("AMMO_PRESS_CLEAN_USES_INT", delegate(TagState state)
			{
				state.Enable().SetInt(0);
			});
			press.ModifyTag("AMMO_PRESS_CLEAN_PROGRESS_INT", delegate(TagState state)
			{
				state.Enable().SetInt(0);
			});
			press.ModifyTag("AMMO_PRESS_CLEAN_TARGET_INT", delegate(TagState state)
			{
				state.Enable().SetInt(0);
			});
		}
		return powered;
	}

	private static void StartCleaning(GameItem press, GameItem used)
	{
		string cleanId = used.GetTagReadonly("RELOAD_USED_CASING_CLEAN_ID_STRING").GetString();
		int uses = Mathf.Max(1, GetUsesLeft(used));
		int work = GetCleaningWork(used);
		used.Destroy();
		press.ModifyTag("AMMO_PRESS_CLEAN_OUTPUT_ID_STRING", delegate(TagState state)
		{
			state.Enable().SetString(cleanId);
		});
		press.ModifyTag("AMMO_PRESS_CLEAN_USES_INT", delegate(TagState state)
		{
			state.Enable().SetInt(uses);
		});
		press.ModifyTag("AMMO_PRESS_CLEAN_PROGRESS_INT", delegate(TagState state)
		{
			state.Enable().SetInt(0);
		});
		press.ModifyTag("AMMO_PRESS_CLEAN_TARGET_INT", delegate(TagState state)
		{
			state.Enable().SetInt(work);
		});
	}

	private static void PlaceCleaned(GameItem press, GameInventory cleanOutputGrid)
	{
		string @string = press.GetTagReadonly("AMMO_PRESS_CLEAN_OUTPUT_ID_STRING").GetString();
		int cleanedUses = GetCleanedUses(press.GetTagReadonly("AMMO_PRESS_CLEAN_USES_INT").GetInt(), GetSpeedUpgrades(press));
		if (!string.IsNullOrEmpty(@string) && cleanedUses > 0)
		{
			AddUsesToGrid(cleanOutputGrid, @string, cleanedUses, "ammo press cleaning output");
		}
	}

	public static void AddUsesToGrid(GameInventory grid, string componentId, int uses, string reason)
	{
		if (grid == null || string.IsNullOrEmpty(componentId) || uses <= 0)
		{
			return;
		}
		foreach (GameItem item in InGridOrder(grid))
		{
			if (uses <= 0)
			{
				break;
			}
			if (item.IsID(componentId) && GeneralHelper.IsItemOwned(item))
			{
				int usesLeft = GetUsesLeft(item);
				int num = item.GetTagReadonly("MAX_USE_COUNT_INT").GetInt() - usesLeft;
				if (num > 0)
				{
					int num2 = Mathf.Min(num, uses);
					UseCountHelper.SetCurrentUseCount(item, usesLeft + num2);
					RefreshComponentValue(item);
					item.Validate();
					uses -= num2;
				}
			}
		}
		if (!DirectoryMaster.Has<GameItem>(componentId))
		{
			return;
		}
		for (int i = 0; i < 100; i++)
		{
			if (uses <= 0)
			{
				break;
			}
			GameItem gameItem = DirectoryMaster.Item(componentId);
			int num3 = Mathf.Min(Mathf.Max(1, gameItem.GetTagReadonly("MAX_USE_COUNT_INT").GetInt()), uses);
			UseCountHelper.SetCurrentUseCount(gameItem, num3);
			RefreshComponentValue(gameItem);
			uses -= num3;
			PlaceOrSpill(grid, gameItem, reason);
		}
	}

	public static void CreateTooltip(RichTextBuilder builder, GameItem item)
	{
		if (!IsPress(item))
		{
			return;
		}
		if (IsWorking(item))
		{
			string @string = item.GetTagReadonly("AMMO_PRESS_CURRENT_OUTPUT_ID_STRING").GetString();
			if (!string.IsNullOrEmpty(@string))
			{
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_ammo_press_tooltip_pressing", "Pressing: {0}", GeneralHelper.GetDisplayNameFromID(@string)), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
			}
		}
		if (IsCleaning(item))
		{
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_ammo_press_tooltip_cleaning", "Cleaning: {0} ({1}%)", GeneralHelper.GetDisplayNameFromID(item.GetTagReadonly("AMMO_PRESS_CLEAN_OUTPUT_ID_STRING").GetString()), Mathf.FloorToInt(GetCleaningRatio(item) * 100f)), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
		}
		builder.AddLine(" ");
		builder.AddLine(LocHelper.GetLocalizedMechanic("mech_fridge_tooltip_upgrade_header"), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
		builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_ammo_press_tooltip_upgrade_speed", "Progress Speed ({0}): {1}/{2}", LocHelper.GetLocalizedItem("item_scrap_metal_name"), GetSpeedUpgrades(item), 10), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
		builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_ammo_press_tooltip_clean_yield", "Cleaning Yield: {0} casings per {1} used casings", GetCleanedUses(10, GetSpeedUpgrades(item)), 10), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
		builder.AddLine(LocHelper.GetLocalizedMechanic("mech_fridge_tooltip_upgrade_efficiency", LocHelper.GetLocalizedItem("item_common_electronic_name"), GetPowerUpgrades(item), 12), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
	}

	public static void CreateComponentTooltip(RichTextBuilder builder, GameItem item)
	{
		if (IsComponent(item, "used_casing"))
		{
			string @string = item.GetTagReadonly("RELOAD_USED_CASING_CLEAN_ID_STRING").GetString();
			if (!string.IsNullOrEmpty(@string))
			{
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_reload_used_casing_tooltip_cleans", "Cleans into: {0}", GeneralHelper.GetDisplayNameFromID(@string)), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
				builder.AddLine(LocHelper.GetLocalizedMechanic("mech_machine_required_work") + " " + GetCleaningWork(item), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
			}
		}
		else
		{
			if (!IsComponent(item, "projectile"))
			{
				return;
			}
			string string2 = item.GetTagReadonly("RELOAD_PROJECTILE_AMMO_ID_STRING").GetString();
			if (!string.IsNullOrEmpty(string2))
			{
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_reload_projectile_tooltip_makes", "Makes: {0}", GeneralHelper.GetDisplayNameFromID(string2)), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
				builder.AddLine(LocHelper.GetLocalizedMechanic("mech_machine_required_work") + " " + item.GetTagReadonly("RELOAD_PROJECTILE_WORK_INT").GetInt(), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
				int powderUses = GetPowderUses(item);
				if (powderUses > 1 && !IsSingleComponent(item))
				{
					builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_reload_projectile_tooltip_powder", "Gunpowder required: {0} uses", powderUses), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
				}
			}
		}
	}
}
