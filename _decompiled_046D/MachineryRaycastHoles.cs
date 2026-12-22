using System;
using UnityEngine;

public class MachineryRaycastHoles : MonoBehaviour, ICanvasRaycastFilter
{
	public Func<Vector2, bool> isHole;

	public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
	{
		if (isHole == null)
		{
			return true;
		}
		RectTransform rectTransform = (RectTransform)base.transform;
		if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out var localPoint))
		{
			return true;
		}
		Rect rect = rectTransform.rect;
		return !isHole(new Vector2(localPoint.x - rect.xMin, rect.yMax - localPoint.y));
	}
}
