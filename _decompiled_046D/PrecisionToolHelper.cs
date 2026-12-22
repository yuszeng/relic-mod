using System;
using System.Collections.Generic;
using UnityEngine;

public static class PrecisionToolHelper
{
	public const string PRECISION_TOOL_ID = "precision_tool";

	public const string PRECISION_TOOL_ADV_ID = "precision_tool_adv";

	public const string PRECISION_TOOL_TAG = "PRECISION_TOOL_TAG";

	public const string PRECISION_TOOL_BONUS_INT = "PRECISION_TOOL_BONUS_INT";

	public const int BONUS = 20;

	public const int ADV_BONUS = 50;

	public const int VALUE = 100;

	public const int ADV_VALUE = 300;

	private static int cachedFrame = -1;

	private static int cachedBonus = 0;

	public static void InitPrecisionTool(GameItem item, int bonus)
	{
		item.SetGameItemType("TOOL");
		item.EnableTag("PRECISION_TOOL_TAG");
		item.ModifyTag("PRECISION_TOOL_BONUS_INT", delegate(TagState state)
		{
			state.Enable().SetInt(bonus);
		});
		item.onLoaded = (Action<GameItem>)Delegate.Combine(item.onLoaded, (Action<GameItem>)delegate(GameItem loaded)
		{
			loaded.ModifyTag("PRECISION_TOOL_BONUS_INT", delegate(TagState state)
			{
				state.Enable().SetInt(bonus);
			});
		});
		item.maySelectSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => true;
		item.canSelectSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => true;
		item.mayThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(item.mayThisTargetItemFunc, (Func<GameItem, GameItem, bool>)((GameItem tool, GameItem target) => CanDisassemble(tool, target)));
		item.canThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(item.canThisTargetItemFunc, (Func<GameItem, GameItem, bool>)((GameItem tool, GameItem target) => CanDisassemble(tool, target)));
		item.onThisTargetItemFunc = (Action<GameItem, GameItem>)Delegate.Combine(item.onThisTargetItemFunc, (Action<GameItem, GameItem>)delegate(GameItem tool, GameItem target)
		{
			if (CanDisassemble(tool, target))
			{
				GunHelper.DisassembleWeaponLossless(target);
			}
		});
	}

	public static bool CanDisassemble(GameItem tool, GameItem gun)
	{
		if (!IsPrecisionTool(tool) || gun == null || !gun.IsTag("ADV_GUN_TAG"))
		{
			return false;
		}
		return GeneralHelper.IsItemOwned(tool, gun);
	}

	public static bool IsPrecisionTool(GameItem item)
	{
		return item?.IsTag("PRECISION_TOOL_TAG") ?? false;
	}

	public static int GetBonus(GameItem tool)
	{
		if (!IsPrecisionTool(tool))
		{
			return 0;
		}
		return Mathf.Max(0, tool.GetTagReadonly("PRECISION_TOOL_BONUS_INT").GetInt());
	}

	public static int GetRepairBonus()
	{
		if (cachedFrame == Time.frameCount)
		{
			return cachedBonus;
		}
		int num = 0;
		foreach (GameItem item in GetToolsInScene())
		{
			num = Mathf.Max(num, GetBonus(item));
		}
		cachedFrame = Time.frameCount;
		cachedBonus = num;
		return num;
	}

	public static List<GameItem> GetToolsInScene()
	{
		List<GameItem> list = new List<GameItem>();
		if (EmporiumEntry.Instance == null)
		{
			return list;
		}
		foreach (GameItem item in (MapUIManager.Instance != null && MapUIManager.Instance.IsOutside) ? EmporiumEntry.Instance.GetAllAfterhourOwnedItems() : EmporiumEntry.Instance.GetAllOwnedItems())
		{
			if (item.IsTag("PRECISION_TOOL_TAG"))
			{
				list.Add(item);
			}
		}
		return list;
	}
}
