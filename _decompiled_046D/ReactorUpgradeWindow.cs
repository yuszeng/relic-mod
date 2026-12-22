using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public static class ReactorUpgradeWindow
{
	private class NodeView
	{
		public ReactorUpgradeGraph.Node node;

		public CustomUIElement panel;

		public CustomUIElement button;

		public CustomUIElement bar;

		public CanvasGroup group;
	}

	private class LinkView
	{
		public ReactorUpgradeGraph.Node from;

		public List<Image> segments = new List<Image>();
	}

	private const string WINDOW_ID = "reactor_upgrades";

	private const string POINTS_LABEL_ID = "points";

	private const string ENERGY_LABEL_ID = "energy";

	private const float NODE_W = 200f;

	private const float NODE_PAD = 8f;

	private const float NODE_SPACING = 4f;

	private const float ICON_AREA_H = 64f;

	private const float BUTTON_TEXT_MIN_SIZE = 9f;

	private const float GAP_X = 36f;

	private const float GAP_Y = 20f;

	private const float LINE_THICKNESS = 4f;

	private const float LOCKED_ALPHA = 0.6f;

	private static GameItem openReactor;

	private static readonly List<NodeView> nodeViews = new List<NodeView>();

	private static readonly List<LinkView> linkViews = new List<LinkView>();

	private static float NodeHeight => 136f;

	private static Color LinkOff => MachineryStyle.RULE;

	private static Color LinkOn => MachineryStyle.PROGRESS_FILL;

	private static CustomUIWindow Window()
	{
		CustomUIWindow customUIWindow = ((CustomUIManager.Instance != null) ? CustomUIManager.Instance.GetWindow("reactor_upgrades") : null);
		if (customUIWindow == null || !customUIWindow.IsAlive)
		{
			return null;
		}
		return customUIWindow;
	}

	public static void Open(GameItem reactor)
	{
		if (CustomUIManager.Instance == null)
		{
			Debug.LogError("[Reactor] No CustomUIManager, cannot open the upgrade window");
			return;
		}
		CustomUIWindow customUIWindow = Window();
		if (customUIWindow != null && openReactor == reactor)
		{
			customUIWindow.Close();
			return;
		}
		Vector2? vector = customUIWindow?.Rect.anchoredPosition;
		customUIWindow?.Close();
		openReactor = reactor;
		nodeViews.Clear();
		linkViews.Clear();
		Vector2 size = GraphSize();
		CustomUIBuilder customUIBuilder = CustomUIManager.Instance.CreateWindow("reactor_upgrades", reactor.name, "paper", null, CustomUIManager.Style.Machinery).SetSize(size.x + 64f, size.y + 200f).SetDraggable(draggable: true)
			.SetCloseOnEscape()
			.OnClose(OnClosed);
		customUIBuilder.AddLabel(PointsText(reactor), "points");
		customUIBuilder.AddLabel(EnergyLine(reactor), "energy");
		customUIBuilder.AddSeparator();
		RectTransform graph = CreateGraphArea(customUIBuilder.CurrentContainer, size);
		BuildLinks(graph);
		BuildNodes(customUIBuilder.Handle, graph);
		CustomUIWindow customUIWindow2 = customUIBuilder.Show();
		FitWindow(customUIWindow2, size.x);
		if (vector.HasValue)
		{
			customUIWindow2.SetPosition(vector.Value);
		}
		else
		{
			customUIWindow2.Center();
		}
		Refresh();
		if (AudioManager.Instance != null)
		{
			AudioManager.Instance.TryPlayOne(reactor.soundContainerOpen);
		}
	}

	public static void RefreshIfOpen(GameItem reactor)
	{
		if (reactor != null && reactor == openReactor)
		{
			Refresh();
		}
	}

	private static void OnClosed()
	{
		if (openReactor != null && AudioManager.Instance != null)
		{
			AudioManager.Instance.TryPlayOne(openReactor.soundContainerClose);
		}
		openReactor = null;
		nodeViews.Clear();
		linkViews.Clear();
	}

	private static Vector2 CellPosition(Vector2Int cell)
	{
		return new Vector2((float)cell.x * 236f, (float)cell.y * (NodeHeight + 20f));
	}

	private static Vector2 CellCenter(Vector2Int cell)
	{
		return CellPosition(cell) + new Vector2(100f, NodeHeight * 0.5f);
	}

	private static Vector2 GraphSize()
	{
		int num = 1;
		int num2 = 1;
		foreach (ReactorUpgradeGraph.Node node in ReactorUpgradeGraph.Nodes)
		{
			num = Mathf.Max(num, node.cell.x + 1);
			num2 = Mathf.Max(num2, node.cell.y + 1);
		}
		return new Vector2((float)num * 200f + (float)(num - 1) * 36f, (float)num2 * NodeHeight + (float)(num2 - 1) * 20f);
	}

	private static void Place(RectTransform rect, Vector2 topLeft, Vector2 size)
	{
		rect.anchorMin = new Vector2(0f, 1f);
		rect.anchorMax = new Vector2(0f, 1f);
		rect.pivot = new Vector2(0f, 1f);
		rect.anchoredPosition = new Vector2(topLeft.x, 0f - topLeft.y);
		rect.sizeDelta = size;
	}

	private static RectTransform CreateGraphArea(RectTransform parent, Vector2 size)
	{
		GameObject gameObject = new GameObject("graph", typeof(RectTransform));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		LayoutElement layoutElement = gameObject.AddComponent<LayoutElement>();
		layoutElement.minWidth = size.x;
		layoutElement.preferredWidth = size.x;
		layoutElement.minHeight = size.y;
		layoutElement.preferredHeight = size.y;
		layoutElement.flexibleWidth = 0f;
		layoutElement.flexibleHeight = 0f;
		return gameObject.transform as RectTransform;
	}

	private static void BuildLinks(RectTransform graph)
	{
		foreach (ReactorUpgradeGraph.Node node2 in ReactorUpgradeGraph.Nodes)
		{
			if (node2.connectedFrom == null)
			{
				continue;
			}
			string[] connectedFrom = node2.connectedFrom;
			foreach (string text in connectedFrom)
			{
				ReactorUpgradeGraph.Node node = ReactorUpgradeGraph.Find(text);
				if (node == null)
				{
					Debug.LogError("[Reactor] Node '" + node2.id + "' is connected from unknown node '" + text + "'");
				}
				else
				{
					LinkView linkView = new LinkView
					{
						from = node
					};
					Vector2 a = CellCenter(node.cell);
					Vector2 b = CellCenter(node2.cell);
					Vector2 vector = new Vector2(b.x, a.y);
					Rect fromCard = CellRect(node.cell);
					Rect toCard = CellRect(node2.cell);
					AddTrimmedSegment(linkView, graph, a, vector, fromCard, toCard);
					AddTrimmedSegment(linkView, graph, vector, b, fromCard, toCard);
					linkViews.Add(linkView);
				}
			}
		}
	}

	private static Rect CellRect(Vector2Int cell)
	{
		return new Rect(CellPosition(cell), new Vector2(200f, NodeHeight));
	}

	private static void AddTrimmedSegment(LinkView link, RectTransform graph, Vector2 a, Vector2 b, Rect fromCard, Rect toCard)
	{
		if (!(a == b) && TrimToCardEdge(ref a, b, fromCard) && TrimToCardEdge(ref a, b, toCard) && TrimToCardEdge(ref b, a, fromCard) && TrimToCardEdge(ref b, a, toCard))
		{
			link.segments.Add(AddSegment(graph, a, b));
		}
	}

	private static bool TrimToCardEdge(ref Vector2 end, Vector2 other, Rect card)
	{
		if (!card.Contains(end))
		{
			return true;
		}
		if (card.Contains(other))
		{
			return false;
		}
		float num = 2f;
		if (Mathf.Approximately(end.y, other.y))
		{
			end.x = ((other.x > end.x) ? (card.xMax + num) : (card.xMin - num));
		}
		else
		{
			end.y = ((other.y > end.y) ? (card.yMax + num) : (card.yMin - num));
		}
		return true;
	}

	private static Image AddSegment(RectTransform graph, Vector2 a, Vector2 b)
	{
		GameObject gameObject = new GameObject("link", typeof(RectTransform));
		gameObject.transform.SetParent(graph, worldPositionStays: false);
		float num = 2f;
		Vector2 vector = new Vector2(Mathf.Min(a.x, b.x) - num, Mathf.Min(a.y, b.y) - num);
		Place(size: new Vector2(Mathf.Max(a.x, b.x) + num, Mathf.Max(a.y, b.y) + num) - vector, rect: gameObject.transform as RectTransform, topLeft: vector);
		Image image = gameObject.AddComponent<Image>();
		image.sprite = MachineryStyle.White;
		image.type = Image.Type.Simple;
		image.color = LinkOff;
		image.raycastTarget = false;
		return image;
	}

	private static void BuildNodes(CustomUIWindow window, RectTransform graph)
	{
		CustomUIBuilder customUIBuilder = new CustomUIBuilder(CustomUIManager.Instance, window, graph);
		Vector2 size = new Vector2(200f, NodeHeight);
		foreach (ReactorUpgradeGraph.Node node in ReactorUpgradeGraph.Nodes)
		{
			ReactorUpgradeGraph.Node current = node;
			NodeView nodeView = new NodeView
			{
				node = current
			};
			customUIBuilder.BeginPanel(200f, NodeHeight);
			nodeView.panel = customUIBuilder.Last;
			Place(customUIBuilder.CurrentContainer, CellPosition(current.cell), size);
			nodeView.group = customUIBuilder.CurrentContainer.gameObject.AddComponent<CanvasGroup>();
			customUIBuilder.BeginRow(0f, TextAnchor.MiddleCenter);
			SetFixedHeight(customUIBuilder.CurrentContainer.gameObject, 64f);
			Sprite icon = ReactorUpgradeGraph.GetIcon(current);
			Vector2 vector = IconSize(icon);
			customUIBuilder.AddImage(icon, vector.x, vector.y);
			if (icon == null)
			{
				customUIBuilder.Last?.SetImageColor(Color.clear);
			}
			customUIBuilder.Last?.SetFixedWidth(vector.x);
			if (customUIBuilder.Last != null)
			{
				SetFixedHeight(customUIBuilder.Last.root, vector.y);
			}
			customUIBuilder.End();
			customUIBuilder.AddButton("", delegate
			{
				OnNodeClicked(current);
			});
			nodeView.button = customUIBuilder.Last;
			nodeView.button?.SetFlexible(1f, -1f);
			FitButtonText(nodeView.button);
			customUIBuilder.AddProgressBar();
			nodeView.bar = customUIBuilder.Last;
			customUIBuilder.End();
			nodeViews.Add(nodeView);
		}
	}

	private static void SetFixedHeight(GameObject go, float height)
	{
		if (!(go == null))
		{
			LayoutElement layoutElement = go.GetComponent<LayoutElement>();
			if (layoutElement == null)
			{
				layoutElement = go.AddComponent<LayoutElement>();
			}
			layoutElement.minHeight = height;
			layoutElement.preferredHeight = height;
			layoutElement.flexibleHeight = 0f;
		}
	}

	private static Vector2 IconSize(Sprite sprite)
	{
		if (sprite == null)
		{
			return new Vector2(64f, 64f);
		}
		Vector2 result = sprite.rect.size * 2f;
		if (result.x > 184f || result.y > 64f)
		{
			result = sprite.rect.size;
		}
		return result;
	}

	private static void FitButtonText(CustomUIElement button)
	{
		if (button != null && !(button.text == null))
		{
			button.text.fontSizeMax = button.text.fontSize;
			button.text.fontSizeMin = 9f;
			button.text.enableAutoSizing = true;
		}
	}

	private static void FitWindow(CustomUIWindow window, float graphWidth)
	{
		RectTransform rectTransform = window?.frame?.contentRoot;
		if (window != null && !(window.Rect == null) && !(rectTransform == null))
		{
			float num = window.Rect.rect.width - rectTransform.rect.width;
			float num2 = window.Rect.rect.height - rectTransform.rect.height;
			float width = Mathf.Ceil(graphWidth + num);
			window.SetSize(width, window.Rect.rect.height);
			LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform);
			window.SetSize(width, Mathf.Ceil(LayoutUtility.GetPreferredHeight(rectTransform) + num2));
			LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform);
		}
	}

	private static string PointsText(GameItem reactor)
	{
		return ReactorHelper.PointsText(reactor);
	}

	private static string EnergyLine(GameItem reactor)
	{
		return ReactorHelper.EnergyText(reactor) + "  ·  " + ReactorHelper.GenerationText(reactor);
	}

	private static void OnNodeClicked(ReactorUpgradeGraph.Node node)
	{
		if (openReactor == null || !GeneralHelper.IsItemOwned(openReactor))
		{
			Window()?.Close();
		}
		else if (ReactorUpgradeGraph.Spend(openReactor, node))
		{
			if (EmporiumAudioPlayer.Instance != null)
			{
				EmporiumAudioPlayer.Instance.ratchet.Play();
			}
			Refresh();
		}
	}

	private static void Refresh()
	{
		CustomUIWindow customUIWindow = Window();
		if (customUIWindow == null || openReactor == null)
		{
			return;
		}
		customUIWindow.Get("points")?.SetText(PointsText(openReactor));
		customUIWindow.Get("energy")?.SetText(EnergyLine(openReactor));
		foreach (NodeView nodeView in nodeViews)
		{
			int level = ReactorUpgradeGraph.GetLevel(openReactor, nodeView.node);
			bool flag = ReactorUpgradeGraph.IsAvailable(openReactor, nodeView.node);
			bool flag2 = level >= nodeView.node.maxLevel;
			if (nodeView.group != null)
			{
				nodeView.group.alpha = (flag ? 1f : 0.6f);
			}
			nodeView.bar?.SetProgress((nodeView.node.maxLevel > 0) ? ((float)level / (float)nodeView.node.maxLevel) : 0f);
			if (nodeView.button != null)
			{
				nodeView.button.SetText(nodeView.node.name() + "  " + level + "/" + nodeView.node.maxLevel);
				nodeView.button.SetInteractable(flag2 || ReactorUpgradeGraph.CanSpend(openReactor, nodeView.node));
				if (flag2 && nodeView.button.button != null)
				{
					nodeView.button.button.interactable = false;
				}
			}
			nodeView.panel?.SetTooltip(ReactorUpgradeGraph.Describe(nodeView.node));
		}
		foreach (LinkView linkView in linkViews)
		{
			Color color = (ReactorUpgradeGraph.IsFull(openReactor, linkView.from) ? LinkOn : LinkOff);
			foreach (Image segment in linkView.segments)
			{
				if (segment != null)
				{
					segment.color = color;
				}
			}
		}
	}
}
