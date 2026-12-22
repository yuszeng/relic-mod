using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public static class HackedKeycardHelper
{
	public const string IDENTIFIER = "hacked_blank_keycard";

	public const string HACKED_KEYCARD_TAG = "HACKED_KEYCARD_TAG";

	public const string HACKED_KEYCARD_CHARGES_STRING = "HACKED_KEYCARD_CHARGES_STRING";

	public const string HACKED_KEYCARD_STAY_IN_INPUT_TAG = "HACKED_KEYCARD_STAY_IN_INPUT_TAG";

	public const int VALUE = 400;

	public const int JACKSON_STOCK_CHANCE = 33;

	public const int JACKSON_STOCK_CHANCE_OWNED = 8;

	private static readonly string[] DISPLAY_ORDER = new string[7] { "LOCK_ID_SER", "LOCK_ID_SUP", "LOCK_ID_MED", "LOCK_ID_ENG", "LOCK_ID_SCI", "LOCK_ID_SEC", "LOCK_ID_COMMAND" };

	public static readonly Dictionary<string, Func<string>> AccessNames = new Dictionary<string, Func<string>>();

	public static readonly Dictionary<string, string> KeycardLockIds = new Dictionary<string, string>
	{
		{ "ser_keycard", "LOCK_ID_SER" },
		{ "sup_keycard", "LOCK_ID_SUP" },
		{ "med_keycard", "LOCK_ID_MED" },
		{ "eng_keycard", "LOCK_ID_ENG" },
		{ "sci_keycard", "LOCK_ID_SCI" },
		{ "sec_keycard", "LOCK_ID_SEC" },
		{ "cmd_keycard", "LOCK_ID_COMMAND" }
	};

	public static bool IsHackedKeycard(GameItem item)
	{
		return item?.IsTag("HACKED_KEYCARD_TAG") ?? false;
	}

	public static Dictionary<string, int> GetAllCharges(GameItem card)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		if (!IsHackedKeycard(card))
		{
			return dictionary;
		}
		string @string = card.GetTagReadonly("HACKED_KEYCARD_CHARGES_STRING").GetString();
		if (string.IsNullOrEmpty(@string))
		{
			return dictionary;
		}
		string[] array = @string.Split(';');
		foreach (string text in array)
		{
			int num = text.LastIndexOf('=');
			if (num > 0 && int.TryParse(text.Substring(num + 1), out var result) && result > 0)
			{
				string key = text.Substring(0, num);
				dictionary.TryGetValue(key, out var value);
				dictionary[key] = value + result;
			}
		}
		return dictionary;
	}

	public static int GetCharges(GameItem card, string lockId)
	{
		if (string.IsNullOrEmpty(lockId))
		{
			return 0;
		}
		GetAllCharges(card).TryGetValue(lockId, out var value);
		return value;
	}

	public static int GetTotalCharges(GameItem card)
	{
		int num = 0;
		foreach (int value in GetAllCharges(card).Values)
		{
			num += value;
		}
		return num;
	}

	public static void AddCharges(GameItem card, string lockId, int amount)
	{
		if (!IsHackedKeycard(card) || string.IsNullOrEmpty(lockId))
		{
			return;
		}
		Dictionary<string, int> allCharges = GetAllCharges(card);
		allCharges.TryGetValue(lockId, out var value);
		int num = Mathf.Max(0, value + amount);
		if (num > 0)
		{
			allCharges[lockId] = num;
		}
		else
		{
			allCharges.Remove(lockId);
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (KeyValuePair<string, int> item in allCharges)
		{
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append(';');
			}
			stringBuilder.Append(item.Key).Append('=').Append(item.Value);
		}
		string savedText = stringBuilder.ToString();
		card.ModifyTag("HACKED_KEYCARD_CHARGES_STRING", delegate(TagState state)
		{
			state.Enable().SetString(savedText);
		});
	}

	public static bool TryAbsorb(GameItem keycard, GameItem card, string lockId)
	{
		if (!IsHackedKeycard(card) || keycard == null || keycard == card || string.IsNullOrEmpty(lockId))
		{
			return false;
		}
		if (!GeneralHelper.IsItemOwned(keycard) || !GeneralHelper.IsItemOwned(card))
		{
			return false;
		}
		if (GeneralHelper.IsItemLocked(keycard))
		{
			return false;
		}
		AddCharges(card, lockId, 1);
		EmporiumAudioPlayer.Instance.audioClickClick.Play();
		keycard.Destroy();
		card.Validate();
		return true;
	}

	public static string GetKeycardLockId(string keycardId)
	{
		if (string.IsNullOrEmpty(keycardId))
		{
			return null;
		}
		if (!KeycardLockIds.TryGetValue(keycardId, out var value))
		{
			return null;
		}
		return value;
	}

	public static bool FinishWriting(GameItem card, string keycardId)
	{
		if (!IsHackedKeycard(card))
		{
			return false;
		}
		card.shortDescription = GetDescription();
		GeneralHelper.UnlockItem(card);
		string keycardLockId = GetKeycardLockId(keycardId);
		if (keycardLockId != null)
		{
			AddCharges(card, keycardLockId, 1);
		}
		card.Validate();
		return keycardLockId != null;
	}

	public static bool StaysInInput(GameItem card)
	{
		if (IsHackedKeycard(card))
		{
			return card.IsTag("HACKED_KEYCARD_STAY_IN_INPUT_TAG");
		}
		return false;
	}

	public static void ToggleStayInInput(GameItem card)
	{
		if (IsHackedKeycard(card) && GeneralHelper.IsItemOwned(card))
		{
			if (StaysInInput(card))
			{
				card.DisableTag("HACKED_KEYCARD_STAY_IN_INPUT_TAG");
			}
			else
			{
				card.EnableTag("HACKED_KEYCARD_STAY_IN_INPUT_TAG");
			}
			AudioManager.Instance.Play3("click_vintage");
			card.Validate();
		}
	}

	public static string PickCharge(GameItem card, GameItem box)
	{
		string @lock = LockHelper.GetLock(box);
		if (GetCharges(card, @lock) > 0 && LockHelper.CanOpenLock(box, @lock))
		{
			return @lock;
		}
		if (GetCharges(card, "LOCK_ID_COMMAND") > 0 && LockHelper.CanOpenLock(box, "LOCK_ID_COMMAND"))
		{
			return "LOCK_ID_COMMAND";
		}
		return null;
	}

	public static bool CanAnyOpen(List<GameItem> items, GameItem box)
	{
		foreach (GameItem item in items)
		{
			if (IsHackedKeycard(item) && PickCharge(item, box) != null)
			{
				return true;
			}
		}
		return false;
	}

	private static bool MayUseOn(GameItem card, GameItem target)
	{
		if (target == null || !GeneralHelper.IsItemOwned(card) || !GeneralHelper.IsItemOwned(target))
		{
			return false;
		}
		if (!LockHelper.IsLockedContainer(target))
		{
			return GetKeycardLockId(target.identifier) != null;
		}
		return true;
	}

	private static void UseOn(GameItem card, GameItem target)
	{
		string keycardLockId = GetKeycardLockId(target.identifier);
		if (keycardLockId != null)
		{
			if (!TryAbsorb(target, card, keycardLockId))
			{
				EmporiumAudioPlayer.Instance.audioNegativeTwoBeep.Play();
			}
		}
		else
		{
			UseOnLock(card, target);
		}
	}

	public static void UseOnLock(GameItem card, GameItem box)
	{
		if (LockHelper.IsCurrentlyLocked(box))
		{
			string text = PickCharge(card, box);
			if (text == null)
			{
				EmporiumAudioPlayer.Instance.audioNegativeTwoBeep.Play();
				return;
			}
			EmporiumAudioPlayer.Instance.audioClickClick.Play();
			AddCharges(card, text, -1);
			LockHelper.UnlockContainer(box);
			card.Validate();
		}
	}

	private static string GetDescription()
	{
		return LocHelper.GetLocalizedOrDefault("Item", "item_hacked_blank_keycard_desc", "A discreet modified keycard that can scan and cache the unique one-time authentication codes of other disposable keycards.");
	}

	public static GameItem Create()
	{
		GameItem gameItem = ItemDirectory.CreateEmptyItem().SetSpriteAndShape("Items/items_misc", "blank_card_hacked");
		gameItem.name = LocHelper.GetLocalizedOrDefault("Item", "item_hacked_blank_keycard_name", "Hacked Blank Keycard");
		gameItem.shortDescription = GetDescription();
		gameItem.SetGameItemType("TOOL");
		gameItem.unitValue = 400L;
		gameItem.EnableTag("HACKED_KEYCARD_TAG");
		gameItem.EnableTag("IMPORTANT_TAG");
		AudioHelper.InitPlasticCard(gameItem);
		gameItem.maySelectSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => true;
		gameItem.canSelectSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => true;
		gameItem.mayThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(gameItem.mayThisTargetItemFunc, (Func<GameItem, GameItem, bool>)((GameItem s, GameItem t) => MayUseOn(s, t)));
		gameItem.canThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(gameItem.canThisTargetItemFunc, (Func<GameItem, GameItem, bool>)((GameItem s, GameItem t) => MayUseOn(s, t)));
		gameItem.onThisTargetItemFunc = (Action<GameItem, GameItem>)Delegate.Combine(gameItem.onThisTargetItemFunc, (Action<GameItem, GameItem>)delegate(GameItem s, GameItem t)
		{
			UseOn(s, t);
		});
		gameItem.mayToggleSlotItemFunc = (GameItem self, GameInventory _, SlotMarker _) => GeneralHelper.IsItemOwned(self);
		gameItem.canToggleSlotItemFunc = (GameItem self, GameInventory _, SlotMarker _) => GeneralHelper.IsItemOwned(self);
		gameItem.onToggleSlotItemFunc = delegate(GameItem self, GameInventory _, SlotMarker _)
		{
			ToggleStayInInput(self);
		};
		return gameItem;
	}

	private static string GetAccessName(string lockId)
	{
		switch (lockId)
		{
		case "LOCK_ID_SER":
			return LocHelper.GetLocalizedItem("item_ser_keycard_name");
		case "LOCK_ID_SUP":
			return LocHelper.GetLocalizedItem("item_sup_keycard_name");
		case "LOCK_ID_MED":
			return LocHelper.GetLocalizedItem("item_med_keycard_name");
		case "LOCK_ID_ENG":
			return LocHelper.GetLocalizedItem("item_eng_keycard_name");
		case "LOCK_ID_SCI":
			return LocHelper.GetLocalizedItem("item_sci_keycard_name");
		case "LOCK_ID_SEC":
			return LocHelper.GetLocalizedItem("item_sec_keycard_name");
		case "LOCK_ID_COMMAND":
			return LocHelper.GetLocalizedItem("item_cmd_keycard_name");
		default:
		{
			if (AccessNames.TryGetValue(lockId, out var value) && value != null)
			{
				return value();
			}
			return lockId;
		}
		}
	}

	public static void CreateTooltip(RichTextBuilder builder, GameItem item)
	{
		if (!IsHackedKeycard(item))
		{
			return;
		}
		Dictionary<string, int> allCharges = GetAllCharges(item);
		if (allCharges.Count == 0)
		{
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_hacked_keycard_empty", "No access stored"), ignoreEmpty: true, RenderHandler.ColorPalette.LightOrange);
		}
		else
		{
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_hacked_keycard_header", "Stored access:"), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
			string[] dISPLAY_ORDER = DISPLAY_ORDER;
			foreach (string text in dISPLAY_ORDER)
			{
				if (allCharges.TryGetValue(text, out var value))
				{
					AddChargeLine(builder, text, value);
					allCharges.Remove(text);
				}
			}
			foreach (KeyValuePair<string, int> item2 in allCharges)
			{
				AddChargeLine(builder, item2.Key, item2.Value);
			}
		}
		if (PlayerStore.Instance != null && PlayerStore.Instance.exchangeManager != null && PlayerStore.Instance.exchangeManager.isExchangeUnlocked)
		{
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_hacked_keycard_exchange", "In the trash can, its stored access pays for Underground Exchange deals in place of keycards."), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
		}
		builder.AddLine(StaysInInput(item) ? LocHelper.GetLocalizedMechanicOrDefault("mech_hacked_keycard_stay_on", "Stays in the Desequencer's input slot") : LocHelper.GetLocalizedMechanicOrDefault("mech_hacked_keycard_stay_off", "Moves to the Desequencer's output slot"), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
		builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_hacked_keycard_stay_hint", "Toggle to switch."), ignoreEmpty: true, RenderHandler.ColorPalette.LightGray, bold: false, italic: true);
	}

	private static void AddChargeLine(RichTextBuilder builder, string lockId, int count)
	{
		builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_hacked_keycard_charge", "{0}: {1}", GetAccessName(lockId), count), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
	}
}
