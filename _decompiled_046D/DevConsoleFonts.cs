using System.Collections.Generic;
using QFSW.QC;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DevConsoleFonts
{
	private static readonly List<(TMP_FontAsset font, TMP_FontAsset fallback)> added = new List<(TMP_FontAsset, TMP_FontAsset)>();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
	private static void Init()
	{
		if (DevTools.IsEnabled)
		{
			SceneManager.sceneLoaded += delegate
			{
				AddFallbacks();
			};
			AddFallbacks();
		}
	}

	private static void AddFallbacks()
	{
		FontLoader instance = FontLoader.Instance;
		if (instance == null)
		{
			return;
		}
		TMP_FontAsset[] fallbacks = new TMP_FontAsset[3] { instance.simplifiedChineseFont, instance.japaneseFont, instance.koreanFont };
		QuantumConsole[] array = Object.FindObjectsOfType<QuantumConsole>(includeInactive: true);
		foreach (QuantumConsole quantumConsole in array)
		{
			if (quantumConsole.Theme != null && quantumConsole.Theme.Font != null)
			{
				Add(quantumConsole.Theme.Font, fallbacks);
			}
			TMP_Text[] componentsInChildren = quantumConsole.GetComponentsInChildren<TMP_Text>(includeInactive: true);
			foreach (TMP_Text tMP_Text in componentsInChildren)
			{
				if (tMP_Text.font != null)
				{
					Add(tMP_Text.font, fallbacks);
				}
			}
		}
	}

	private static void Add(TMP_FontAsset font, TMP_FontAsset[] fallbacks)
	{
		if (font.fallbackFontAssetTable == null)
		{
			font.fallbackFontAssetTable = new List<TMP_FontAsset>();
		}
		foreach (TMP_FontAsset tMP_FontAsset in fallbacks)
		{
			if (!(tMP_FontAsset == null) && !(tMP_FontAsset == font) && !font.fallbackFontAssetTable.Contains(tMP_FontAsset))
			{
				font.fallbackFontAssetTable.Add(tMP_FontAsset);
				added.Add((font, tMP_FontAsset));
			}
		}
	}
}
