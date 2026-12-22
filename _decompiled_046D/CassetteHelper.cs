using System.Collections.Generic;
using UnityEngine;

public class CassetteHelper
{
	public const string CASSETTE_TAG = "CASSETTE_TAG";

	public const string CASSETTE_CONTENT = "CASSETTE_CONTENT";

	public const int FRAME_WIDTH_PX = 2;

	private const RenderHandler.ColorPalette FRAME_COLOR = RenderHandler.ColorPalette.Green;

	private const float FRAME_PAUSED_ALPHA = 0.45f;

	public const int TRACK_COUNT = 14;

	public const int STATE_PRISTINE = 0;

	public const int STATE_DAMAGED = 1;

	public const int STATE_CORRUPTED = 2;

	public const int INVENTOR_UNOWNED_DAMAGED_CHANCE = 4;

	public const int INVENTOR_UNOWNED_PRISTINE_CHANCE = 2;

	public const int SUPPLIER_UNOWNED_DAMAGED_CHANCE = 20;

	public const int SUPPLIER_UNOWNED_PRISTINE_CHANCE = 10;

	public static void InitCassetteItem(GameItem gameItem, string trackId)
	{
		gameItem.EnableTag("CASSETTE_TAG");
		gameItem.ModifyTag("CASSETTE_CONTENT", delegate(TagState state)
		{
			state.Enable().SetString(trackId);
		});
	}

	public static Color? GetPlayingFrameColor(GameItem item)
	{
		if (item == null || !item.IsTag("CASSETTE_TAG"))
		{
			return null;
		}
		GameInventory parentInventory = item.parentInventory;
		GameItem deckOwner = MachineCassettePlayer.GetDeckOwner(parentInventory);
		if (deckOwner == null)
		{
			return null;
		}
		int @int = deckOwner.GetTagReadonly("CASETTE_PLAYER_STATE_INT").GetInt();
		if (@int != 1 && @int != 2)
		{
			return null;
		}
		int int2 = deckOwner.GetTagReadonly("CURRENT_PLAYING_CASSETTE_INDEX_TAG").GetInt();
		int num = 0;
		foreach (GameItem childItem in parentInventory.childItems)
		{
			if (!childItem.IsTag("CASSETTE_TAG"))
			{
				continue;
			}
			if (childItem == item)
			{
				if (num != int2)
				{
					return null;
				}
				Color value = RenderHandler.GetColorFromPalette(RenderHandler.ColorPalette.Green);
				if (@int == 2)
				{
					value.a *= 0.45f;
				}
				return value;
			}
			num++;
		}
		return null;
	}

	public static string GetCassetteId(int track, int state)
	{
		return "cassette" + track + state switch
		{
			2 => "d", 
			1 => "l", 
			_ => "", 
		};
	}

	public static HashSet<string> GetOwnedCassetteIds()
	{
		HashSet<string> hashSet = new HashSet<string>();
		EmporiumEntry instance = EmporiumEntry.Instance;
		if (instance == null)
		{
			return hashSet;
		}
		if (instance.cassettePlayer != null)
		{
			foreach (GameItem item in instance.cassettePlayer.FindAllChildItems())
			{
				if (item.IsTag("CASSETTE_TAG"))
				{
					hashSet.Add(item.identifier);
				}
			}
		}
		foreach (GameItem allOwnedItem in instance.GetAllOwnedItems())
		{
			if (allOwnedItem.IsTag("CASSETTE_TAG"))
			{
				hashSet.Add(allOwnedItem.identifier);
			}
		}
		foreach (GameItem parkedItem in HiddenStashHelper.GetParkedItems())
		{
			if (parkedItem.IsTag("CASSETTE_TAG") && GeneralHelper.IsItemOwned(parkedItem))
			{
				hashSet.Add(parkedItem.identifier);
			}
		}
		return hashSet;
	}

	public static string PickUnownedCassetteId(int state)
	{
		HashSet<string> ownedCassetteIds = GetOwnedCassetteIds();
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		List<string> list3 = new List<string>();
		for (int i = 1; i <= 14; i++)
		{
			string cassetteId = GetCassetteId(i, state);
			if (ownedCassetteIds.Contains(cassetteId))
			{
				continue;
			}
			bool flag = false;
			bool flag2 = false;
			for (int j = 0; j <= 2; j++)
			{
				if (j != state && ownedCassetteIds.Contains(GetCassetteId(i, j)))
				{
					if (j < state)
					{
						flag = true;
					}
					else
					{
						flag2 = true;
					}
				}
			}
			if (flag)
			{
				list3.Add(cassetteId);
			}
			else if (flag2)
			{
				list2.Add(cassetteId);
			}
			else
			{
				list.Add(cassetteId);
			}
		}
		List<string> list4 = ((list.Count > 0) ? list : ((list2.Count > 0) ? list2 : list3));
		if (list4.Count <= 0)
		{
			return null;
		}
		return RNG.GetRandomElement(list4);
	}

	public static GameItem CreateUnownedCassette(int state)
	{
		string text = PickUnownedCassetteId(state);
		if (text == null || !DirectoryMaster.Has<GameItem>(text))
		{
			return null;
		}
		return DirectoryMaster.Item(text);
	}

	public static void RollUnownedCassetteForSale(int chance, int state)
	{
		if (RNG.Roll(chance))
		{
			GameItem gameItem = CreateUnownedCassette(state);
			if (gameItem != null)
			{
				PlayerStore.Instance.AddDirectSellingItemToTable(gameItem);
			}
		}
	}
}
