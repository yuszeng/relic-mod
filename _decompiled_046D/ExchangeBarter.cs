using System;
using System.Collections.Generic;
using System.Linq;

public class ExchangeBarter
{
	public class Payment
	{
		public List<GameItem> items = new List<GameItem>();

		public List<(GameItem card, string lockId)> charges = new List<(GameItem, string)>();
	}

	public string identifier;

	public List<BarterCondition> conditions = new List<BarterCondition>();

	public int priority;

	public int barterCounterPerNight = 1;

	public int currentBarterCounter;

	public Action<List<GameItem>> onAccept;

	public bool isPromotional;

	public bool IsRequiredItemPresent()
	{
		if (GetRequiredItems().Count == conditions.Count && GetRequiredItems().Count != 0)
		{
			return true;
		}
		return false;
	}

	public List<GameItem> GetRequiredItemsOld()
	{
		List<GameItem> list = GraphUtils.FindAllChildrenType<GameItem>(EmporiumEntry.Instance.trashcan);
		List<GameItem> list2 = new List<GameItem>();
		foreach (BarterCondition condition in conditions)
		{
			foreach (GameItem item in list)
			{
				if (condition.IsItemValid(item))
				{
					list2.Add(item);
					list.Remove(item);
					break;
				}
			}
		}
		return list2;
	}

	public List<GameItem> GetRequiredItems()
	{
		List<GameItem> source = GraphUtils.FindAllChildrenType<GameItem>(EmporiumEntry.Instance.trashcan) ?? new List<GameItem>();
		List<GameItem> list = new List<GameItem>();
		HashSet<GameItem> usedItems = new HashSet<GameItem>();
		foreach (BarterCondition condition in conditions)
		{
			GameItem gameItem2 = source.FirstOrDefault((GameItem gameItem) => !usedItems.Contains(gameItem) && condition.IsItemValid(gameItem));
			if (gameItem2 != null)
			{
				list.Add(gameItem2);
				usedItems.Add(gameItem2);
			}
		}
		return list;
	}

	public bool CanAccept()
	{
		return CanPay(allowCommandWildcard: true);
	}

	public void Accept()
	{
		TryAccept(allowCommandWildcard: true);
	}

	public Payment FindPayment(bool allowCommandWildcard)
	{
		if (conditions.Count == 0)
		{
			return null;
		}
		List<GameItem> list = GraphUtils.FindAllChildrenType<GameItem>(EmporiumEntry.Instance.trashcan) ?? new List<GameItem>();
		Payment payment = new Payment();
		HashSet<GameItem> usedItems = new HashSet<GameItem>();
		foreach (BarterCondition condition in conditions)
		{
			GameItem gameItem2 = list.FirstOrDefault((GameItem gameItem) => !usedItems.Contains(gameItem) && condition.IsItemValid(gameItem));
			if (gameItem2 != null)
			{
				payment.items.Add(gameItem2);
				usedItems.Add(gameItem2);
				continue;
			}
			string keycardLockId = GetKeycardLockId(condition);
			if (keycardLockId == null)
			{
				return null;
			}
			var (gameItem3, item) = FindStoredAccess(list, payment, keycardLockId);
			if (gameItem3 == null && allowCommandWildcard && keycardLockId != "LOCK_ID_COMMAND")
			{
				(gameItem3, item) = FindStoredAccess(list, payment, "LOCK_ID_COMMAND");
			}
			if (gameItem3 == null)
			{
				return null;
			}
			payment.charges.Add((gameItem3, item));
		}
		return payment;
	}

	private static string GetKeycardLockId(BarterCondition condition)
	{
		if (string.IsNullOrEmpty(condition.requiredItemId) || !string.IsNullOrEmpty(condition.requiredItemTag))
		{
			return null;
		}
		return HackedKeycardHelper.GetKeycardLockId(condition.requiredItemId);
	}

	private static (GameItem card, string lockId) FindStoredAccess(List<GameItem> gameItems, Payment payment, string lockId)
	{
		foreach (GameItem gameItem in gameItems)
		{
			if (HackedKeycardHelper.IsHackedKeycard(gameItem))
			{
				int num = payment.charges.Count(((GameItem card, string lockId) charge) => charge.card == gameItem && charge.lockId == lockId);
				if (HackedKeycardHelper.GetCharges(gameItem, lockId) > num)
				{
					return (card: gameItem, lockId: lockId);
				}
			}
		}
		return (card: null, lockId: null);
	}

	public bool CanPay(bool allowCommandWildcard)
	{
		if (currentBarterCounter > 0)
		{
			return FindPayment(allowCommandWildcard) != null;
		}
		return false;
	}

	public bool TryAccept(bool allowCommandWildcard)
	{
		if (currentBarterCounter <= 0)
		{
			return false;
		}
		Payment payment = FindPayment(allowCommandWildcard);
		if (payment == null)
		{
			return false;
		}
		Debug.Log(identifier + " Exchange Accepted");
		currentBarterCounter--;
		if (onAccept != null)
		{
			onAccept(payment.items);
		}
		for (int num = payment.items.Count - 1; num >= 0; num--)
		{
			payment.items[num].Destroy();
		}
		foreach (var (card, lockId) in payment.charges)
		{
			HackedKeycardHelper.AddCharges(card, lockId, -1);
		}
		foreach (GameItem item in payment.charges.Select(((GameItem card, string lockId) charge) => charge.card).Distinct())
		{
			item.Validate();
		}
		return true;
	}

	public void Reset()
	{
		currentBarterCounter = barterCounterPerNight;
	}
}
