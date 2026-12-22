using System;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

public class DifficultySetting
{
	public enum Kind
	{
		Slider,
		Toggle
	}

	public enum Harder
	{
		Higher,
		Lower
	}

	public string id;

	public string section;

	public Kind kind;

	public float min;

	public float max;

	public float step = 1f;

	public Harder harder;

	public string notBelow;

	public Func<string> label;

	public Func<string> tooltip;

	public Func<DifficultyRules, float> get;

	public Action<DifficultyRules, float> set;

	private const float COMPARE_TOLERANCE = 0.0005f;

	private static readonly Regex GROUPED_THOUSANDS = new Regex("^\\d{1,3}([,. \u00a0]\\d{3})+$");

	public int StepCount
	{
		get
		{
			if (kind != Kind.Toggle)
			{
				return Mathf.Max(1, Mathf.RoundToInt((max - min) / SafeStep));
			}
			return 1;
		}
	}

	private float SafeStep
	{
		get
		{
			if (!(step > 0f))
			{
				return 1f;
			}
			return step;
		}
	}

	public float Sanitize(float value)
	{
		if (float.IsNaN(value) || float.IsInfinity(value))
		{
			value = min;
		}
		if (kind == Kind.Toggle)
		{
			if (!(value >= 0.5f))
			{
				return 0f;
			}
			return 1f;
		}
		double num = Math.Max(min, Math.Min(max, value));
		double val = (double)min + Math.Round((num - (double)min) / (double)SafeStep) * (double)SafeStep;
		val = Math.Max(min, Math.Min(max, val));
		return (float)Math.Round(val, 3);
	}

	public static bool SameValue(float a, float b)
	{
		return Mathf.Abs(a - b) <= 0.0005f;
	}

	public bool IsAtLeastAsHard(float value, float reference)
	{
		if (harder != 0)
		{
			return value <= reference + 0.0005f;
		}
		return value >= reference - 0.0005f;
	}

	public int ToStepIndex(float value)
	{
		return Mathf.Clamp(Mathf.RoundToInt((Sanitize(value) - min) / SafeStep), 0, StepCount);
	}

	public float FromStepIndex(float index)
	{
		return Sanitize(min + (float)Mathf.RoundToInt(index) * SafeStep);
	}

	public static string Format(float value)
	{
		return value.ToString("0.###", CultureInfo.InvariantCulture);
	}

	public static bool TryParse(string text, out float value)
	{
		value = 0f;
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		return float.TryParse(text.Trim().Replace(',', '.').Replace("%", "")
			.Replace("x", "")
			.Replace("X", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
	}

	public bool TryParseInput(string text, out float value)
	{
		if (kind == Kind.Slider && step >= 1f && Mathf.Approximately(step, Mathf.Round(step)) && Mathf.Approximately(min, Mathf.Round(min)) && !string.IsNullOrWhiteSpace(text))
		{
			string text2 = text.Trim().Replace("%", "");
			if (GROUPED_THOUSANDS.IsMatch(text2))
			{
				return float.TryParse(text2.Replace(",", "").Replace(".", "").Replace(" ", "")
					.Replace("\u00a0", ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
			}
		}
		return TryParse(text, out value);
	}
}
