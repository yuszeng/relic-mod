using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using QFSW.QC;
using UnityEngine;

public class ChemicalHelper
{
	private sealed class LiquidRefreshRecord
	{
		public bool valid;

		public int[] parts;

		public int capacity;

		public GameInventory parentInventory;

		public long unitValue;

		public string spritePath;

		public Func<GameItem, List<ItemSpriteModifier>> spriteModifierFunc;

		public ItemFeature feature;

		public int labelledPurity;

		public ItemCondition fakeCondition;

		public ItemCondition realCondition;

		public bool reactionSettled;

		public double settledTemp;
	}

	public const int AMBIENT_TEMPERATURE = 26;

	public const int HEATING_PLATE_LOW = 100000;

	public const int HEATING_PLATE_HIGH = 400000;

	public const string CHEM_ITEM_TAG = "CHEM_ITEM_TAG";

	public const string BLENDABLE_TAG = "BLENDABLE_TAG";

	public const string SOLUBLE_TAG = "SOLUBLE_TAG";

	public const string CONTAINER_TEMP_TAG = "CONTAINER_TEMP_TAG";

	public const string CHEMICAL_MACHINE_UPGRADE_COUNT = "CHEMICAL_MACHINE_UPGRADE_COUNT";

	public const string HEATING_TAG = "HEATING_TAG";

	private static readonly Action<GameItem, GameInventory, SlotMarker> containerTempTick = delegate(GameItem container, GameInventory _, SlotMarker _)
	{
		if (!WaterHelper.IsEmpty(container))
		{
			HandleAmbientTempDrop(container);
			if (!IsReactionSkipAllowed())
			{
				HandleTemperatureReaction(container);
			}
			else
			{
				liquidRefreshRecords.TryGetValue(container, out var value);
				double num = container.ReadTagDouble("CONTAINER_TEMP_TAG");
				bool flag = value != null && IsRecordCurrent(container, value);
				if (!flag || !value.reactionSettled || value.settledTemp != num)
				{
					quietReactionContainer = null;
					HandleTemperatureReaction(container);
					bool flag2 = quietReactionContainer == container;
					quietReactionContainer = null;
					if (value != null)
					{
						value.reactionSettled = flag && flag2 && container.ReadTagDouble("CONTAINER_TEMP_TAG") == num;
						value.settledTemp = num;
					}
				}
			}
		}
	};

	private static int reactionSkipCheckedFrame = -1;

	private static bool reactionSkipAllowed;

	private static GameItem quietReactionContainer;

	public static bool SkipSettledReactions = true;

	private static readonly ConditionalWeakTable<GameItem, LiquidRefreshRecord> liquidRefreshRecords = new ConditionalWeakTable<GameItem, LiquidRefreshRecord>();

	public const double COFFEE_ALCOHOL_RATE = 0.2;

	public const double COFFEE_WATER_RATE = 0.2;

	public const double COFFEE_ALCOHOL_EFFICIENCY_SLICE = 0.15;

	public const double COFFEE_WATER_EFFICIENCY_SLICE = 0.05;

	public const double NOMORE_MIN_TEMP = 45.0;

	public const double NOMORE_FAST_TEMP = 50.0;

	public const double NOMORE_MAX_TEMP = 55.0;

	public const double CHAR_MIN_TEMP = 130.0;

	public const double CHAR_FAST_TEMP = 140.0;

	public const double CHAR_ASH_TEMP = 150.0;

	public const double CHAR_ASH_FULL_TEMP = 160.0;

	public const double CHAR_YIELD = 0.5;

	public const double CHAR_RATE_SLOW = 0.2;

	public const double CHAR_RATE_FAST = 0.2;

	public const double CHAR_ASH_RATE = 0.005;

	public const double CHAR_ASH_RESIDUE = 0.25;

	private static readonly string[] CharrableLiquids = new string[3] { "plant_matter", "starch", "sugar" };

	public const double SALTPETER_MIN_TEMP = 20.0;

	public const double SALTPETER_MAX_TEMP = 40.0;

	public const double SALTPETER_RATE = 0.2;

	public const double SALTPETER_YIELD = 0.25;

	public const int SALTPETER_PER_MINERAL = 10;

	public const int CULTURE_FULL_SPEED_RATIO = 20;

	public const int BLACK_POWDER_SALTPETER_PARTS = 15;

	public const int BLACK_POWDER_CHAR_PARTS = 3;

	public const int BLACK_POWDER_SULFUR_PARTS = 2;

	public const int BLACK_POWDER_TOTAL_PARTS = 20;

	public const double BLACK_POWDER_RATE = 0.2;

	public const int BLACK_POWDER_MIN_PER_TICK = 1000;

	public const double CHLORINE_POTENCY = 5.1;

	public const double SUGAR_PRECIPITATION_RATE = 0.2;

	private const double killThreshold = 70.0;

	private const double instantKill = 100.0;

	private const double killRatePerSecond = 0.2;

	public static bool IsNightSimulationRunning { get; private set; }

	public static void InitChemItem(GameItem item, bool isBlendable = false, bool isSoluble = false)
	{
		item.EnableTag("CHEM_ITEM_TAG");
		if (isBlendable)
		{
			item.EnableTag("BLENDABLE_TAG");
		}
		if (isSoluble)
		{
			item.EnableTag("SOLUBLE_TAG");
			item.maySelectSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => true;
			item.canSelectSlotItemFunc = (GameItem item, GameInventory _, SlotMarker _) => true;
			item.mayThisTargetItemFunc = (GameItem s, GameItem t) => (t.IsTag("LIQUID_CONTAINER_TAG") && GeneralHelper.IsItemOwned(t) && GeneralHelper.IsItemOwned(s)) ? true : false;
			item.canThisTargetItemFunc = (GameItem s, GameItem t) => (t.IsTag("LIQUID_CONTAINER_TAG") && GeneralHelper.IsItemOwned(t) && GeneralHelper.IsItemOwned(s)) ? true : false;
			item.onItemTargetItemFunc = delegate(GameItem s, GameItem t)
			{
				if (t.IsTag("LIQUID_CONTAINER_TAG"))
				{
					DissolveInto(item, t);
				}
			};
		}
		foreach (Liquid liquid in Liquid.Liquids)
		{
			item.ModifyTag(liquid.currentPart, delegate(TagState state)
			{
				state.Enable().SetInt(0);
			});
		}
	}

	public static void SetChemContentML(GameItem item, string liquidID, double volume)
	{
		item.ModifyTag(Liquid.GetCurrentPartFromId(liquidID), delegate(TagState state)
		{
			state.Enable().SetInt((int)(volume * 1000.0));
		});
	}

	public static void SetChemContentUL(GameItem item, string liquidID, int volume)
	{
		item.ModifyTag(Liquid.GetCurrentPartFromId(liquidID), delegate(TagState state)
		{
			state.Enable().SetInt(volume);
		});
	}

	public static void AddChemContentUL(GameItem item, string liquidID, int volume)
	{
		item.ModifyTag(Liquid.GetCurrentPartFromId(liquidID), delegate(TagState state)
		{
			state.Enable().SetInt(state.GetInt() + volume);
		});
	}

	public static void BlendInto(GameItem chemicalItem, GameItem liquidContainer, int loss = 0)
	{
		int num = 10;
		double num2 = (double)Math.Max(0, Math.Min(100, loss)) / 100.0;
		Dictionary<Liquid, int> dictionary = new Dictionary<Liquid, int>();
		foreach (Liquid liquid in Liquid.Liquids)
		{
			int num3 = (int)Math.Round((double)chemicalItem.ReadTagInt(liquid.currentPart) * (1.0 - num2), MidpointRounding.AwayFromZero);
			if (num3 > 0)
			{
				dictionary[liquid] = num3;
			}
		}
		for (int i = 0; i < num; i++)
		{
			foreach (KeyValuePair<Liquid, int> item in dictionary)
			{
				int num4 = item.Value / num + ((i < item.Value % num) ? 1 : 0);
				if (num4 > 0)
				{
					WaterHelper.AddLiquid(liquidContainer, item.Key.identifier, num4);
				}
			}
		}
		WaterHelper.RemoveExcessLiquid(liquidContainer);
		chemicalItem.Destroy();
	}

	public static void DissolveInto(GameItem chemicalItem, GameItem liquidContainer)
	{
		int freeCapacity = WaterHelper.GetFreeCapacity(liquidContainer);
		int totalVolume = GetTotalVolume(chemicalItem);
		if (totalVolume <= freeCapacity)
		{
			foreach (Liquid liquid in Liquid.Liquids)
			{
				int amount = chemicalItem.ReadTagInt(liquid.currentPart);
				int currentAmount = liquidContainer.ReadTagInt(liquid.currentPart);
				liquidContainer.ModifyTag(liquid.currentPart, delegate(TagState state)
				{
					state.Enable().SetInt(currentAmount + amount);
				}, skipValidate: true);
			}
		}
		else
		{
			int volumeInPart = totalVolume - freeCapacity;
			WaterHelper.Remove(liquidContainer, volumeInPart);
			foreach (Liquid liquid2 in Liquid.Liquids)
			{
				int amount2 = chemicalItem.ReadTagInt(liquid2.currentPart);
				int currentAmount2 = liquidContainer.ReadTagInt(liquid2.currentPart);
				liquidContainer.ModifyTag(liquid2.currentPart, delegate(TagState state)
				{
					state.Enable().SetInt(currentAmount2 + amount2);
				}, skipValidate: true);
			}
		}
		chemicalItem.Destroy();
		WaterFeatureHelper.UpdateWaterFeature(liquidContainer, isExpose: false);
		SpriteHelper.UpdateWaterContainerSprite(liquidContainer);
	}

	private static double GetCooledTemp(double initialTemp, double ambientTemp, int volume, double timeSeconds, double coolingFactor = 0.05)
	{
		if (volume <= 0)
		{
			return initialTemp;
		}
		double num = coolingFactor / (Math.Sqrt(volume) + 1.0 + 10.0);
		return ambientTemp + (initialTemp - ambientTemp) * Math.Exp((0.0 - num) * timeSeconds);
	}

	public static void HandleAmbientTempDrop(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return;
		}
		if (container.IsTag("HEATING_TAG"))
		{
			container.DisableTag("HEATING_TAG", skipValidate: true);
			return;
		}
		double num = container.ReadTagDouble("CONTAINER_TEMP_TAG");
		if (num != 26.0 || !container.state.TryGetTag("CONTAINER_TEMP_TAG", out var state2) || !state2.valueEnabled || state2.valueDouble != 26.0)
		{
			double newTemp = GetCooledTemp(num, 26.0, WaterHelper.GetTotalVolume(container), 125.0);
			container.ModifyTag("CONTAINER_TEMP_TAG", delegate(TagState state)
			{
				state.Enable().SetDouble(newTemp);
			}, skipValidate: true);
		}
	}

	[Command("chem-skip", "Shows or sets (on / off) whether liquid containers that stopped reacting skip their reaction chain. The verbose log prints what each night's chemistry cost", Platform.AllPlatforms, MonoTargetType.Single)]
	public static string SkipSettledReactionsCommand(string value = null)
	{
		if (value == "on")
		{
			SkipSettledReactions = true;
		}
		else if (value == "off")
		{
			SkipSettledReactions = false;
		}
		else if (!string.IsNullOrEmpty(value))
		{
			return "Use: chem-skip on, chem-skip off, or chem-skip alone to read the setting.";
		}
		reactionSkipCheckedFrame = -1;
		if (!SkipSettledReactions)
		{
			return "Settled container skip: off. Every filled container runs the whole reaction chain on every tick.";
		}
		if (!IsReactionSkipAllowed())
		{
			return "Settled container skip: on, but not in effect: a mod patches a chemistry method, so every container runs the whole chain.";
		}
		return "Settled container skip: on.";
	}

	private static bool IsReactionSkipAllowed()
	{
		if (!SkipSettledReactions)
		{
			return false;
		}
		try
		{
			int frameCount = Time.frameCount;
			if (frameCount == reactionSkipCheckedFrame)
			{
				return reactionSkipAllowed;
			}
			bool result = true;
			foreach (MethodBase allPatchedMethod in Harmony.GetAllPatchedMethods())
			{
				if (IsReactionChainMethod(allPatchedMethod))
				{
					Patches patchInfo = Harmony.GetPatchInfo(allPatchedMethod);
					if (patchInfo != null && patchInfo.Prefixes.Count + patchInfo.Postfixes.Count + patchInfo.Transpilers.Count + patchInfo.Finalizers.Count != 0)
					{
						result = false;
						break;
					}
				}
			}
			reactionSkipAllowed = result;
			reactionSkipCheckedFrame = frameCount;
			return result;
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static bool IsReactionChainMethod(MethodBase method)
	{
		Type declaringType = method.DeclaringType;
		if (declaringType == null)
		{
			return false;
		}
		if (declaringType == typeof(ChemicalHelper) || declaringType.DeclaringType == typeof(ChemicalHelper))
		{
			return true;
		}
		if (declaringType == typeof(WaterHelper))
		{
			if (!(method.Name == "IsEmpty") && !(method.Name == "IsWet"))
			{
				return method.Name == "GetTotalVolume";
			}
			return true;
		}
		if (declaringType == typeof(Liquid))
		{
			return method.Name == "GetCurrentPartFromId";
		}
		return false;
	}

	public static void InitContainerTempFunction(GameItem container)
	{
		container.onOneSecondItemFunc = containerTempTick;
	}

	public static int GetTotalVolume(GameItem chemicalItem)
	{
		if (!chemicalItem.IsTag("CHEM_ITEM_TAG"))
		{
			return 0;
		}
		int num = 0;
		foreach (Liquid liquid in Liquid.Liquids)
		{
			num += chemicalItem.ReadTagInt(liquid.currentPart);
		}
		return num;
	}

	public static int RemoveVolume(GameItem chemicalItem, int percentToRemove)
	{
		if (!chemicalItem.IsTag("CHEM_ITEM_TAG"))
		{
			return 0;
		}
		int totalVolume = GetTotalVolume(chemicalItem);
		int num = (int)((long)totalVolume * (long)Math.Max(0, Math.Min(100, percentToRemove)) / 100);
		if (num <= 0)
		{
			return 0;
		}
		if (totalVolume <= 0)
		{
			return 0;
		}
		int[] liquidParts = WaterHelper.GetLiquidParts(chemicalItem);
		int[] array = WaterHelper.SplitProportionally(liquidParts, num);
		for (int i = 0; i < Liquid.Liquids.Count; i++)
		{
			if (array[i] > 0)
			{
				int newAmount = liquidParts[i] - array[i];
				chemicalItem.ModifyTag(Liquid.Liquids[i].currentPart, delegate(TagState state)
				{
					state.Enable().SetInt(newAmount);
				}, skipValidate: true);
			}
		}
		return num;
	}

	public static void HandleTemperatureReaction(GameItem container)
	{
		if (!WaterHelper.IsEmpty(container) && 0 + HandleMicrobeHeat(container) + HandleMicrobeAlcohol(container) + HandleCatalyticCultureHeat(container) + HandleOrganicWasteHeat(container) + HandleDreamCapMushReaction(container) + HandleNightmareCapMushReaction(container) + HandleCoffeeBeanExtractionSolvent(container) + HandleCoffeeBeanExtractionWater(container) + HandleNomoreReaction(container) + HandleDreamCapExtractDegradation(container) + HandleDreamCapMushDegradation(container) + HandleNightmareCapExtractDegradation(container) + HandleNightmareCapMushDegradation(container) + HandleCharringReaction(container) + HandleCharAshing(container) + HandleSaltpeterReaction(container) + HandleBlackPowderReaction(container) + HandleOrganicWasteMineralization(container) + HandleAcidBaseMicrobeKill(container) + HandleStabilizingAgentSedimentation(container) + HandleProteinPrecipitation(container) + HandleSugarPrecipitation(container) + HandleLipobondAgentSedimentation(container) + HandleAcidBaseNeutralization(container) + HandleFantaHeat(container) + HandleMethylolHeatReaction(container) + HandleChlorine(container) + HandleBoilingReaction(container) > 0)
		{
			if (IsLiquidRefreshCurrent(container))
			{
				quietReactionContainer = container;
				return;
			}
			ItemFeature waterFeature = WaterFeatureHelper.GetWaterFeature(container);
			WaterFeatureHelper.OnLiquidChanged(container, waterFeature.IsExposed());
			RememberLiquidRefresh(container);
		}
	}

	private static bool IsLiquidRefreshCurrent(GameItem container)
	{
		if (!liquidRefreshRecords.TryGetValue(container, out var value))
		{
			return false;
		}
		return IsRecordCurrent(container, value);
	}

	private static bool IsRecordCurrent(GameItem container, LiquidRefreshRecord record)
	{
		if (!record.valid)
		{
			return false;
		}
		if (container.unitValue != record.unitValue)
		{
			return false;
		}
		if (container.parentInventory != record.parentInventory)
		{
			return false;
		}
		if ((object)container.getItemSpriteModifierForItemFunc != record.spriteModifierFunc)
		{
			return false;
		}
		if (container.spritePath != record.spritePath)
		{
			return false;
		}
		ItemFeature itemFeature = container.FindItemFeatureByCategory("CATEGORY_WATER_PURITY");
		if (itemFeature == null || itemFeature != record.feature)
		{
			return false;
		}
		if (!itemFeature.useCondition || itemFeature.isDisabled)
		{
			return false;
		}
		if (itemFeature.customIntValue1 != record.labelledPurity)
		{
			return false;
		}
		if (itemFeature.fakeCondition != record.fakeCondition || itemFeature.realCondition != record.realCondition)
		{
			return false;
		}
		if (container.state.IsTag("STRIP_TESTED_TAG"))
		{
			return false;
		}
		if (container.IsTag("LIQUID_CONTAINER_BASE_PRICE_TAG"))
		{
			if (!container.IsGameItemType("WATER") || container.IsGameItemType("HOUSEHOLD_GOOD"))
			{
				return false;
			}
			if (!container.state.IsTag("WATER") || container.state.IsTag("HOUSEHOLD_GOOD"))
			{
				return false;
			}
		}
		if (container.ReadTagInt("LIQUID_CONTAINER_CAPACITY") != record.capacity)
		{
			return false;
		}
		List<Liquid> liquids = Liquid.Liquids;
		if (record.parts.Length != liquids.Count)
		{
			return false;
		}
		for (int i = 0; i < liquids.Count; i++)
		{
			if (container.ReadTagInt(liquids[i].currentPart) != record.parts[i])
			{
				return false;
			}
		}
		return true;
	}

	private static void RememberLiquidRefresh(GameItem container)
	{
		LiquidRefreshRecord orCreateValue = liquidRefreshRecords.GetOrCreateValue(container);
		orCreateValue.valid = false;
		orCreateValue.reactionSettled = false;
		if (container.IsTag("WINE_CONTAINER_TAG") || container.IsTag("RAS_WATER_TANK_TAG") || ItemMouseDragHandler.current.GetCurrentItem() == container || (ItemMultiSelectHandler.current != null && ItemMultiSelectHandler.current.IsGroupDraggingItem(container)))
		{
			return;
		}
		ItemFeature itemFeature = container.FindItemFeatureByCategory("CATEGORY_WATER_PURITY");
		if (itemFeature != null && itemFeature.useCondition)
		{
			List<Liquid> liquids = Liquid.Liquids;
			if (orCreateValue.parts == null || orCreateValue.parts.Length != liquids.Count)
			{
				orCreateValue.parts = new int[liquids.Count];
			}
			for (int i = 0; i < liquids.Count; i++)
			{
				orCreateValue.parts[i] = container.ReadTagInt(liquids[i].currentPart);
			}
			orCreateValue.capacity = container.ReadTagInt("LIQUID_CONTAINER_CAPACITY");
			orCreateValue.parentInventory = container.parentInventory;
			orCreateValue.unitValue = container.unitValue;
			orCreateValue.spritePath = container.spritePath;
			orCreateValue.spriteModifierFunc = container.getItemSpriteModifierForItemFunc;
			orCreateValue.feature = itemFeature;
			orCreateValue.labelledPurity = itemFeature.customIntValue1;
			orCreateValue.fakeCondition = itemFeature.fakeCondition;
			orCreateValue.realCondition = itemFeature.realCondition;
			orCreateValue.valid = true;
		}
	}

	public static int HandleDreamCapExtractDegradation(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		double num = container.ReadTagDouble("CONTAINER_TEMP_TAG");
		int extractAmount = container.ReadTagInt(Liquid.GetCurrentPartFromId("dream_cap_extract"));
		if (extractAmount <= 0)
		{
			return 0;
		}
		if (num < 60.0)
		{
			return 0;
		}
		double num2 = 0.0;
		if (num >= 60.0 && num < 70.0)
		{
			num2 = 0.1 * ((num - 60.0) / 10.0);
		}
		else if (num >= 70.0 && num < 100.0)
		{
			num2 = 0.1 + 0.8 * ((num - 70.0) / 30.0);
		}
		else if (num >= 100.0)
		{
			num2 = 0.9 + 0.1 * Math.Min((num - 100.0) / 20.0, 1.0);
		}
		int destroyedAmount = (int)((double)extractAmount * num2);
		if (destroyedAmount > 0)
		{
			container.ModifyTag(Liquid.GetCurrentPartFromId("dream_cap_extract"), delegate(TagState state)
			{
				state.Enable().SetInt(extractAmount - destroyedAmount);
			}, skipValidate: true);
		}
		return destroyedAmount;
	}

	public static int HandleBoilingReaction(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		double num = container.ReadTagDouble("CONTAINER_TEMP_TAG");
		foreach (Liquid liquid in Liquid.Liquids)
		{
			if (liquid.isEvaporative && num > liquid.boilingPoint)
			{
				int amountToRemove = (int)((double)container.ReadTagInt(liquid.currentPart) * 0.02);
				amountToRemove = Math.Max(amountToRemove, 100);
				int originalAmount = container.ReadTagInt(liquid.currentPart);
				if (amountToRemove > originalAmount)
				{
					amountToRemove = originalAmount;
				}
				container.ModifyTag(Liquid.GetCurrentPartFromId(liquid.identifier), delegate(TagState state)
				{
					state.Enable().SetInt(originalAmount - amountToRemove);
				}, skipValidate: true);
			}
		}
		return 1;
	}

	public static int HandleDreamCapMushDegradation(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		double num = container.ReadTagDouble("CONTAINER_TEMP_TAG");
		int mushAmount = container.ReadTagInt(Liquid.GetCurrentPartFromId("dream_cap_mush"));
		if (mushAmount <= 0)
		{
			return 0;
		}
		if (num < 50.0)
		{
			return 0;
		}
		double num2 = 0.0;
		if (num >= 50.0 && num < 70.0)
		{
			num2 = 0.1 * ((num - 50.0) / 10.0);
		}
		else if (num >= 70.0 && num < 100.0)
		{
			num2 = 0.1 + 0.8 * ((num - 70.0) / 30.0);
		}
		else if (num >= 100.0)
		{
			num2 = 0.9 + 0.1 * Math.Min((num - 100.0) / 20.0, 1.0);
		}
		int degradedAmount = (int)((double)mushAmount * num2);
		if (degradedAmount > 0)
		{
			container.ModifyTag(Liquid.GetCurrentPartFromId("dream_cap_mush"), delegate(TagState state)
			{
				state.Enable().SetInt(mushAmount - degradedAmount);
			}, skipValidate: true);
			int currentPlantMatter = container.ReadTagInt(Liquid.GetCurrentPartFromId("plant_matter"));
			container.ModifyTag(Liquid.GetCurrentPartFromId("plant_matter"), delegate(TagState state)
			{
				state.Enable().SetInt(currentPlantMatter + degradedAmount);
			}, skipValidate: true);
		}
		return degradedAmount;
	}

	public static int HandleCoffeeBeanExtractionSolvent(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		if (container.ReadTagDouble("CONTAINER_TEMP_TAG") < 50.0)
		{
			return 0;
		}
		int mushPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("coffee_mush"));
		int num = container.ReadTagInt(Liquid.GetCurrentPartFromId("alcohol"));
		if (mushPart <= 0 || num <= 0)
		{
			return 0;
		}
		int mushToProcess = Math.Max(1, (int)Math.Round((double)mushPart * 0.2));
		double num2 = (double)num / (double)Math.Max(1, (int)Math.Round((double)mushPart * 0.15));
		double num3 = 0.75;
		double val;
		if (num2 < 5.0)
		{
			val = num3 * (num2 / 5.0);
			val = Math.Max(0.0, val);
		}
		else
		{
			val = num3;
		}
		int extractAmount = (int)Math.Round((double)mushToProcess * val);
		int plantMatterAmount = mushToProcess - extractAmount;
		container.ModifyTag(Liquid.GetCurrentPartFromId("coffee_mush"), delegate(TagState state)
		{
			state.Enable().SetInt(mushPart - mushToProcess);
		}, skipValidate: true);
		int currentExtract = container.ReadTagInt(Liquid.GetCurrentPartFromId("caffeine"));
		container.ModifyTag(Liquid.GetCurrentPartFromId("caffeine"), delegate(TagState state)
		{
			state.Enable().SetInt(currentExtract + extractAmount);
		}, skipValidate: true);
		int currentPlantMatter = container.ReadTagInt(Liquid.GetCurrentPartFromId("plant_matter"));
		container.ModifyTag(Liquid.GetCurrentPartFromId("plant_matter"), delegate(TagState state)
		{
			state.Enable().SetInt(currentPlantMatter + plantMatterAmount);
		}, skipValidate: true);
		return 1;
	}

	public static int HandleCoffeeBeanExtractionWater(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		if (container.ReadTagDouble("CONTAINER_TEMP_TAG") < 80.0)
		{
			return 0;
		}
		int mushPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("coffee_mush"));
		int num = container.ReadTagInt(Liquid.GetCurrentPartFromId("water"));
		if (mushPart <= 0 || num <= 0)
		{
			return 0;
		}
		int mushToProcess = Math.Max(1, (int)Math.Round((double)mushPart * 0.2));
		double num2 = (double)num / (double)Math.Max(1, (int)Math.Round((double)mushPart * 0.05));
		double num3 = 0.125;
		double val;
		if (num2 < 5.0)
		{
			val = num3 * (num2 / 5.0);
			val = Math.Max(0.0, val);
		}
		else
		{
			val = num3;
		}
		int extractAmount = (int)Math.Round((double)mushToProcess * val);
		int plantMatterAmount = mushToProcess - extractAmount;
		container.ModifyTag(Liquid.GetCurrentPartFromId("coffee_mush"), delegate(TagState state)
		{
			state.Enable().SetInt(mushPart - mushToProcess);
		}, skipValidate: true);
		int currentExtract = container.ReadTagInt(Liquid.GetCurrentPartFromId("caffeine"));
		container.ModifyTag(Liquid.GetCurrentPartFromId("caffeine"), delegate(TagState state)
		{
			state.Enable().SetInt(currentExtract + extractAmount);
		}, skipValidate: true);
		int currentPlantMatter = container.ReadTagInt(Liquid.GetCurrentPartFromId("plant_matter"));
		container.ModifyTag(Liquid.GetCurrentPartFromId("plant_matter"), delegate(TagState state)
		{
			state.Enable().SetInt(currentPlantMatter + plantMatterAmount);
		}, skipValidate: true);
		return 1;
	}

	public static int HandleDreamCapMushReaction(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		if (container.ReadTagDouble("CONTAINER_TEMP_TAG") < 40.0)
		{
			return 0;
		}
		int dreamCapMushPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("dream_cap_mush"));
		int num = container.ReadTagInt(Liquid.GetCurrentPartFromId("alcohol"));
		if (dreamCapMushPart <= 0 || num <= 0)
		{
			return 0;
		}
		int mushToProcess = Math.Max(2000, (int)Math.Round((double)dreamCapMushPart * 0.1));
		mushToProcess = Math.Min(mushToProcess, dreamCapMushPart);
		double num2 = (double)num / (double)dreamCapMushPart;
		double num3 = ((num2 >= 5.0) ? 0.5 : Math.Max(0.0, 0.5 * (num2 / 5.0)));
		int extractAmount = (int)Math.Round((double)mushToProcess * num3);
		int plantMatterAmount = mushToProcess - extractAmount;
		container.ModifyTag(Liquid.GetCurrentPartFromId("dream_cap_mush"), delegate(TagState state)
		{
			state.Enable().SetInt(dreamCapMushPart - mushToProcess);
		}, skipValidate: true);
		int currentExtract = container.ReadTagInt(Liquid.GetCurrentPartFromId("dream_cap_extract"));
		container.ModifyTag(Liquid.GetCurrentPartFromId("dream_cap_extract"), delegate(TagState state)
		{
			state.Enable().SetInt(currentExtract + extractAmount);
		}, skipValidate: true);
		int currentPlantMatter = container.ReadTagInt(Liquid.GetCurrentPartFromId("plant_matter"));
		container.ModifyTag(Liquid.GetCurrentPartFromId("plant_matter"), delegate(TagState state)
		{
			state.Enable().SetInt(currentPlantMatter + plantMatterAmount);
		}, skipValidate: true);
		return 1;
	}

	public static int HandleNightmareCapMushReaction(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		if (container.ReadTagDouble("CONTAINER_TEMP_TAG") < 40.0)
		{
			return 0;
		}
		int nightmareCapMushPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("nightmare_cap_mush"));
		int num = container.ReadTagInt(Liquid.GetCurrentPartFromId("alcohol"));
		if (nightmareCapMushPart <= 0 || num <= 0)
		{
			return 0;
		}
		int mushToProcess = Math.Max(2000, (int)Math.Round((double)nightmareCapMushPart * 0.1));
		mushToProcess = Math.Min(mushToProcess, nightmareCapMushPart);
		double num2 = (double)num / (double)nightmareCapMushPart;
		double num3 = ((num2 >= 5.0) ? 0.5 : Math.Max(0.0, 0.5 * (num2 / 5.0)));
		int extractAmount = (int)Math.Round((double)mushToProcess * num3);
		int plantMatterAmount = mushToProcess - extractAmount;
		container.ModifyTag(Liquid.GetCurrentPartFromId("nightmare_cap_mush"), delegate(TagState state)
		{
			state.Enable().SetInt(nightmareCapMushPart - mushToProcess);
		}, skipValidate: true);
		int currentExtract = container.ReadTagInt(Liquid.GetCurrentPartFromId("nightmare_extract"));
		container.ModifyTag(Liquid.GetCurrentPartFromId("nightmare_extract"), delegate(TagState state)
		{
			state.Enable().SetInt(currentExtract + extractAmount);
		}, skipValidate: true);
		int currentPlantMatter = container.ReadTagInt(Liquid.GetCurrentPartFromId("plant_matter"));
		container.ModifyTag(Liquid.GetCurrentPartFromId("plant_matter"), delegate(TagState state)
		{
			state.Enable().SetInt(currentPlantMatter + plantMatterAmount);
		}, skipValidate: true);
		return 1;
	}

	public static int HandleNomoreReaction(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		double num = container.ReadTagDouble("CONTAINER_TEMP_TAG");
		if (num < 45.0 || num > 55.0)
		{
			return 0;
		}
		int extractPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("dream_cap_extract"));
		int reducingAgentPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("reducing_agent"));
		int num2 = container.ReadTagInt(Liquid.GetCurrentPartFromId("lipobond_agent"));
		int num3 = container.ReadTagInt(Liquid.GetCurrentPartFromId("alcohol"));
		int nomorePart = container.ReadTagInt(Liquid.GetCurrentPartFromId("nomore"));
		int debrisPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("debris"));
		if (extractPart <= 0 || reducingAgentPart <= 0 || num2 <= 0)
		{
			return 0;
		}
		if ((long)num3 * 10L > WaterHelper.GetTotalVolume(container))
		{
			return 0;
		}
		double num4 = ((num >= 50.0) ? 0.1 : 0.05);
		double num5 = Math.Min(1.0, (double)num2 * 4.0 / (double)extractPart);
		int num6 = Math.Min(extractPart, reducingAgentPart);
		int amountToReact = (int)Math.Round((double)num6 * num4 * num5);
		amountToReact = Math.Max(amountToReact, Math.Min(num6, 100));
		amountToReact = Math.Min(amountToReact, num6);
		int nomoreProduced = (int)Math.Round((double)amountToReact * 0.6);
		int debrisProduced = amountToReact - nomoreProduced;
		container.ModifyTag(Liquid.GetCurrentPartFromId("dream_cap_extract"), delegate(TagState state)
		{
			state.Enable().SetInt(extractPart - amountToReact);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("reducing_agent"), delegate(TagState state)
		{
			state.Enable().SetInt(reducingAgentPart - amountToReact);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("nomore"), delegate(TagState state)
		{
			state.Enable().SetInt(nomorePart + nomoreProduced);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("debris"), delegate(TagState state)
		{
			state.Enable().SetInt(debrisPart + debrisProduced);
		}, skipValidate: true);
		return 1;
	}

	public static int HandleCharringReaction(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		double num = container.ReadTagDouble("CONTAINER_TEMP_TAG");
		if (num < 130.0)
		{
			return 0;
		}
		bool flag = false;
		string[] charrableLiquids = CharrableLiquids;
		foreach (string identifier in charrableLiquids)
		{
			if (container.ReadTagInt(Liquid.GetCurrentPartFromId(identifier)) > 0)
			{
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			return 0;
		}
		if (WaterHelper.IsWet(container))
		{
			return 0;
		}
		double num2 = ((num >= 140.0) ? 0.2 : 0.2);
		int charProduced = 0;
		charrableLiquids = CharrableLiquids;
		foreach (string identifier2 in charrableLiquids)
		{
			string currentPartFromId = Liquid.GetCurrentPartFromId(identifier2);
			int num3 = container.ReadTagInt(currentPartFromId);
			if (num3 > 0)
			{
				int val = (int)Math.Round((double)num3 * num2);
				val = Math.Max(val, Math.Min(num3, 100));
				val = Math.Min(val, num3);
				charProduced += (int)Math.Round((double)val * 0.5);
				int left = num3 - val;
				container.ModifyTag(currentPartFromId, delegate(TagState state)
				{
					state.Enable().SetInt(left);
				}, skipValidate: true);
			}
		}
		int charPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("char"));
		container.ModifyTag(Liquid.GetCurrentPartFromId("char"), delegate(TagState state)
		{
			state.Enable().SetInt(charPart + charProduced);
		}, skipValidate: true);
		return 1;
	}

	public static int HandleCharAshing(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		double num = container.ReadTagDouble("CONTAINER_TEMP_TAG");
		if (num <= 150.0)
		{
			return 0;
		}
		int charPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("char"));
		if (charPart <= 0)
		{
			return 0;
		}
		if (WaterHelper.IsWet(container))
		{
			return 0;
		}
		double num2 = Math.Min(1.0, (num - 150.0) / 10.0);
		int amountToBurn = (int)Math.Round((double)charPart * 0.005 * num2);
		if (amountToBurn <= 0)
		{
			return 0;
		}
		int ashProduced = (int)Math.Round((double)amountToBurn * 0.25);
		int mineralPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("mineral"));
		container.ModifyTag(Liquid.GetCurrentPartFromId("char"), delegate(TagState state)
		{
			state.Enable().SetInt(charPart - amountToBurn);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("mineral"), delegate(TagState state)
		{
			state.Enable().SetInt(mineralPart + ashProduced);
		}, skipValidate: true);
		return 1;
	}

	public static int HandleSaltpeterReaction(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		int num = container.ReadTagInt(Liquid.GetCurrentPartFromId("catalytic_culture"));
		if (num <= 0)
		{
			return 0;
		}
		double num2 = container.ReadTagDouble("CONTAINER_TEMP_TAG");
		if (num2 < 20.0 || num2 > 40.0)
		{
			return 0;
		}
		int wastePart = container.ReadTagInt(Liquid.GetCurrentPartFromId("organic_waste"));
		if (wastePart <= 0)
		{
			return 0;
		}
		int mineralPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("mineral"));
		if (mineralPart <= 0)
		{
			return 0;
		}
		double num3 = Math.Min(1.0, (double)num * 20.0 / (double)wastePart);
		int amountToReact = (int)Math.Round((double)wastePart * 0.2 * num3);
		amountToReact = Math.Max(amountToReact, Math.Min(wastePart, (int)(10.0 * num3)));
		long val = (long)Math.Floor((double)(mineralPart * 10) / 0.25);
		amountToReact = (int)Math.Min(amountToReact, Math.Min(wastePart, val));
		if (amountToReact <= 0)
		{
			return 0;
		}
		int saltpeterProduced = (int)Math.Round((double)amountToReact * 0.25);
		int debrisProduced = amountToReact - saltpeterProduced;
		int mineralUsed = Math.Min(mineralPart, (int)Math.Round((double)saltpeterProduced / 10.0, MidpointRounding.AwayFromZero));
		int saltpeterPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("saltpeter"));
		int debrisPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("debris"));
		container.ModifyTag(Liquid.GetCurrentPartFromId("organic_waste"), delegate(TagState state)
		{
			state.Enable().SetInt(wastePart - amountToReact);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("mineral"), delegate(TagState state)
		{
			state.Enable().SetInt(mineralPart - mineralUsed);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("saltpeter"), delegate(TagState state)
		{
			state.Enable().SetInt(saltpeterPart + saltpeterProduced);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("debris"), delegate(TagState state)
		{
			state.Enable().SetInt(debrisPart + debrisProduced);
		}, skipValidate: true);
		return 1;
	}

	public static int HandleBlackPowderReaction(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		int sulfurPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("sulfur"));
		if (sulfurPart <= 0)
		{
			return 0;
		}
		int saltpeterPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("saltpeter"));
		if (saltpeterPart <= 0)
		{
			return 0;
		}
		int charPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("char"));
		if (charPart <= 0)
		{
			return 0;
		}
		int num = Math.Min(saltpeterPart / 15, Math.Min(charPart / 3, sulfurPart / 2));
		if (num <= 0)
		{
			return 0;
		}
		int val = (int)Math.Round((double)num * 0.2);
		val = Math.Max(val, Math.Min(num, 50));
		val = Math.Min(val, num);
		int saltpeterUsed = val * 15;
		int charUsed = val * 3;
		int sulfurUsed = val * 2;
		int produced = saltpeterUsed + charUsed + sulfurUsed;
		int blackPowderPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("black_powder"));
		container.ModifyTag(Liquid.GetCurrentPartFromId("saltpeter"), delegate(TagState state)
		{
			state.Enable().SetInt(saltpeterPart - saltpeterUsed);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("char"), delegate(TagState state)
		{
			state.Enable().SetInt(charPart - charUsed);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("sulfur"), delegate(TagState state)
		{
			state.Enable().SetInt(sulfurPart - sulfurUsed);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("black_powder"), delegate(TagState state)
		{
			state.Enable().SetInt(blackPowderPart + produced);
		}, skipValidate: true);
		return 1;
	}

	public static int HandleCatalyticCultureHeat(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		int num = container.ReadTagInt(Liquid.GetCurrentPartFromId("catalytic_culture"));
		if (num <= 0)
		{
			return 0;
		}
		double num2 = container.ReadTagDouble("CONTAINER_TEMP_TAG");
		if (num2 < 70.0)
		{
			return 0;
		}
		int remaining = ((!(num2 >= 100.0)) ? ((int)Math.Max(0.0, (double)num * 0.8)) : 0);
		container.ModifyTag(Liquid.GetCurrentPartFromId("catalytic_culture"), delegate(TagState state)
		{
			state.Enable().SetInt(remaining);
		}, skipValidate: true);
		return 1;
	}

	public static int HandleNightmareCapExtractDegradation(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		double num = container.ReadTagDouble("CONTAINER_TEMP_TAG");
		int extractAmount = container.ReadTagInt(Liquid.GetCurrentPartFromId("nightmare_extract"));
		if (extractAmount <= 0)
		{
			return 0;
		}
		if (num < 50.0)
		{
			return 0;
		}
		double num2 = 0.0;
		if (num >= 50.0 && num < 70.0)
		{
			num2 = 0.1 * ((num - 50.0) / 2.0);
		}
		else if (num >= 70.0 && num < 100.0)
		{
			num2 = 0.1 + 0.8 * ((num - 70.0) / 30.0);
		}
		else if (num >= 100.0)
		{
			num2 = 0.9 + 0.1 * Math.Min((num - 100.0) / 20.0, 1.0);
		}
		int destroyedAmount = (int)((double)extractAmount * num2);
		if (destroyedAmount > 0)
		{
			container.ModifyTag(Liquid.GetCurrentPartFromId("nightmare_extract"), delegate(TagState state)
			{
				state.Enable().SetInt(extractAmount - destroyedAmount);
			}, skipValidate: true);
		}
		return destroyedAmount;
	}

	public static int HandleNightmareCapMushDegradation(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		double num = container.ReadTagDouble("CONTAINER_TEMP_TAG");
		int mushAmount = container.ReadTagInt(Liquid.GetCurrentPartFromId("nightmare_cap_mush"));
		if (mushAmount <= 0)
		{
			return 0;
		}
		if (num < 50.0)
		{
			return 0;
		}
		double num2 = 0.0;
		if (num >= 50.0 && num < 70.0)
		{
			num2 = 0.1 * ((num - 50.0) / 10.0);
		}
		else if (num >= 70.0 && num < 100.0)
		{
			num2 = 0.1 + 0.8 * ((num - 70.0) / 30.0);
		}
		else if (num >= 100.0)
		{
			num2 = 0.9 + 0.1 * Math.Min((num - 100.0) / 20.0, 1.0);
		}
		int degradedAmount = (int)((double)mushAmount * num2);
		if (degradedAmount > 0)
		{
			container.ModifyTag(Liquid.GetCurrentPartFromId("nightmare_cap_mush"), delegate(TagState state)
			{
				state.Enable().SetInt(mushAmount - degradedAmount);
			}, skipValidate: true);
			int currentPlantMatter = container.ReadTagInt(Liquid.GetCurrentPartFromId("plant_matter"));
			container.ModifyTag(Liquid.GetCurrentPartFromId("plant_matter"), delegate(TagState state)
			{
				state.Enable().SetInt(currentPlantMatter + degradedAmount);
			}, skipValidate: true);
		}
		return degradedAmount;
	}

	public static int HandleChlorine(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		int num = container.ReadTagInt(Liquid.GetCurrentPartFromId("chlorine"));
		int microbePart = container.ReadTagInt(Liquid.GetCurrentPartFromId("microbe"));
		int num2 = container.ReadTagInt(Liquid.GetCurrentPartFromId("chemical_contaminant"));
		int num3 = container.ReadTagInt(Liquid.GetCurrentPartFromId("water"));
		if (num <= 0 || num3 <= 0)
		{
			return 0;
		}
		int totalVolume = WaterHelper.GetTotalVolume(container);
		int num4 = Math.Min(num, 15000);
		long num5 = (long)((double)num4 * 5.1);
		int num6 = (int)((float)totalVolume * 0.007f);
		int num7 = (int)((num2 > num6) ? Math.Min(num2 - num6, num5) : 0);
		num5 -= num7;
		int newChemicals = num2 - num7;
		int microbesDestroyed = (int)Math.Min(microbePart, num5);
		num5 -= microbesDestroyed;
		int culturePart = container.ReadTagInt(Liquid.GetCurrentPartFromId("catalytic_culture"));
		int cultureDestroyed = (int)Math.Min(culturePart, num5);
		int chlorineAfterReaction = num - num4;
		int selfDegraded = Math.Min(chlorineAfterReaction, Math.Max(1000, (int)((double)chlorineAfterReaction * 0.2)));
		container.ModifyTag(Liquid.GetCurrentPartFromId("chlorine"), delegate(TagState state)
		{
			state.Enable().SetInt(chlorineAfterReaction - selfDegraded);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("microbe"), delegate(TagState state)
		{
			state.Enable().SetInt(microbePart - microbesDestroyed);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("chemical_contaminant"), delegate(TagState state)
		{
			state.Enable().SetInt(newChemicals);
		}, skipValidate: true);
		if (cultureDestroyed > 0)
		{
			container.ModifyTag(Liquid.GetCurrentPartFromId("catalytic_culture"), delegate(TagState state)
			{
				state.Enable().SetInt(culturePart - cultureDestroyed);
			}, skipValidate: true);
		}
		return 1;
	}

	public static int HandleAcidBaseNeutralization(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		int acidPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("acid"));
		int basePart = container.ReadTagInt(Liquid.GetCurrentPartFromId("base"));
		if (acidPart <= 0 || basePart <= 0)
		{
			return 0;
		}
		int num = Math.Min(acidPart, basePart);
		int amountToNeutralize = Math.Min(num, Math.Max(1000, (int)((double)num * 0.1)));
		container.ModifyTag(Liquid.GetCurrentPartFromId("acid"), delegate(TagState state)
		{
			state.Enable().SetInt(acidPart - amountToNeutralize);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("base"), delegate(TagState state)
		{
			state.Enable().SetInt(basePart - amountToNeutralize);
		}, skipValidate: true);
		return 1;
	}

	public static int HandleOrganicWasteMineralization(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		int acidPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("acid"));
		int basePart = container.ReadTagInt(Liquid.GetCurrentPartFromId("base"));
		int organicWastePart = container.ReadTagInt(Liquid.GetCurrentPartFromId("organic_waste"));
		int mineralPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("mineral"));
		if (organicWastePart <= 0)
		{
			return 0;
		}
		int num = acidPart + basePart;
		if (num <= 0)
		{
			return 0;
		}
		int organicWasteToProcess = (int)Math.Min(organicWastePart, (long)num * 40L);
		if (organicWasteToProcess <= 0)
		{
			return 0;
		}
		int num2 = (organicWasteToProcess + 39) / 40;
		int mineralProduced = organicWasteToProcess / 10;
		int acidConsumed = Math.Min(acidPart, num2);
		int baseConsumed = Math.Min(basePart, num2 - acidConsumed);
		container.ModifyTag(Liquid.GetCurrentPartFromId("organic_waste"), delegate(TagState state)
		{
			state.Enable().SetInt(organicWastePart - organicWasteToProcess);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("mineral"), delegate(TagState state)
		{
			state.Enable().SetInt(mineralPart + mineralProduced);
		}, skipValidate: true);
		if (acidConsumed > 0)
		{
			container.ModifyTag(Liquid.GetCurrentPartFromId("acid"), delegate(TagState state)
			{
				state.Enable().SetInt(acidPart - acidConsumed);
			}, skipValidate: true);
		}
		if (baseConsumed > 0)
		{
			container.ModifyTag(Liquid.GetCurrentPartFromId("base"), delegate(TagState state)
			{
				state.Enable().SetInt(basePart - baseConsumed);
			}, skipValidate: true);
		}
		return 1;
	}

	public static int HandleAcidBaseMicrobeKill(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		int acidPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("acid"));
		int basePart = container.ReadTagInt(Liquid.GetCurrentPartFromId("base"));
		int microbePart = container.ReadTagInt(Liquid.GetCurrentPartFromId("microbe"));
		if (microbePart <= 0)
		{
			return 0;
		}
		int num = acidPart + basePart;
		if (num <= 0)
		{
			return 0;
		}
		int microbeToKill = (int)Math.Min(microbePart, (long)num * 20L);
		if (microbeToKill <= 0)
		{
			return 0;
		}
		int num2 = (microbeToKill + 99) / 100;
		int acidConsumed = Math.Min(acidPart, num2);
		int baseConsumed = Math.Min(basePart, num2 - acidConsumed);
		container.ModifyTag(Liquid.GetCurrentPartFromId("microbe"), delegate(TagState state)
		{
			state.Enable().SetInt(microbePart - microbeToKill);
		}, skipValidate: true);
		if (acidConsumed > 0)
		{
			container.ModifyTag(Liquid.GetCurrentPartFromId("acid"), delegate(TagState state)
			{
				state.Enable().SetInt(acidPart - acidConsumed);
			}, skipValidate: true);
		}
		if (baseConsumed > 0)
		{
			container.ModifyTag(Liquid.GetCurrentPartFromId("base"), delegate(TagState state)
			{
				state.Enable().SetInt(basePart - baseConsumed);
			}, skipValidate: true);
		}
		return 1;
	}

	public static int HandleStabilizingAgentSedimentation(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		int acidPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("acid"));
		int basePart = container.ReadTagInt(Liquid.GetCurrentPartFromId("base"));
		int stabilizingAgentPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("stabilizing_agent"));
		int debrisPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("debris"));
		if (stabilizingAgentPart <= 0)
		{
			return 0;
		}
		if (acidPart <= 0 && basePart <= 0)
		{
			return 0;
		}
		int num = Math.Min(acidPart + basePart, stabilizingAgentPart);
		int amountToNeutralize = Math.Min(num, Math.Max(1000, (int)((double)num * 0.2)));
		container.ModifyTag(Liquid.GetCurrentPartFromId("stabilizing_agent"), delegate(TagState state)
		{
			state.Enable().SetInt(stabilizingAgentPart - amountToNeutralize);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("debris"), delegate(TagState state)
		{
			state.Enable().SetInt(debrisPart + amountToNeutralize);
		}, skipValidate: true);
		int acidToRemove = Math.Min(acidPart, Math.Max(100, (int)((double)acidPart * 0.05)));
		int baseToRemove = Math.Min(basePart, Math.Max(100, (int)((double)basePart * 0.05)));
		container.ModifyTag(Liquid.GetCurrentPartFromId("acid"), delegate(TagState state)
		{
			state.Enable().SetInt(Math.Max(0, acidPart - acidToRemove));
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("base"), delegate(TagState state)
		{
			state.Enable().SetInt(Math.Max(0, basePart - baseToRemove));
		}, skipValidate: true);
		return 1;
	}

	public static int HandleProteinPrecipitation(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		int acidPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("acid"));
		int basePart = container.ReadTagInt(Liquid.GetCurrentPartFromId("base"));
		int proteinPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("protein"));
		int debrisPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("debris"));
		if (proteinPart <= 0)
		{
			return 0;
		}
		int num = Math.Max(0, acidPart - basePart);
		int num2 = Math.Max(0, basePart - acidPart);
		int num3 = num + num2;
		if (num3 <= 0)
		{
			return 0;
		}
		int num4 = Math.Min(num3, proteinPart);
		int amountToDenature = Math.Max(1, (int)((double)num4 * 0.2));
		amountToDenature = Math.Min(amountToDenature, num4);
		int acidToRemove = Math.Min(num, amountToDenature);
		int baseToRemove = Math.Min(num2, amountToDenature - acidToRemove);
		container.ModifyTag(Liquid.GetCurrentPartFromId("protein"), delegate(TagState state)
		{
			state.Enable().SetInt(proteinPart - amountToDenature);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("debris"), delegate(TagState state)
		{
			state.Enable().SetInt(debrisPart + amountToDenature);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("acid"), delegate(TagState state)
		{
			state.Enable().SetInt(Math.Max(0, acidPart - acidToRemove));
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("base"), delegate(TagState state)
		{
			state.Enable().SetInt(Math.Max(0, basePart - baseToRemove));
		}, skipValidate: true);
		return 1;
	}

	public static int HandleSugarPrecipitation(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		int sugarPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("sugar"));
		if (sugarPart <= 0)
		{
			return 0;
		}
		int acidPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("acid"));
		int basePart = container.ReadTagInt(Liquid.GetCurrentPartFromId("base"));
		int num = Math.Max(0, acidPart - basePart);
		int num2 = Math.Max(0, basePart - acidPart);
		int num3 = num + num2;
		if (num3 <= 0)
		{
			return 0;
		}
		int num4 = Math.Min(num3, sugarPart);
		int amountToBreakDown = Math.Max(1, (int)((double)num4 * 0.2));
		amountToBreakDown = Math.Min(amountToBreakDown, num4);
		int acidToRemove = Math.Min(num, amountToBreakDown);
		int baseToRemove = Math.Min(num2, amountToBreakDown - acidToRemove);
		int debrisPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("debris"));
		container.ModifyTag(Liquid.GetCurrentPartFromId("sugar"), delegate(TagState state)
		{
			state.Enable().SetInt(sugarPart - amountToBreakDown);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("debris"), delegate(TagState state)
		{
			state.Enable().SetInt(debrisPart + amountToBreakDown);
		}, skipValidate: true);
		if (acidToRemove > 0)
		{
			container.ModifyTag(Liquid.GetCurrentPartFromId("acid"), delegate(TagState state)
			{
				state.Enable().SetInt(acidPart - acidToRemove);
			}, skipValidate: true);
		}
		if (baseToRemove > 0)
		{
			container.ModifyTag(Liquid.GetCurrentPartFromId("base"), delegate(TagState state)
			{
				state.Enable().SetInt(basePart - baseToRemove);
			}, skipValidate: true);
		}
		return 1;
	}

	public static int HandleLipobondAgentSedimentation(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		int lipobondAgentPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("lipobond_agent"));
		int oilPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("fat"));
		int debrisPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("debris"));
		if (lipobondAgentPart <= 0)
		{
			return 0;
		}
		if (oilPart <= 0)
		{
			return 0;
		}
		int num = (int)Math.Min(oilPart, (long)lipobondAgentPart * 8L);
		int oilToSediment = Math.Min(num, Math.Max(1000, (int)((double)num * 0.2)));
		int lipobondConsumed = oilToSediment / 8;
		container.ModifyTag(Liquid.GetCurrentPartFromId("fat"), delegate(TagState state)
		{
			state.Enable().SetInt(oilPart - oilToSediment);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("lipobond_agent"), delegate(TagState state)
		{
			state.Enable().SetInt(lipobondAgentPart - lipobondConsumed);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("debris"), delegate(TagState state)
		{
			state.Enable().SetInt(debrisPart + oilToSediment + lipobondConsumed);
		}, skipValidate: true);
		return 1;
	}

	public static int HandleMethylolHeatReaction(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		int methylolPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("methylol"));
		int reducingAgentPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("reducing_agent"));
		int fantaPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("fanta"));
		int num = container.ReadTagInt(Liquid.GetCurrentPartFromId("stabilizing_agent"));
		double num2 = container.ReadTagDouble("CONTAINER_TEMP_TAG");
		if (methylolPart <= 0)
		{
			return 0;
		}
		if (methylolPart <= num)
		{
			return 0;
		}
		int num3 = Math.Min(methylolPart - num, reducingAgentPart);
		double num4 = 0.0;
		if (num2 >= 110.0 && num2 < 120.0)
		{
			num4 = 0.025;
		}
		else
		{
			if (!(num2 >= 120.0) || !(num2 < 130.0))
			{
				return 0;
			}
			num4 = 0.15;
		}
		int amountToReact = Math.Min(num3, Math.Max(1000, (int)((double)num3 * num4)));
		container.ModifyTag(Liquid.GetCurrentPartFromId("methylol"), delegate(TagState state)
		{
			state.Enable().SetInt(methylolPart - amountToReact);
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("reducing_agent"), delegate(TagState state)
		{
			state.Enable().SetInt(Math.Max(0, reducingAgentPart - (int)Math.Round((double)amountToReact * 0.75)));
		}, skipValidate: true);
		container.ModifyTag(Liquid.GetCurrentPartFromId("fanta"), delegate(TagState state)
		{
			state.Enable().SetInt(fantaPart + (int)Math.Round((double)amountToReact * 0.1));
		}, skipValidate: true);
		return 1;
	}

	public static int HandleFantaHeat(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		double num = container.ReadTagDouble("CONTAINER_TEMP_TAG");
		int fantaPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("fanta"));
		if (fantaPart <= 0)
		{
			return 0;
		}
		if (num >= 130.0)
		{
			fantaPart = (int)Math.Max(0.0, (double)fantaPart * 0.98);
		}
		container.ModifyTag(Liquid.GetCurrentPartFromId("fanta"), delegate(TagState state)
		{
			state.Enable().SetInt(fantaPart);
		}, skipValidate: true);
		return 1;
	}

	public static int HandleMicrobeHeat(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		double num = container.ReadTagDouble("CONTAINER_TEMP_TAG");
		int microbePart = container.ReadTagInt(Liquid.GetCurrentPartFromId("microbe"));
		if (microbePart <= 0)
		{
			return 0;
		}
		if (num >= 100.0)
		{
			microbePart = 0;
		}
		else if (num >= 70.0)
		{
			microbePart = (int)Math.Max(0.0, (double)microbePart * 0.8);
		}
		container.ModifyTag(Liquid.GetCurrentPartFromId("microbe"), delegate(TagState state)
		{
			state.Enable().SetInt(microbePart);
		}, skipValidate: true);
		return 1;
	}

	public static int HandleMicrobeAlcohol(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		int num = container.ReadTagInt(Liquid.GetCurrentPartFromId("alcohol"));
		int microbePart = container.ReadTagInt(Liquid.GetCurrentPartFromId("microbe"));
		if (num <= 0 || microbePart <= 0)
		{
			return 0;
		}
		int totalVolume = WaterHelper.GetTotalVolume(container);
		if ((double)num < (double)totalVolume * 0.4)
		{
			return 0;
		}
		int num2 = Math.Min(microbePart, num);
		microbePart -= num2;
		container.ModifyTag(Liquid.GetCurrentPartFromId("microbe"), delegate(TagState state)
		{
			state.Enable().SetInt(microbePart);
		}, skipValidate: true);
		return 1;
	}

	public static int HandleOrganicWasteHeat(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			return 0;
		}
		double num = container.ReadTagDouble("CONTAINER_TEMP_TAG");
		int organicWastePart = container.ReadTagInt(Liquid.GetCurrentPartFromId("organic_waste"));
		if (organicWastePart <= 0)
		{
			return 0;
		}
		if (num >= 80.0)
		{
			int val = ((!(num >= 100.0)) ? ((int)Math.Ceiling((double)organicWastePart * 0.15)) : organicWastePart);
			val = Math.Min(val, organicWastePart);
			int num2 = (int)Math.Round((double)val * 0.33);
			organicWastePart -= val;
			int physicalContaminantPart = container.ReadTagInt(Liquid.GetCurrentPartFromId("physical_contaminant"));
			physicalContaminantPart += num2;
			container.ModifyTag(Liquid.GetCurrentPartFromId("organic_waste"), delegate(TagState state)
			{
				state.Enable().SetInt(organicWastePart);
			}, skipValidate: true);
			container.ModifyTag(Liquid.GetCurrentPartFromId("physical_contaminant"), delegate(TagState state)
			{
				state.Enable().SetInt(physicalContaminantPart);
			}, skipValidate: true);
		}
		return 1;
	}

	private static double MixTemperature(int receiverVolume, double receiverTemp, int incomingVolume, double incomingTemp)
	{
		long num = (long)receiverVolume + (long)incomingVolume;
		if (num == 0L)
		{
			return 0.0;
		}
		return ((double)receiverVolume * receiverTemp + (double)incomingVolume * incomingTemp) / (double)num;
	}

	public static void HandleReceiveLiquidTemp(GameItem container, int volume, double sourceTemp = 26.0)
	{
		if (volume > 0)
		{
			int totalVolume = WaterHelper.GetTotalVolume(container);
			double receiverTemp = container.ReadTagDouble("CONTAINER_TEMP_TAG");
			double newTemp = MixTemperature(totalVolume, receiverTemp, volume, sourceTemp);
			container.ModifyTag("CONTAINER_TEMP_TAG", delegate(TagState state)
			{
				state.Enable().SetDouble(newTemp);
			}, skipValidate: true);
		}
	}

	public static void HandleReceiveLiquidTemp(GameItem container, int volume, GameItem sourceContainer)
	{
		double sourceTemp = sourceContainer.ReadTagDouble("CONTAINER_TEMP_TAG");
		HandleReceiveLiquidTemp(container, volume, sourceTemp);
	}

	public static void HandleEmptyContainerTemp(GameItem container)
	{
		if (WaterHelper.IsEmpty(container))
		{
			container.ModifyTag("CONTAINER_TEMP_TAG", delegate(TagState state)
			{
				state.Enable().SetDouble(24.0);
			}, skipValidate: true);
		}
	}

	public static void InitContainerTemp(GameItem container)
	{
		if (!container.IsTag("CONTAINER_TEMP_TAG"))
		{
			container.ModifyTag("CONTAINER_TEMP_TAG", delegate(TagState state)
			{
				state.Enable().SetDouble(24.0);
			}, skipValidate: true);
		}
	}

	public static double ConvertCtoK(double celsius)
	{
		return celsius + 273.15;
	}

	public static void TransferLiquidToChem(GameItem container, GameItem chemicalItem, int volumeInPart)
	{
		List<KeyValuePair<string, int>> liquidList = WaterHelper.RemoveAndReturn(container, volumeInPart);
		AddLiquidToChemFromList(chemicalItem, liquidList);
	}

	public static void AddLiquidToChemFromList(GameItem chemicalItem, List<KeyValuePair<string, int>> liquidList)
	{
		foreach (KeyValuePair<string, int> liquid in liquidList)
		{
			chemicalItem.ModifyTag(Liquid.GetCurrentPartFromId(liquid.Key), delegate(TagState state)
			{
				state.Enable().SetInt(liquid.Value);
			});
		}
	}

	public static void RemoveAllLiquid(GameItem chemicalItem)
	{
		foreach (Liquid liquid in Liquid.Liquids)
		{
			chemicalItem.ModifyTag(liquid.currentPart, delegate(TagState state)
			{
				state.Enable().SetInt(0);
			});
		}
	}

	public static void RunNightlyChemicalSimulation()
	{
		List<GameItem> list = new List<GameItem>();
		List<GameItem> allItems = EmporiumEntry.Instance.GetAllItems();
		allItems.AddRange(HiddenStashHelper.GetParkedItems());
		int num = 0;
		foreach (GameItem item in allItems)
		{
			if (item != null && item.onOneSecondItemFunc != null && (!(item.onOneSecondItemFunc == containerTempTick) || !WaterHelper.IsEmpty(item)))
			{
				if (item.onOneSecondItemFunc == containerTempTick)
				{
					num++;
				}
				list.Add(item);
			}
		}
		Stopwatch stopwatch = Stopwatch.StartNew();
		IsNightSimulationRunning = true;
		try
		{
			for (int i = 0; i < 360; i++)
			{
				foreach (GameItem item2 in list)
				{
					if (item2.onOneSecondItemFunc != null && (!(item2 is GameItemElement gameItemElement) || !gameItemElement.IsDestroyed()))
					{
						item2.onOneSecondItemFunc(item2, item2.parentInventory, null);
					}
				}
			}
		}
		finally
		{
			IsNightSimulationRunning = false;
		}
		Debug.Log(string.Format("[Night] chemistry simulation: {0} ticking items ({1} filled liquid containers), {2} ms, settled container skip {3}", list.Count, num, stopwatch.ElapsedMilliseconds, IsReactionSkipAllowed() ? "on" : (SkipSettledReactions ? "off (a mod patches the chemistry)" : "off (chem-skip)")));
	}
}
