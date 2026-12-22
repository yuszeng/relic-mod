using System;
using System.Collections.Generic;
using UnityEngine;

public static class StockPageHelper
{
	public const int MAX_PAGES = 12;

	private static EmporiumEntry owner;

	private static StoreClient client;

	private static readonly List<GameGridInventory> pool = new List<GameGridInventory>();

	private static readonly List<GameGridInventory> pages = new List<GameGridInventory>();

	private static int current;

	private static bool stockingAhead;

	public static void BeginStockingAhead()
	{
		Clear();
		stockingAhead = true;
	}

	public static void EndStockingAhead()
	{
		stockingAhead = false;
	}

	public static void AdoptPages(StoreClient storeClient)
	{
		if (storeClient != null && !(owner != EmporiumEntry.Instance) && pages.Count != 0)
		{
			client = storeClient;
			if (pages.Count > 1 && NegociationUIManager.Instance != null)
			{
				NegociationUIManager.Instance.OpenUI();
			}
		}
	}

	private static StoreClient CurrentClient()
	{
		if (PlayerStore.Instance == null || PlayerStore.Instance.currentClientInstance == null)
		{
			return null;
		}
		return PlayerStore.Instance.currentClientInstance.GetClientBlueprint();
	}

	public static bool IsPagingFor(bool isOwned)
	{
		if (isOwned || EmporiumEntry.Instance == null)
		{
			return false;
		}
		if (stockingAhead)
		{
			return true;
		}
		StoreClient storeClient = CurrentClient();
		if (storeClient == null || storeClient.barterOffer != null)
		{
			return false;
		}
		if (storeClient.gunOrderData != null && storeClient.gunOrderData.isItemReward)
		{
			return true;
		}
		if (storeClient.clientIntent != StoreClient.ClientIntent.SELL)
		{
			return storeClient.clientIntent == StoreClient.ClientIntent.SELLNBUY;
		}
		return true;
	}

	private static bool IsActiveFor(StoreClient storeClient)
	{
		if (storeClient != null && client == storeClient && owner == EmporiumEntry.Instance)
		{
			return pages.Count > 0;
		}
		return false;
	}

	public static int GetPageCount(StoreClient storeClient)
	{
		if (!IsActiveFor(storeClient))
		{
			return 0;
		}
		return pages.Count;
	}

	public static int GetCurrentPage(StoreClient storeClient)
	{
		if (!IsActiveFor(storeClient))
		{
			return 0;
		}
		return current;
	}

	public static bool HasHeldStock(StoreClient storeClient)
	{
		if (!IsActiveFor(storeClient))
		{
			return false;
		}
		foreach (GameGridInventory page in pages)
		{
			if (page.childItems.Count > 0)
			{
				return true;
			}
		}
		return false;
	}

	public static List<GameItem> GetHeldItems(StoreClient storeClient)
	{
		List<GameItem> list = new List<GameItem>();
		if (!IsActiveFor(storeClient))
		{
			return list;
		}
		foreach (GameGridInventory page in pages)
		{
			list.AddRange(page.childItems);
		}
		return list;
	}

	private static void Sync(StoreClient storeClient)
	{
		if (owner != EmporiumEntry.Instance)
		{
			owner = EmporiumEntry.Instance;
			pool.Clear();
			pages.Clear();
			client = null;
			current = 0;
		}
		if (client != storeClient)
		{
			DestroyHeld();
			client = storeClient;
		}
	}

	public static bool PlaceOrHold(GameItem item)
	{
		if (item == null)
		{
			return false;
		}
		try
		{
			Sync(stockingAhead ? null : CurrentClient());
			GraphUtils.TryAcceptAll(EmporiumEntry.Instance.frontInvinvElement, item);
			if (IsLoose(item))
			{
				bool num = pages.Count > 1;
				Hold(item);
				DropPagesWhenAllShown();
				if (!num && pages.Count > 1 && !stockingAhead && NegociationUIManager.Instance != null)
				{
					NegociationUIManager.Instance.OpenUI();
				}
			}
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogError("[StockPages] '" + item.identifier + "' could not be put on the counter or in a stock page and is discarded: " + ex);
		}
		try
		{
			return GraphUtils.DestroyIfUnplaced(item, "does not fit the front counter or a stock page");
		}
		catch (Exception ex2)
		{
			UnityEngine.Debug.LogError("[StockPages] '" + item.identifier + "' could not be discarded cleanly: " + ex2);
			return false;
		}
	}

	private static bool IsLoose(GameItem item)
	{
		if (item.parentInventory == null)
		{
			return item.unitCount > 0;
		}
		return false;
	}

	private static void Hold(GameItem item)
	{
		if (pages.Count == 0)
		{
			pages.Add(TakeGrid());
			current = 0;
		}
		for (int i = 0; i < pages.Count; i++)
		{
			if (!IsLoose(item))
			{
				break;
			}
			if (i != current)
			{
				GraphUtils.TryAcceptAll(pages[i], item);
			}
		}
		while (IsLoose(item) && pages.Count < 12)
		{
			GameGridInventory gameGridInventory = TakeGrid();
			GraphUtils.TryAcceptAll(gameGridInventory, item);
			if (gameGridInventory.childItems.Count != 0)
			{
				pages.Add(gameGridInventory);
				continue;
			}
			break;
		}
	}

	private static GameGridInventory TakeGrid()
	{
		GridShape inventoryShape = EmporiumEntry.Instance.frontInvinvElement.inventoryShape;
		foreach (GameGridInventory item in pool)
		{
			if (!pages.Contains(item) && item.childItems.Count <= 0 && item.inventoryShape.width == inventoryShape.width && item.inventoryShape.height == inventoryShape.height)
			{
				return item;
			}
		}
		GameGridInventory gameGridInventory2 = new GameGridInventory(inventoryShape.width, inventoryShape.height);
		gameGridInventory2.mayInventoryAddItemFunc = EmporiumEntry.Instance.frontInvinvElement.mayInventoryAddItemFunc;
		pool.Add(gameGridInventory2);
		return gameGridInventory2;
	}

	private static bool IsOnCounter(GameItem item)
	{
		if (item == null || item.parentInventory == null)
		{
			return false;
		}
		EmporiumEntry instance = EmporiumEntry.Instance;
		if (item.parentInventory != instance.frontInvinvElement)
		{
			return item.parentInventory == instance.backInvinvElement;
		}
		return true;
	}

	private static List<GameItem> SellerItemsOnCounters()
	{
		List<GameItem> list = new List<GameItem>();
		EmporiumEntry instance = EmporiumEntry.Instance;
		foreach (GameItem childItem in instance.backInvinvElement.childItems)
		{
			if (!GeneralHelper.IsItemOwned(childItem))
			{
				list.Add(childItem);
			}
		}
		foreach (GameItem childItem2 in instance.frontInvinvElement.childItems)
		{
			if (!GeneralHelper.IsItemOwned(childItem2))
			{
				list.Add(childItem2);
			}
		}
		return list;
	}

	private static void Stow(GameItem item, GameGridInventory shown)
	{
		item.CloseContentWindow(includeChildren: true);
		GraphUtils.TryAcceptAll(shown, item);
		for (int i = 0; i < pages.Count; i++)
		{
			if (!IsOnCounter(item))
			{
				break;
			}
			if (pages[i] != shown)
			{
				GraphUtils.TryAcceptAll(pages[i], item);
			}
		}
		if (IsOnCounter(item) && pages.Count < 12)
		{
			GameGridInventory gameGridInventory = TakeGrid();
			GraphUtils.TryAcceptAll(gameGridInventory, item);
			if (gameGridInventory.childItems.Count > 0)
			{
				pages.Add(gameGridInventory);
			}
		}
		if (item.parentInventory == null)
		{
			GraphUtils.DestroyIfUnplaced(item);
		}
	}

	private static void Unstow(GameGridInventory page)
	{
		GameGridInventory frontInvinvElement = EmporiumEntry.Instance.frontInvinvElement;
		foreach (GameItem childItem in page.childItems)
		{
			bool flag = frontInvinvElement.childItems.Count == 0;
			GraphUtils.TryAcceptAll(frontInvinvElement, childItem);
			if (childItem.parentInventory == null)
			{
				GraphUtils.DestroyIfUnplaced(childItem);
			}
			else if (flag && frontInvinvElement.childItems.Count == 0)
			{
				GraphUtils.ReportUnplaced(childItem.identifier, childItem.unitCount, "stock page item an empty front counter refuses");
				childItem.Destroy();
			}
		}
	}

	private static bool IsSellerGoodOnFrontCounter()
	{
		foreach (GameItem childItem in EmporiumEntry.Instance.frontInvinvElement.childItems)
		{
			if (!GeneralHelper.IsItemOwned(childItem))
			{
				return true;
			}
		}
		return false;
	}

	private static void ShowCurrentPage()
	{
		while (pages.Count > 0)
		{
			Unstow(pages[current]);
			if (pages[current].childItems.Count > 0 || IsSellerGoodOnFrontCounter())
			{
				break;
			}
			pages.RemoveAt(current);
			if (pages.Count == 0)
			{
				break;
			}
			current %= pages.Count;
		}
		if (pages.Count == 0)
		{
			current = 0;
		}
		DropPagesWhenAllShown();
	}

	public static bool ShowPageByOffset(StoreClient storeClient, int offset)
	{
		if (!IsActiveFor(storeClient))
		{
			return false;
		}
		EmporiumEntry.Instance.DeselectDragItem(nonOwnedOnly: true);
		GameGridInventory gameGridInventory = pages[current];
		foreach (GameItem item in SellerItemsOnCounters())
		{
			Stow(item, gameGridInventory);
		}
		List<GameGridInventory> list = new List<GameGridInventory>();
		int num = 0;
		bool flag = false;
		for (int i = 0; i < pages.Count; i++)
		{
			if (pages[i].childItems.Count != 0)
			{
				if (pages[i] == gameGridInventory)
				{
					flag = true;
					num = list.Count;
				}
				else if (!flag && i < current)
				{
					num = list.Count + 1;
				}
				list.Add(pages[i]);
			}
		}
		pages.Clear();
		pages.AddRange(list);
		if (pages.Count == 0)
		{
			current = 0;
			return true;
		}
		current = ((flag ? (num + offset) : ((offset < 0) ? (num - 1) : num)) % pages.Count + pages.Count) % pages.Count;
		ShowCurrentPage();
		return true;
	}

	private static void DropPagesWhenAllShown()
	{
		if (pages.Count == 1 && pages[0].childItems.Count == 0)
		{
			pages.Clear();
			current = 0;
		}
	}

	public static void OnPurchaseDone(StoreClient storeClient)
	{
		if (IsActiveFor(storeClient))
		{
			if (SellerItemsOnCounters().Count > 0)
			{
				Unstow(pages[current]);
				DropPagesWhenAllShown();
			}
			else
			{
				ShowPageByOffset(storeClient, 0);
			}
		}
	}

	public static void Clear()
	{
		if (owner != EmporiumEntry.Instance)
		{
			owner = EmporiumEntry.Instance;
			pool.Clear();
			pages.Clear();
		}
		else
		{
			DestroyHeld();
		}
		client = null;
		current = 0;
	}

	private static void DestroyHeld()
	{
		foreach (GameGridInventory page in pages)
		{
			foreach (GameItem childItem in page.childItems)
			{
				childItem.Destroy();
			}
		}
		pages.Clear();
		current = 0;
	}
}
