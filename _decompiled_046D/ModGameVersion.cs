using System;
using System.Collections.Generic;
using System.Linq;

public static class ModGameVersion
{
	public enum Match
	{
		Yes,
		No,
		Legacy,
		Invalid
	}

	public static string Current => "1.0.1.5";

	public static int[] Parse(string version)
	{
		List<int> list = new List<int>();
		string text = (version ?? "").Trim();
		int i;
		for (i = 0; i < text.Length && (char.IsDigit(text[i]) || text[i] == '.'); i++)
		{
		}
		string[] array = text.Substring(0, i).Split('.');
		foreach (string text2 in array)
		{
			if (text2.Length != 0)
			{
				list.Add(int.TryParse(text2, out var result) ? result : int.MaxValue);
			}
		}
		return list.ToArray();
	}

	public static int Compare(string a, string b)
	{
		return Compare(Parse(a), Parse(b), int.MaxValue);
	}

	public static bool IsAtLeast(string version)
	{
		int[] array = Parse(version);
		if (array.Length != 0)
		{
			return Compare(Parse(Current), array, int.MaxValue) >= 0;
		}
		return false;
	}

	public static Match Check(string entry)
	{
		return Check(entry, Current);
	}

	public static Match Check(string entry, string gameVersion)
	{
		string text = (entry ?? "").Trim();
		int[] array = Parse(gameVersion);
		if (text.Length == 0 || array.Length == 0)
		{
			return Match.Invalid;
		}
		if (text.EndsWith("+", StringComparison.Ordinal))
		{
			return Match.Invalid;
		}
		int num = text.IndexOf('-');
		if (num > 0)
		{
			string text2 = text.Substring(num + 1).Trim();
			if (text2.Length > 0 && (char.IsDigit(text2[0]) || text2[0] == '*'))
			{
				int[] array2 = Parse(text.Substring(0, num));
				int[] array3 = Parse(StripWildcard(text2));
				if (array2.Length == 0 || array3.Length == 0)
				{
					return Match.Invalid;
				}
				if (Compare(array2, array3, array3.Length) > 0)
				{
					return Match.Invalid;
				}
				if (array3[0] == 0)
				{
					return Match.Legacy;
				}
				if (Compare(array, array2, int.MaxValue) < 0 || Compare(array, array3, array3.Length) > 0)
				{
					return Match.No;
				}
				return Match.Yes;
			}
		}
		int[] array4 = Parse(StripWildcard(text));
		if (array4.Length == 0)
		{
			return Match.Invalid;
		}
		if (array4[0] == 0)
		{
			return Match.Legacy;
		}
		if (!IsPrefix(array4, array) && !IsPrefix(array, array4))
		{
			return Match.No;
		}
		return Match.Yes;
	}

	public static bool NeedsWarning(IEnumerable<string> entries)
	{
		bool result = false;
		using IEnumerator<string> enumerator = (entries ?? Enumerable.Empty<string>()).GetEnumerator();
		while (enumerator.MoveNext())
		{
			switch (Check(enumerator.Current))
			{
			case Match.Yes:
				return false;
			case Match.No:
			case Match.Invalid:
				result = true;
				break;
			}
		}
		return result;
	}

	public static string Describe(string entry)
	{
		return Check(entry) switch
		{
			Match.Yes => entry + " (covers " + Current + ")", 
			Match.No => entry + " (does not cover " + Current + ")", 
			Match.Legacy => entry + " (pre-1.0 numbering, ignored)", 
			_ => entry + " (not a version or a closed range; open-ended ranges are not accepted)", 
		};
	}

	private static string StripWildcard(string text)
	{
		string text2 = text.Trim();
		while (text2.EndsWith("*", StringComparison.Ordinal) || text2.EndsWith(".", StringComparison.Ordinal))
		{
			text2 = text2.Substring(0, text2.Length - 1);
		}
		return text2;
	}

	private static bool IsPrefix(int[] prefix, int[] of)
	{
		if (prefix.Length > of.Length)
		{
			return false;
		}
		for (int i = 0; i < prefix.Length; i++)
		{
			if (prefix[i] != of[i])
			{
				return false;
			}
		}
		return true;
	}

	private static int Compare(int[] a, int[] b, int depth)
	{
		int num = Math.Min(Math.Max(a.Length, b.Length), depth);
		for (int i = 0; i < num; i++)
		{
			int num2 = ((i < a.Length) ? a[i] : 0);
			int num3 = ((i < b.Length) ? b[i] : 0);
			if (num2 != num3)
			{
				if (num2 >= num3)
				{
					return 1;
				}
				return -1;
			}
		}
		return 0;
	}
}
