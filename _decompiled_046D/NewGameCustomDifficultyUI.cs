using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class NewGameCustomDifficultyUI
{
	private class Row
	{
		public DifficultySetting setting;

		public CustomUIElement label;

		public CustomUIElement input;

		public CustomUIElement slider;

		public CustomUIElement toggle;

		public Color normalColor;
	}

	public const string WINDOW_ID = "new_game_custom_difficulty";

	private const float CONTENT_X = 80f;

	private const float CONTENT_Y = 116f;

	private const float CONTENT_W = 900f;

	private const float CONTENT_H = 655f;

	private const float NAME_Y = 793f;

	private const float NAME_H = 64f;

	private const float NAME_FONT_SIZE = 36f;

	private const float SIDE_BUTTON_W = 160f;

	private const float SIDE_BUTTON_GAP = 12f;

	private const float STATUS_X = 695f;

	private const float STATUS_W = 285f;

	private const float STATUS_FONT_SIZE = 18f;

	private const float INPUT_WIDTH = 96f;

	private const float SLIDER_WIDTH = 240f;

	private const float PRESET_BUTTON_WIDTH = 170f;

	private const float SECTION_GAP = 12f;

	private const int SEPARATOR_PADDING = 2;

	private const int INPUT_CHARACTER_LIMIT = 8;

	private const string TOOLTIP_LINK_PREFIX = "customdiff:";

	private static readonly Color CHANGED_COLOR = new Color32(byte.MaxValue, 240, 155, byte.MaxValue);

	private static CustomUIWindow window;

	private static NewGameDifficultyFrame frame;

	private static readonly List<Row> rows = new List<Row>();

	private static CustomUIElement changedLabel;

	private static CustomUIElement achievementsNote;

	private static CustomUIElement nameLabel;

	private static TextMeshProUGUI statusText;

	private static bool startingGame;

	private static bool continueHovered;

	public static bool IsOpen
	{
		get
		{
			if (window != null && window.IsAlive)
			{
				return window.IsVisible;
			}
			return false;
		}
	}

	public static bool Open()
	{
		CustomUIManager instance = CustomUIManager.Instance;
		if (instance == null)
		{
			Debug.LogError("[NewGameCustomDifficultyUI] No CustomUIManager in the scene, cannot open the custom difficulty screen");
			return false;
		}
		if (instance.newGameDifficultyPrefab == null)
		{
			Debug.LogError("[NewGameCustomDifficultyUI] CustomUIManager.newGameDifficultyPrefab is not assigned. Run Build > Generate New Game Difficulty UI Prefab in the menu scene.");
			return false;
		}
		CustomDifficulty.LoadMenuState();
		ResetReferences();
		window = instance.CreateWindow("new_game_custom_difficulty", null, "menu", instance.newGameDifficultyPrefab).SetCloseOnEscape().OnClose(OnWindowClosed)
			.Handle;
		frame = ((window.root != null) ? window.root.GetComponent<NewGameDifficultyFrame>() : null);
		if (frame == null || frame.panel == null)
		{
			Debug.LogError("[NewGameCustomDifficultyUI] newGameDifficultyPrefab has no NewGameDifficultyFrame on its root; regenerate it");
			startingGame = true;
			window.Close();
			return false;
		}
		PrepareShell();
		BuildContent(instance);
		BuildName(instance);
		BuildBottomBand();
		window.Show();
		RefreshAll();
		return true;
	}

	public static void Close()
	{
		if (window != null && window.IsAlive)
		{
			window.Close();
		}
	}

	private static void ResetReferences()
	{
		rows.Clear();
		changedLabel = null;
		achievementsNote = null;
		nameLabel = null;
		statusText = null;
		startingGame = false;
		continueHovered = false;
	}

	private static void OnWindowClosed()
	{
		bool num = !startingGame;
		window = null;
		frame = null;
		ResetReferences();
		if (num)
		{
			CustomDifficulty.StoreMenuState();
			NewGameDifficultyUI.Open();
		}
	}

	private static void PrepareShell()
	{
		if (frame.platesHost != null)
		{
			frame.platesHost.gameObject.SetActive(value: false);
		}
		if (frame.prevButton != null)
		{
			frame.prevButton.gameObject.SetActive(value: false);
		}
		if (frame.nextButton != null)
		{
			frame.nextButton.gameObject.SetActive(value: false);
		}
		if (frame.optionsHost != null)
		{
			frame.optionsHost.gameObject.SetActive(value: false);
		}
		frame.headerTitle.text = T("difficulty_custom_window_title", "Custom Difficulty");
		frame.continueLabel.text = LocHelper.GetLocalizedMainMenu("new_start_game");
		frame.backButton.onClick.AddListener(NewGameUIElements.PlayClick);
		frame.continueButton.onClick.RemoveAllListeners();
		frame.continueButton.onClick.AddListener(OnStartClicked);
		WildNetworkSlot wildNetworkSlot = frame.continueButton.GetComponent<WildNetworkSlot>();
		if (wildNetworkSlot == null)
		{
			wildNetworkSlot = frame.continueButton.gameObject.AddComponent<WildNetworkSlot>();
		}
		wildNetworkSlot.id = "start";
		wildNetworkSlot.onHover = delegate(string _, bool entering)
		{
			continueHovered = entering;
			if (frame != null)
			{
				NewGameUIElements.RefreshContinueLook(frame, continueHovered);
			}
		};
		frame.continueButton.interactable = true;
		NewGameUIElements.RefreshContinueLook(frame, continueHovered);
	}

	private static CustomUIBuilder BuilderIn(CustomUIManager manager, string name, float x, float y, float width, float height, TextAnchor alignment)
	{
		RectTransform rectTransform = NewGameUIElements.NewRect(frame.panel, name, x, y, width, height);
		VerticalLayoutGroup verticalLayoutGroup = rectTransform.gameObject.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.spacing = 8f;
		verticalLayoutGroup.childAlignment = alignment;
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childForceExpandWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		return manager.BuildInto(rectTransform, useMetaPrefabs: true, "new_game_custom_difficulty_" + name);
	}

	private static void BuildContent(CustomUIManager manager)
	{
		CustomUIBuilder customUIBuilder = BuilderIn(manager, "content", 80f, 116f, 900f, 655f, TextAnchor.UpperLeft);
		if (customUIBuilder == null)
		{
			return;
		}
		customUIBuilder.BeginRow(8f, TextAnchor.MiddleLeft);
		customUIBuilder.AddLabel(T("difficulty_custom_start_from", "Start from:"));
		string[] presets = CustomDifficulty.Presets;
		foreach (string text in presets)
		{
			Difficulty difficulty = Difficulty.Get(text);
			if (difficulty != null)
			{
				string id = text;
				customUIBuilder.AddButton(difficulty.GetTitle(), delegate
				{
					OnPresetClicked(id);
				});
				customUIBuilder.Last.SetFixedWidth(170f);
			}
		}
		customUIBuilder.AddFlexibleSpace();
		customUIBuilder.End();
		customUIBuilder.BeginRow(8f, TextAnchor.MiddleLeft);
		customUIBuilder.AddLabel("");
		changedLabel = customUIBuilder.Last;
		customUIBuilder.AddFlexibleSpace();
		customUIBuilder.AddWarning(LocHelper.GetLocalizedOrDefault("MainMenu", "difficulty_custom_note_achievements", "Achievements are disabled"));
		achievementsNote = customUIBuilder.Last;
		customUIBuilder.End();
		customUIBuilder.AddSeparator(null, 2);
		customUIBuilder.BeginScrollFlexible();
		foreach (CustomDifficulty.Section section in CustomDifficulty.Sections)
		{
			BuildSection(customUIBuilder, section);
		}
		customUIBuilder.End();
	}

	private static string T(string key, string english, params object[] args)
	{
		return LocHelper.GetLocalizedOrDefault("MainMenu", key, english, args);
	}

	private static void BuildSection(CustomUIBuilder b, CustomDifficulty.Section section)
	{
		bool flag = false;
		foreach (DifficultySetting setting in CustomDifficulty.Settings)
		{
			if (!(setting.section != section.id))
			{
				if (!flag)
				{
					flag = true;
					b.BeginRow(4f, TextAnchor.MiddleLeft);
					b.AddHeader(Safe(section.label, section.id));
					b.End();
					b.AddSeparator(null, 2);
				}
				BuildRow(b, setting);
			}
		}
		if (flag)
		{
			b.AddSpace(12f);
		}
	}

	private static void BuildRow(CustomUIBuilder b, DifficultySetting setting)
	{
		Row row = new Row
		{
			setting = setting
		};
		string text2 = Safe(setting.label, setting.id);
		if (setting.tooltip != null)
		{
			string text3 = "customdiff:" + setting.id;
			TMPIconHover.CustomLinks[text3] = setting.tooltip;
			text2 = text2 + " <link=\"" + text3 + "\"><sprite name=\"info\" tint=1></link>";
		}
		b.BeginRow(4f, TextAnchor.MiddleLeft);
		b.AddLabel(text2);
		row.label = b.Last;
		row.normalColor = ((row.label != null && row.label.text != null) ? row.label.text.color : Color.white);
		b.AddFlexibleSpace();
		float value = CustomDifficulty.GetValue(setting);
		if (setting.kind == DifficultySetting.Kind.Toggle)
		{
			b.AddToggle("", value >= 0.5f, delegate(bool on)
			{
				OnToggleChanged(row, on);
			});
			row.toggle = b.Last;
		}
		else
		{
			b.AddInput("", DifficultySetting.Format(value), delegate(string text)
			{
				OnInputEdited(row, text);
			});
			row.input = b.Last;
			row.input.SetFixedWidth(96f);
			if (row.input.input != null)
			{
				row.input.input.characterLimit = 8;
			}
			b.AddSlider(0f, setting.StepCount, setting.ToStepIndex(value), delegate(float index)
			{
				OnSliderMoved(row, index);
			}, wholeNumbers: true);
			row.slider = b.Last;
			row.slider.SetFixedWidth(240f);
		}
		b.End();
		rows.Add(row);
	}

	private static string Safe(Func<string> provider, string fallback)
	{
		if (provider == null)
		{
			return fallback;
		}
		try
		{
			return provider() ?? fallback;
		}
		catch (Exception ex)
		{
			Debug.LogError("[NewGameCustomDifficultyUI] Text provider threw: " + ex);
			return fallback;
		}
	}

	private static void BuildName(CustomUIManager manager)
	{
		CustomUIBuilder customUIBuilder = BuilderIn(manager, "name", 80f, 793f, 900f, 64f, TextAnchor.MiddleCenter);
		if (customUIBuilder != null)
		{
			customUIBuilder.BeginRow(0f, TextAnchor.MiddleCenter);
			customUIBuilder.AddFlexibleSpace();
			customUIBuilder.AddLabel("");
			nameLabel = customUIBuilder.Last;
			customUIBuilder.AddFlexibleSpace();
			customUIBuilder.End();
			if (nameLabel != null && nameLabel.text != null)
			{
				nameLabel.text.enableAutoSizing = false;
				nameLabel.text.fontSize = 36f;
				nameLabel.text.alignment = TextAlignmentOptions.Center;
				nameLabel.text.enableWordWrapping = false;
				nameLabel.text.overflowMode = TextOverflowModes.Overflow;
			}
		}
	}

	private static void BuildBottomBand()
	{
		NewGameCommonButton.Build(frame, frame.panel, "ImportButton", 80f, 891f, 160f, 42f, T("difficulty_custom_import", "Import"), OnImportClicked);
		NewGameCommonButton.Build(frame, frame.panel, "ExportButton", 252f, 891f, 160f, 42f, T("difficulty_custom_export", "Export"), OnExportClicked);
		statusText = NewGameUIElements.NewText(frame, frame.panel, "Status", 695f, 891f, 285f, 42f, FontLoader.FontRole.Noto_Sans_Normal, 18f, NewGameStyle.CREDITS_TEXT, TextAlignmentOptions.MidlineLeft, wrap: true);
		WildNetworkUI.AutoSize(statusText, 12f);
		statusText.text = "";
	}

	private static void OnSliderMoved(Row row, float stepIndex)
	{
		if (IsOpen)
		{
			float value = CustomDifficulty.SetValue(row.setting, row.setting.FromStepIndex(stepIndex));
			WriteRow(row, value);
			RefreshLinkedRows(row);
			RefreshSummary();
			SetStatus("");
		}
	}

	private static void OnInputEdited(Row row, string text)
	{
		if (IsOpen)
		{
			float value;
			float value2 = (row.setting.TryParseInput(text, out value) ? CustomDifficulty.SetValue(row.setting, value) : CustomDifficulty.GetValue(row.setting));
			WriteRow(row, value2);
			RefreshLinkedRows(row);
			RefreshSummary();
			SetStatus("");
		}
	}

	private static void OnToggleChanged(Row row, bool on)
	{
		if (IsOpen)
		{
			CustomDifficulty.SetValue(row.setting, on ? 1f : 0f);
			RefreshRowLook(row);
			RefreshSummary();
			SetStatus("");
		}
	}

	private static void RefreshLinkedRows(Row changed)
	{
		foreach (Row row in rows)
		{
			if (row != changed && !string.IsNullOrEmpty(row.setting.notBelow))
			{
				WriteRow(row, CustomDifficulty.GetValue(row.setting));
			}
		}
	}

	private static void WriteRow(Row row, float value)
	{
		if (row.toggle != null)
		{
			row.toggle.SetBool(value >= 0.5f);
		}
		if (row.input != null)
		{
			row.input.SetString(DifficultySetting.Format(value));
		}
		if (row.slider != null)
		{
			row.slider.SetFloat(row.setting.ToStepIndex(value));
		}
		RefreshRowLook(row);
	}

	private static void RefreshRowLook(Row row)
	{
		if (row.label != null && !(row.label.text == null))
		{
			row.label.text.color = (CustomDifficulty.IsChanged(row.setting) ? CHANGED_COLOR : row.normalColor);
		}
	}

	private static void RefreshAll()
	{
		if (!IsOpen)
		{
			return;
		}
		foreach (Row row in rows)
		{
			WriteRow(row, CustomDifficulty.GetValue(row.setting));
		}
		RefreshSummary();
	}

	private static void RefreshSummary()
	{
		if (IsOpen)
		{
			string localizedOrDefault = LocHelper.GetLocalizedOrDefault("MainMenu", "difficulty_custom_note_name", "Plays as: {0}", CustomDifficulty.DisplayTitle());
			string localizedOrDefault2 = LocHelper.GetLocalizedOrDefault("MainMenu", "difficulty_custom_note_changed", "Settings changed: {0}", CustomDifficulty.ChangedCount());
			nameLabel?.SetText(localizedOrDefault);
			changedLabel?.SetText(localizedOrDefault2);
			achievementsNote?.SetVisible(CustomDifficulty.MatchDefinition() == null);
		}
	}

	private static void SetStatus(string text)
	{
		if (IsOpen && !(statusText == null))
		{
			statusText.text = text ?? "";
		}
	}

	private static void OnPresetClicked(string presetId)
	{
		if (IsOpen)
		{
			NewGameUIElements.PlayClick();
			CustomDifficulty.ResetToPreset(presetId);
			RefreshAll();
			SetStatus("");
		}
	}

	private static void OnExportClicked()
	{
		if (IsOpen)
		{
			NewGameUIElements.PlayClick();
			GUIUtility.systemCopyBuffer = CustomDifficulty.Export();
			SetStatus(T("difficulty_custom_export_done", "Settings copied to the clipboard."));
		}
	}

	private static void OnImportClicked()
	{
		if (IsOpen)
		{
			NewGameUIElements.PlayClick();
			if (CustomDifficulty.TryImport(GUIUtility.systemCopyBuffer))
			{
				RefreshAll();
				SetStatus(T("difficulty_custom_import_done", "Settings imported from the clipboard."));
			}
			else
			{
				SetStatus("");
			}
		}
	}

	private static void OnStartClicked()
	{
		if (IsOpen && !(MainMenuUIController.Instance == null) && !(NewGameData.Instance == null))
		{
			CustomDifficulty.StoreMenuState();
			NewGameData.Instance.difficultyId = "custom";
			Difficulty difficulty = Difficulty.Get("custom");
			NewGameData.Instance.hardMode = difficulty?.IsAtLeast("hard") ?? false;
			startingGame = true;
			Close();
			MainMenuUIController.Instance.OnPerkFinishedClick();
		}
	}
}
