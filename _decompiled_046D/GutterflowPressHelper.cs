using System.Collections.Generic;
using UnityEngine;

public static class GutterflowPressHelper
{
	public const string IDENTIFIER = "gutterflow_press";

	public const string PRESS_TAG = "GUTTERFLOW_PRESS_TAG";

	public const string INSTALLED_TAG = "GUTTERFLOW_PRESS_INSTALLED_TAG";

	public const string PENDING_UL_INT = "GUTTERFLOW_PRESS_PENDING_UL_INT";

	public const string LAST_NIGHT_KCAL_INT = "GUTTERFLOW_PRESS_LAST_NIGHT_KCAL_INT";

	public const string PURIFIER_ID = "water_purifier";

	public const string PANEL_ROLE = "pellet";

	private const string NOTE_ROLE = "note";

	public const int VALUE = 300;

	public const int GRID_WIDTH = 6;

	public const int GRID_HEIGHT = 4;

	public const int KCAL_PER_ML = 20;

	public const int KCAL_STEP = 100;

	private const int UL_PER_STEP = 5000;

	public static bool IsPress(GameItem item)
	{
		return item?.IsTag("GUTTERFLOW_PRESS_TAG") ?? false;
	}

	public static bool IsInstalled(GameItem machine)
	{
		return machine?.IsTag("GUTTERFLOW_PRESS_INSTALLED_TAG") ?? false;
	}

	public static GameItem Create()
	{
		GameItem gameItem = ItemDirectory.CreateEmptyItem().SetSpriteAndShape("Items/items_tool", "gutterflow_press");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_gutterflow_press_name", "Gutterflow Press");
		gameItem.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_gutterflow_press_desc", "Use it on a Water Purifier to install it. The purifier then presses the Organic Waste it removes from water into Gutterflow Pellets.");
		gameItem.unitValue = 300L;
		gameItem.EnableTag("GUTTERFLOW_PRESS_TAG");
		gameItem.SetGameItemType("TOOL");
		AudioHelper.InitSolidMetal(gameItem);
		gameItem.maySelectSlotItemFunc = (GameItem s, GameInventory _, SlotMarker _) => GeneralHelper.IsItemOwned(s);
		gameItem.canSelectSlotItemFunc = (GameItem s, GameInventory _, SlotMarker _) => GeneralHelper.IsItemOwned(s);
		gameItem.mayThisTargetItemFunc = (GameItem s, GameItem t) => GeneralHelper.IsItemOwned(s, t) && CanInstall(t);
		gameItem.canThisTargetItemFunc = (GameItem s, GameItem t) => GeneralHelper.IsItemOwned(s, t) && CanInstall(t);
		gameItem.onThisTargetItemFunc = delegate(GameItem s, GameItem t)
		{
			Install(t, s);
		};
		return gameItem;
	}

	private static MachineryPanelRow GetRow(GameItem machine)
	{
		return machine?.contentWindow?.childElement as MachineryPanelRow;
	}

	public static GameGridInventory GetTray(GameItem machine)
	{
		return (GetRow(machine)?.GetPanel("pellet")?.content as MachineryIntake)?.content as GameGridInventory;
	}

	public static bool CanInstall(GameItem machine)
	{
		if (machine != null && machine.IsID("water_purifier") && !IsInstalled(machine))
		{
			return GetRow(machine) != null;
		}
		return false;
	}

	public static void Install(GameItem machine, GameItem press)
	{
		if (CanInstall(machine))
		{
			machine.EnableTag("GUTTERFLOW_PRESS_INSTALLED_TAG");
			AddTray(machine);
			machine.unitValue += press.unitValue;
			press.Destroy();
			EmporiumAudioPlayer.Instance.ratchet.Play();
		}
	}

	public static void RestorePanel(GameItem item)
	{
		if (item != null && item.IsID("water_purifier") && IsInstalled(item))
		{
			AddTray(item);
		}
	}

	private static void AddTray(GameItem machine)
	{
		MachineryPanelRow row = GetRow(machine);
		if (row == null || row.GetPanel("pellet") != null)
		{
			return;
		}
		GameGridInventory gameGridInventory = new GameGridInventory(6, 4);
		gameGridInventory.mayInventoryAddItemFunc = (GameItem item, GameInventory _) => GeneralHelper.IsItemOwned(item) && GutterflowPelletHelper.IsPellet(item);
		row.Add(MachineHelper.Panel(LocHelper.GetLocalizedMechanic("mech_furnace_label_output"), gameGridInventory, "pellet"));
		List<int> list = new List<int>();
		int num = -1;
		int num2 = -1;
		for (int i = 0; i < row.Panels.Count; i++)
		{
			if (row.Panels[i].role == "pellet")
			{
				num = i;
			}
			else if (row.Panels[i].role == "note")
			{
				num2 = i;
			}
			else
			{
				list.Add(i);
			}
		}
		if (num >= 0)
		{
			list.Add(num);
		}
		if (num2 >= 0)
		{
			list.Add(num2);
		}
		row.SetDisplayOrder(list.ToArray());
		row.Validate();
		machine.contentWindow.Validate();
	}

	public static int GetOrganicWaste(GameItem container)
	{
		return container?.GetTagReadonly(Liquid.GetCurrentPartFromId("organic_waste")).GetInt() ?? 0;
	}

	public static void BeginNight(GameItem machine)
	{
		if (IsInstalled(machine))
		{
			machine.ModifyTag("GUTTERFLOW_PRESS_LAST_NIGHT_KCAL_INT", delegate(TagState state)
			{
				state.Enable().SetInt(0);
			});
		}
	}

	public static void OnPurified(GameItem machine, int organicRemovedUl)
	{
		if (!IsInstalled(machine) || organicRemovedUl <= 0)
		{
			return;
		}
		long num = (long)machine.GetTagReadonly("GUTTERFLOW_PRESS_PENDING_UL_INT").GetInt() + (long)organicRemovedUl;
		int num2 = (int)(num / 5000);
		int left = (int)(num - (long)num2 * 5000L);
		machine.ModifyTag("GUTTERFLOW_PRESS_PENDING_UL_INT", delegate(TagState state)
		{
			state.Enable().SetInt(left);
		});
		int kcal = num2 * 100;
		Debug.Log("Gutterflow Press: " + organicRemovedUl + " ul of organic waste removed, " + kcal + " kcal pressed, " + left + " ul waiting");
		if (kcal > 0)
		{
			machine.ModifyTag("GUTTERFLOW_PRESS_LAST_NIGHT_KCAL_INT", delegate(TagState state)
			{
				state.Enable().SetInt(kcal);
			});
			AddPellets(machine, kcal);
		}
	}

	private static void AddPellets(GameItem machine, int kcal)
	{
		GameGridInventory tray = GetTray(machine);
		if (tray == null)
		{
			return;
		}
		foreach (GameItem childItem in tray.childItems)
		{
			if (kcal <= 0)
			{
				break;
			}
			if (GutterflowPelletHelper.IsPellet(childItem))
			{
				int num = 4000 - GutterflowPelletHelper.GetKcal(childItem);
				if (num > 0)
				{
					int num2 = Mathf.Min(num, kcal);
					GutterflowPelletHelper.SetKcal(childItem, GutterflowPelletHelper.GetKcal(childItem) + num2);
					kcal -= num2;
				}
			}
		}
		while (kcal > 0)
		{
			int num3 = Mathf.Min(kcal, 4000);
			kcal -= num3;
			GameItem pellet = DirectoryMaster.Item("gutterflow_pellet");
			GutterflowPelletHelper.SetKcal(pellet, num3);
			Place(tray, pellet);
		}
	}

	private static void Place(GameGridInventory tray, GameItem pellet)
	{
		if (!GraphUtils.CanAccept(tray, pellet))
		{
			Debug.Log("Gutterflow Press: the tray did not take a bag of " + GutterflowPelletHelper.GetKcal(pellet) + " kcal (" + tray.childItems.Count + " items in it), sending it to the store");
		}
		GraphUtils.EmporiumTryAdd(tray, pellet);
	}

	public static void CreateTooltip(RichTextBuilder builder, GameItem item)
	{
		if (IsInstalled(item) && item.IsID("water_purifier") && !item.IsTag("BROKEN_MACHINE_TAG"))
		{
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_gutterflow_press_tooltip_rate", "Gutterflow Press: {0} kcal of pellets per mL of Organic Waste removed", 20), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
			int @int = item.GetTagReadonly("GUTTERFLOW_PRESS_LAST_NIGHT_KCAL_INT").GetInt();
			if (@int > 0)
			{
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_gutterflow_press_tooltip_last_night", "Pellets Pressed (Last Night): {0} kcal", @int), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
			}
		}
	}
}
