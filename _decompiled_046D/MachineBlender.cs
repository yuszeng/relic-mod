using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MachineBlender
{
	public const string AUTO_BLEND_BOOL = "BLENDER_AUTO_BLEND_BOOL";

	private static bool blending;

	private static readonly Dictionary<GameItem, (GameGridInventory grid, GameSlotInventory container, bool blended)> pendingAutoBlend = new Dictionary<GameItem, (GameGridInventory, GameSlotInventory, bool)>();

	private static bool autoBlendPassQueued;

	private static int autoBlendPassFrame;

	public static GameItem Blender()
	{
		var (contentWindow, moduleGrid, inputGrid, containerSlot, machineryButton) = CreateMachineInventoryWindow(8, 8);
		SetupInputGrid(inputGrid);
		SetupWaterSlot(containerSlot);
		GameItem machine = ItemDirectory.CreateEmptyItem().SetContentWindow(contentWindow).SetSpriteAndShape("Items/items_tool2", "blender");
		containerSlot.onSlotAddItemEndFunc = delegate
		{
			machine.SetSpriteAndShape("Items/items_tool2", "blender_b");
			OnItemInserted(machine, inputGrid, containerSlot, null);
		};
		containerSlot.onSlotRemoveItemEndFunc = delegate
		{
			machine.SetSpriteAndShape("Items/items_tool2", "blender");
		};
		SetupChemModuleGrid(moduleGrid, machine);
		AudioHelper.InitMetalMachine(machine);
		machine.name = LocHelper.GetLocalizedItem("item_blender_name");
		machine.shortDescription = LocHelper.GetLocalizedItem("item_blender_desc");
		machine.flavorText = "";
		machine.unitValue = 200L;
		machine.EnableTag("CONTAINER_TAG");
		machine.SetGameItemType("MACHINE");
		machineryButton.SetCallback(delegate
		{
			Blend(machine, inputGrid, containerSlot);
		});
		GameGridInventory gameGridInventory = inputGrid;
		gameGridInventory.onSlotAddItemEndFunc = (Action<GameItem, GameInventory, SlotMarker>)Delegate.Combine(gameGridInventory.onSlotAddItemEndFunc, (Action<GameItem, GameInventory, SlotMarker>)delegate(GameItem added, GameInventory _, SlotMarker _)
		{
			OnItemInserted(machine, inputGrid, containerSlot, added);
		});
		machine.ModifyTag("BLENDER_AUTO_BLEND_BOOL", delegate(TagState state)
		{
			state.Enable().SetBool(val: false);
		});
		machine.mayToggleSlotItemFunc = (GameItem s, GameInventory _, SlotMarker _) => GeneralHelper.IsItemOwned(s);
		machine.canToggleSlotItemFunc = (GameItem s, GameInventory _, SlotMarker _) => GeneralHelper.IsItemOwned(s);
		machine.onToggleSlotItemFunc = delegate(GameItem s, GameInventory _, SlotMarker _)
		{
			bool on = !IsAutoBlendOn(s);
			s.ModifyTag("BLENDER_AUTO_BLEND_BOOL", delegate(TagState state)
			{
				state.Enable().SetBool(on);
			});
			AudioManager.Instance.Play3("click_vintage");
			if (on && BlendContents(machine, inputGrid, containerSlot, null))
			{
				AudioManager.Instance.Play2("blender");
			}
		};
		return machine;
	}

	public static bool IsAutoBlendOn(GameItem blender)
	{
		return blender.GetTagReadonly("BLENDER_AUTO_BLEND_BOOL").GetBool();
	}

	public static void Blend(GameItem machine, GameGridInventory inputGrid, GameSlotInventory containerSlot)
	{
		if (containerSlot.childItem != null && !WaterHelper.IsFull(containerSlot.childItem))
		{
			AudioManager.Instance.Play2("blender");
			BlendContents(machine, inputGrid, containerSlot, null);
		}
	}

	private static bool BlendContents(GameItem machine, GameGridInventory inputGrid, GameSlotInventory containerSlot, GameItem except)
	{
		if (machine == null || inputGrid == null || containerSlot == null || blending)
		{
			return false;
		}
		blending = true;
		try
		{
			bool result = false;
			foreach (GameItem item in inputGrid.childItems.ToList())
			{
				if (containerSlot.childItem == null || WaterHelper.IsFull(containerSlot.childItem))
				{
					break;
				}
				if (item != except && item.IsTag("BLENDABLE_TAG"))
				{
					ChemicalHelper.BlendInto(item, containerSlot.childItem, GetLoss(machine));
					result = true;
				}
			}
			return result;
		}
		finally
		{
			blending = false;
		}
	}

	private static void OnItemInserted(GameItem machine, GameGridInventory inputGrid, GameSlotInventory containerSlot, GameItem added)
	{
		if (!blending && !SaveManager.IsDecoding && IsAutoBlendOn(machine))
		{
			bool flag = added != null && BlendContents(machine, inputGrid, containerSlot, added);
			pendingAutoBlend.TryGetValue(machine, out (GameGridInventory, GameSlotInventory, bool) value);
			pendingAutoBlend[machine] = (inputGrid, containerSlot, value.Item3 || flag);
			if ((!autoBlendPassQueued || Time.frameCount - autoBlendPassFrame > 1) && !(OverlayHandler.current == null))
			{
				autoBlendPassQueued = true;
				autoBlendPassFrame = Time.frameCount;
				OverlayHandler.current.StartCoroutine(RunPendingAutoBlends());
			}
		}
	}

	private static IEnumerator RunPendingAutoBlends()
	{
		yield return null;
		autoBlendPassQueued = false;
		List<KeyValuePair<GameItem, (GameGridInventory grid, GameSlotInventory container, bool blended)>> list = pendingAutoBlend.ToList();
		pendingAutoBlend.Clear();
		foreach (KeyValuePair<GameItem, (GameGridInventory, GameSlotInventory, bool)> item in list)
		{
			GameItem key = item.Key;
			if (!(key is GameItemElement gameItemElement) || !gameItemElement.IsDestroyed())
			{
				bool flag = item.Value.Item3;
				if (IsAutoBlendOn(key) && BlendContents(key, item.Value.Item1, item.Value.Item2, null))
				{
					flag = true;
				}
				if (flag)
				{
					AudioManager.Instance.Play2("blender");
				}
			}
		}
	}

	public static bool FlushPendingAutoBlend(GameInventory grid)
	{
		if (grid == null || blending || pendingAutoBlend.Count == 0)
		{
			return false;
		}
		GameItem gameItem = null;
		foreach (KeyValuePair<GameItem, (GameGridInventory, GameSlotInventory, bool)> item in pendingAutoBlend)
		{
			if (item.Value.Item1 == grid)
			{
				gameItem = item.Key;
				break;
			}
		}
		if (gameItem == null || !IsAutoBlendOn(gameItem))
		{
			return false;
		}
		if (gameItem is GameItemElement gameItemElement && gameItemElement.IsDestroyed())
		{
			return false;
		}
		(GameGridInventory, GameSlotInventory, bool) tuple = pendingAutoBlend[gameItem];
		if (!BlendContents(gameItem, tuple.Item1, tuple.Item2, null))
		{
			return false;
		}
		pendingAutoBlend[gameItem] = (tuple.Item1, tuple.Item2, true);
		return true;
	}

	private static void SetupWaterSlot(GameSlotInventory waterSlot)
	{
		waterSlot.mayInventoryAddItemFunc = (GameItem item, GameInventory _) => GeneralHelper.IsItemOwned(item) && item.IsTag("LIQUID_CONTAINER_TAG");
		waterSlot.SetBackgroundFadeSprite("Items/water_container4", "xl");
	}

	private static void SetupInputGrid(GameGridInventory inputGrid)
	{
		inputGrid.mayInventoryAddItemFunc = (GameItem item, GameInventory inv) => ContainerHelper.CanContainerStoredItem(item, inv);
	}

	public static void SetupChemModuleGrid(GameGridInventory moduleGrid, GameItem machine)
	{
		string[] tags = new string[1] { "MODULE_TYPE_CHEM" };
		ContainerHelper.AllowOnlyTaggedItemsOr(moduleGrid, tags, ownedOnly: true);
		moduleGrid.slotPriorityFunc = (GameItem _, GameInventory _, SlotMarker _) => 3;
		moduleGrid.onSlotAddItemEndFunc = delegate(GameItem addedItem, GameInventory parentInventory, SlotMarker slot)
		{
			if (addedItem.IsTag("MODULE_TAG"))
			{
				int count2 = machine.GetTagReadonly("CHEMICAL_MACHINE_UPGRADE_COUNT").GetInt();
				ModuleHelper.SetModuleStuck(addedItem);
				machine.ModifyTag("CHEMICAL_MACHINE_UPGRADE_COUNT", delegate(TagState state)
				{
					state.Enable().SetInt(count2 + 1);
				});
			}
		};
		moduleGrid.onSlotRemoveItemEndFunc = delegate(GameItem addedItem, GameInventory parentInventory, SlotMarker slot)
		{
			if (addedItem.IsTag("MODULE_TAG"))
			{
				int count = machine.GetTagReadonly("CHEMICAL_MACHINE_UPGRADE_COUNT").GetInt();
				machine.ModifyTag("CHEMICAL_MACHINE_UPGRADE_COUNT", delegate(TagState state)
				{
					state.Enable().SetInt(count - 1);
				});
			}
		};
	}

	public static (PixelWindow, GameGridInventory, GameGridInventory, GameSlotInventory, MachineryButton) CreateMachineInventoryWindow(int width, int height, bool isDraggable = true, bool isCentered = true, int minWidth = 150)
	{
		GameGridInventory gameGridInventory = new GameGridInventory(4, 4);
		GameGridInventory gameGridInventory2 = new GameGridInventory(4, 4);
		GameSlotInventory gameSlotInventory = new GameSlotInventory();
		MachineryButton machineryButton = new MachineryButton(LocHelper.GetLocalizedMechanic("mech_blender_btn_start"));
		gameGridInventory2.slotPriorityFunc = (GameItem _, GameInventory _, SlotMarker _) => 2;
		gameSlotInventory.slotPriorityFunc = (GameItem _, GameInventory _, SlotMarker _) => 3;
		return (MachineHelper.CreateMachineryWindow(isDraggable, MachineHelper.Panel(LocHelper.GetLocalizedMechanic("mech_blender_label_module"), gameGridInventory, "module"), MachineHelper.Panel(LocHelper.GetLocalizedMechanic("mech_blender_label_input"), gameGridInventory2, "input"), MachineHelper.Panel(LocHelper.GetLocalizedMechanic("mech_blender_label_container"), gameSlotInventory, "container"), MachineHelper.Panel(LocHelper.GetLocalizedMechanic("mech_blender_label_control"), machineryButton, "control")), gameGridInventory, gameGridInventory2, gameSlotInventory, machineryButton);
	}

	public static void CreateTooltip(RichTextBuilder builder, GameItem item)
	{
		if (item.identifier.Equals("blender"))
		{
			int loss = GetLoss(item);
			if (loss > 0)
			{
				builder.AddLine(LocHelper.GetLocalizedMechanic("mech_blender_content_lost", loss), ignoreEmpty: true, RenderHandler.ColorPalette.LightRed);
			}
			else
			{
				builder.AddLine(LocHelper.GetLocalizedMechanic("mech_blender_content_lost", 0), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
			}
			MachineFeedDispenser.AddAutoBlendLine(builder, IsAutoBlendOn(item));
		}
	}

	public static int GetUpgradeCount(GameItem item)
	{
		if (item.contentWindow == null || item.contentWindow.child == null)
		{
			return 0;
		}
		return ((GameInventory)MachineHelper.GetBodyStorage(item, 0)).childItems.FindAll((GameItem i) => i.IsTag("MODULE_TAG")).Count;
	}

	public static int GetLoss(GameItem item)
	{
		return GetUpgradeCount(item) switch
		{
			0 => 35, 
			1 => 20, 
			2 => 10, 
			3 => 5, 
			_ => 0, 
		};
	}
}
