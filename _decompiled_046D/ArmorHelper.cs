using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ArmorHelper
{
	private class DamageSprites
	{
		public string atlasPath;

		public string normal;

		public string damaged;

		public string veryDamaged;
	}

	public struct ArmorStats
	{
		public int currentArmor;

		public int maxArmor;

		public int efficiency;

		public int mitigation;

		public int protection;

		public int resilience;

		public int accuracyModifier;

		public int dodgeModifier;
	}

	public const string ARMOR_TAG = "armor_item";

	public const string DEFAULT_ARMOR_VALUE = "default_armor_value";

	public const string CURRENT_MAX_ARMOR_VALUE = "current_max_armor_value";

	public const string CURRENT_ARMOR_VALUE = "current_armor_value";

	public const string ARMOR_EFFICIENCY = "armor_efficiency";

	public const string ARMOR_MITIGATION = "armor_mitigation";

	public const string ARMOR_PROTECTION = "armor_protection";

	public const string ARMOR_RESILIENCE = "armor_resilience";

	public const string ARMOR_ACCURACY_MODIFIER = "armor_accuracy_modifier";

	public const string ARMOR_DODGE_MODIFIER = "armor_dodge_modifier";

	public const string ARMOR_PLATE_TAG = "armor_plate";

	public const string ARMOR_PLATE_CARRIER_TAG = "armor_plate_carrier";

	public const int DAMAGED_PERCENT = 50;

	public const int VERY_DAMAGED_PERCENT = 25;

	private static readonly Dictionary<string, DamageSprites> damageSpritesByIdentifier = new Dictionary<string, DamageSprites>();

	public static void RegisterDamageSprites(string identifier, string atlasPath, string normalSprite, string damagedSprite, string veryDamagedSprite)
	{
		if (!string.IsNullOrEmpty(identifier))
		{
			damageSpritesByIdentifier[identifier] = new DamageSprites
			{
				atlasPath = atlasPath,
				normal = normalSprite,
				damaged = damagedSprite,
				veryDamaged = veryDamagedSprite
			};
		}
	}

	public static void RefreshDamageSprite(GameItem item)
	{
		if (item == null || string.IsNullOrEmpty(item.identifier) || !damageSpritesByIdentifier.TryGetValue(item.identifier, out var value))
		{
			return;
		}
		int num = item.ReadTagInt("current_armor_value");
		int num2 = item.ReadTagInt("current_max_armor_value");
		string text = value.normal;
		if (num * 100 <= num2 * 25)
		{
			text = value.veryDamaged;
		}
		else if (num * 100 <= num2 * 50)
		{
			text = value.damaged;
		}
		if (!(item.spriteAtlasPath == value.atlasPath) || !(item.spritePath == text))
		{
			if (item is GameItemElement)
			{
				item.SetSpriteQuick(value.atlasPath, text);
			}
			else
			{
				item.SetSprite(value.atlasPath, text);
			}
		}
	}

	public static void SetArmorValue(GameItem item, int armorValue)
	{
		int b = item.ReadTagInt("current_max_armor_value");
		int newArmor = Mathf.Clamp(armorValue, 0, Mathf.Max(0, b));
		item.ModifyTag("current_armor_value", delegate(TagState state)
		{
			state.Enable().SetInt(newArmor);
		});
		RefreshDamageSprite(item);
	}

	public static void InitArmorPlate(GameItem item)
	{
		item.EnableTag("armor_plate");
	}

	public static bool IsPlate(GameItem item)
	{
		return item?.IsTag("armor_plate") ?? false;
	}

	public static bool IsPlateCarrier(GameItem item)
	{
		return item?.IsTag("armor_plate_carrier") ?? false;
	}

	public static GameSlotInventory SetupPlateSlot(GameItem carrier, string backgroundAtlas = "Items/items_armor", string backgroundSprite = "titan_armor")
	{
		GameSlotInventory gameSlotInventory = new GameSlotInventory(3, 3);
		gameSlotInventory.SetBackgroundFadeSprite(backgroundAtlas, backgroundSprite);
		gameSlotInventory.mayInventoryAddItemFunc = (GameItem item, GameInventory _) => IsPlate(item) && GeneralHelper.IsItemOwned(item);
		gameSlotInventory.maxSlotAddItemFunc = (GameItem item, GameInventory _, SlotMarker _) => IsPlate(item) ? 1 : 0;
		PixelWindow contentWindow = MachineHelper.CreateMachineryWindow(true, MachineHelper.Panel(LocHelper.GetLocalizedMechanicOrDefault("mech_armor_vest_label_plate", "Plate"), gameSlotInventory, "plate"));
		carrier.SetContentWindow(contentWindow);
		carrier.EnableTag("armor_plate_carrier");
		return gameSlotInventory;
	}

	public static GameItem GetCarriedPlate(GameItem carrier)
	{
		if (!IsPlateCarrier(carrier))
		{
			return null;
		}
		List<GameItem> list = GraphUtils.FindAllChildrenType(carrier, (GameItem item) => IsPlate(item));
		if (list.Count <= 0)
		{
			return null;
		}
		return list[0];
	}

	public static ArmorStats GetArmorStats(GameItem item, bool withCarriedPlate = true)
	{
		ArmorStats result = default(ArmorStats);
		if (item == null || !item.IsTag("armor_item"))
		{
			return result;
		}
		result.currentArmor = item.ReadTagInt("current_armor_value");
		result.maxArmor = item.ReadTagInt("current_max_armor_value");
		result.efficiency = item.ReadTagInt("armor_efficiency");
		result.mitigation = item.ReadTagInt("armor_mitigation");
		result.protection = item.ReadTagInt("armor_protection");
		result.resilience = item.ReadTagInt("armor_resilience");
		result.accuracyModifier = item.ReadTagInt("armor_accuracy_modifier");
		result.dodgeModifier = item.ReadTagInt("armor_dodge_modifier");
		GameItem gameItem = (withCarriedPlate ? GetCarriedPlate(item) : null);
		if (gameItem != null)
		{
			ArmorStats armorStats = GetArmorStats(gameItem, withCarriedPlate: false);
			result.currentArmor += armorStats.currentArmor;
			result.maxArmor += armorStats.maxArmor;
			result.efficiency = Mathf.Min(100, result.efficiency + armorStats.efficiency);
			result.mitigation = Mathf.Min(100, result.mitigation + armorStats.mitigation);
			result.protection += armorStats.protection;
			result.resilience += armorStats.resilience;
			result.accuracyModifier += armorStats.accuracyModifier;
			result.dodgeModifier += armorStats.dodgeModifier;
		}
		return result;
	}

	public static int DistributeDamage(List<GameItem> allArmorItem, int damage, GameCharacterItem entity)
	{
		int num = damage * -1;
		int absorbedDamdage = 0;
		for (bool flag = true; flag && num > 0; flag = AnyArmorValueRemain(allArmorItem))
		{
			foreach (GameItem item in allArmorItem)
			{
				int armorValue = item.GetTagReadonly("current_armor_value").GetInt();
				if (armorValue > 0 && num > 0)
				{
					if (!RNG.Roll(item.GetTagReadonly("armor_mitigation").GetInt()))
					{
						item.ModifyTag("current_armor_value", delegate(TagState state)
						{
							state.SetInt(armorValue - 1);
						});
						RefreshDamageSprite(item);
					}
					num--;
					absorbedDamdage++;
				}
				if (num <= 0)
				{
					return 0;
				}
			}
		}
		if (absorbedDamdage != 0)
		{
			ActionQueue.current.Add(new EmptyAction(0.20000000298023224).SetBeginFunc(delegate
			{
				CombatLog.log(entity.name + "'s armor was able to defend against " + absorbedDamdage + " damage!");
				SplashTextManager.Instance.DisplayFloatText(entity, (-absorbedDamdage).ToString(), SplashTextManager.TextMode.ArmorDamage);
			}));
		}
		return num;
	}

	public static int DistributeDamageWithEfficiency(List<GameItem> allArmorItem, int damage, GameCharacterItem entity)
	{
		int num = damage * -1;
		int absorbedDamdage = 0;
		allArmorItem.OrderBy((GameItem item) => item.GetTagReadonly("armor_efficiency").GetInt()).ToList();
		foreach (GameItem item in allArmorItem)
		{
			int @int = item.GetTagReadonly("current_armor_value").GetInt();
			int int2 = item.GetTagReadonly("armor_resilience").GetInt();
			if (0 >= @int && int2 > 0)
			{
				int num2 = 0;
				num2 = ((num <= int2) ? num : int2);
				num -= num2;
				absorbedDamdage += num2;
			}
		}
		foreach (GameItem item2 in allArmorItem)
		{
			int int3 = item2.GetTagReadonly("armor_protection").GetInt();
			int armorValue2 = item2.GetTagReadonly("current_armor_value").GetInt();
			if (int3 > 0 || num < 1)
			{
				int maxBlockingDamage = 0;
				if (num > int3)
				{
					maxBlockingDamage = int3;
				}
				else
				{
					maxBlockingDamage = num;
				}
				if (armorValue2 <= maxBlockingDamage)
				{
					int3 = armorValue2;
				}
				num -= maxBlockingDamage;
				absorbedDamdage += maxBlockingDamage;
				item2.ModifyTag("current_armor_value", delegate(TagState state)
				{
					state.SetInt(armorValue2 - maxBlockingDamage);
				});
				RefreshDamageSprite(item2);
				if (num < 1)
				{
					break;
				}
			}
		}
		for (int i = 0; i <= num; i++)
		{
			foreach (GameItem item3 in allArmorItem)
			{
				int armorValue = item3.GetTagReadonly("current_armor_value").GetInt();
				int int4 = item3.GetTagReadonly("armor_efficiency").GetInt();
				if (armorValue <= 0 || num <= 0 || !RNG.Roll(int4))
				{
					continue;
				}
				if (!RNG.Roll(item3.GetTagReadonly("armor_mitigation").GetInt()))
				{
					item3.ModifyTag("current_armor_value", delegate(TagState state)
					{
						state.SetInt(armorValue - 1);
					});
					RefreshDamageSprite(item3);
				}
				num--;
				absorbedDamdage++;
				break;
			}
		}
		if (absorbedDamdage != 0)
		{
			ActionQueue.current.Add(new EmptyAction(0.20000000298023224).SetBeginFunc(delegate
			{
				CombatLog.log(entity.name + "'s armor was able to defend against " + absorbedDamdage + " damage!");
				SplashTextManager.Instance.DisplayFloatText(entity, (-absorbedDamdage).ToString(), SplashTextManager.TextMode.ArmorDamage);
			}));
		}
		return num;
	}

	public static bool AnyArmorValueRemain(List<GameItem> allArmorItem)
	{
		bool result = false;
		foreach (GameItem item in allArmorItem)
		{
			if (item.GetTagReadonly("current_armor_value").GetInt() > 0)
			{
				result = true;
			}
		}
		return result;
	}

	public static void CreateArmorItemTooltip(RichTextBuilder builder, GameItem item)
	{
		if (!item.IsTag("armor_item") || item.IsTag("BACKPACK_TAG"))
		{
			return;
		}
		ArmorStats armorStats = GetArmorStats(item);
		int maxArmor = armorStats.maxArmor;
		if (maxArmor <= 0)
		{
			return;
		}
		int currentArmor = armorStats.currentArmor;
		int mitigation = armorStats.mitigation;
		int protection = armorStats.protection;
		int resilience = armorStats.resilience;
		int accuracyModifier = armorStats.accuracyModifier;
		int dodgeModifier = armorStats.dodgeModifier;
		builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_armor_tooltip_efficiency", "Efficiency: {0}%", armorStats.efficiency), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
		if (mitigation != 0)
		{
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_armor_tooltip_mitigation", "Mitigation: {0}%", mitigation), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
		}
		if (protection != 0)
		{
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_armor_tooltip_protection", "Protection: {0}", protection), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
		}
		if (resilience != 0)
		{
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_armor_tooltip_resilience", "Resilience: {0}", resilience), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
		}
		if (accuracyModifier != 0)
		{
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_armor_tooltip_accuracy", "Accuracy: {0}", FormatModifier(accuracyModifier)), ignoreEmpty: true, RenderHandler.ColorPalette.LightOrange);
		}
		if (dodgeModifier != 0)
		{
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_armor_tooltip_dodge", "Dodge: {0}", FormatModifier(dodgeModifier)), ignoreEmpty: true, RenderHandler.ColorPalette.LightOrange);
		}
		builder.Add(LocHelper.GetLocalizedMechanicOrDefault("mech_armor_tooltip_label", "Armor:") + " ", RenderHandler.ColorPalette.LightCyan);
		builder.AddProgressBar((float)currentArmor / (float)maxArmor, 10, RenderHandler.ColorPalette.LightCyan, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
		builder.AddLine("(" + currentArmor + "/" + maxArmor + ")", ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
		if (IsPlateCarrier(item))
		{
			GameItem carriedPlate = GetCarriedPlate(item);
			if (carriedPlate != null)
			{
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_armor_tooltip_plate", "Plate: {0}", carriedPlate.name), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
			}
			else
			{
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_armor_tooltip_plate_none", "Plate: none (takes one armor plate)"), ignoreEmpty: true, RenderHandler.ColorPalette.LightOrange);
			}
		}
	}

	private static string FormatModifier(int value)
	{
		if (value <= 0)
		{
			return value.ToString();
		}
		return "+" + value;
	}

	public static void RepairArmorWithoutLoss(GameItem item)
	{
		int maxArmor = item.GetTagReadonly("current_max_armor_value").GetInt();
		item.ModifyTag("current_armor_value", delegate(TagState state)
		{
			state.SetInt(maxArmor);
		});
		RefreshDamageSprite(item);
	}

	public static void RepairArmorWithLoss(GameItem item)
	{
		int maxArmor = item.GetTagReadonly("current_max_armor_value").GetInt();
		if (maxArmor > 0)
		{
			item.ModifyTag("current_max_armor_value", delegate(TagState state)
			{
				state.SetInt(maxArmor - 1);
			});
			item.ModifyTag("current_armor_value", delegate(TagState state)
			{
				state.SetInt(maxArmor - 1);
			});
			RefreshDamageSprite(item);
		}
	}

	public static void RepairArmorWithAmount(GameItem item, int repairAmount)
	{
		int @int = item.GetTagReadonly("current_max_armor_value").GetInt();
		int int2 = item.GetTagReadonly("current_armor_value").GetInt();
		int newArmor = int2 + repairAmount;
		if (newArmor > @int)
		{
			newArmor = @int;
		}
		if (@int > 0)
		{
			item.ModifyTag("current_armor_value", delegate(TagState state)
			{
				state.SetInt(newArmor);
			});
			RefreshDamageSprite(item);
		}
	}

	public static void InitArmorItem(GameItem item, int defaultArmorValue, int efficiency, int mitigation, int protection, int resilience = 0, int accuracyModifier = 0, int dodgeModifier = 0)
	{
		item.EnableTag("armor_item");
		item.ModifyTag("default_armor_value", delegate(TagState state)
		{
			state.Enable().SetInt(defaultArmorValue);
		});
		item.ModifyTag("current_max_armor_value", delegate(TagState state)
		{
			state.Enable().SetInt(defaultArmorValue);
		});
		item.ModifyTag("current_armor_value", delegate(TagState state)
		{
			state.Enable().SetInt(defaultArmorValue);
		});
		item.ModifyTag("armor_efficiency", delegate(TagState state)
		{
			state.Enable().SetInt(efficiency);
		});
		item.ModifyTag("armor_mitigation", delegate(TagState state)
		{
			state.Enable().SetInt(mitigation);
		});
		item.ModifyTag("armor_protection", delegate(TagState state)
		{
			state.Enable().SetInt(protection);
		});
		item.ModifyTag("armor_resilience", delegate(TagState state)
		{
			state.Enable().SetInt(resilience);
		});
		item.ModifyTag("armor_accuracy_modifier", delegate(TagState state)
		{
			state.Enable().SetInt(accuracyModifier);
		});
		item.ModifyTag("armor_dodge_modifier", delegate(TagState state)
		{
			state.Enable().SetInt(dodgeModifier);
		});
		item.SetType("armor_item");
		item.SetGameItemType("ARMOR");
		item.onSlotAddItemFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(item.onSlotAddItemFunc, (Action<GameItem, GameInventory, SlotMarker>)delegate(GameItem i, GameInventory _, SlotMarker _)
		{
			if (GraphUtils.FindParentType<GameItem>(i) is GameCharacterItem gameCharacterItem2)
			{
				gameCharacterItem2.accuracyPercentage += accuracyModifier;
				gameCharacterItem2.dodge += dodgeModifier;
			}
		});
		item.onSlotRemoveItemFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(item.onSlotRemoveItemFunc, (Action<GameItem, GameInventory, SlotMarker>)delegate(GameItem i, GameInventory _, SlotMarker _)
		{
			if (GraphUtils.FindParentType<GameItem>(i) is GameCharacterItem gameCharacterItem)
			{
				gameCharacterItem.accuracyPercentage -= accuracyModifier;
				gameCharacterItem.dodge -= dodgeModifier;
			}
		});
	}

	public static void ModifyArmor(GameItem item, int removeArmorValue, int removeMaxArmorValue)
	{
		int currentArmor = item.GetTagReadonly("current_armor_value").GetInt();
		int maxArmor = item.GetTagReadonly("current_max_armor_value").GetInt();
		item.ModifyTag("current_max_armor_value", delegate(TagState state)
		{
			state.Enable().SetInt(maxArmor - removeMaxArmorValue);
		});
		item.ModifyTag("current_armor_value", delegate(TagState state)
		{
			state.Enable().SetInt(currentArmor - removeArmorValue);
		});
		RefreshDamageSprite(item);
	}

	public static int GetArmorItemValue(GameItem item)
	{
		if (item.IsTag("armor_item"))
		{
			int @int = item.GetTagReadonly("current_armor_value").GetInt();
			int int2 = item.GetTagReadonly("current_max_armor_value").GetInt();
			int int3 = item.GetTagReadonly("armor_efficiency").GetInt();
			return (@int + int2) * int3 / 100;
		}
		return 0;
	}
}
