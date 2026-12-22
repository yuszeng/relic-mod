using System;
using System.Collections.Generic;

public class GameEnding
{
	public string id;

	public string source;

	public Func<string> titleProvider;

	public Func<string> descriptionProvider;

	public bool victory;

	public Action onTriggered;

	private static List<GameEnding> vanilla;

	private static readonly List<GameEnding> modded = new List<GameEnding>();

	public bool IsMod => source != null;

	public string GetTitle()
	{
		return Resolve(titleProvider);
	}

	public string GetDescription()
	{
		return Resolve(descriptionProvider);
	}

	public void RunOnTriggered()
	{
		if (onTriggered == null)
		{
			return;
		}
		try
		{
			onTriggered();
		}
		catch (Exception arg)
		{
			Debug.LogError($"[GameEnding] onTriggered of '{id}' threw: {arg}");
		}
	}

	private string Resolve(Func<string> provider)
	{
		if (provider == null)
		{
			return "";
		}
		try
		{
			return provider() ?? "";
		}
		catch (Exception arg)
		{
			Debug.LogError($"[GameEnding] Text provider of '{id}' threw: {arg}");
			return "";
		}
	}

	public static List<GameEnding> GetAll()
	{
		List<GameEnding> list = new List<GameEnding>(Vanilla());
		list.AddRange(modded);
		return list;
	}

	public static GameEnding Get(string id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return null;
		}
		foreach (GameEnding item in modded)
		{
			if (item.id == id)
			{
				return item;
			}
		}
		foreach (GameEnding item2 in Vanilla())
		{
			if (item2.id == id)
			{
				return item2;
			}
		}
		return null;
	}

	public static bool IsVanillaId(string id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return false;
		}
		foreach (GameEnding item in Vanilla())
		{
			if (item.id == id)
			{
				return true;
			}
		}
		return false;
	}

	public static void Register(GameEnding ending)
	{
		if (ending == null || string.IsNullOrEmpty(ending.id))
		{
			Debug.LogError("[GameEnding] An ending needs an id");
			return;
		}
		if (string.IsNullOrEmpty(ending.source))
		{
			Debug.LogError("[GameEnding] Mod ending '" + ending.id + "' needs its mod id as source");
			return;
		}
		if (IsVanillaId(ending.id))
		{
			Debug.LogError("[GameEnding] '" + ending.id + "' is a vanilla ending id; pick another (prefix it with the mod id)");
			return;
		}
		modded.RemoveAll((GameEnding e) => e.id == ending.id);
		modded.Add(ending);
	}

	public static int RemoveMod(string modId)
	{
		if (string.IsNullOrEmpty(modId))
		{
			return 0;
		}
		return modded.RemoveAll((GameEnding e) => e.source == modId);
	}

	private static List<GameEnding> Vanilla()
	{
		if (vanilla != null)
		{
			return vanilla;
		}
		vanilla = new List<GameEnding>
		{
			Define("rent", "mech_end_rent_reason", "mech_end_rent_desc"),
			Define("arrest", "mech_end_arrest_reason", "mech_end_arrest_desc"),
			Define("execution", "mech_end_execution_reason", "mech_end_execution_desc"),
			Define("buyout", "mech_end_buyout_reason", "mech_end_buyout_desc", victory: true),
			Define("buyout_mortgage", "mech_end_buyout_reason", "mech_end_buyout_mortgage_desc", victory: true),
			Define("repo", "mech_end_repo_reason", "mech_end_repo_desc"),
			Define("mob", "mech_end_mob_reason", "mech_end_mob_desc"),
			Define("sec", "mech_end_sec_reason", "mech_end_sec_desc"),
			Define("hitman", "mech_end_hitman_reason", "mech_end_hitman_desc"),
			Define("sentinel", "mech_end_sentinel_reason", "mech_end_sentinel_desc"),
			Define("bombed", "mech_end_bombed_reason", "mech_end_bombed_desc"),
			Define("lou_bombed", "mech_end_bombed_reason", "mech_end_lou_bombed_desc"),
			Define("lou_bombed_debt", "mech_end_bombed_reason", "mech_end_lou_debt_desc"),
			Define("cartel_retired", "mech_end_cartel_retired_reason", "mech_end_cartel_retired_desc"),
			Define("vendor_permit", "mech_end_vendor_permit_reason", "mech_end_vendor_permit_desc"),
			Define("aug", "mech_end_aug_reason", "mech_end_aug_desc"),
			Define("reactor", "mech_end_reactor_reason", "mech_end_reactor_desc")
		};
		return vanilla;
	}

	private static GameEnding Define(string id, string titleKey, string descriptionKey, bool victory = false)
	{
		return new GameEnding
		{
			id = id,
			titleProvider = () => LocHelper.GetLocalizedMechanic(titleKey),
			descriptionProvider = () => LocHelper.GetLocalizedMechanic(descriptionKey),
			victory = victory
		};
	}
}
