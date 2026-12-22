using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class BetaNotice
{
	public const string MARKER_FILE = "beta.txt";

	private const float PANEL_W = 640f;

	private const float PAD = 32f;

	private const float SPACING = 16f;

	private const float BUTTON_W = 220f;

	private const float BACKDROP_ALPHA = 0.6f;

	private static bool? isBeta;

	private static bool shownThisLaunch;

	private static GameObject root;

	public static bool IsBetaBranch
	{
		get
		{
			if (!isBeta.HasValue)
			{
				try
				{
					isBeta = File.Exists(DevTools.MarkerPath("beta.txt"));
				}
				catch (Exception)
				{
					isBeta = false;
				}
				if (isBeta.Value)
				{
					UnityEngine.Debug.Log("[BetaNotice] beta.txt found next to the executable: beta branch build.");
				}
			}
			return isBeta.Value;
		}
	}

	public static void ShowOnLaunch()
	{
		if (shownThisLaunch || !IsBetaBranch)
		{
			return;
		}
		if (CustomUIManager.Instance == null || CustomUIManager.Instance.metaPanelPrefab == null)
		{
			UnityEngine.Debug.LogWarning("[BetaNotice] No CustomUIManager or meta panel prefab, the beta notice is skipped");
			return;
		}
		shownThisLaunch = true;
		try
		{
			Build();
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogError("[BetaNotice] Building the beta notice failed: " + ex);
			Close();
		}
	}

	public static void Close()
	{
		if (root != null)
		{
			UnityEngine.Object.Destroy(root);
		}
		root = null;
	}

	private static void Build()
	{
		CustomUIManager instance = CustomUIManager.Instance;
		root = new GameObject("BetaNotice", typeof(RectTransform));
		RectTransform rectTransform = (RectTransform)root.transform;
		rectTransform.SetParent(instance.GetLayerRoot("menu"), worldPositionStays: false);
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		rectTransform.offsetMin = Vector2.zero;
		rectTransform.offsetMax = Vector2.zero;
		rectTransform.SetAsLastSibling();
		root.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
		GameObject gameObject = UnityEngine.Object.Instantiate(instance.metaPanelPrefab, rectTransform);
		gameObject.name = "panel";
		RectTransform rectTransform2 = (RectTransform)gameObject.transform;
		rectTransform2.anchorMin = new Vector2(0.5f, 0.5f);
		rectTransform2.anchorMax = new Vector2(0.5f, 0.5f);
		rectTransform2.pivot = new Vector2(0.5f, 0.5f);
		rectTransform2.sizeDelta = new Vector2(640f, 320f);
		rectTransform2.anchoredPosition = Vector2.zero;
		GameObject gameObject2 = new GameObject("content", typeof(RectTransform));
		RectTransform rectTransform3 = (RectTransform)gameObject2.transform;
		rectTransform3.SetParent(rectTransform2, worldPositionStays: false);
		rectTransform3.anchorMin = Vector2.zero;
		rectTransform3.anchorMax = Vector2.one;
		rectTransform3.offsetMin = new Vector2(32f, 32f);
		rectTransform3.offsetMax = new Vector2(-32f, -32f);
		VerticalLayoutGroup verticalLayoutGroup = gameObject2.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.spacing = 16f;
		verticalLayoutGroup.childAlignment = TextAnchor.UpperCenter;
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childForceExpandWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		CustomUIBuilder customUIBuilder = instance.BuildInto(rectTransform3, useMetaPrefabs: true, "beta_notice");
		customUIBuilder.AddHeader(LocHelper.GetLocalizedOrDefault("MainMenu", "beta_notice_title", "Beta Branch"));
		CenterText(customUIBuilder.Last);
		customUIBuilder.AddSeparator();
		customUIBuilder.AddLabel(LocHelper.GetLocalizedOrDefault("MainMenu", "beta_notice_body", "You are playing a beta branch version of the game. The translation of some text may not be available yet, or may not be final."));
		CenterText(customUIBuilder.Last);
		customUIBuilder.BeginRow(0f, TextAnchor.MiddleCenter);
		customUIBuilder.AddFlexibleSpace();
		customUIBuilder.AddButton(LocHelper.GetLocalizedMainMenu("close"), Close);
		customUIBuilder.Last?.SetFixedWidth(220f);
		customUIBuilder.AddFlexibleSpace();
		customUIBuilder.End();
		LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform3);
		float y = Mathf.Ceil(LayoutUtility.GetPreferredHeight(rectTransform3) + 64f);
		rectTransform2.sizeDelta = new Vector2(640f, y);
		LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform3);
	}

	private static void CenterText(CustomUIElement element)
	{
		if (element != null && !(element.text == null))
		{
			element.text.enableWordWrapping = true;
			element.text.horizontalAlignment = HorizontalAlignmentOptions.Center;
		}
	}
}
