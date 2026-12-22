using System;
using System.Linq;
using UnityEngine;

public static class DeconstructorHelper
{
	public const string IDENTIFIER = "deconstructor";

	public const string DECONSTRUCTOR_TAG = "DECONSTRUCTOR_TAG";

	public const int VALUE = 1200;

	public const int BASE_POWER = 12;

	public const int BASE_PARTS_PER_NIGHT = 16;

	public const int MIN_PARTS_PER_NIGHT = 1;

	public const int INPUT_WIDTH = 6;

	public const int INPUT_HEIGHT = 4;

	public const int OUTPUT_WIDTH = 13;

	public const int OUTPUT_HEIGHT = 8;

	public const int QUALITY_PER_YIELD_POINT = 2;

	private static bool isProducing;

	public static bool IsDeconstructor(GameItem item)
	{
		return item?.IsTag("DECONSTRUCTOR_TAG") ?? false;
	}

	public static int GetPartsPerNight(GameItem machine)
	{
		int currentPerformanceBonus = MachineryHelper.GetCurrentPerformanceBonus(machine);
		int val = (int)Math.Round((double)(16 * (100 + currentPerformanceBonus)) / 100.0, MidpointRounding.AwayFromZero);
		return Math.Max(1, val);
	}

	public static int GetYieldPercent(GameItem machine)
	{
		return Math.Max(0, 100 + MachineryHelper.GetCurrentQualityBonus(machine) / 2);
	}

	public static int RollUnits(float chancePercent, int yieldPercent)
	{
		float num = chancePercent / 100f * (float)yieldPercent / 100f;
		int num2 = Mathf.FloorToInt(num);
		float num3 = num - (float)num2;
		if (num3 > 0.0001f && RNG.Roll(num3 * 100f))
		{
			num2++;
		}
		return num2;
	}

	public static bool MayEnterOutput(GameItem item, GameInventory inventory)
	{
		if (isProducing)
		{
			return true;
		}
		if (!GeneralHelper.IsItemOwned(item))
		{
			return false;
		}
		if (item.IsGameItemType("MACHINE"))
		{
			return false;
		}
		if (item.IsTag("BACKPACK_TAG"))
		{
			return false;
		}
		if (item.IsGameItemType("SUPPLY_CRATE") || item.IsTag("SUPPLY_CRATE"))
		{
			return false;
		}
		return true;
	}

	public static bool MayEnterInput(GameItem item, GameInventory inventory)
	{
		if (GeneralHelper.IsItemOwned(item))
		{
			return item.IsTag("RUINED_MACHINE_V2_TAG");
		}
		return false;
	}

	public static void RunNight(GameItem machine, GameSlotInventory batterySlot, GameInventory moduleGrid, GameInventory inputGrid, GameGridInventory outputGrid)
	{
		int partsPerNight = GetPartsPerNight(machine);
		int yieldPercent = GetYieldPercent(machine);
		int num = 0;
		bool flag = false;
		bool flag2 = false;
		foreach (GameItem item3 in inputGrid.childItems.ToList())
		{
			if (!MayEnterInput(item3, inputGrid))
			{
				continue;
			}
			while (!flag2)
			{
				bool flag3 = !RuinedMachineHelper.HasPartsLeft(item3);
				if (!flag3 && num >= partsPerNight)
				{
					flag2 = true;
					break;
				}
				if (!flag)
				{
					if (!MachineHelper.TryDrawCyclePower(machine, batterySlot))
					{
						flag2 = true;
						break;
					}
					flag = true;
				}
				if (flag3)
				{
					foreach (var item4 in RuinedMachineHelper.GetDismantleYield(item3))
					{
						string item = item4.id;
						int item2 = item4.count;
						for (int i = 0; i < item2; i++)
						{
							PlaceMaterial(outputGrid, item);
						}
					}
					item3.Destroy();
					break;
				}
				RuinedMachineHelper.AutoStripStep autoStripStep = RuinedMachineHelper.StripNextPart(item3);
				if (autoStripStep == null)
				{
					continue;
				}
				if (autoStripStep.loot != null)
				{
					if (!CarryOut(autoStripStep.loot, outputGrid))
					{
						flag2 = true;
						break;
					}
				}
				else if (autoStripStep.yieldId != null)
				{
					int num2 = RollUnits(autoStripStep.yieldChance, yieldPercent);
					for (int j = 0; j < num2; j++)
					{
						PlaceMaterial(outputGrid, autoStripStep.yieldId);
					}
				}
				num++;
			}
			if (!flag2)
			{
				continue;
			}
			break;
		}
		if (flag)
		{
			MachineHelper.OnMachineActioned(machine, moduleGrid);
		}
	}

	private static void PlaceMaterial(GameGridInventory outputGrid, string materialId)
	{
		GameItem gameItem = DirectoryMaster.Item(materialId);
		MaterialCompactorHelper.Kind kind = MaterialCompactorHelper.KindOfMaterial(materialId);
		if (kind != null && TryPack(outputGrid, kind, gameItem.unitValue))
		{
			gameItem.Destroy();
		}
		else if (!TryPlaceInOutput(outputGrid, gameItem))
		{
			if (kind != null && TryPackSpill(outputGrid, kind, gameItem))
			{
				gameItem.Destroy();
			}
			else
			{
				GraphUtils.EmporiumTryAdd(outputGrid, gameItem);
			}
		}
	}

	private static bool TryPackSpill(GameGridInventory outputGrid, MaterialCompactorHelper.Kind kind, GameItem unit)
	{
		long unitValue = unit.unitValue;
		if (HopperHelper.TryRouteOverflowInto(outputGrid, unit, (GameInventory target) => target is GameGridInventory grid2 && MaterialCompactorHelper.TryPackUnitInto(grid2, kind, unitValue)))
		{
			return true;
		}
		GraphNodeStorage[] storeSpillChain = GraphUtils.GetStoreSpillChain();
		for (int i = 0; i < storeSpillChain.Length; i++)
		{
			if (storeSpillChain[i] is GameGridInventory grid && MaterialCompactorHelper.TryPackUnitInto(grid, kind, unitValue))
			{
				return true;
			}
		}
		return false;
	}

	private static bool TryPack(GameGridInventory outputGrid, MaterialCompactorHelper.Kind kind, long unitValue)
	{
		isProducing = true;
		try
		{
			return MaterialCompactorHelper.TryPackUnitInto(outputGrid, kind, unitValue);
		}
		finally
		{
			isProducing = false;
		}
	}

	private static bool TryPlaceInOutput(GameGridInventory outputGrid, GameItem item)
	{
		isProducing = true;
		try
		{
			if (GraphUtils.CanAccept(outputGrid, item))
			{
				GraphUtils.TryAcceptAll(outputGrid, item);
			}
		}
		finally
		{
			isProducing = false;
		}
		return item.parentInventory == outputGrid;
	}

	private static bool CarryOut(GameItem loot, GameGridInventory outputGrid)
	{
		GameInventory parentInventory = loot.parentInventory;
		bool gone = false;
		RuinedMachineHelper.RunWithoutTamper(delegate
		{
			if (loot.IsTag("MODULE_STUCK_TAG"))
			{
				ModuleHelper.SetModuleUnstuck(loot);
			}
			MaterialCompactorHelper.Kind kind = MaterialCompactorHelper.KindOfMaterial(loot.identifier);
			if (kind != null && MaterialCompactorHelper.IsPackable(kind, loot) && TryPack(outputGrid, kind, loot.unitValue))
			{
				loot.Destroy();
				gone = true;
			}
			else if (!TryPlaceInOutput(outputGrid, loot))
			{
				if (kind != null && MaterialCompactorHelper.IsPackable(kind, loot) && TryPackSpill(outputGrid, kind, loot))
				{
					loot.Destroy();
					gone = true;
				}
				else
				{
					GraphUtils.EmporiumTryAdd(outputGrid, loot);
				}
			}
		});
		if (!gone)
		{
			return loot.parentInventory != parentInventory;
		}
		return true;
	}

	public static void CreateTooltip(RichTextBuilder builder, GameItem item)
	{
		if (IsDeconstructor(item) && !item.IsTag("BROKEN_MACHINE_TAG"))
		{
			int partsPerNight = GetPartsPerNight(item);
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_deconstructor_tooltip_capacity", "Deconstruction Capacity: {0} Parts per night", partsPerNight), ignoreEmpty: true, BonusColor(partsPerNight, 16));
			int yieldPercent = GetYieldPercent(item);
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_deconstructor_tooltip_yield", "Material Yield: {0}%", yieldPercent), ignoreEmpty: true, BonusColor(yieldPercent, 100));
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
