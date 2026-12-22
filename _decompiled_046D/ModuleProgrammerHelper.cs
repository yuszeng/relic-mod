using System;
using System.Collections.Generic;
using UnityEngine;

public static class ModuleProgrammerHelper
{
	private class Look
	{
		public string bottom;

		public string top;

		public int cellsWide;

		public float slotCenterY;

		public int Width => cellsWide * 16;

		public int Height => 48;
	}

	public const string IDENTIFIER = "module_programmer";

	public const string PROGRAMMER_TAG = "MODULE_PROGRAMMER_TAG";

	public const string CHARGE_INT = "MODULE_PROGRAMMER_CHARGE_INT";

	public const int VALUE = 500;

	public const int REWRITE_COST = 24;

	public const int POWER_USE = 24;

	public const int MAX_CHARGES = 6;

	public const int MAX_ENERGY = 144;

	public const string HYPERTECH_IDENTIFIER = "module_programmer_hypertech";

	public const string HYPERTECH_TAG = "MODULE_PROGRAMMER_HYPERTECH_TAG";

	public const string HYPERTECH_RATE_INT = "MODULE_PROGRAMMER_HYPERTECH_RATE_INT";

	public const int HYPERTECH_VALUE = 18000;

	public const int HYPERTECH_BASE_RATE = 24;

	public const int HYPERTECH_UPGRADE_RATE = 24;

	public static readonly HashSet<string> ProgrammableModuleIds = new HashSet<string> { "system_module_performance", "system_module_efficiancy", "system_module_quality", "system_module_overclock", "system_module_eco", "system_module_fineness", "system_module_streamlining" };

	private const string SPRITE_ATLAS = "Items/items_tool3";

	private const int CELL_SIZE = 16;

	private const int CELLS_HIGH = 3;

	private static readonly Look STANDARD_LOOK = new Look
	{
		bottom = "module_programmer_bot",
		top = "module_programmer_top",
		cellsWide = 3,
		slotCenterY = 22.5f
	};

	private static readonly Look HYPERTECH_LOOK = new Look
	{
		bottom = "hyper_module_programmer_box",
		top = "hyper_module_programmer_top",
		cellsWide = 4,
		slotCenterY = 23f
	};

	private const float OPAQUE_ALPHA = 0.1f;

	private static readonly Dictionary<Sprite, RectInt> artBoundsBySprite = new Dictionary<Sprite, RectInt>();

	public static bool IsProgrammer(GameItem item)
	{
		return item?.IsTag("MODULE_PROGRAMMER_TAG") ?? false;
	}

	public static bool IsHypertech(GameItem item)
	{
		return item?.IsTag("MODULE_PROGRAMMER_HYPERTECH_TAG") ?? false;
	}

	public static bool CanProgram(GameItem module)
	{
		if (module != null && module.IsTag("MODULE_TAG"))
		{
			return ProgrammableModuleIds.Contains(module.identifier);
		}
		return false;
	}

	private static string SlotTag(int slot)
	{
		if (slot != 1)
		{
			return "MODULE_EFFECT2_TAG";
		}
		return "MODULE_EFFECT1_TAG";
	}

	public static string GetTrait(GameItem module, int slot)
	{
		string tagName = SlotTag(slot);
		if (module == null || !module.IsTag(tagName))
		{
			return null;
		}
		string @string = module.GetTagReadonly(tagName).GetString();
		if (!string.IsNullOrEmpty(@string))
		{
			return @string;
		}
		return null;
	}

	private static bool AreIncompatible(string first, string second)
	{
		Dictionary<string, ModuleEffectHelper.ModuleEffect> moduleEffects = ModuleEffectHelper.moduleEffects;
		if (moduleEffects.TryGetValue(first, out var value) && value.incompatibleWithEffects.Contains(second))
		{
			return true;
		}
		if (moduleEffects.TryGetValue(second, out var value2) && value2.incompatibleWithEffects.Contains(first))
		{
			return true;
		}
		return false;
	}

	public static List<string> GetRewriteCandidates(GameItem module, int slot)
	{
		List<string> list = new List<string>();
		if (!CanProgram(module))
		{
			return list;
		}
		string trait = GetTrait(module, slot);
		string trait2 = GetTrait(module, (slot != 1) ? 1 : 2);
		bool flag = module.IsGameItemType("NODE");
		foreach (KeyValuePair<string, ModuleEffectHelper.ModuleEffect> moduleEffect in ModuleEffectHelper.moduleEffects)
		{
			ModuleEffectHelper.ModuleEffect.ModuleEffectType effectType = moduleEffect.Value.effectType;
			if ((!flag || effectType != ModuleEffectHelper.ModuleEffect.ModuleEffectType.ModuleOnly) && (flag || effectType != ModuleEffectHelper.ModuleEffect.ModuleEffectType.NodeOnly) && !(moduleEffect.Key == trait) && !(moduleEffect.Key == trait2) && (trait2 == null || !AreIncompatible(moduleEffect.Key, trait2)) && ModuleEffectHelper.CanUndoEffect(moduleEffect.Key))
			{
				list.Add(moduleEffect.Key);
			}
		}
		return list;
	}

	public static bool CanRewrite(GameItem module, int slot)
	{
		if (!CanProgram(module))
		{
			return false;
		}
		string trait = GetTrait(module, slot);
		if (trait != null && !ModuleEffectHelper.CanUndoEffect(trait))
		{
			return false;
		}
		return GetRewriteCandidates(module, slot).Count > 0;
	}

	public static bool RewriteTrait(GameItem module, int slot)
	{
		if (!CanRewrite(module, slot))
		{
			return false;
		}
		List<string> rewriteCandidates = GetRewriteCandidates(module, slot);
		string tagName = SlotTag(slot);
		string trait = GetTrait(module, slot);
		if (trait != null)
		{
			ModuleEffectHelper.UndoEffect(module, trait);
			module.ModifyTag(tagName, delegate(TagState state)
			{
				state.SetString("");
			});
			module.DisableTag(tagName);
		}
		string written = RNG.GetRandomElement(rewriteCandidates);
		module.ModifyTag(tagName, delegate(TagState state)
		{
			state.Enable().SetString(written);
		});
		ModuleEffectHelper.moduleEffects[written].onCreateAction?.Invoke(module, slot);
		ModuleEffectHelper.ResetAllTempStat(module);
		module.Validate();
		return true;
	}

	public static int GetEnergy(GameItem programmer)
	{
		int num = Mathf.Max(0, programmer.GetTagReadonly("MODULE_PROGRAMMER_CHARGE_INT").GetInt());
		if (!IsHypertech(programmer))
		{
			return Mathf.Min(num, 144);
		}
		return num;
	}

	public static int GetCharges(GameItem programmer)
	{
		return GetEnergy(programmer) / 24;
	}

	public static bool IsReady(GameItem programmer)
	{
		return GetCharges(programmer) >= 1;
	}

	public static int GetNightlyRate(GameItem programmer)
	{
		if (!IsHypertech(programmer))
		{
			return 24;
		}
		int @int = programmer.GetTagReadonly("MODULE_PROGRAMMER_HYPERTECH_RATE_INT").GetInt();
		if (@int <= 0)
		{
			return 24;
		}
		return @int;
	}

	private static void ChargeForTheNight(GameItem programmer, GameSlotInventory batterySlot)
	{
		bool flag = IsHypertech(programmer);
		int energy = GetEnergy(programmer);
		if (!flag && energy >= 144)
		{
			return;
		}
		int nightlyRate = GetNightlyRate(programmer);
		if (batterySlot.childItem != null && PowerHelper.DrawPowerSource(batterySlot.childItem, nightlyRate))
		{
			int charged = (int)(flag ? Math.Min(2147483647L, (long)energy + (long)nightlyRate) : Mathf.Min(144, energy + nightlyRate));
			programmer.ModifyTag("MODULE_PROGRAMMER_CHARGE_INT", delegate(TagState state)
			{
				state.Enable().SetInt(charged);
			});
		}
	}

	private static void SpendCharge(GameItem programmer)
	{
		int left = Mathf.Max(0, GetEnergy(programmer) - 24);
		programmer.ModifyTag("MODULE_PROGRAMMER_CHARGE_INT", delegate(TagState state)
		{
			state.Enable().SetInt(left);
		});
	}

	private static void SetPowerTags(GameItem programmer)
	{
		int rate = GetNightlyRate(programmer);
		programmer.ModifyTag("machinery_drawn_power", delegate(TagState state)
		{
			state.Enable().SetInt(rate);
		});
		programmer.ModifyTag("MACHINERY_DRAWN_POWER_BASE", delegate(TagState state)
		{
			state.Enable().SetInt(rate);
		});
	}

	public static int GetHypertechLevel(GameItem hypertech)
	{
		return 1 + Mathf.Max(0, GetNightlyRate(hypertech) - 24) / 24;
	}

	public static bool CanUpgradeHypertech(GameItem standard, GameItem hypertech)
	{
		if (!IsHypertech(hypertech) || !IsProgrammer(standard) || IsHypertech(standard))
		{
			return false;
		}
		if (!GeneralHelper.IsItemOwned(standard) || !GeneralHelper.IsItemOwned(hypertech))
		{
			return false;
		}
		return GraphUtils.FindAllChildrenType<GameItem>(standard).Count == 0;
	}

	public static void UpgradeHypertech(GameItem hypertech)
	{
		int rate = GetNightlyRate(hypertech) + 24;
		hypertech.ModifyTag("MODULE_PROGRAMMER_HYPERTECH_RATE_INT", delegate(TagState state)
		{
			state.Enable().SetInt(rate);
		});
		SetPowerTags(hypertech);
	}

	public static GameItem Create()
	{
		return Build(hypertech: false);
	}

	public static GameItem CreateHypertech()
	{
		return Build(hypertech: true);
	}

	private static GameItem Build(bool hypertech)
	{
		Look look = (hypertech ? HYPERTECH_LOOK : STANDARD_LOOK);
		GameSlotInventory batterySlot = new GameSlotInventory();
		GameSlotInventory moduleSlot = new GameSlotInventory();
		MachineryButton rewriteFirst = new MachineryButton(LocHelper.GetLocalizedMechanicOrDefault("mech_module_programmer_btn_rewrite_1", "Rewrite Module Trait 1"));
		MachineryButton rewriteSecond = new MachineryButton(LocHelper.GetLocalizedMechanicOrDefault("mech_module_programmer_btn_rewrite_2", "Rewrite Module Trait 2"));
		MachineryText traitFirst = MachineryText.Status(TraitLabel(1), TraitName(null, 1));
		MachineryText traitSecond = MachineryText.Status(TraitLabel(2), TraitName(null, 2));
		MachineryProgressBar chargeBar = new MachineryProgressBar();
		MachineryText chargeText = new MachineryText("");
		MachineryText rateText = new MachineryText("");
		MachineryStack content = (hypertech ? MachineryStack.Vertical(traitFirst, rewriteFirst, traitSecond, rewriteSecond, chargeText, rateText) : MachineryStack.Vertical(traitFirst, rewriteFirst, traitSecond, rewriteSecond, chargeBar, chargeText));
		PixelWindow contentWindow = MachineHelper.CreateMachineryWindow(true, MachineHelper.PowerPanel(batterySlot), MachineHelper.Panel(LocHelper.GetLocalizedMechanicOrDefault("mech_module_programmer_label_module", "Module"), moduleSlot, "module"), MachineHelper.Panel(LocHelper.GetLocalizedMechanic("mech_blender_label_control"), content, "control"));
		GameItem item = ItemDirectory.CreateEmptyItem().SetContentWindow(contentWindow);
		item.SetSprite("Items/items_tool3", look.bottom);
		item.SetShape(new GridShapeBuilder().SetData(FullShapeData(look), look.cellsWide));
		if (hypertech)
		{
			item.name = LocHelper.GetLocalizedOrDefault("Item", "item_module_programmer_hypertech_name", "Hypertech Module Programmer");
			item.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_module_programmer_hypertech_desc", "A Module Programmer that banks its charges without limit. It gains a charge every night from its Energy Cell. Each rewrite replaces one trait of a module with a random other one.");
			item.unitValue = 18000L;
			item.EnableTag("MODULE_PROGRAMMER_HYPERTECH_TAG");
			item.ModifyTag("MODULE_PROGRAMMER_HYPERTECH_RATE_INT", delegate(TagState state)
			{
				state.Enable().SetInt(24);
			});
		}
		else
		{
			item.name = LocHelper.GetLocalizedOrDefault("Item", "item_module_programmer_name", "Module Programmer");
			item.shortDescription = LocHelper.GetLocalizedOrDefault("Item", "item_module_programmer_desc", "A tool that rewrites the traits of a module. Each rewrite replaces one trait with a random other one. Recharges over time.");
			item.unitValue = 500L;
		}
		item.SetGameItemType("TOOL");
		item.EnableTag("MODULE_PROGRAMMER_TAG");
		item.ModifyTag("MODULE_PROGRAMMER_CHARGE_INT", delegate(TagState state)
		{
			state.Enable().SetInt(0);
		});
		SetPowerTags(item);
		MachineHelper.SetupBatterySlot(batterySlot, item);
		moduleSlot.mayInventoryAddItemFunc = (GameItem module, GameInventory _) => GeneralHelper.IsItemOwned(module) && CanProgram(module);
		moduleSlot.SetBackgroundFadeSprite("Items/items_module", "module_white");
		rewriteFirst.SetCallback(delegate
		{
			Rewrite(1);
		});
		rewriteSecond.SetCallback(delegate
		{
			Rewrite(2);
		});
		GameSlotInventory gameSlotInventory = moduleSlot;
		gameSlotInventory.onSlotAddItemLateFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(gameSlotInventory.onSlotAddItemLateFunc, (Action<GameItem, GameInventory, SlotMarker>)delegate
		{
			Refresh();
		});
		GameSlotInventory gameSlotInventory2 = moduleSlot;
		gameSlotInventory2.onSlotRemoveItemLateFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(gameSlotInventory2.onSlotRemoveItemLateFunc, (Action<GameItem, GameInventory, SlotMarker>)delegate
		{
			Refresh();
		});
		GameSlotInventory gameSlotInventory3 = moduleSlot;
		gameSlotInventory3.onSlotAddItemFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(gameSlotInventory3.onSlotAddItemFunc, (Action<GameItem, GameInventory, SlotMarker>)delegate
		{
			AudioManager.Instance.Play3("module_insert");
		});
		GameSlotInventory gameSlotInventory4 = moduleSlot;
		gameSlotInventory4.onSlotRemoveItemFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(gameSlotInventory4.onSlotRemoveItemFunc, (Action<GameItem, GameInventory, SlotMarker>)delegate
		{
			AudioManager.Instance.Play3("module_remove");
		});
		item.onCycleEndSlotItemFunc = delegate(GameItem self, GameInventory _, SlotMarker _)
		{
			ChargeForTheNight(self, batterySlot);
			Refresh();
		};
		GameItem gameItem = item;
		gameItem.onLoaded = (Action<GameItem>)Delegate.Combine(gameItem.onLoaded, (Action<GameItem>)delegate
		{
			Refresh();
		});
		if (hypertech)
		{
			GameItem gameItem2 = item;
			gameItem2.onItemTargetThisFunc = (Action<GameItem, GameItem>)Delegate.Combine(gameItem2.onItemTargetThisFunc, (Action<GameItem, GameItem>)delegate
			{
				Refresh();
			});
		}
		else
		{
			item.maySelectSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => true;
			item.canSelectSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => true;
			GameItem gameItem3 = item;
			gameItem3.mayThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(gameItem3.mayThisTargetItemFunc, (Func<GameItem, GameItem, bool>)((GameItem self, GameItem target) => IsHypertech(target) && GeneralHelper.IsItemOwned(self) && GeneralHelper.IsItemOwned(target)));
			GameItem gameItem4 = item;
			gameItem4.canThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(gameItem4.canThisTargetItemFunc, (Func<GameItem, GameItem, bool>)((GameItem self, GameItem target) => CanUpgradeHypertech(self, target)));
			GameItem gameItem5 = item;
			gameItem5.onThisTargetItemFunc = (Action<GameItem, GameItem>)Delegate.Combine(gameItem5.onThisTargetItemFunc, (Action<GameItem, GameItem>)delegate(GameItem self, GameItem target)
			{
				if (CanUpgradeHypertech(self, target))
				{
					UpgradeHypertech(target);
					AudioManager.Instance.Play2("turbo");
					self.Destroy();
				}
			});
		}
		item.getItemSpriteModifierForItemFunc = (GameItem _) => BuildSpriteLayers(look, moduleSlot.childItem);
		AudioHelper.InitPlasticMachinery(item);
		ContainerHelper.AddContainerTooltipTag(item);
		Refresh();
		return item;
		void Refresh()
		{
			GameItem childItem = moduleSlot.childItem;
			bool num = IsReady(item);
			if (num && CanRewrite(childItem, 1))
			{
				rewriteFirst.Enable();
			}
			else
			{
				rewriteFirst.Disable();
			}
			if (num && CanRewrite(childItem, 2))
			{
				rewriteSecond.Enable();
			}
			else
			{
				rewriteSecond.Disable();
			}
			traitFirst.SetStatus(TraitLabel(1), TraitName(childItem, 1));
			traitSecond.SetStatus(TraitLabel(2), TraitName(childItem, 2));
			if (hypertech)
			{
				chargeText.SetText(StoredChargesLine(item));
				rateText.SetText(ChargesPerNightLine(item));
			}
			else
			{
				chargeBar.SetValue((float)GetEnergy(item) / 144f);
				chargeText.SetText(LocHelper.GetLocalizedMechanicOrDefault("mech_module_programmer_charge", "Charges: {0}/{1}", GetCharges(item), 6));
			}
			item.Validate();
		}
		void Rewrite(int slot)
		{
			GameItem childItem2 = moduleSlot.childItem;
			if (IsReady(item) && RewriteTrait(childItem2, slot))
			{
				SpendCharge(item);
				AudioManager.Instance.Play2("turbo");
				Refresh();
			}
		}
	}

	private static string StoredChargesLine(GameItem programmer)
	{
		return LocHelper.GetLocalizedMechanicOrDefault("mech_module_programmer_charges_stored", "Charges: {0}", GetCharges(programmer));
	}

	private static string ChargesPerNightLine(GameItem programmer)
	{
		return LocHelper.GetLocalizedMechanicOrDefault("mech_module_programmer_charges_per_night", "Charges per Night: {0}", GetNightlyRate(programmer) / 24);
	}

	private static string TraitLabel(int slot)
	{
		if (slot != 1)
		{
			return LocHelper.GetLocalizedMechanicOrDefault("mech_module_programmer_trait_2", "Trait 2");
		}
		return LocHelper.GetLocalizedMechanicOrDefault("mech_module_programmer_trait_1", "Trait 1");
	}

	private static string TraitName(GameItem module, int slot)
	{
		string trait = GetTrait(module, slot);
		if (trait != null && ModuleEffectHelper.moduleEffects.TryGetValue(trait, out var value))
		{
			return value.displayName;
		}
		return LocHelper.GetLocalizedMechanicOrDefault("mech_module_programmer_trait_none", "None");
	}

	private static byte[] FullShapeData(Look look)
	{
		byte[] array = new byte[look.cellsWide * 3];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = 1;
		}
		return array;
	}

	private static List<ItemSpriteModifier> BuildSpriteLayers(Look look, GameItem module)
	{
		List<ItemSpriteModifier> list = new List<ItemSpriteModifier>();
		Sprite sprite = ((module is GameItemElement gameItemElement) ? gameItemElement.ResolveSpriteByName(module.spritePath) : null);
		if (sprite != null)
		{
			list.Add(new ItemSpriteModifier(sprite, GetModulePosition(look, sprite)));
		}
		list.Add(new ItemSpriteModifier(RenderHandler.LoadFromAtlas("Items/items_tool3", look.top), Vector2.zero, 0, isFlipped: false, 1));
		return list;
	}

	private static Vector2 GetModulePosition(Look look, Sprite moduleSprite)
	{
		RectInt artBounds = GetArtBounds(moduleSprite);
		float x = look.Width - (artBounds.x + artBounds.width);
		float value = Mathf.Round(look.slotCenterY - ((float)artBounds.y + (float)artBounds.height / 2f));
		float num = -artBounds.y;
		float num2 = look.Height - (artBounds.y + artBounds.height);
		value = ((num2 >= num) ? Mathf.Clamp(value, num, num2) : num);
		return new Vector2(x, 0f - value);
	}

	private static RectInt GetArtBounds(Sprite sprite)
	{
		if (artBoundsBySprite.TryGetValue(sprite, out var value))
		{
			return value;
		}
		int num = Mathf.Max(1, (int)sprite.rect.width);
		int num2 = Mathf.Max(1, (int)sprite.rect.height);
		RectInt rectInt = new RectInt(0, 0, num, num2);
		try
		{
			if (sprite.texture != null && sprite.texture.isReadable)
			{
				Color[] pixels = sprite.texture.GetPixels((int)sprite.rect.x, (int)sprite.rect.y, num, num2);
				int num3 = num;
				int num4 = -1;
				int num5 = num2;
				int num6 = -1;
				for (int i = 0; i < num2; i++)
				{
					for (int j = 0; j < num; j++)
					{
						if (!(pixels[i * num + j].a <= 0.1f))
						{
							if (j < num3)
							{
								num3 = j;
							}
							if (j > num4)
							{
								num4 = j;
							}
							if (i < num5)
							{
								num5 = i;
							}
							if (i > num6)
							{
								num6 = i;
							}
						}
					}
				}
				if (num4 >= 0)
				{
					rectInt = new RectInt(num3, num2 - 1 - num6, num4 - num3 + 1, num6 - num5 + 1);
				}
			}
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogWarning("[ModuleProgrammer] Could not read the pixels of sprite '" + sprite.name + "', using its whole rectangle: " + ex.Message);
		}
		artBoundsBySprite[sprite] = rectInt;
		return rectInt;
	}

	public static void CreateTooltip(RichTextBuilder builder, GameItem item)
	{
		if (IsProgrammer(item))
		{
			bool flag = IsReady(item);
			string text = (flag ? LocHelper.GetLocalizedMechanic("mech_turbo_booster_status_ready") : LocHelper.GetLocalizedMechanic("mech_turbo_booster_status_recharging"));
			builder.AddLine(LocHelper.GetLocalizedMechanic("mech_turbo_booster_status", text), ignoreEmpty: true, flag ? RenderHandler.ColorPalette.LightGreen : RenderHandler.ColorPalette.LightOrange);
			if (IsHypertech(item))
			{
				builder.AddLine(StoredChargesLine(item), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
				builder.AddLine(ChargesPerNightLine(item), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_module_programmer_hypertech_upgrade_hint", "Use a Module Programmer on it to permanently gain one more charge per night, at a higher power draw."), ignoreEmpty: true, RenderHandler.ColorPalette.LightGray);
			}
			else
			{
				builder.AddProgressBar((float)GetEnergy(item) / 144f, 10, RenderHandler.ColorPalette.LightGreen, RenderHandler.ColorPalette.VeryDarkGreen, null, " ");
				builder.AddLine(LocHelper.GetLocalizedMechanic("mech_turbo_booster_progress", GetCharges(item), 6), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
			}
		}
	}
}
