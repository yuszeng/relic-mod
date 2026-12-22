using System.Collections.Generic;
using UnityEngine;

public static class RepackagerHelper
{
	public const string IDENTIFIER = "repackager";

	public const string REPACKAGER_TAG = "REPACKAGER_TAG";

	public const string HEAT_UPGRADE_COUNT_INT = "REPACKAGER_HEAT_UPGRADE_COUNT_INT";

	public const string POWER_UPGRADE_COUNT_INT = "REPACKAGER_POWER_UPGRADE_COUNT_INT";

	public const int VALUE = 300;

	public const int POWER_USE = 4;

	public const int HEAT_PER_SIDE = 8;

	public const int MAX_SIDES_COUNTED = 4;

	public const int MAX_UPGRADES = 4;

	public const int HEAT_UPGRADE_PER_SIDE = 2;

	public const int HEAT_UPGRADE_POWER_INCREASE = 2;

	public const int POWER_UPGRADE_REDUCTION = 2;

	public const int MIN_POWER_USE = 1;

	public static bool IsRepackager(GameItem item)
	{
		return item?.IsTag("REPACKAGER_TAG") ?? false;
	}

	public static int GetHeatUpgrades(GameItem tool)
	{
		return Mathf.Clamp(tool.GetTagReadonly("REPACKAGER_HEAT_UPGRADE_COUNT_INT").GetInt(), 0, 4);
	}

	public static int GetPowerUpgrades(GameItem tool)
	{
		return Mathf.Clamp(tool.GetTagReadonly("REPACKAGER_POWER_UPGRADE_COUNT_INT").GetInt(), 0, 4);
	}

	public static int GetHeatPerSide(GameItem tool)
	{
		return 8 + GetHeatUpgrades(tool) * 2;
	}

	public static int GetPowerUse(GameItem tool)
	{
		int b = 4 + GetHeatUpgrades(tool) * 2 - GetPowerUpgrades(tool) * 2;
		return Mathf.Max(1, b);
	}

	private static void UpdatePowerUsage(GameItem tool)
	{
		int powerUse = GetPowerUse(tool);
		tool.ModifyTag("machinery_drawn_power", delegate(TagState state)
		{
			state.Enable().SetInt(powerUse);
		});
	}

	public static bool CanUpgradeHeat(GameItem tool)
	{
		if (IsRepackager(tool) && GeneralHelper.IsItemOwned(tool))
		{
			return GetHeatUpgrades(tool) < 4;
		}
		return false;
	}

	public static bool CanUpgradeEfficiency(GameItem tool)
	{
		if (IsRepackager(tool) && GeneralHelper.IsItemOwned(tool))
		{
			return GetPowerUpgrades(tool) < 4;
		}
		return false;
	}

	public static void UpgradeHeat(GameItem tool, GameItem scrapMetal)
	{
		if (CanUpgradeHeat(tool))
		{
			int count = GetHeatUpgrades(tool) + 1;
			tool.ModifyTag("REPACKAGER_HEAT_UPGRADE_COUNT_INT", delegate(TagState state)
			{
				state.Enable().SetInt(count);
			});
			FinishUpgrade(tool, scrapMetal);
		}
	}

	public static void UpgradeEfficiency(GameItem tool, GameItem electronicPart)
	{
		if (CanUpgradeEfficiency(tool))
		{
			int count = GetPowerUpgrades(tool) + 1;
			tool.ModifyTag("REPACKAGER_POWER_UPGRADE_COUNT_INT", delegate(TagState state)
			{
				state.Enable().SetInt(count);
			});
			FinishUpgrade(tool, electronicPart);
		}
	}

	private static void FinishUpgrade(GameItem tool, GameItem material)
	{
		UpdatePowerUsage(tool);
		tool.unitValue += material.unitValue;
		StartingPerkContent.ConsumeUpgradeMaterial(material);
		EmporiumAudioPlayer.Instance.ratchet.Play();
		tool.Validate();
	}

	public static int CountTouchingSides(GameItem first, GameItem second)
	{
		if (first == null || second == null || first == second)
		{
			return 0;
		}
		GridShape modifiedShape = first.modifiedShape;
		GridShape modifiedShape2 = second.modifiedShape;
		if (modifiedShape == null || modifiedShape2 == null)
		{
			return 0;
		}
		int num = 0;
		for (int i = modifiedShape.minY; i <= modifiedShape.maxY; i++)
		{
			for (int j = modifiedShape.minX; j <= modifiedShape.maxX; j++)
			{
				if (modifiedShape.Get(j, i) == 1)
				{
					if (modifiedShape2.Get(j + 1, i) == 1)
					{
						num++;
					}
					if (modifiedShape2.Get(j - 1, i) == 1)
					{
						num++;
					}
					if (modifiedShape2.Get(j, i + 1) == 1)
					{
						num++;
					}
					if (modifiedShape2.Get(j, i - 1) == 1)
					{
						num++;
					}
				}
			}
		}
		return num;
	}

	public static int GetHeatReduction(GameItem tool, int touchingSides)
	{
		return Mathf.Clamp(touchingSides, 0, 4) * GetHeatPerSide(tool);
	}

	public static List<(GameItem item, int touchingSides)> GetTargets(GameItem tool)
	{
		List<(GameItem, int)> list = new List<(GameItem, int)>();
		if (tool == null || tool.parentInventory == null)
		{
			return list;
		}
		foreach (GameItem item in tool.FindAdjacentType<GameItem>())
		{
			if (item != tool && StolenHelper.IsStolenItem(item) && GeneralHelper.IsItemOwned(item))
			{
				int num = CountTouchingSides(tool, item);
				if (num > 0)
				{
					list.Add((item, num));
				}
			}
		}
		return list;
	}

	public static void RunNight(GameItem tool, GameSlotInventory batterySlot)
	{
		if (!GeneralHelper.IsItemOwned(tool))
		{
			return;
		}
		List<(GameItem, int)> targets = GetTargets(tool);
		if (targets.Count == 0 || batterySlot.childItem == null || !PowerHelper.DrawPowerSource(batterySlot.childItem, GetPowerUse(tool)))
		{
			return;
		}
		foreach (var (gameItem, touchingSides) in targets)
		{
			StolenHelper.ReduceHeat(gameItem, GetHeatReduction(tool, touchingSides));
			gameItem.Validate();
		}
	}

	public static GameItem Create()
	{
		GameSlotInventory batterySlot = new GameSlotInventory();
		PixelWindow contentWindow = MachineHelper.CreateMachineryWindow(true, MachineHelper.PowerPanel(batterySlot));
		GameItem gameItem = ItemDirectory.CreateEmptyItem().SetContentWindow(contentWindow).SetSpriteAndShape("Items/items_tool2", "repackager");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_repackager_name", "Repackager");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_repackager_desc", "Reduces the Heat of adjacent stolen items overnight.");
		gameItem.flavorText = LocHelper.GetLocalizedOrDefault("Item", "item_repackager_flavor", "An industrial packaging tool, often used to relabel and repackage stolen items.");
		gameItem.SetGameItemType("TOOL");
		gameItem.unitValue = 300L;
		gameItem.EnableTag("REPACKAGER_TAG");
		gameItem.ModifyTag("REPACKAGER_HEAT_UPGRADE_COUNT_INT", delegate(TagState state)
		{
			state.Enable().SetInt(0);
		});
		gameItem.ModifyTag("REPACKAGER_POWER_UPGRADE_COUNT_INT", delegate(TagState state)
		{
			state.Enable().SetInt(0);
		});
		gameItem.ModifyTag("machinery_drawn_power", delegate(TagState state)
		{
			state.Enable().SetInt(4);
		});
		gameItem.ModifyTag("MACHINERY_DRAWN_POWER_BASE", delegate(TagState state)
		{
			state.Enable().SetInt(4);
		});
		MachineHelper.SetupBatterySlot(batterySlot, gameItem);
		gameItem.onCycleEndSlotItemFunc = delegate(GameItem self, GameInventory _, SlotMarker _)
		{
			RunNight(self, batterySlot);
		};
		AudioHelper.InitPlasticMachinery(gameItem);
		ContainerHelper.AddContainerTooltipTag(gameItem);
		return gameItem;
	}

	public static void CreateTooltip(RichTextBuilder builder, GameItem item)
	{
		if (IsRepackager(item))
		{
			int heatUpgrades = GetHeatUpgrades(item);
			int heatPerSide = GetHeatPerSide(item);
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_repackager_tooltip_rate", "Heat Reduction: {0}% per side in contact, up to {1}% per item each night", heatPerSide, heatPerSide * 4), ignoreEmpty: true, (heatUpgrades > 0) ? RenderHandler.ColorPalette.LightGreen : RenderHandler.ColorPalette.LightCyan);
			builder.AddLine(" ");
			builder.AddLine(LocHelper.GetLocalizedMechanic("mech_fridge_tooltip_upgrade_header"), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_repackager_tooltip_upgrade_heat", "Heat Reduction ({0}): {1}/{2}", LocHelper.GetLocalizedItem("item_scrap_metal_name"), heatUpgrades, 4), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
			builder.AddLine(LocHelper.GetLocalizedMechanic("mech_fridge_tooltip_upgrade_efficiency", LocHelper.GetLocalizedItem("item_common_electronic_name"), GetPowerUpgrades(item), 4), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
		}
	}
}
