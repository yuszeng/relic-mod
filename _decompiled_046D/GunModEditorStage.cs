using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GunModEditorStage : MonoBehaviour, IPointerDownHandler, IEventSystemHandler, IDragHandler, IPointerUpHandler, IScrollHandler, IPointerEnterHandler, IPointerExitHandler
{
	public struct Overlay
	{
		public string modId;

		public Sprite sprite;

		public Vector2 position;

		public int orientation;

		public bool flip;

		public int layer;
	}

	public struct Cell
	{
		public int x;

		public int y;

		public int kind;
	}

	private enum DragKind
	{
		None,
		Pan,
		Sprite,
		Cells,
		CellBlock
	}

	public const int CELL = 16;

	public const int MIN_ZOOM = 1;

	public const int MAX_ZOOM = 12;

	private static readonly Color BACKGROUND = new Color(0.09f, 0.1f, 0.13f, 1f);

	private static readonly Color CELL_GUN = new Color(1f, 1f, 1f, 0.09f);

	private static readonly Color CELL_OTHER = new Color(0.45f, 0.65f, 1f, 0.2f);

	private static readonly Color CELL_SELECTED = new Color(0.5f, 0.9f, 0.45f, 0.32f);

	private static readonly Color CELL_EMPTY = new Color(1f, 1f, 1f, 0.035f);

	private const int GRID_MARGIN = 4;

	private static readonly Color DIMMED = new Color(1f, 1f, 1f, 0.7f);

	private static readonly Color OUTLINE = new Color(1f, 0.85f, 0.3f, 0.95f);

	public Action<string> onPickMod;

	public Action<Vector2Int> onMoveSprite;

	public Action<Vector2Int> onMoveCells;

	public Action<RectInt> onSetCells;

	public Action onDragEnd;

	public bool footprintMode;

	public bool showOutline = true;

	private RectTransform area;

	private RectTransform content;

	private readonly List<(RectTransform rect, string modId)> overlayRects = new List<(RectTransform, string)>();

	private readonly List<RectTransform> selectedRects = new List<RectTransform>();

	private string selectedModId;

	private readonly HashSet<Vector2Int> selectedCells = new HashSet<Vector2Int>();

	private Vector2Int blockAnchor;

	private RectInt blockReported;

	private DragKind drag;

	private Vector2 dragStart;

	private Vector2Int dragReported;

	private Vector2 panLast;

	private bool fitPending = true;

	private Rect fitBounds = new Rect(0f, -64f, 128f, 64f);

	public bool Hovered { get; private set; }

	public int Zoom { get; private set; } = 4;


	public Vector2 Pan
	{
		get
		{
			if (!(content != null))
			{
				return Vector2.zero;
			}
			return content.anchoredPosition;
		}
	}

	public static GunModEditorStage Create(RectTransform parent, float height)
	{
		GameObject gameObject = new GameObject("GunModEditorStage", typeof(RectTransform));
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		LayoutElement layoutElement = gameObject.AddComponent<LayoutElement>();
		layoutElement.minHeight = height;
		layoutElement.preferredHeight = height;
		layoutElement.flexibleWidth = 1f;
		Image image = gameObject.AddComponent<Image>();
		image.color = BACKGROUND;
		image.raycastTarget = true;
		gameObject.AddComponent<RectMask2D>();
		GunModEditorStage gunModEditorStage = gameObject.AddComponent<GunModEditorStage>();
		gunModEditorStage.area = (RectTransform)gameObject.transform;
		GameObject gameObject2 = new GameObject("Content", typeof(RectTransform));
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gunModEditorStage.content = (RectTransform)gameObject2.transform;
		RectTransform rectTransform = gunModEditorStage.content;
		RectTransform rectTransform2 = gunModEditorStage.content;
		Vector2 vector2 = (gunModEditorStage.content.pivot = new Vector2(0.5f, 0.5f));
		Vector2 anchorMin = (rectTransform2.anchorMax = vector2);
		rectTransform.anchorMin = anchorMin;
		gunModEditorStage.content.sizeDelta = Vector2.zero;
		gunModEditorStage.ApplyZoom();
		return gunModEditorStage;
	}

	public void Clear()
	{
		overlayRects.Clear();
		selectedRects.Clear();
		selectedCells.Clear();
		if (!(content == null))
		{
			for (int num = content.childCount - 1; num >= 0; num--)
			{
				UnityEngine.Object.Destroy(content.GetChild(num).gameObject);
			}
		}
	}

	public void Show(Sprite gunSprite, List<Cell> cells, List<Overlay> overlays, string selectedMod)
	{
		Clear();
		selectedModId = selectedMod;
		float num = 0f;
		float num2 = 0f;
		float num3 = 0f;
		float num4 = 0f;
		if (gunSprite != null)
		{
			num2 = gunSprite.rect.width;
			num4 = 0f - gunSprite.rect.height;
		}
		HashSet<Vector2Int> hashSet = new HashSet<Vector2Int>();
		int num5 = 0;
		int num6 = 0;
		int num7 = 0;
		int num8 = 0;
		foreach (Cell cell in cells)
		{
			DrawCell(cell.x, cell.y, (cell.kind == 2) ? CELL_SELECTED : ((cell.kind == 1) ? CELL_OTHER : CELL_GUN));
			hashSet.Add(new Vector2Int(cell.x, cell.y));
			if (cell.kind == 2)
			{
				selectedCells.Add(new Vector2Int(cell.x, cell.y));
			}
			num5 = Mathf.Min(num5, cell.x);
			num7 = Mathf.Max(num7, cell.x);
			num6 = Mathf.Min(num6, cell.y);
			num8 = Mathf.Max(num8, cell.y);
			num = Mathf.Min(num, cell.x * 16);
			num2 = Mathf.Max(num2, (cell.x + 1) * 16);
			num3 = Mathf.Max(num3, -cell.y * 16);
			num4 = Mathf.Min(num4, -(cell.y + 1) * 16);
		}
		if (footprintMode)
		{
			for (int i = num6 - 4; i <= num8 + 4; i++)
			{
				for (int j = num5 - 4; j <= num7 + 4; j++)
				{
					if (!hashSet.Contains(new Vector2Int(j, i)))
					{
						DrawCell(j, i, CELL_EMPTY);
					}
				}
			}
		}
		List<Overlay> list = OrderByLayer(overlays);
		bool flag = false;
		foreach (Overlay item in list)
		{
			if (!flag && item.layer >= 0)
			{
				DrawGun(gunSprite);
				flag = true;
			}
			if (item.sprite == null)
			{
				continue;
			}
			bool flag2 = item.modId == selectedMod;
			RectTransform rectTransform = NewImage("Mod " + item.modId, item.sprite, (flag2 || selectedMod == null) ? Color.white : DIMMED);
			PlaceOverlay(rectTransform, item);
			overlayRects.Add((rectTransform, item.modId));
			if (flag2)
			{
				selectedRects.Add(rectTransform);
				if (showOutline)
				{
					AddOutline(rectTransform);
				}
			}
			float num9 = Mathf.Max(item.sprite.rect.width, item.sprite.rect.height);
			num = Mathf.Min(num, item.position.x - num9);
			num2 = Mathf.Max(num2, item.position.x + num9);
			num3 = Mathf.Max(num3, item.position.y + num9);
			num4 = Mathf.Min(num4, item.position.y - num9);
		}
		if (!flag)
		{
			DrawGun(gunSprite);
		}
		fitBounds = Rect.MinMaxRect(num, num4, num2, num3);
	}

	public static List<Overlay> OrderByLayer(List<Overlay> overlays)
	{
		List<Overlay> list = new List<Overlay>();
		foreach (Overlay overlay in overlays)
		{
			int num = list.Count;
			while (num > 0 && list[num - 1].layer > overlay.layer)
			{
				num--;
			}
			list.Insert(num, overlay);
		}
		return list;
	}

	public static Vector2 OverlayPivot(int orientation, bool flip)
	{
		float num = (flip ? 1f : 0f);
		return ((orientation % 4 + 4) % 4) switch
		{
			0 => new Vector2(num, 1f), 
			1 => new Vector2(1f - num, 1f), 
			2 => new Vector2(1f - num, 0f), 
			_ => new Vector2(num, 0f), 
		};
	}

	public static void PlaceOverlay(RectTransform rect, Overlay overlay)
	{
		int num = (overlay.orientation % 4 + 4) % 4;
		rect.sizeDelta = overlay.sprite.rect.size;
		rect.localScale = new Vector3(overlay.flip ? (-1f) : 1f, 1f, 1f);
		rect.pivot = OverlayPivot(num, overlay.flip);
		rect.localEulerAngles = 90f * (float)num * Vector3.forward;
		rect.anchoredPosition = overlay.position;
	}

	public static Rect OverlayBounds(Overlay overlay)
	{
		int num = (overlay.orientation % 4 + 4) % 4;
		float width = overlay.sprite.rect.width;
		float height = overlay.sprite.rect.height;
		Vector2 vector = OverlayPivot(num, overlay.flip);
		float num2 = float.MaxValue;
		float num3 = float.MaxValue;
		float num4 = float.MinValue;
		float num5 = float.MinValue;
		for (int i = 0; i < 4; i++)
		{
			float num6 = (((i & 1) == 0) ? (0f - vector.x) : (1f - vector.x)) * width;
			float num7 = (((i & 2) == 0) ? (0f - vector.y) : (1f - vector.y)) * height;
			if (overlay.flip)
			{
				num6 = 0f - num6;
			}
			for (int j = 0; j < num; j++)
			{
				float num8 = 0f - num7;
				num7 = num6;
				num6 = num8;
			}
			num6 += overlay.position.x;
			num7 += overlay.position.y;
			num2 = Mathf.Min(num2, num6);
			num4 = Mathf.Max(num4, num6);
			num3 = Mathf.Min(num3, num7);
			num5 = Mathf.Max(num5, num7);
		}
		return Rect.MinMaxRect(num2, num3, num4, num5);
	}

	private void DrawCell(int x, int y, Color color)
	{
		RectTransform rectTransform = NewImage("Cell", null, color);
		rectTransform.pivot = new Vector2(0f, 1f);
		rectTransform.sizeDelta = new Vector2(15f, 15f);
		rectTransform.anchoredPosition = new Vector2((float)(x * 16) + 0.5f, (float)(-y * 16) - 0.5f);
	}

	private void DrawGun(Sprite gunSprite)
	{
		if (!(gunSprite == null))
		{
			RectTransform rectTransform = NewImage("Gun", gunSprite, Color.white);
			rectTransform.pivot = new Vector2(0f, 1f);
			rectTransform.sizeDelta = gunSprite.rect.size;
			rectTransform.anchoredPosition = Vector2.zero;
		}
	}

	private RectTransform NewImage(string objectName, Sprite sprite, Color color)
	{
		GameObject obj = new GameObject(objectName, typeof(RectTransform));
		obj.transform.SetParent(content, worldPositionStays: false);
		Image image = obj.AddComponent<Image>();
		image.sprite = sprite;
		image.color = color;
		image.raycastTarget = false;
		RectTransform obj2 = (RectTransform)obj.transform;
		Vector2 anchorMin = (obj2.anchorMax = new Vector2(0.5f, 0.5f));
		obj2.anchorMin = anchorMin;
		return obj2;
	}

	private static void AddOutline(RectTransform parent)
	{
		AddEdge(parent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0.5f));
		AddEdge(parent, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0.5f));
		AddEdge(parent, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0.5f, 0f));
		AddEdge(parent, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0f));
	}

	private static void AddEdge(RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
	{
		GameObject obj = new GameObject("Edge", typeof(RectTransform));
		obj.transform.SetParent(parent, worldPositionStays: false);
		Image image = obj.AddComponent<Image>();
		image.color = OUTLINE;
		image.raycastTarget = false;
		RectTransform obj2 = (RectTransform)obj.transform;
		obj2.anchorMin = anchorMin;
		obj2.anchorMax = anchorMax;
		obj2.pivot = new Vector2(0.5f, 0.5f);
		obj2.sizeDelta = size;
		obj2.anchoredPosition = Vector2.zero;
	}

	public void NudgeSelected(Vector2 delta)
	{
		foreach (RectTransform selectedRect in selectedRects)
		{
			if (selectedRect != null)
			{
				selectedRect.anchoredPosition += delta;
			}
		}
	}

	public void FitNextFrame()
	{
		fitPending = true;
	}

	private void LateUpdate()
	{
		if (fitPending && !(area == null) && !(area.rect.width < 1f))
		{
			fitPending = false;
			float num = Mathf.Max(16f, fitBounds.width + 32f);
			float num2 = Mathf.Max(16f, fitBounds.height + 32f);
			Zoom = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(area.rect.width / num, area.rect.height / num2)), 1, 12);
			ApplyZoom();
			content.anchoredPosition = -fitBounds.center * Zoom;
		}
	}

	private void ApplyZoom()
	{
		if (content != null)
		{
			content.localScale = new Vector3(Zoom, Zoom, 1f);
		}
	}

	public void SetView(int zoom, Vector2 pan)
	{
		fitPending = false;
		Zoom = Mathf.Clamp(zoom, 1, 12);
		ApplyZoom();
		content.anchoredPosition = pan;
	}

	public void OnScroll(PointerEventData eventData)
	{
		int num = Mathf.Clamp(Zoom + ((eventData.scrollDelta.y > 0f) ? 1 : (-1)), 1, 12);
		if (num != Zoom)
		{
			content.anchoredPosition = content.anchoredPosition / Zoom * num;
			Zoom = num;
			ApplyZoom();
		}
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		Hovered = true;
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		Hovered = false;
	}

	private bool ContentPoint(PointerEventData eventData, out Vector2 point)
	{
		return RectTransformUtility.ScreenPointToLocalPointInRectangle(content, eventData.position, eventData.pressEventCamera, out point);
	}

	private bool AreaPoint(PointerEventData eventData, out Vector2 point)
	{
		return RectTransformUtility.ScreenPointToLocalPointInRectangle(area, eventData.position, eventData.pressEventCamera, out point);
	}

	private static Vector2Int CellAt(Vector2 contentPoint)
	{
		return new Vector2Int(Mathf.FloorToInt(contentPoint.x / 16f), Mathf.FloorToInt((0f - contentPoint.y) / 16f));
	}

	private string ModUnder(PointerEventData eventData)
	{
		for (int num = overlayRects.Count - 1; num >= 0; num--)
		{
			RectTransform item = overlayRects[num].rect;
			if (item != null && RectTransformUtility.RectangleContainsScreenPoint(item, eventData.position, eventData.pressEventCamera))
			{
				return overlayRects[num].modId;
			}
		}
		return null;
	}

	public void OnPointerDown(PointerEventData eventData)
	{
		drag = DragKind.None;
		if (eventData.button != 0)
		{
			if (AreaPoint(eventData, out panLast))
			{
				drag = DragKind.Pan;
			}
		}
		else
		{
			if (!ContentPoint(eventData, out dragStart))
			{
				return;
			}
			dragReported = Vector2Int.zero;
			if (footprintMode)
			{
				if (selectedModId == null)
				{
					drag = DragKind.Pan;
				}
				else if (selectedCells.Contains(CellAt(dragStart)))
				{
					drag = DragKind.Cells;
				}
				else
				{
					drag = DragKind.CellBlock;
					blockAnchor = CellAt(dragStart);
					blockReported = new RectInt(blockAnchor.x, blockAnchor.y, 1, 1);
					onSetCells?.Invoke(blockReported);
				}
			}
			else
			{
				string text = ModUnder(eventData);
				if (text != null && text == selectedModId)
				{
					drag = DragKind.Sprite;
				}
				else if (text != null)
				{
					onPickMod?.Invoke(text);
				}
				else
				{
					drag = DragKind.Pan;
				}
			}
			if (drag == DragKind.Pan)
			{
				AreaPoint(eventData, out panLast);
			}
		}
	}

	public void OnDrag(PointerEventData eventData)
	{
		if (drag == DragKind.Pan)
		{
			if (AreaPoint(eventData, out var point))
			{
				content.anchoredPosition += point - panLast;
				panLast = point;
			}
		}
		else
		{
			if (drag == DragKind.None || !ContentPoint(eventData, out var point2))
			{
				return;
			}
			if (drag == DragKind.CellBlock)
			{
				Vector2Int vector2Int = CellAt(point2);
				RectInt obj = new RectInt(Mathf.Min(blockAnchor.x, vector2Int.x), Mathf.Min(blockAnchor.y, vector2Int.y), Mathf.Abs(vector2Int.x - blockAnchor.x) + 1, Mathf.Abs(vector2Int.y - blockAnchor.y) + 1);
				if (!obj.Equals(blockReported))
				{
					blockReported = obj;
					onSetCells?.Invoke(obj);
				}
				return;
			}
			Vector2 vector = point2 - dragStart;
			if (drag == DragKind.Sprite)
			{
				Vector2Int vector2Int2 = new Vector2Int(Mathf.RoundToInt(vector.x), Mathf.RoundToInt(vector.y));
				Vector2Int vector2Int3 = vector2Int2 - dragReported;
				if (!(vector2Int3 == Vector2Int.zero))
				{
					dragReported = vector2Int2;
					onMoveSprite?.Invoke(vector2Int3);
				}
			}
			else
			{
				Vector2Int vector2Int4 = new Vector2Int(Mathf.RoundToInt(vector.x / 16f), Mathf.RoundToInt((0f - vector.y) / 16f));
				Vector2Int vector2Int5 = vector2Int4 - dragReported;
				if (!(vector2Int5 == Vector2Int.zero))
				{
					dragReported = vector2Int4;
					onMoveCells?.Invoke(vector2Int5);
				}
			}
		}
	}

	public void OnPointerUp(PointerEventData eventData)
	{
		bool num = drag == DragKind.Sprite || drag == DragKind.Cells || drag == DragKind.CellBlock;
		drag = DragKind.None;
		if (num)
		{
			onDragEnd?.Invoke();
		}
	}
}
