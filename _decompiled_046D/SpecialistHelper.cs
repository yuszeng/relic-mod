using System;
using System.Collections.Generic;

public static class SpecialistHelper
{
	public const int FIRST_UNLOCK_PRICE_PERCENT = 200;

	public const int FIRST_UNLOCK_PRICE_STEP_PERCENT = 100;

	public const int APPRAISAL_JOIN_PRICE_PERCENT = 300;

	public const string GROUP_WATER = "water";

	public const string GROUP_FARMER = "farmer";

	public const string GROUP_GUNSMITH = "gunsmith";

	public const string GROUP_CHEMIST = "chemist";

	public const string GROUP_RANCHER = "rancher";

	public const string GROUP_AQUACULTURE = "aquaculture";

	public const string GROUP_JUNKER = "junker";

	public const string GROUP_MARKETPLACE = "marketplace";

	public const string GROUP_INSPECTION = "inspection";

	public const string GROUP_UNDERGROUND_EXCHANGE = "underground_exchange";

	public const string GROUP_WINEMAKER = "winemaker";

	private static readonly NewGameData.StartType[] Apprentice = new NewGameData.StartType[2]
	{
		NewGameData.StartType.APPRENTICE,
		NewGameData.StartType.ROCK_BOTTOM
	};

	public static readonly Dictionary<string, NewGameData.StartType[]> GroupOwners = new Dictionary<string, NewGameData.StartType[]>
	{
		{
			"water",
			new NewGameData.StartType[4]
			{
				NewGameData.StartType.WATER_MERCHANT,
				NewGameData.StartType.DRUG_DEALER,
				NewGameData.StartType.FARMER,
				NewGameData.StartType.AQUAFARMER
			}
		},
		{
			"farmer",
			new NewGameData.StartType[1] { NewGameData.StartType.FARMER }
		},
		{
			"gunsmith",
			new NewGameData.StartType[1] { NewGameData.StartType.GUNSMITH }
		},
		{
			"chemist",
			new NewGameData.StartType[1] { NewGameData.StartType.DRUG_DEALER }
		},
		{
			"rancher",
			new NewGameData.StartType[1] { NewGameData.StartType.RANCHER }
		},
		{
			"aquaculture",
			new NewGameData.StartType[1] { NewGameData.StartType.AQUAFARMER }
		},
		{
			"junker",
			new NewGameData.StartType[1] { NewGameData.StartType.SCAV }
		},
		{ "marketplace", Apprentice },
		{ "inspection", Apprentice },
		{
			"underground_exchange",
			new NewGameData.StartType[1] { NewGameData.StartType.FENCE }
		},
		{
			"winemaker",
			new NewGameData.StartType[0]
		}
	};

	public static readonly Dictionary<string, string> UpgradeGroups = new Dictionary<string, string>
	{
		{ "WATER_TRADER", "water" },
		{ "GUTTERFLOW_TAP", "water" },
		{ "RUSTWATER_TAP", "water" },
		{ "RETIRED_FARMER", "farmer" },
		{ "PLANT_DNA", "farmer" },
		{ "RETIRED_GUNSMITH", "gunsmith" },
		{ "GUN_PERMIT_I", "gunsmith" },
		{ "GUN_PERMIT_II", "gunsmith" },
		{ "GUN_PERMIT_III", "gunsmith" },
		{ "AMMO_RELOADING", "gunsmith" },
		{ "RETIRED_CHEMIST", "chemist" },
		{ "RETIRED_RANCHER", "rancher" },
		{ "AQUACULTURE", "aquaculture" },
		{ "AQUACULTURE_II", "aquaculture" },
		{ "RUINED_MACHINE_UNLOCK", "junker" },
		{ "RUINED_MACHINE1", "junker" },
		{ "RUINED_MACHINE2", "junker" },
		{ "RUINED_MACHINE3", "junker" },
		{ "MARKETPLACE_REQUESTS", "marketplace" },
		{ "COUNTERFEIT_SPOTTING", "inspection" },
		{ "UNDERGROUND_EXCHANGE_ACCESS", "underground_exchange" },
		{ "WINEMAKER", "winemaker" }
	};

	public const string VISUAL_INSPECTION_CLIENT_ID = "mentor_visual_inspection";

	public const string EXCHANGE_CLIENT_ID = "janitorUEIntroduction";

	public const string EXCHANGE_FENCE_CLIENT_ID = "janitorUEIntroductionFence";

	public static bool IsActive()
	{
		if (PlayerStore.Instance != null && PlayerStore.Instance.startingPerks != null)
		{
			return StartingPerk.IsSpecialist();
		}
		return false;
	}

	private static bool IsProfession(NewGameData.StartType[] professions)
	{
		return Array.IndexOf(professions, PlayerStore.Instance.startType) >= 0;
	}

	private static bool IsBought(string upgradeId)
	{
		Dictionary<string, NetworkUpgrade> dictionary = PlayerStore.Instance?.networkUpgrade;
		if (dictionary != null && dictionary.TryGetValue(upgradeId, out var value))
		{
			return value.IsUnlocked();
		}
		return false;
	}

	public static bool IsOwnGroup(string group)
	{
		if (group != null && GroupOwners.TryGetValue(group, out var value))
		{
			return IsProfession(value);
		}
		return false;
	}

	public static bool IsGroupOpened(string group)
	{
		foreach (KeyValuePair<string, string> upgradeGroup in UpgradeGroups)
		{
			if (upgradeGroup.Value == group && IsBought(upgradeGroup.Key))
			{
				return true;
			}
		}
		return false;
	}

	public static int CountOutsideGroupsOpened()
	{
		HashSet<string> hashSet = new HashSet<string>();
		foreach (KeyValuePair<string, string> upgradeGroup in UpgradeGroups)
		{
			if (!hashSet.Contains(upgradeGroup.Value) && !IsOwnGroup(upgradeGroup.Value) && (!(upgradeGroup.Value == "underground_exchange") || !StartingPerk.IsSawyerCrew()) && IsBought(upgradeGroup.Key))
			{
				hashSet.Add(upgradeGroup.Value);
			}
		}
		return hashSet.Count;
	}

	public static int GetPricePercent(string upgradeId)
	{
		if (upgradeId == null || !IsActive())
		{
			return 100;
		}
		if (!UpgradeGroups.TryGetValue(upgradeId, out var value))
		{
			return 100;
		}
		if (IsOwnGroup(value) || IsGroupOpened(value))
		{
			return 100;
		}
		return 200 + 100 * CountOutsideGroupsOpened();
	}

	public static bool IsUpgradeHidden(string upgradeId)
	{
		if (upgradeId == "UNDERGROUND_EXCHANGE_ACCESS")
		{
			if (!IsActive() || PlayerStore.Instance.startType == NewGameData.StartType.FENCE)
			{
				return true;
			}
			if (PlayerStore.Instance.storeClientData.isSawyerDead)
			{
				return !IsBought(upgradeId);
			}
			return false;
		}
		if (upgradeId == "COUNTERFEIT_SPOTTING")
		{
			if (IsActive())
			{
				return IsProfession(Apprentice);
			}
			return true;
		}
		return false;
	}

	public static bool CanInspectVisually()
	{
		if (IsActive() && !IsProfession(Apprentice))
		{
			return IsBought("COUNTERFEIT_SPOTTING");
		}
		return true;
	}

	public static bool CanUseExchange()
	{
		if (IsActive() && PlayerStore.Instance.startType != NewGameData.StartType.FENCE)
		{
			return IsBought("UNDERGROUND_EXCHANGE_ACCESS");
		}
		return true;
	}

	public static bool CanGetBlackLamp()
	{
		return CanUseExchange();
	}

	public static int GetAppraisalJoinPricePercent()
	{
		if (!IsActive() || IsProfession(Apprentice))
		{
			return 100;
		}
		return 300;
	}

	public static bool IsClientBlocked(string clientId)
	{
		if (clientId == null || !IsActive())
		{
			return false;
		}
		switch (clientId)
		{
		case "mentor_visual_inspection":
			return !IsProfession(Apprentice);
		case "janitorUEIntroduction":
		case "janitorUEIntroductionFence":
			return PlayerStore.Instance.startType != NewGameData.StartType.FENCE;
		default:
			return false;
		}
	}

	public static bool IsInspectionBought()
	{
		return IsBought("COUNTERFEIT_SPOTTING");
	}

	public static void UnlockExchange()
	{
		PlayerStore.Instance.exchangeManager.isExchangeUnlocked = true;
		GraphUtils.EmporiumTryAdd(EmporiumEntry.Instance.backInvinvElement, DirectoryMaster.Item("exchange_directive"));
	}

	public static void GiveSawyerCrewExchange()
	{
		if (IsActive() && StartingPerk.IsSawyerCrew() && PlayerStore.Instance.startType != NewGameData.StartType.FENCE)
		{
			NetworkUpgrade.MarkUnlockedSilently("UNDERGROUND_EXCHANGE_ACCESS");
			PlayerStore.Instance.exchangeManager.isExchangeUnlocked = true;
			GraphUtils.EmporiumTryAdd(EmporiumEntry.Instance.invElement, DirectoryMaster.Item("exchange_directive"));
		}
	}

	public static void UnlockInspection()
	{
		PlayerStore instance = PlayerStore.Instance;
		GameInventory backInvinvElement = EmporiumEntry.Instance.backInvinvElement;
		instance.isVisualInspectionIntroduced = true;
		GraphUtils.EmporiumTryAdd(backInvinvElement, IntelHelper.CreateMentorNoteVisualInspection());
		GraphUtils.EmporiumTryAdd(backInvinvElement, DirectoryMaster.Item("cigarette_guide"));
		GraphUtils.EmporiumTryAdd(backInvinvElement, DirectoryMaster.Item("cigarette_color"));
		GraphUtils.EmporiumTryAdd(backInvinvElement, DirectoryMaster.Item("magnifier"));
		if (!instance.isStampIntroduced && !StartingPerk.IsBannedCommissary())
		{
			instance.isStampIntroduced = true;
			GraphUtils.EmporiumTryAdd(backInvinvElement, IntelHelper.CreateMentorNoteStamp());
			GraphUtils.EmporiumTryAdd(backInvinvElement, IntelHelper.CreateMentorNoteCommissary());
			GraphUtils.EmporiumTryAdd(backInvinvElement, DirectoryMaster.Item("stamp_guide"));
			GraphUtils.EmporiumTryAdd(backInvinvElement, DirectoryMaster.Item("logo_checker"));
		}
		if (!instance.isInjectorIntroduced)
		{
			instance.isInjectorIntroduced = true;
			GraphUtils.EmporiumTryAdd(backInvinvElement, DirectoryMaster.Item("injector_guide"));
		}
	}

	public static void GiveStartingSign()
	{
		GraphUtils.EmporiumTryAdd(EmporiumEntry.Instance.invElement, ItemFeatureHelper.SetShabby(DirectoryMaster.Item("sign_out_of_stock")));
	}
}
