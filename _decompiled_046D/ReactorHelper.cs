using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class ReactorHelper
{
	public const string REACTOR_ID = "makeshift_reactor";

	public const string REACTOR_TAG = "MAKESHIFT_REACTOR_TAG";

	public const string INTEGRITY_INT = "REACTOR_INTEGRITY_INT";

	public const string MAX_INTEGRITY_INT = "REACTOR_MAX_INTEGRITY_INT";

	public const string UPGRADES_INT = "REACTOR_UPGRADES_INT";

	public const string WASTE_PROGRESS_INT = "REACTOR_WASTE_PROGRESS_INT";

	public const string ENERGY_INT = "REACTOR_ENERGY_INT";

	public const string MAX_ENERGY_INT = "REACTOR_MAX_ENERGY_INT";

	public const int START_MAX_ENERGY = 250;

	public const int BASE_GENERATION = 10;

	public const int START_INTEGRITY = 100;

	public const int BASE_DECAY = 18;

	public const int POWER_THRESHOLD = 25;

	public const int WARNING_INTEGRITY = 50;

	public const int SCRAP_REPAIR = 60;

	public const int JUNK_REPAIR = 30;

	public const int JUNK_MAX_LOSS = 5;

	public const int BASE_CHARGE = 1;

	public const int MAX_UPGRADES = 18;

	public const int MAX_CHARGE = 4;

	public const int UPGRADES_PER_CHARGE_STEP = 5;

	public const int DAMAGE_PER_WASTE = 160;

	public const int STOCK_REACTOR_VALUE = 150;

	private const string SPRITE_ATLAS = "Items/items_ship";

	private const string SPRITE = "makeshift_reactor";

	private static bool explodedTonight;

	private static int storeEnergyFrame = -1;

	private static int storeEnergyCached;

	public static GameItem CreateReactor()
	{
		GameItem gameItem = ItemDirectory.CreateEmptyItem().SetSpriteAndShape("Items/items_ship", "makeshift_reactor");
		gameItem.name = LocHelper.GetLocalizedItem("item_makeshift_reactor_name");
		gameItem.shortDescription = Description();
		gameItem.unitValue = 0L;
		gameItem.EnableTag("MAKESHIFT_REACTOR_TAG");
		gameItem.EnableTag("IMPORTANT_TAG");
		gameItem.SetGameItemType("MACHINE");
		gameItem.onLoaded = (Action<GameItem>)Delegate.Combine(gameItem.onLoaded, (Action<GameItem>)delegate(GameItem loaded)
		{
			loaded.SetGameItemType("MACHINE");
		});
		gameItem.ModifyTag("REACTOR_INTEGRITY_INT", delegate(TagState state)
		{
			state.Enable().SetInt(100);
		});
		gameItem.ModifyTag("REACTOR_MAX_INTEGRITY_INT", delegate(TagState state)
		{
			state.Enable().SetInt(100);
		});
		gameItem.ModifyTag("REACTOR_UPGRADES_INT", delegate(TagState state)
		{
			state.Enable().SetInt(0);
		});
		gameItem.ModifyTag("REACTOR_WASTE_PROGRESS_INT", delegate(TagState state)
		{
			state.Enable().SetInt(0);
		});
		gameItem.ModifyTag("REACTOR_UPGRADE_POINTS_INT", delegate(TagState state)
		{
			state.Enable().SetInt(0);
		});
		InitEnergy(gameItem);
		gameItem.onLoaded = (Action<GameItem>)Delegate.Combine(gameItem.onLoaded, (Action<GameItem>)delegate(GameItem loaded)
		{
			ReactorUpgradeGraph.ConvertLegacy(loaded);
			if (!loaded.IsTag("REACTOR_MAX_ENERGY_INT"))
			{
				InitEnergy(loaded);
			}
			loaded.shortDescription = Description();
		});
		gameItem.mayActivateSlotItemFunc = (GameItem self, GameInventory _, SlotMarker _) => GeneralHelper.IsItemOwned(self);
		gameItem.canActivateSlotItemFunc = (GameItem self, GameInventory _, SlotMarker _) => GeneralHelper.IsItemOwned(self);
		gameItem.onActivateSlotItemFunc = delegate(GameItem self, GameInventory _, SlotMarker _)
		{
			ReactorUpgradeWindow.Open(self);
		};
		AudioHelper.InitMetalMachine(gameItem);
		gameItem.onCycleEndEarlySlotItemFunc = delegate(GameItem self, GameInventory _, SlotMarker _)
		{
			ChargeAdjacent(self);
		};
		return gameItem;
	}

	private static string Description()
	{
		return LocHelper.GetLocalizedOrDefault("Item", "item_makeshift_reactor_desc_points", "Powers the Store while its integrity is above {0}. Loses integrity every night and explodes at 0. Scrap metal restores {1} integrity. Junk restores {2} integrity but lowers maximum integrity by {3}. Each common electronic part gives 1 upgrade point: activate the reactor to spend them. Gains stored charge every night, which pays for your Current Converters first. An Energy Cell used on the reactor raises its maximum stored charge.", 25, 60, 30, 5);
	}

	private static void InitEnergy(GameItem reactor)
	{
		reactor.ModifyTag("REACTOR_MAX_ENERGY_INT", delegate(TagState state)
		{
			state.Enable().SetInt(250);
		});
		reactor.ModifyTag("REACTOR_ENERGY_INT", delegate(TagState state)
		{
			state.Enable().SetInt(0);
		});
	}

	public static int GetMaxEnergy(GameItem reactor)
	{
		if (!reactor.IsTag("REACTOR_MAX_ENERGY_INT"))
		{
			return 250;
		}
		return reactor.ReadTagInt("REACTOR_MAX_ENERGY_INT");
	}

	public static int GetEnergy(GameItem reactor)
	{
		return Mathf.Clamp(reactor.ReadTagInt("REACTOR_ENERGY_INT"), 0, GetMaxEnergy(reactor));
	}

	public static int GetGeneration(GameItem reactor)
	{
		return 10 + ReactorUpgradeGraph.GetEffectTotal(reactor, ReactorUpgradeGraph.Effect.Generation);
	}

	private static void SetEnergy(GameItem reactor, int energy)
	{
		int clamped = Mathf.Clamp(energy, 0, GetMaxEnergy(reactor));
		reactor.ModifyTag("REACTOR_ENERGY_INT", delegate(TagState state)
		{
			state.Enable().SetInt(clamped);
		});
		storeEnergyFrame = -1;
	}

	public static bool IsUpgradeCell(GameItem item)
	{
		if (item != null)
		{
			if (!item.IsID("energy_credit"))
			{
				return item.IsID("energy_credit_ext");
			}
			return true;
		}
		return false;
	}

	public static bool CanAddCell(GameItem cell, GameItem target)
	{
		if (IsReactor(target))
		{
			return IsUpgradeCell(cell);
		}
		return false;
	}

	public static void AddCell(GameItem cell, GameItem reactor)
	{
		if (CanAddCell(cell, reactor))
		{
			int num = cell.ReadTagInt("power_source_item_max_energy");
			int num2 = Mathf.Clamp(cell.ReadTagInt("power_source_item_energy"), 0, num);
			int energy = GetEnergy(reactor);
			int max = GetMaxEnergy(reactor) + num;
			reactor.ModifyTag("REACTOR_MAX_ENERGY_INT", delegate(TagState state)
			{
				state.Enable().SetInt(max);
			});
			SetEnergy(reactor, energy + num2);
			cell.Destroy();
			EmporiumAudioPlayer.Instance.ratchet.Play();
			ReactorUpgradeWindow.RefreshIfOpen(reactor);
		}
	}

	public static int GetStoreEnergy()
	{
		if (!StartingPerk.IsMakeshiftReactor() || EmporiumEntry.Instance == null)
		{
			return 0;
		}
		if (storeEnergyFrame == Time.frameCount)
		{
			return storeEnergyCached;
		}
		int num = 0;
		foreach (GameItem item in FindReactors())
		{
			if (GeneralHelper.IsItemOwned(item))
			{
				num += GetEnergy(item);
			}
		}
		storeEnergyFrame = Time.frameCount;
		storeEnergyCached = num;
		return num;
	}

	public static int DrawStoreEnergy(int amount)
	{
		if (amount <= 0 || !StartingPerk.IsMakeshiftReactor() || EmporiumEntry.Instance == null)
		{
			return 0;
		}
		int num = amount;
		foreach (GameItem item in FindReactors())
		{
			if (num <= 0)
			{
				break;
			}
			if (GeneralHelper.IsItemOwned(item))
			{
				int num2 = Mathf.Min(num, GetEnergy(item));
				if (num2 > 0)
				{
					SetEnergy(item, GetEnergy(item) - num2);
					num -= num2;
					ReactorUpgradeWindow.RefreshIfOpen(item);
				}
			}
		}
		return amount - num;
	}

	public static bool IsReactor(GameItem item)
	{
		return item?.IsTag("MAKESHIFT_REACTOR_TAG") ?? false;
	}

	public static int GetIntegrity(GameItem reactor)
	{
		return reactor.GetTagReadonly("REACTOR_INTEGRITY_INT").GetInt();
	}

	public static int GetMaxIntegrity(GameItem reactor)
	{
		return reactor.GetTagReadonly("REACTOR_MAX_INTEGRITY_INT").GetInt();
	}

	public static int GetUpgrades(GameItem reactor)
	{
		return ReactorUpgradeGraph.GetEffectTotal(reactor, ReactorUpgradeGraph.Effect.Decay);
	}

	public static int GetDecay(GameItem reactor)
	{
		return Mathf.Max(0, 18 - GetUpgrades(reactor));
	}

	public static int GetChargePerNight(GameItem reactor)
	{
		return 1 + ReactorUpgradeGraph.GetEffectTotal(reactor, ReactorUpgradeGraph.Effect.Charge);
	}

	public static bool ProvidesPower(GameItem reactor)
	{
		return GetIntegrity(reactor) > 25;
	}

	public static int GetJunkMaxLoss(GameItem reactor)
	{
		return Mathf.Max(0, 5 - ReactorUpgradeGraph.GetEffectTotal(reactor, ReactorUpgradeGraph.Effect.JunkLoss));
	}

	public static bool IsPowerOutputDoubled()
	{
		if (EmporiumEntry.Instance == null)
		{
			return false;
		}
		foreach (GameItem item in FindReactors())
		{
			if (ReactorUpgradeGraph.GetEffectTotal(item, ReactorUpgradeGraph.Effect.PowerOutput) > 0)
			{
				return true;
			}
		}
		return false;
	}

	private static void SetIntegrity(GameItem reactor, int value)
	{
		reactor.ModifyTag("REACTOR_INTEGRITY_INT", delegate(TagState state)
		{
			state.Enable().SetInt(value);
		});
	}

	private static List<GameItem> FindReactors()
	{
		return EmporiumEntry.Instance.GetAllItems().Where(IsReactor).ToList();
	}

	public static bool IsStorePowered()
	{
		return FindReactors().Any(ProvidesPower);
	}

	public static void TryOfferStockReactor(List<GameItem> playerItems)
	{
		if (StartingPerk.IsMakeshiftReactor() && !playerItems.Any(IsReactor))
		{
			GameItem gameItem = DirectoryMaster.Item("makeshift_reactor");
			gameItem.unitValue = 150L;
			PlayerStore.Instance.AddDirectSellingItemToTable(gameItem);
		}
	}

	public static void OnNight()
	{
		foreach (GameItem item in FindReactors())
		{
			int decay = GetDecay(item);
			int integrity = GetIntegrity(item);
			int num = Mathf.Max(0, integrity - decay);
			SetIntegrity(item, num);
			int wasteProgress = item.GetTagReadonly("REACTOR_WASTE_PROGRESS_INT").GetInt() + (integrity - num);
			while (wasteProgress >= 160)
			{
				wasteProgress -= 160;
				GraphUtils.EmporiumTryAdd(item.parentInventory ?? EmporiumEntry.Instance.invElement, DirectoryMaster.Item("nuclear_waste"));
			}
			item.ModifyTag("REACTOR_WASTE_PROGRESS_INT", delegate(TagState state)
			{
				state.Enable().SetInt(wasteProgress);
			});
			if (num <= 0)
			{
				explodedTonight = true;
				continue;
			}
			if (num <= 25)
			{
				PlayerStore.Instance.AddNightLog(NoPowerText(), "cc7755");
			}
			if (WillExplodeNextNight(item))
			{
				PlayerStore.Instance.AddNightLog(CriticalText(), "9c3738");
			}
			if (ProvidesPower(item))
			{
				SetEnergy(item, GetEnergy(item) + GetGeneration(item));
			}
		}
	}

	public static bool WillExplodeNextNight(GameItem reactor)
	{
		int decay = GetDecay(reactor);
		if (decay > 0)
		{
			return GetIntegrity(reactor) - decay <= 0;
		}
		return false;
	}

	private static string NoPowerText()
	{
		return LocHelper.GetLocalizedMechanic("mech_nightlog_reactor_no_power");
	}

	private static string CriticalText()
	{
		return LocHelper.GetLocalizedMechanic("mech_nightlog_reactor_critical");
	}

	public static bool ConsumeExplosion()
	{
		bool result = explodedTonight;
		explodedTonight = false;
		return result;
	}

	private static void ChargeAdjacent(GameItem reactor)
	{
		int chargePerNight = GetChargePerNight(reactor);
		if (chargePerNight <= 0 || !ProvidesPower(reactor))
		{
			return;
		}
		foreach (GameItem item in reactor.FindAdjacentType<GameItem>())
		{
			if (item.IsTag("power_source_item"))
			{
				PowerHelper.ChargeBattery(item, chargePerNight);
			}
			else if (item.IsTag("MACHINE_RECHARGABLE_TAG"))
			{
				MachineHelper.RechargeMachineBattery(item, chargePerNight);
			}
		}
	}

	public static bool CanRepair(GameItem target)
	{
		if (IsReactor(target))
		{
			return GetIntegrity(target) < GetMaxIntegrity(target);
		}
		return false;
	}

	public static void RepairWithScrap(GameItem reactor, GameItem scrap)
	{
		if (CanRepair(reactor))
		{
			SetIntegrity(reactor, Mathf.Min(GetMaxIntegrity(reactor), GetIntegrity(reactor) + 60));
			scrap.Destroy();
			OnRepaired();
		}
	}

	public static void RepairWithJunk(GameItem reactor, GameItem junk)
	{
		if (CanRepair(reactor))
		{
			int max = Mathf.Max(0, GetMaxIntegrity(reactor) - GetJunkMaxLoss(reactor));
			reactor.ModifyTag("REACTOR_MAX_INTEGRITY_INT", delegate(TagState state)
			{
				state.Enable().SetInt(max);
			});
			SetIntegrity(reactor, Mathf.Min(max, GetIntegrity(reactor) + 30));
			junk.Destroy();
			OnRepaired();
		}
	}

	public static bool CanUpgrade(GameItem target)
	{
		if (IsReactor(target))
		{
			return ReactorUpgradeGraph.HasRoomForPoint(target);
		}
		return false;
	}

	public static void Upgrade(GameItem reactor, GameItem electronic)
	{
		if (CanUpgrade(reactor))
		{
			ReactorUpgradeGraph.AddPoint(reactor);
			StartingPerkContent.ConsumeUpgradeMaterial(electronic);
			EmporiumAudioPlayer.Instance.ratchet.Play();
			ReactorUpgradeWindow.RefreshIfOpen(reactor);
		}
	}

	private static void OnRepaired()
	{
		EmporiumAudioPlayer.Instance.ratchet.Play();
		if (StartingPerk.IsMakeshiftReactor())
		{
			PlayerStore.Instance.UpdatePowerState();
			PlayerStore.Instance.LoadPower();
		}
	}

	public static string PointsText(GameItem reactor)
	{
		return LocHelper.GetLocalizedMechanicOrDefault("mech_reactor_points", "Upgrade points: {0}", ReactorUpgradeGraph.GetPoints(reactor));
	}

	public static string EnergyText(GameItem reactor)
	{
		return LocHelper.GetLocalizedMechanicOrDefault("mech_reactor_tooltip_energy", "Stored charge: {0}/{1} kJ", GetEnergy(reactor), GetMaxEnergy(reactor));
	}

	public static string GenerationText(GameItem reactor)
	{
		int num = (ProvidesPower(reactor) ? GetGeneration(reactor) : 0);
		return LocHelper.GetLocalizedMechanicOrDefault("mech_reactor_tooltip_generation", "Stored charge gain per night: {0} kJ", num);
	}

	public static void CreateTooltip(RichTextBuilder builder, GameItem item)
	{
		if (IsReactor(item))
		{
			int integrity = GetIntegrity(item);
			RenderHandler.ColorPalette color = ((integrity <= 25) ? RenderHandler.ColorPalette.LightRed : ((integrity <= 50) ? RenderHandler.ColorPalette.LightOrange : RenderHandler.ColorPalette.LightGreen));
			builder.AddLine(" ");
			builder.AddLine(LocHelper.GetLocalizedMechanic("mech_reactor_tooltip_integrity", integrity, GetMaxIntegrity(item)), ignoreEmpty: true, color);
			if (!ProvidesPower(item))
			{
				builder.AddLine(NoPowerText(), ignoreEmpty: true, RenderHandler.ColorPalette.LightRed);
			}
			if (WillExplodeNextNight(item))
			{
				builder.AddLine(CriticalText(), ignoreEmpty: true, RenderHandler.ColorPalette.Red);
			}
			builder.AddLine(LocHelper.GetLocalizedMechanic("mech_reactor_tooltip_decay", GetDecay(item)), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
			builder.AddLine(LocHelper.GetLocalizedMechanic("mech_reactor_tooltip_upgrades", ReactorUpgradeGraph.GetAssignedLevels(item), ReactorUpgradeGraph.GetTotalLevels()), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
			if (ReactorUpgradeGraph.GetPoints(item) > 0)
			{
				builder.AddLine(PointsText(item), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
			}
			int chargePerNight = GetChargePerNight(item);
			if (chargePerNight > 0)
			{
				builder.AddLine(LocHelper.GetLocalizedMechanic("mech_reactor_tooltip_charge", chargePerNight), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
			}
			builder.AddLine(EnergyText(item), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
			builder.AddLine(GenerationText(item), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
			int junkMaxLoss = GetJunkMaxLoss(item);
			if (junkMaxLoss != 5)
			{
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_reactor_tooltip_junk_loss", "Maximum integrity lost per junk repair: {0}", junkMaxLoss), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
			}
			if (ReactorUpgradeGraph.GetEffectTotal(item, ReactorUpgradeGraph.Effect.PowerOutput) > 0)
			{
				builder.AddLine(ReactorUpgradeGraph.PowerOutputText(), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
			}
		}
	}
}
