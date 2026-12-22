using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public static class OutOfStockSignHelper
{
	public class Merchant
	{
		public string id;

		public int weekday;

		public Func<string> name;

		public Func<bool> isUnlocked;
	}

	public class InspectableKind
	{
		public string id;

		public Func<string> name;

		public Func<bool> isUnlocked;

		public Func<GameItem> create;
	}

	public class RandomGroup
	{
		public string id;

		public Func<string> name;

		public HashSet<string> clientIds;

		public Section section;
	}

	public enum Section
	{
		Buyers,
		Sellers,
		Special
	}

	public const string SIGN_ID = "sign_out_of_stock";

	public const string OFF_STRING = "OUT_OF_STOCK_SIGN_OFF_STRING";

	public const int VALUE = 400;

	public const string JUNKER = "retired_junker";

	public const string WATER_MERCHANT = "retired_water_merchant";

	public const string GUNSMITH = "retired_gunsmith";

	public const string FARMER = "retired_farmer";

	public const string WINEMAKER = "retired_winemaker";

	public const string RANCHER = "retired_rancher";

	public const string AQUAFARMER = "retired_aquafarmer";

	public const string CHEMIST = "retired_chemist";

	public const int WEEKDAY_JUNKER = 1;

	public const int WEEKDAY_AQUAFARMER = 2;

	public const int WEEKDAY_CHEMIST = 2;

	public const int WEEKDAY_WATER_MERCHANT = 3;

	public const int WEEKDAY_GUNSMITH = 4;

	public const int WEEKDAY_FARMER = 5;

	public const int WEEKDAY_WINEMAKER = 5;

	public const int WEEKDAY_RANCHER = 5;

	public static readonly List<Merchant> Merchants = new List<Merchant>
	{
		new Merchant
		{
			id = "retired_junker",
			weekday = 1,
			name = () => LocHelper.GetLocalizedClientName("name_retired_junker"),
			isUnlocked = () => PlayerStore.Instance.IsJunkerStart() || NetworkUpgrade.IsRuinedMachineUnlocked()
		},
		new Merchant
		{
			id = "retired_aquafarmer",
			weekday = 2,
			name = () => LocHelper.GetLocalizedClientName("name_retired_aquafarmer"),
			isUnlocked = () => NetworkUpgrade.IsAquacultureUnlocked()
		},
		new Merchant
		{
			id = "retired_chemist",
			weekday = 2,
			name = () => LocHelper.GetLocalizedClientName("name_retired_chemist"),
			isUnlocked = () => PlayerStore.Instance.IsChemistStart() || NetworkUpgrade.IsRetiredChemistUnlocked()
		},
		new Merchant
		{
			id = "retired_water_merchant",
			weekday = 3,
			name = () => LocHelper.GetLocalizedClientName("name_retired_water_merchant"),
			isUnlocked = () => PlayerStore.Instance.IsWaterMerchantStart() || NetworkUpgrade.IsWaterTraderUnlocked()
		},
		new Merchant
		{
			id = "retired_gunsmith",
			weekday = 4,
			name = () => LocHelper.GetLocalizedClientName("name_retired_gunsmith"),
			isUnlocked = () => PlayerStore.Instance.IsGunsmithStart() || NetworkUpgrade.IsRetiredGunsmithUnlocked()
		},
		new Merchant
		{
			id = "retired_farmer",
			weekday = 5,
			name = () => LocHelper.GetLocalizedClientName("name_retired_farmer"),
			isUnlocked = () => PlayerStore.Instance.IsFarmerStart() || NetworkUpgrade.IsRetiredFarmerUnlocked()
		},
		new Merchant
		{
			id = "retired_winemaker",
			weekday = 5,
			name = () => LocHelper.GetLocalizedClientName("name_retired_winemaker"),
			isUnlocked = () => NetworkUpgrade.IsWinemakerUnlocked()
		},
		new Merchant
		{
			id = "retired_rancher",
			weekday = 5,
			name = () => LocHelper.GetLocalizedClientName("name_retired_rancher"),
			isUnlocked = () => PlayerStore.Instance.IsRancherStart() || NetworkUpgrade.IsRetiredRancherUnlocked()
		}
	};

	public const string INSPECTABLE_SELLER = "scavInspectable";

	public const string INSPECTABLE_STAMP = "inspectable_stamp";

	public const string INSPECTABLE_CIGARETTE = "inspectable_cigarette";

	public const string INSPECTABLE_INJECTOR = "inspectable_injector";

	public static readonly List<InspectableKind> InspectableKinds = new List<InspectableKind>
	{
		new InspectableKind
		{
			id = "inspectable_stamp",
			name = () => LocHelper.GetLocalizedItem("item_food_stamp_name"),
			isUnlocked = () => PlayerStore.Instance.isStampIntroduced,
			create = () => PreBuiltItemHelper.CreateRandomStamp()
		},
		new InspectableKind
		{
			id = "inspectable_cigarette",
			name = () => LocHelper.GetLocalizedItem("item_packet_red_cigarette_name"),
			isUnlocked = () => PlayerStore.Instance.isVisualInspectionIntroduced,
			create = () => PreBuiltItemHelper.RandomCigarette()
		},
		new InspectableKind
		{
			id = "inspectable_injector",
			name = () => LocHelper.GetLocalizedItem("item_large_purple_injector_name"),
			isUnlocked = () => PlayerStore.Instance.isInjectorIntroduced,
			create = () => PreBuiltItemHelper.CreateRandomInjector()
		}
	};

	public const string STAMP_SELLER = "scavStamp";

	public const string SCAV_GENERAL = "scavGeneral";

	public const string BARTER = "random_barter";

	public const string FOOD_BUYERS = "random_food_buyer";

	public const string WEAPON_BUYERS = "random_weapon_buyer";

	public const string HOUSEHOLD_BUYERS = "random_household_buyer";

	public const string BULK_FOOD_SELLER = "random_bulk_food_seller";

	public const string WATER_SELLERS = "random_water_seller";

	public const string MATERIAL_SELLERS = "random_material_seller";

	public const string MEDICAL_SELLERS = "random_medical_seller";

	public static readonly List<RandomGroup> RandomGroups = new List<RandomGroup>
	{
		new RandomGroup
		{
			id = "scavGeneral",
			name = () => LocHelper.GetLocalizedUIOrDefault("ui_out_of_stock_sign_scav_general", "General scavenger"),
			clientIds = new HashSet<string> { "scavGeneral" },
			section = Section.Sellers
		},
		new RandomGroup
		{
			id = "random_bulk_food_seller",
			name = () => LocHelper.GetLocalizedUIOrDefault("ui_out_of_stock_sign_bulk_food_seller", "Bulk food scavenger"),
			clientIds = new HashSet<string> { "scavCrate" },
			section = Section.Sellers
		},
		new RandomGroup
		{
			id = "random_water_seller",
			name = () => LocHelper.GetLocalizedUIOrDefault("ui_out_of_stock_sign_water_sellers", "Water sellers"),
			clientIds = new HashSet<string> { "waterSeller" },
			section = Section.Sellers
		},
		new RandomGroup
		{
			id = "random_material_seller",
			name = () => LocHelper.GetLocalizedUIOrDefault("ui_out_of_stock_sign_material_sellers", "Material sellers"),
			clientIds = new HashSet<string> { "junker", "miner" },
			section = Section.Sellers
		},
		new RandomGroup
		{
			id = "random_medical_seller",
			name = () => LocHelper.GetLocalizedUIOrDefault("ui_out_of_stock_sign_medical_sellers", "Medical sellers"),
			clientIds = new HashSet<string> { "shadyPharma", "lowerLevelChemist" },
			section = Section.Sellers
		},
		new RandomGroup
		{
			id = "random_barter",
			name = () => LocHelper.GetLocalizedUIOrDefault("ui_out_of_stock_sign_barter", "Barter customers"),
			clientIds = new HashSet<string> { "addictGeneralBarter", "normalFoodBarter" },
			section = Section.Special
		},
		new RandomGroup
		{
			id = "random_food_buyer",
			name = () => LocHelper.GetLocalizedUIOrDefault("ui_out_of_stock_sign_food_buyers", "Food buyers"),
			clientIds = new HashSet<string> { "spacerFood", "spacerFoodVariety", "foodBankBuyer" },
			section = Section.Buyers
		},
		new RandomGroup
		{
			id = "random_weapon_buyer",
			name = () => LocHelper.GetLocalizedUIOrDefault("ui_out_of_stock_sign_weapon_buyers", "Weapon buyers"),
			clientIds = new HashSet<string> { "mercenaryBuyer" },
			section = Section.Buyers
		},
		new RandomGroup
		{
			id = "random_household_buyer",
			name = () => LocHelper.GetLocalizedUIOrDefault("ui_out_of_stock_sign_household_buyers", "Household goods buyers"),
			clientIds = new HashSet<string> { "spacerAmenityVariety" },
			section = Section.Buyers
		}
	};

	public const string INFO_DEALER = "shadyCustomerInformation";

	private const string WINDOW_ID = "out_of_stock_sign";

	private const float WINDOW_WIDTH = 525f;

	private const float WINDOW_HEIGHT = 375f;

	private const float LIST_MIN_HEIGHT = 212f;

	private const float SECTION_GAP = 10f;

	private static GameItem openSign;

	private static bool silentClose;

	private static RectTransform listContent;

	public static List<Merchant> GetUnlockedMerchants()
	{
		if (PlayerStore.Instance == null)
		{
			return new List<Merchant>();
		}
		return Merchants.Where((Merchant merchant) => merchant.isUnlocked()).ToList();
	}

	public static List<InspectableKind> GetUnlockedInspectableKinds()
	{
		if (PlayerStore.Instance == null)
		{
			return new List<InspectableKind>();
		}
		return InspectableKinds.Where((InspectableKind kind) => kind.isUnlocked()).ToList();
	}

	public static List<InspectableKind> GetInspectableKindsOnOffer()
	{
		List<InspectableKind> unlockedInspectableKinds = GetUnlockedInspectableKinds();
		HashSet<string> off = GetTurnedAwayIds();
		List<InspectableKind> list = unlockedInspectableKinds.Where((InspectableKind kind) => !off.Contains(kind.id)).ToList();
		if (list.Count <= 0)
		{
			return unlockedInspectableKinds;
		}
		return list;
	}

	public static bool IsInspectableSellerTurnedAway()
	{
		if (IsInspectionLockedOff())
		{
			return true;
		}
		HashSet<string> off = GetTurnedAwayIds();
		if (off.Count == 0)
		{
			return false;
		}
		if (off.Contains("scavInspectable"))
		{
			return true;
		}
		List<InspectableKind> unlockedInspectableKinds = GetUnlockedInspectableKinds();
		if (unlockedInspectableKinds.Count > 0)
		{
			return unlockedInspectableKinds.All((InspectableKind kind) => off.Contains(kind.id));
		}
		return false;
	}

	public static bool IsInspectableKindTurnedAway(string kindId)
	{
		if (IsInspectionLockedOff())
		{
			return true;
		}
		return IsTurnedAway(kindId);
	}

	public static bool IsInspectionLockedOff()
	{
		return !SpecialistHelper.CanInspectVisually();
	}

	private static string InspectableSellerName()
	{
		return LocHelper.GetLocalizedUIOrDefault("ui_out_of_stock_sign_inspectable_seller", "Inspectable item seller");
	}

	private static string InfoDealerName()
	{
		return LocHelper.GetLocalizedUI("ui_nego_title_info_dealer");
	}

	public static bool IsRandomClientTurnedAway(string clientId)
	{
		if (string.IsNullOrEmpty(clientId))
		{
			return false;
		}
		if (clientId == "scavInspectable")
		{
			return IsInspectableSellerTurnedAway();
		}
		if (clientId == "scavStamp")
		{
			return IsInspectableKindTurnedAway("inspectable_stamp");
		}
		foreach (RandomGroup randomGroup in RandomGroups)
		{
			if (randomGroup.clientIds.Contains(clientId))
			{
				return IsTurnedAway(randomGroup.id);
			}
		}
		return false;
	}

	public static string DisplayName(Merchant merchant)
	{
		return LocGenderHelper.Resolve(merchant.name(), LocGenderHelper.GetGenderFromSpriteName(merchant.id));
	}

	public static string WeekdayName(int weekday)
	{
		return ((weekday % 7 + 7) % 7) switch
		{
			0 => LocHelper.GetLocalizedMechanic("mech_calendar_sunday"), 
			1 => LocHelper.GetLocalizedMechanic("mech_calendar_monday"), 
			2 => LocHelper.GetLocalizedMechanic("mech_calendar_tuesday"), 
			3 => LocHelper.GetLocalizedMechanic("mech_calendar_wednesday"), 
			4 => LocHelper.GetLocalizedMechanic("mech_calendar_thursday"), 
			5 => LocHelper.GetLocalizedMechanic("mech_calendar_friday"), 
			_ => LocHelper.GetLocalizedMechanic("mech_calendar_saturday"), 
		};
	}

	public static bool IsSign(GameItem item)
	{
		if (item != null)
		{
			return item.identifier == "sign_out_of_stock";
		}
		return false;
	}

	public static void InitSign(GameItem item)
	{
		item.name = LocHelper.GetLocalizedOrDefault("Item", "item_sign_out_of_stock_name", "Out of Stock Neon Sign");
		item.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_sign_out_of_stock_desc", "Can be configured to keep certain customers from visiting. It must be in the Display Case before the Shutter Door is opened to work. Unique customers and customers from event ignore this sign.");
		item.unitValue = 400L;
		item.EnableTag("IMPORTANT_TAG");
		item.ModifyTag("OUT_OF_STOCK_SIGN_OFF_STRING", delegate(TagState state)
		{
			state.Enable().SetString("");
		});
		ShowcaseHelper.InitShowcaseSpecialItem(item, "");
		item.onLoaded = (Action<GameItem>)Delegate.Combine(item.onLoaded, (Action<GameItem>)delegate(GameItem loaded)
		{
			ShowcaseHelper.InitShowcaseSpecialItem(loaded, "");
		});
		item.mayActivateSlotItemFunc = (GameItem self, GameInventory _, SlotMarker _) => GeneralHelper.IsItemOwned(self);
		item.canActivateSlotItemFunc = (GameItem self, GameInventory _, SlotMarker _) => GeneralHelper.IsItemOwned(self);
		item.onActivateSlotItemFunc = delegate(GameItem self, GameInventory _, SlotMarker _)
		{
			OpenWindow(self);
		};
	}

	public static List<string> GetOffList(GameItem sign)
	{
		string text = sign?.ReadTagString("OUT_OF_STOCK_SIGN_OFF_STRING");
		if (!string.IsNullOrEmpty(text))
		{
			return (from id in text.Split(';')
				where id.Length > 0
				select id).ToList();
		}
		return new List<string>();
	}

	public static bool IsOff(GameItem sign, string merchantId)
	{
		return GetOffList(sign).Contains(merchantId);
	}

	public static void SetOff(GameItem sign, string merchantId, bool off)
	{
		if (sign != null && !string.IsNullOrEmpty(merchantId))
		{
			List<string> offList = GetOffList(sign);
			offList.Remove(merchantId);
			if (off)
			{
				offList.Add(merchantId);
			}
			string joined = string.Join(";", offList);
			sign.ModifyTag("OUT_OF_STOCK_SIGN_OFF_STRING", delegate(TagState state)
			{
				state.Enable().SetString(joined);
			});
		}
	}

	public static HashSet<string> GetTurnedAwayIds()
	{
		HashSet<string> hashSet = new HashSet<string>();
		if (EmporiumEntry.Instance == null || EmporiumEntry.Instance.showcaseElement == null)
		{
			return hashSet;
		}
		foreach (GameItem childItem in EmporiumEntry.Instance.showcaseElement.childItems)
		{
			if (IsSign(childItem) && GeneralHelper.IsItemOwned(childItem))
			{
				hashSet.UnionWith(GetOffList(childItem));
			}
		}
		return hashSet;
	}

	public static bool IsTurnedAway(string merchantId)
	{
		return GetTurnedAwayIds().Contains(merchantId);
	}

	public static void OpenWindow(GameItem sign)
	{
		OpenWindow(sign, playSound: true);
	}

	private static void OpenWindow(GameItem sign, bool playSound)
	{
		if (CustomUIManager.Instance == null)
		{
			Debug.LogError("[OutOfStockSign] No CustomUIManager, cannot open the window");
			return;
		}
		CustomUIWindow window = CustomUIManager.Instance.GetWindow("out_of_stock_sign");
		bool flag = window?.IsAlive ?? false;
		if (playSound && flag && openSign == sign)
		{
			window.Close();
			return;
		}
		Vector2? vector = (flag ? new Vector2?(window.Rect.anchoredPosition) : null);
		silentClose = flag;
		CustomUIBuilder customUIBuilder;
		try
		{
			customUIBuilder = CustomUIManager.Instance.CreateWindow("out_of_stock_sign", sign.GetDisplayName(), "paper");
		}
		finally
		{
			silentClose = false;
		}
		customUIBuilder.SetSize(525f, 375f).SetDraggable(draggable: true).SetCloseOnEscape()
			.OnClose(OnWindowClosed);
		openSign = sign;
		customUIBuilder.BeginScrollFlexible(212f);
		listContent = customUIBuilder.CurrentContainer;
		AddSectionTitle(customUIBuilder, LocHelper.GetLocalizedUIOrDefault("ui_out_of_stock_sign_section_merchants", "Retired Merchants:"), first: true);
		List<Merchant> unlockedMerchants = GetUnlockedMerchants();
		if (unlockedMerchants.Count == 0)
		{
			customUIBuilder.AddLabel(LocHelper.GetLocalizedUIOrDefault("ui_out_of_stock_sign_none", "No retired merchant visits your store yet."));
		}
		foreach (Merchant item in unlockedMerchants)
		{
			AddRow(customUIBuilder, sign, item);
		}
		AddSectionTitle(customUIBuilder, LocHelper.GetLocalizedUIOrDefault("ui_out_of_stock_sign_section_buyers", "Buyers:"));
		AddGroupRows(customUIBuilder, sign, Section.Buyers);
		AddSectionTitle(customUIBuilder, LocHelper.GetLocalizedUIOrDefault("ui_out_of_stock_sign_section_sellers", "Sellers:"));
		AddGroupRows(customUIBuilder, sign, Section.Sellers);
		bool flag2 = IsInspectionLockedOff();
		List<InspectableKind> list = (flag2 ? InspectableKinds : GetUnlockedInspectableKinds());
		if (flag2)
		{
			AddLockedOffRow(customUIBuilder, InspectableSellerName(), LocHelper.GetLocalizedUIOrDefault("ui_out_of_stock_sign_visits_random", "Visits: at random"));
		}
		else if (list.Count > 0)
		{
			AddRandomRow(customUIBuilder, sign, "scavInspectable", InspectableSellerName());
		}
		AddSectionTitle(customUIBuilder, LocHelper.GetLocalizedUIOrDefault("ui_out_of_stock_sign_section_special", "Special:"));
		AddGroupRows(customUIBuilder, sign, Section.Special);
		AddRandomRow(customUIBuilder, sign, "shadyCustomerInformation", InfoDealerName());
		if (list.Count > 0)
		{
			AddSectionTitle(customUIBuilder, LocHelper.GetLocalizedUIOrDefault("ui_out_of_stock_sign_section_items", "Inspectable Items:"));
			foreach (InspectableKind item2 in list)
			{
				if (flag2)
				{
					AddLockedOffRow(customUIBuilder, item2.name(), LocHelper.GetLocalizedUI("ui_appraisal_items_allowed"));
				}
				else
				{
					AddKindRow(customUIBuilder, sign, item2);
				}
			}
		}
		customUIBuilder.End();
		if (vector.HasValue)
		{
			customUIBuilder.SetPosition(vector.Value);
		}
		else
		{
			customUIBuilder.Center();
		}
		customUIBuilder.Show();
		if (playSound)
		{
			EmporiumAudioPlayer.Instance?.PlayMatched();
		}
	}

	private static void AddSectionTitle(CustomUIBuilder builder, string title, bool first = false)
	{
		if (!first)
		{
			builder.AddSpace(10f);
		}
		builder.AddLabel("<b>" + title + "</b>");
	}

	private static void AddGroupRows(CustomUIBuilder builder, GameItem sign, Section section)
	{
		foreach (RandomGroup randomGroup in RandomGroups)
		{
			if (randomGroup.section == section)
			{
				AddRandomRow(builder, sign, randomGroup.id, randomGroup.name());
			}
		}
	}

	private static void OnWindowClosed()
	{
		openSign = null;
		listContent = null;
		if (!silentClose)
		{
			EmporiumAudioPlayer.Instance?.PlayUnMatched();
		}
	}

	private static void AddRow(CustomUIBuilder builder, GameItem sign, Merchant merchant)
	{
		string id = merchant.id;
		builder.BeginRow(6f, TextAnchor.MiddleLeft);
		builder.AddLabel(DisplayName(merchant));
		builder.AddFlexibleSpace();
		builder.AddToggle(LocHelper.GetLocalizedUIOrDefault("ui_out_of_stock_sign_visits", "Visits: {0}", WeekdayName(merchant.weekday)), !IsOff(sign, id), delegate(bool visits)
		{
			OnToggleClicked();
			SetOff(sign, id, !visits);
		});
		builder.End();
	}

	private static void OnToggleClicked()
	{
		if (AudioManager.Instance != null)
		{
			AudioManager.Instance.Play("interface_click");
		}
		KeepScrollPosition();
	}

	private static void KeepScrollPosition()
	{
		if (!(listContent == null) && !(CustomUIManager.Instance == null))
		{
			CustomUIManager.Instance.StartCoroutine(RestoreScrollPosition(listContent, listContent.anchoredPosition));
		}
	}

	private static IEnumerator RestoreScrollPosition(RectTransform content, Vector2 position)
	{
		yield return new WaitForEndOfFrame();
		if (!(content == null))
		{
			content.anchoredPosition = position;
			ScrollRect componentInParent = content.GetComponentInParent<ScrollRect>();
			if (componentInParent != null)
			{
				componentInParent.velocity = Vector2.zero;
			}
		}
	}

	private static void AddRandomRow(CustomUIBuilder builder, GameItem sign, string id, string name)
	{
		builder.BeginRow(6f, TextAnchor.MiddleLeft);
		builder.AddLabel(name);
		builder.AddFlexibleSpace();
		builder.AddToggle(LocHelper.GetLocalizedUIOrDefault("ui_out_of_stock_sign_visits_random", "Visits: at random"), !IsOff(sign, id), delegate(bool visits)
		{
			OnToggleClicked();
			SetOff(sign, id, !visits);
		});
		builder.End();
	}

	private static void AddLockedOffRow(CustomUIBuilder builder, string name, string caption)
	{
		builder.BeginRow(6f, TextAnchor.MiddleLeft);
		builder.AddLabel(name);
		builder.AddFlexibleSpace();
		builder.AddToggle(caption, initial: false);
		builder.Last?.SetInteractable(interactable: false);
		builder.End();
	}

	private static void AddKindRow(CustomUIBuilder builder, GameItem sign, InspectableKind kind)
	{
		string id = kind.id;
		builder.BeginRow(6f, TextAnchor.MiddleLeft);
		builder.AddLabel(kind.name());
		builder.AddFlexibleSpace();
		builder.AddToggle(LocHelper.GetLocalizedUI("ui_appraisal_items_allowed"), !IsOff(sign, id), delegate(bool allowed)
		{
			OnToggleClicked();
			SetOff(sign, id, !allowed);
		});
		builder.End();
	}
}
