using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

public static class CustomDifficulty
{
	public class Section
	{
		public string id;

		public Func<string> label;
	}

	private static class Harder
	{
		public const DifficultySetting.Harder Higher = DifficultySetting.Harder.Higher;

		public const DifficultySetting.Harder Lower = DifficultySetting.Harder.Lower;
	}

	public const string CODE_PREFIX = "PSD1";

	public const string INDEX_KEY_LAST = "customDifficultyLast";

	public const string SECTION_TRADE = "trade";

	public const string SECTION_RENT = "rent";

	public const string SECTION_PROPERTY = "property";

	public const string SECTION_REPUTATION = "reputation";

	public const string SECTION_SECURITY = "security";

	public const string SECTION_ASSISTANCE = "assistance";

	public static readonly string[] Presets = new string[4] { "cozy", "normal", "hard", "challenge" };

	private static List<Section> sections;

	private static List<DifficultySetting> settings;

	private static string basePreset = "normal";

	private static readonly Dictionary<string, float> values = new Dictionary<string, float>();

	private static string matchId;

	private static bool matchExact;

	private static readonly HashSet<string> brokenGetters = new HashSet<string>();

	public static List<Section> Sections => sections ?? (sections = CreateSections());

	public static List<DifficultySetting> Settings => settings ?? (settings = CreateSettings());

	public static string BasePreset => basePreset;

	public static string MatchId
	{
		get
		{
			EnsureState();
			return matchId;
		}
	}

	public static bool IsExactMatch
	{
		get
		{
			EnsureState();
			if (matchId != null)
			{
				return matchExact;
			}
			return false;
		}
	}

	private static void EnsureState()
	{
		if (values.Count == 0)
		{
			ResetToPreset(basePreset);
		}
	}

	public static Difficulty MatchDefinition()
	{
		string text = MatchId;
		if (text == null)
		{
			return null;
		}
		return Difficulty.Get(text);
	}

	public static string ExactMatchId()
	{
		if (!IsExactMatch)
		{
			return null;
		}
		return matchId;
	}

	private static void RefreshMatch()
	{
		matchId = null;
		matchExact = false;
		for (int num = Presets.Length - 1; num >= 0; num--)
		{
			if (Compare(Presets[num], out var equal) && equal)
			{
				matchId = Presets[num];
				matchExact = true;
				return;
			}
		}
		for (int num2 = Presets.Length - 1; num2 >= 0; num2--)
		{
			if (Compare(Presets[num2], out var _))
			{
				matchId = Presets[num2];
				break;
			}
		}
	}

	private static bool Compare(string presetId, out bool equal)
	{
		equal = true;
		foreach (DifficultySetting setting in Settings)
		{
			float num = PresetValue(setting, presetId);
			float value;
			float num2 = (values.TryGetValue(setting.id, out value) ? value : PresetValue(setting, basePreset));
			if (!DifficultySetting.SameValue(num2, num))
			{
				equal = false;
			}
			if (!setting.IsAtLeastAsHard(num2, num))
			{
				return false;
			}
		}
		return true;
	}

	public static string PlainTitle()
	{
		return LocHelper.GetLocalizedOrDefault("MainMenu", "difficulty_custom_title", "House Rules");
	}

	public static string PlainSubtitle()
	{
		return LocHelper.GetLocalizedOrDefault("MainMenu", "difficulty_custom_subtitle", "Custom Mode");
	}

	public static string DisplayTitle()
	{
		Difficulty difficulty = MatchDefinition();
		if (difficulty == null)
		{
			return PlainTitle();
		}
		if (!IsExactMatch)
		{
			return difficulty.GetTitle() + "+";
		}
		return difficulty.GetTitle();
	}

	public static string DisplaySubtitle()
	{
		Difficulty difficulty = MatchDefinition();
		if (difficulty == null)
		{
			return PlainSubtitle();
		}
		if (!IsExactMatch)
		{
			return difficulty.GetSubtitle() + "+";
		}
		return difficulty.GetSubtitle();
	}

	private static Difficulty PresetDefinition(string presetId)
	{
		return Difficulty.Get(NormalizePreset(presetId)) ?? Difficulty.Normal;
	}

	private static string NormalizePreset(string presetId)
	{
		if (Array.IndexOf(Presets, presetId) < 0)
		{
			return "normal";
		}
		return presetId;
	}

	public static float PresetValue(DifficultySetting setting, string presetId)
	{
		try
		{
			return setting.Sanitize(setting.get(PresetDefinition(presetId).rules));
		}
		catch (Exception arg)
		{
			if (brokenGetters.Add(setting.id ?? ""))
			{
				Debug.LogError($"[CustomDifficulty] Getter of setting '{setting.id}' threw: {arg}");
			}
			return setting.Sanitize(setting.min);
		}
	}

	public static void ResetToPreset(string presetId)
	{
		basePreset = NormalizePreset(presetId);
		values.Clear();
		foreach (DifficultySetting setting in Settings)
		{
			values[setting.id] = PresetValue(setting, basePreset);
		}
		EnforceFloors();
		Apply();
	}

	public static float GetValue(DifficultySetting setting)
	{
		if (values.Count == 0)
		{
			ResetToPreset(basePreset);
		}
		if (!values.TryGetValue(setting.id, out var value))
		{
			return PresetValue(setting, basePreset);
		}
		return value;
	}

	public static float SetValue(DifficultySetting setting, float value)
	{
		if (values.Count == 0)
		{
			ResetToPreset(basePreset);
		}
		values[setting.id] = setting.Sanitize(value);
		EnforceFloors();
		Apply();
		return values[setting.id];
	}

	private static void EnforceFloors()
	{
		foreach (DifficultySetting setting in Settings)
		{
			if (!string.IsNullOrEmpty(setting.notBelow) && values.TryGetValue(setting.id, out var value) && values.TryGetValue(setting.notBelow, out var value2) && value < value2)
			{
				values[setting.id] = setting.Sanitize(value2);
			}
		}
	}

	public static bool IsChanged(DifficultySetting setting)
	{
		return !Mathf.Approximately(GetValue(setting), PresetValue(setting, basePreset));
	}

	public static int ChangedCount()
	{
		int num = 0;
		foreach (DifficultySetting setting in Settings)
		{
			if (IsChanged(setting))
			{
				num++;
			}
		}
		return num;
	}

	public static DifficultyRules BuildRules()
	{
		if (values.Count == 0)
		{
			ResetToPreset(basePreset);
		}
		return Compose();
	}

	private static DifficultyRules Compose()
	{
		DifficultyRules difficultyRules = PresetDefinition(matchId ?? basePreset).rules.Clone();
		foreach (DifficultySetting setting in Settings)
		{
			if (values.TryGetValue(setting.id, out var value))
			{
				try
				{
					setting.set(difficultyRules, value);
				}
				catch (Exception arg)
				{
					Debug.LogError($"[CustomDifficulty] Setting '{setting.id}' threw: {arg}");
				}
			}
		}
		return difficultyRules;
	}

	private static void Apply()
	{
		RefreshMatch();
		Difficulty difficulty = Difficulty.Get("custom");
		if (difficulty != null)
		{
			difficulty.rules = Compose();
		}
	}

	public static string Export()
	{
		if (values.Count == 0)
		{
			ResetToPreset(basePreset);
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("PSD1").Append(':').Append(basePreset);
		foreach (DifficultySetting setting in Settings)
		{
			stringBuilder.Append(';').Append(setting.id).Append('=')
				.Append(DifficultySetting.Format(GetValue(setting)));
		}
		return stringBuilder.ToString();
	}

	public static string ExportForRun()
	{
		EnsureState();
		if (matchId != null)
		{
			basePreset = matchId;
		}
		return Export();
	}

	public static bool TryImport(string code)
	{
		if (string.IsNullOrWhiteSpace(code))
		{
			return false;
		}
		string text = code.Trim();
		string text2 = "PSD1:";
		if (!text.StartsWith(text2, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		string[] array = text.Substring(text2.Length).Split(';');
		if (array.Length == 0 || string.IsNullOrWhiteSpace(array[0]))
		{
			return false;
		}
		string text3 = NormalizePreset(array[0].Trim().ToLowerInvariant());
		Dictionary<string, float> dictionary = new Dictionary<string, float>();
		for (int i = 1; i < array.Length; i++)
		{
			int num = array[i].IndexOf('=');
			if (num > 0)
			{
				string key = array[i].Substring(0, num).Trim();
				if (float.TryParse(array[i].Substring(num + 1).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
				{
					dictionary[key] = result;
				}
			}
		}
		basePreset = text3;
		values.Clear();
		foreach (DifficultySetting setting in Settings)
		{
			values[setting.id] = (dictionary.TryGetValue(setting.id, out var value) ? setting.Sanitize(value) : PresetValue(setting, basePreset));
		}
		EnforceFloors();
		Apply();
		return true;
	}

	public static void LoadRun(string code)
	{
		try
		{
			if (!TryImport(code))
			{
				Debug.LogWarning(string.IsNullOrEmpty(code) ? "[CustomDifficulty] A custom difficulty run without a code, playing with Normal's rules" : ("[CustomDifficulty] Unreadable custom difficulty code, playing with Normal's rules: " + code));
				ResetToPreset("normal");
			}
		}
		catch (Exception ex)
		{
			Debug.LogError("[CustomDifficulty] Binding the run's custom difficulty failed, the rules stay as they were: " + ex);
		}
	}

	public static void LoadMenuState()
	{
		try
		{
			string text = ((NewGameData.Instance != null) ? NewGameData.Instance.customDifficultyCode : null);
			if (string.IsNullOrEmpty(text))
			{
				text = SaveFiles.IndexLoad("customDifficultyLast", "");
			}
			if (!TryImport(text))
			{
				ResetToPreset("normal");
			}
		}
		catch (Exception ex)
		{
			Debug.LogError("[CustomDifficulty] Loading the menu's custom difficulty failed: " + ex);
		}
	}

	public static void StoreMenuState()
	{
		string text = Export();
		if (NewGameData.Instance != null)
		{
			NewGameData.Instance.customDifficultyCode = text;
		}
		SaveFiles.IndexSave("customDifficultyLast", text);
	}

	private static Func<string> Text(string key, string english)
	{
		return () => LocHelper.GetLocalizedOrDefault("MainMenu", key, english);
	}

	private static List<Section> CreateSections()
	{
		return new List<Section>
		{
			new Section
			{
				id = "trade",
				label = Text("difficulty_section_trade", "Trade")
			},
			new Section
			{
				id = "rent",
				label = Text("difficulty_section_rent", "Rent and Services")
			},
			new Section
			{
				id = "property",
				label = Text("difficulty_section_property", "Property")
			},
			new Section
			{
				id = "reputation",
				label = Text("difficulty_section_reputation", "Reputation and Favor")
			},
			new Section
			{
				id = "security",
				label = Text("difficulty_section_security", "Security")
			},
			new Section
			{
				id = "assistance",
				label = Text("difficulty_section_assistance", "Assistance")
			}
		};
	}

	private static DifficultySetting Slider(string id, string section, float min, float max, float step, DifficultySetting.Harder harder, Func<string> label, Func<string> tooltip, Func<DifficultyRules, float> get, Action<DifficultyRules, float> set)
	{
		return new DifficultySetting
		{
			id = id,
			section = section,
			kind = DifficultySetting.Kind.Slider,
			min = min,
			max = max,
			step = step,
			harder = harder,
			label = label,
			tooltip = tooltip,
			get = get,
			set = set
		};
	}

	private static DifficultySetting Toggle(string id, string section, DifficultySetting.Harder harder, Func<string> label, Func<string> tooltip, Func<DifficultyRules, bool> get, Action<DifficultyRules, bool> set)
	{
		return new DifficultySetting
		{
			id = id,
			section = section,
			kind = DifficultySetting.Kind.Toggle,
			min = 0f,
			max = 1f,
			step = 1f,
			harder = harder,
			label = label,
			tooltip = tooltip,
			get = (DifficultyRules r) => (!get(r)) ? 0f : 1f,
			set = delegate(DifficultyRules r, float v)
			{
				set(r, v >= 0.5f);
			}
		};
	}

	private static int Whole(float value)
	{
		return Mathf.RoundToInt(value);
	}

	private static DifficultySetting NotBelow(string otherId, DifficultySetting setting)
	{
		setting.notBelow = otherId;
		return setting;
	}

	private static float Rate(float percent)
	{
		return (float)(Math.Round(percent, 3) / 100.0);
	}

	private static float Growth(float percent)
	{
		return (float)(1.0 + Math.Round(percent, 3) / 100.0);
	}

	private static float Percent(float rate)
	{
		return (float)Math.Round((double)rate * 100.0, 3);
	}

	private static float GrowthPercent(float factor)
	{
		return (float)Math.Round(((double)factor - 1.0) * 100.0, 3);
	}

	private static List<DifficultySetting> CreateSettings()
	{
		return new List<DifficultySetting>
		{
			Slider("retail_markup", "trade", 0f, 30f, 1f, DifficultySetting.Harder.Lower, Text("difficulty_setting_retail_markup", "Retail markup (%)"), null, (DifficultyRules r) => r.retailMarkup, delegate(DifficultyRules r, float v)
			{
				r.retailMarkup = Whole(v);
			}),
			Slider("supplier_markup", "trade", 0.5f, 4f, 0.25f, DifficultySetting.Harder.Higher, Text("difficulty_setting_supplier_markup", "Supplier markup (multiplier)"), null, (DifficultyRules r) => r.supplierMarkupMultiplier, delegate(DifficultyRules r, float v)
			{
				r.supplierMarkupMultiplier = v;
			}),
			Slider("retired_supplier_markup", "trade", 0f, 60f, 5f, DifficultySetting.Harder.Higher, Text("difficulty_setting_retired_supplier_markup", "Retired merchants' markup (%)"), null, (DifficultyRules r) => r.retiredSupplierMarkup, delegate(DifficultyRules r, float v)
			{
				r.retiredSupplierMarkup = Whole(v);
			}),
			Slider("clearance_discount", "trade", 0f, 40f, 1f, DifficultySetting.Harder.Higher, Text("difficulty_setting_clearance_discount", "Clearance discount (%)"), null, (DifficultyRules r) => r.merchantDiscount, delegate(DifficultyRules r, float v)
			{
				int num = Whole(v);
				if (num != r.merchantDiscount)
				{
					r.streetDealerDiscount = num;
				}
				r.merchantDiscount = num;
			}),
			Slider("contraband_markup", "trade", 0.5f, 2f, 0.05f, DifficultySetting.Harder.Lower, Text("difficulty_setting_contraband_markup", "Contraband markups (multiplier)"), null, (DifficultyRules r) => r.contrabandMarkupMultiplier, delegate(DifficultyRules r, float v)
			{
				r.contrabandMarkupMultiplier = v;
			}),
			Slider("inventor_markup", "trade", 0f, 150f, 5f, DifficultySetting.Harder.Higher, Text("difficulty_setting_inventor_markup", "Dr. Jackson's markup (%)"), null, (DifficultyRules r) => r.inventorMarkup, delegate(DifficultyRules r, float v)
			{
				r.inventorMarkup = Whole(v);
			}),
			Slider("upgrade_prices", "trade", 0.5f, 3f, 0.05f, DifficultySetting.Harder.Higher, Text("difficulty_setting_upgrade_prices", "Wild's Network prices (multiplier)"), null, (DifficultyRules r) => r.upgradePriceMultiplier, delegate(DifficultyRules r, float v)
			{
				r.upgradePriceMultiplier = v;
			}),
			Slider("starting_rent", "rent", 50f, 1000f, 10f, DifficultySetting.Harder.Higher, Text("difficulty_setting_starting_rent", "Starting rent"), Text("difficulty_setting_starting_rent_tip", "The weekly rent at the start of the run. Some specializations add their own modifier."), (DifficultyRules r) => r.startingRent, delegate(DifficultyRules r, float v)
			{
				r.startingRent = Whole(v);
			}),
			Slider("rent_increase", "rent", 0f, 20f, 0.5f, DifficultySetting.Harder.Higher, Text("difficulty_setting_rent_increase", "Rent increase (%)"), null, (DifficultyRules r) => GrowthPercent(r.rentIncreaseMultiplier), delegate(DifficultyRules r, float v)
			{
				r.rentIncreaseMultiplier = Growth(v);
			}),
			Toggle("landlord_grace", "rent", DifficultySetting.Harder.Lower, Text("difficulty_setting_landlord_grace", "Start with Rent Grace"), Text("difficulty_setting_landlord_grace_tip", "Allows you to miss one rent payment and pay it together with the next."), (DifficultyRules r) => r.landlordGraceOwnedAtStart, delegate(DifficultyRules r, bool v)
			{
				r.landlordGraceOwnedAtStart = v;
			}),
			Slider("service_cost", "rent", 0.5f, 3f, 0.05f, DifficultySetting.Harder.Higher, Text("difficulty_setting_service_cost", "Nightly service fees (multiplier)"), null, (DifficultyRules r) => r.serviceCostMultiplier, delegate(DifficultyRules r, float v)
			{
				r.serviceCostMultiplier = v;
			}),
			Slider("vendor_permit_fee", "rent", 0f, 10000f, 100f, DifficultySetting.Harder.Higher, Text("difficulty_setting_vendor_permit_fee", "Vendor permit price"), null, (DifficultyRules r) => r.vendorPermitFee, delegate(DifficultyRules r, float v)
			{
				r.vendorPermitFee = Whole(v);
			}),
			Slider("permit_bribe", "rent", 0.5f, 3f, 0.25f, DifficultySetting.Harder.Higher, Text("difficulty_setting_permit_bribe", "Permit official's bribe (multiplier)"), null, (DifficultyRules r) => r.permitBribeMultiplier, delegate(DifficultyRules r, float v)
			{
				r.permitBribeMultiplier = v;
			}),
			Slider("property_price", "property", 6000f, 100000f, 1000f, DifficultySetting.Harder.Higher, Text("difficulty_setting_property_price", "Property price"), null, (DifficultyRules r) => r.propertyBasePrice, delegate(DifficultyRules r, float v)
			{
				r.propertyBasePrice = Whole(v);
			}),
			Slider("property_increase_start_day", "property", 10f, 150f, 5f, DifficultySetting.Harder.Lower, Text("difficulty_setting_property_increase_start_day", "Day the property price starts rising"), null, (DifficultyRules r) => r.propertyPriceIncreaseStartDay, delegate(DifficultyRules r, float v)
			{
				r.propertyPriceIncreaseStartDay = Whole(v);
			}),
			Slider("property_increase_per_day", "property", 0f, 400f, 5f, DifficultySetting.Harder.Higher, Text("difficulty_setting_property_increase_per_day", "Property price rise per day"), null, (DifficultyRules r) => r.propertyPriceIncreasePerDay, delegate(DifficultyRules r, float v)
			{
				r.propertyPriceIncreasePerDay = Whole(v);
			}),
			NotBelow("property_price", Slider("property_max_price", "property", 6000f, 200000f, 1000f, DifficultySetting.Harder.Higher, Text("difficulty_setting_property_max_price", "Maximum property price"), null, (DifficultyRules r) => r.propertyBasePrice + r.propertyPriceIncreaseCap, delegate(DifficultyRules r, float v)
			{
				r.propertyPriceIncreaseCap = Mathf.Max(0, Whole(v) - r.propertyBasePrice);
			})),
			Slider("mortgage_interest", "property", 0f, 200f, 5f, DifficultySetting.Harder.Higher, Text("difficulty_setting_mortgage_interest", "Mortgage interest (%)"), Text("difficulty_setting_mortgage_interest_tip", "The annual interest rate on the loan shark's mortgage for the store."), (DifficultyRules r) => r.mortgageInterestRate, delegate(DifficultyRules r, float v)
			{
				r.mortgageInterestRate = Whole(v);
			}),
			Slider("mortgage_weeks", "property", 4f, 24f, 1f, DifficultySetting.Harder.Lower, Text("difficulty_setting_mortgage_weeks", "Mortgage length (weeks)"), null, (DifficultyRules r) => r.mortgageWeeks, delegate(DifficultyRules r, float v)
			{
				r.mortgageWeeks = Whole(v);
			}),
			Slider("mortgage_down_payment", "property", 5f, 50f, 2.5f, DifficultySetting.Harder.Higher, Text("difficulty_setting_mortgage_down_payment", "Mortgage down payment (%)"), Text("difficulty_setting_mortgage_down_payment_tip", "The share of the property price paid up front. The mortgage is offered once you hold twice that amount."), (DifficultyRules r) => Percent(r.mortgageDownPaymentShare), delegate(DifficultyRules r, float v)
			{
				r.mortgageDownPaymentShare = Rate(v);
			}),
			Slider("reputation_gain", "reputation", 0.25f, 2f, 0.05f, DifficultySetting.Harder.Lower, Text("difficulty_setting_reputation_gain", "Reputation gains (multiplier)"), null, (DifficultyRules r) => r.reputationGainMultiplier, delegate(DifficultyRules r, float v)
			{
				r.reputationGainMultiplier = v;
			}),
			Slider("reputation_loss", "reputation", 0.25f, 3f, 0.05f, DifficultySetting.Harder.Higher, Text("difficulty_setting_reputation_loss", "Reputation losses (multiplier)"), null, (DifficultyRules r) => r.reputationLossMultiplier, delegate(DifficultyRules r, float v)
			{
				r.reputationLossMultiplier = v;
			}),
			Slider("appraisal_gain", "reputation", 0.25f, 2f, 0.05f, DifficultySetting.Harder.Lower, Text("difficulty_setting_appraisal_gain", "Appraiser Board progress gains (multiplier)"), null, (DifficultyRules r) => r.appraisalProgressGainMultiplier, delegate(DifficultyRules r, float v)
			{
				r.appraisalProgressGainMultiplier = v;
			}),
			Slider("appraisal_loss", "reputation", 0.25f, 3f, 0.05f, DifficultySetting.Harder.Higher, Text("difficulty_setting_appraisal_loss", "Appraiser Board progress losses (multiplier)"), null, (DifficultyRules r) => r.appraisalProgressLossMultiplier, delegate(DifficultyRules r, float v)
			{
				r.appraisalProgressLossMultiplier = v;
			}),
			Slider("wild_favor_gain", "reputation", 0f, 3f, 0.05f, DifficultySetting.Harder.Lower, Text("difficulty_setting_wild_favor_gain", "Wild's favor gains (multiplier)"), Text("difficulty_setting_wild_favor_gain_tip", "Scales the favor earned from trades and from the fees of Wild's services."), (DifficultyRules r) => r.wildFavorGainMultiplier, delegate(DifficultyRules r, float v)
			{
				r.wildFavorGainMultiplier = v;
			}),
			Toggle("trade_favor", "reputation", DifficultySetting.Harder.Lower, Text("difficulty_setting_trade_favor", "Earn Wild's favor from trading"), null, (DifficultyRules r) => r.tradeFavorRate > 0f, delegate(DifficultyRules r, bool v)
			{
				if (!v)
				{
					r.tradeFavorRate = 0f;
				}
				else if (r.tradeFavorRate <= 0f)
				{
					r.tradeFavorRate = Difficulty.Normal.rules.tradeFavorRate;
				}
			}),
			Slider("crime_gain", "security", 0.25f, 3f, 0.05f, DifficultySetting.Harder.Higher, Text("difficulty_setting_crime_gain", "Suspected crime gained (multiplier)"), null, (DifficultyRules r) => r.crimeGainMultiplier, delegate(DifficultyRules r, float v)
			{
				r.crimeGainMultiplier = v;
			}),
			Slider("evidence_gain", "security", 0.25f, 3f, 0.05f, DifficultySetting.Harder.Higher, Text("difficulty_setting_evidence_gain", "Investigation speed (multiplier)"), null, (DifficultyRules r) => r.evidenceGainMultiplier, delegate(DifficultyRules r, float v)
			{
				r.evidenceGainMultiplier = v;
			}),
			Slider("inspector_bribe", "security", 0.5f, 3f, 0.25f, DifficultySetting.Harder.Higher, Text("difficulty_setting_inspector_bribe", "Inspector's bribe cost (multiplier)"), null, (DifficultyRules r) => r.inspectorBribeMultiplier, delegate(DifficultyRules r, float v)
			{
				r.inspectorBribeMultiplier = v;
			}),
			Slider("aug_kill_presence_drop", "security", 0f, 40f, 1f, DifficultySetting.Harder.Lower, Text("difficulty_setting_aug_kill_presence_drop", "Aug population removed per Aug shot"), null, (DifficultyRules r) => r.augKillPresenceDrop, delegate(DifficultyRules r, float v)
			{
				r.augKillPresenceDrop = Whole(v);
			}),
			Slider("aug_left_alive_presence_rise", "security", 0f, 30f, 1f, DifficultySetting.Harder.Higher, Text("difficulty_setting_aug_left_alive_presence_rise", "Aug population added per Aug that gets away"), null, (DifficultyRules r) => r.augLeftAlivePresenceRise, delegate(DifficultyRules r, float v)
			{
				r.augLeftAlivePresenceRise = Whole(v);
			}),
			Toggle("aug_warning", "security", DifficultySetting.Harder.Lower, Text("difficulty_setting_aug_warning", "Warning the night before an Aug visit"), null, (DifficultyRules r) => r.augWarning, delegate(DifficultyRules r, bool v)
			{
				r.augWarning = v;
			}),
			Toggle("aug_game_over", "security", DifficultySetting.Harder.Higher, Text("difficulty_setting_aug_game_over", "Game over when the Aug population reaches 100"), null, (DifficultyRules r) => r.augGameOverAtFullPresence, delegate(DifficultyRules r, bool v)
			{
				r.augGameOverAtFullPresence = v;
			}),
			Toggle("wild_bailout", "assistance", DifficultySetting.Harder.Lower, Text("difficulty_setting_wild_bailout", "Wild's bailout"), Text("difficulty_setting_wild_bailout_tip", "Wild sends help, one time only, if your wealth keeps falling."), (DifficultyRules r) => r.wildBailout, delegate(DifficultyRules r, bool v)
			{
				r.wildBailout = v;
			}),
			Toggle("wild_reminders", "assistance", DifficultySetting.Harder.Lower, Text("difficulty_setting_wild_reminders", "Joe Wild's reminder visits"), null, (DifficultyRules r) => r.wildReminders, delegate(DifficultyRules r, bool v)
			{
				r.wildReminders = v;
			}),
			Toggle("display_case_tip", "assistance", DifficultySetting.Harder.Lower, Text("difficulty_setting_display_case_tip", "Display case timing tip"), null, (DifficultyRules r) => r.displayCaseTip, delegate(DifficultyRules r, bool v)
			{
				r.displayCaseTip = v;
			}),
			Toggle("event_end_countdown", "assistance", DifficultySetting.Harder.Lower, Text("difficulty_setting_event_end_countdown", "Show when news events end"), null, (DifficultyRules r) => r.eventEndCountdown, delegate(DifficultyRules r, bool v)
			{
				r.eventEndCountdown = v;
			})
		};
	}
}
