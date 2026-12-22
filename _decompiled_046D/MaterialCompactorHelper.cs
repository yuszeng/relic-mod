using System;
using System.Collections.Generic;
using UnityEngine;

public static class MaterialCompactorHelper
{
	public class Kind
	{
		public readonly string toolId;

		public readonly string toolSprite;

		public readonly string materialId;

		public readonly int materialValue;

		public readonly string compactedId;

		public readonly string compactedSprite;

		public Kind(string toolId, string toolSprite, string materialId, int materialValue, string compactedId, string compactedSprite)
		{
			this.toolId = toolId;
			this.toolSprite = toolSprite;
			this.materialId = materialId;
			this.materialValue = materialValue;
			this.compactedId = compactedId;
			this.compactedSprite = compactedSprite;
		}
	}

	private class LooseUse
	{
		public Func<GameItem, GameItem, bool> may;

		public Func<GameItem, GameItem, bool> can;
	}

	public const string SCRAP_COMPACTOR_ID = "scrap_compactor";

	public const string PARTS_ORGANIZER_ID = "parts_organizer";

	public const string WIRE_SPOOLER_ID = "wire_spooler";

	public const string COMPACTED_SCRAP_METAL_ID = "compacted_scrap_metal";

	public const string ELECTRONIC_TRAY_ID = "common_electronic_tray";

	public const string WIRE_SPOOL_ID = "wire_spool";

	public const string SCRAP_METAL_ID = "scrap_metal";

	public const string ELECTRONIC_ID = "common_electronic";

	public const string WIRE_ID = "wire";

	public const string COMPACTED_JUNK_ID = "compacted_junk";

	public const string SCREW_BOX_ID = "screw_box";

	public const string FILAMENT_SPOOL_ID = "filament_spool";

	public const string JUNK_ID = "junk";

	public const string SCREW_ID = "nuts_metal";

	public const string FILAMENT_ID = "printer_plastic";

	public const string TOOL_TAG = "MATERIAL_COMPACTOR_TOOL_TAG";

	public const string COMPACTED_TAG = "COMPACTED_MATERIAL_TAG";

	public const string COMPACTED_COUNT_INT = "COMPACTED_MATERIAL_COUNT_INT";

	public const string SPOOLER_SINGLE_WIRE_TAG = "WIRE_SPOOLER_SINGLE_WIRE_TAG";

	public const string ATLAS = "Items/items_broken_machine";

	public const int TOOL_VALUE = 250;

	public const int MAX_STACK = 20;

	public const int GRID_WIDTH = 6;

	public const int GRID_HEIGHT = 3;

	private const int COMPACTED_SIDE = 3;

	public static readonly string[] TOOL_IDS = new string[3] { "scrap_compactor", "parts_organizer", "wire_spooler" };

	private static readonly Kind[] KINDS = new Kind[6]
	{
		new Kind("scrap_compactor", "scrap_compactor", "scrap_metal", 10, "compacted_scrap_metal", "compacted_scrap_metal"),
		new Kind("parts_organizer", "part_organizer", "common_electronic", 33, "common_electronic_tray", "common_electronic_tray"),
		new Kind("wire_spooler", "wire_spooler", "wire", 16, "wire_spool", "wire_spool"),
		new Kind("scrap_compactor", "scrap_compactor", "junk", 3, "compacted_junk", "compacted_junk"),
		new Kind("parts_organizer", "part_organizer", "nuts_metal", 14, "screw_box", "screw_box"),
		new Kind("wire_spooler", "wire_spooler", "printer_plastic", 12, "filament_spool", "fillament_spool")
	};

	private static readonly Dictionary<string, LooseUse> LOOSE_USES = new Dictionary<string, LooseUse>();

	public static Kind KindOfTool(GameItem tool)
	{
		if (tool == null || !tool.IsTag("MATERIAL_COMPACTOR_TOOL_TAG"))
		{
			return null;
		}
		Kind[] kINDS = KINDS;
		foreach (Kind kind in kINDS)
		{
			if (kind.toolId.Equals(tool.identifier))
			{
				return kind;
			}
		}
		return null;
	}

	public static Kind KindOfToolFor(GameItem tool, string materialId)
	{
		if (tool == null || materialId == null || !tool.IsTag("MATERIAL_COMPACTOR_TOOL_TAG"))
		{
			return null;
		}
		Kind[] kINDS = KINDS;
		foreach (Kind kind in kINDS)
		{
			if (kind.toolId.Equals(tool.identifier) && kind.materialId.Equals(materialId))
			{
				return kind;
			}
		}
		return null;
	}

	private static Kind SecondKindByToolId(string toolId)
	{
		bool flag = false;
		Kind[] kINDS = KINDS;
		foreach (Kind kind in kINDS)
		{
			if (kind.toolId.Equals(toolId))
			{
				if (flag)
				{
					return kind;
				}
				flag = true;
			}
		}
		return null;
	}

	private static bool IsStoredByTool(string toolId, string itemId)
	{
		Kind[] kINDS = KINDS;
		foreach (Kind kind in kINDS)
		{
			if (kind.toolId.Equals(toolId) && (kind.compactedId.Equals(itemId) || kind.materialId.Equals(itemId)))
			{
				return true;
			}
		}
		return false;
	}

	public static Kind KindOfCompacted(GameItem compacted)
	{
		if (compacted == null || !compacted.IsTag("COMPACTED_MATERIAL_TAG"))
		{
			return null;
		}
		Kind[] kINDS = KINDS;
		foreach (Kind kind in kINDS)
		{
			if (kind.compactedId.Equals(compacted.identifier))
			{
				return kind;
			}
		}
		return null;
	}

	public static Kind KindOfMaterial(string materialId)
	{
		Kind[] kINDS = KINDS;
		foreach (Kind kind in kINDS)
		{
			if (kind.materialId.Equals(materialId))
			{
				return kind;
			}
		}
		return null;
	}

	private static Kind KindByToolId(string toolId)
	{
		Kind[] kINDS = KINDS;
		foreach (Kind kind in kINDS)
		{
			if (kind.toolId.Equals(toolId))
			{
				return kind;
			}
		}
		return null;
	}

	private static Kind KindByCompactedId(string compactedId)
	{
		Kind[] kINDS = KINDS;
		foreach (Kind kind in kINDS)
		{
			if (kind.compactedId.Equals(compactedId))
			{
				return kind;
			}
		}
		return null;
	}

	private static string ToolName(Kind kind)
	{
		string toolId = kind.toolId;
		if (!(toolId == "scrap_compactor"))
		{
			if (toolId == "parts_organizer")
			{
				return LocHelper.GetLocalizedOrDefault("Item", "item_parts_organizer_name", "Parts Organizer");
			}
			return LocHelper.GetLocalizedOrDefault("Item", "item_wire_spooler_name", "Wire Spooler");
		}
		return LocHelper.GetLocalizedOrDefault("Item", "item_scrap_compactor_name", "Scrap Compactor");
	}

	private static string ToolDescription(Kind kind)
	{
		string text = MaterialName(kind);
		string text2 = MaterialName(SecondKindByToolId(kind.toolId) ?? kind);
		string toolId = kind.toolId;
		if (!(toolId == "scrap_compactor"))
		{
			if (toolId == "parts_organizer")
			{
				return LocHelper.GetLocalizedOrDefault("Item", "item_parts_organizer_desc", "Use it on {0} or {1} to sort them into a tray or box of up to {2}. Use it on a tray or box to merge it into the one stored inside.", text, text2, 20);
			}
			return LocHelper.GetLocalizedOrDefault("Item", "item_wire_spooler_desc", "Use it on {0} or {1} to wind it onto a spool of up to {2}. Use it on a spool to merge it into the one stored inside.", text, text2, 20);
		}
		return LocHelper.GetLocalizedOrDefault("Item", "item_scrap_compactor_desc", "Use it on {0} or {1} to press it into a block of up to {2}. Use it on a block to merge it into the one stored inside.", text, text2, 20);
	}

	public static string CompactedName(Kind kind)
	{
		return kind.compactedId switch
		{
			"compacted_scrap_metal" => LocHelper.GetLocalizedOrDefault("Item", "item_compacted_scrap_metal_name", "Compacted Scrap Metal"), 
			"common_electronic_tray" => LocHelper.GetLocalizedOrDefault("Item", "item_common_electronic_tray_name", "Electronic Parts Tray (Common)"), 
			"compacted_junk" => LocHelper.GetLocalizedOrDefault("Item", "item_compacted_junk_name", "Compacted Junk"), 
			"screw_box" => LocHelper.GetLocalizedOrDefault("Item", "item_screw_box_name", "Screw Box"), 
			"filament_spool" => LocHelper.GetLocalizedOrDefault("Item", "item_filament_spool_name", "Filament Spool"), 
			_ => LocHelper.GetLocalizedOrDefault("Item", "item_wire_spool_name", "Wire Spool"), 
		};
	}

	private static string CompactedDescription(Kind kind)
	{
		return kind.compactedId switch
		{
			"compacted_scrap_metal" => LocHelper.GetLocalizedOrDefault("Item", "item_compacted_scrap_metal_desc", "Scrap metal pressed into a block."), 
			"common_electronic_tray" => LocHelper.GetLocalizedOrDefault("Item", "item_common_electronic_tray_desc", "Common electronic parts sorted into a tray."), 
			"compacted_junk" => LocHelper.GetLocalizedOrDefault("Item", "item_compacted_junk_desc", "Junk pressed into a block."), 
			"screw_box" => LocHelper.GetLocalizedOrDefault("Item", "item_screw_box_desc", "Metal screws sorted into a box."), 
			"filament_spool" => LocHelper.GetLocalizedOrDefault("Item", "item_filament_spool_desc", "3D printing filament wound onto a spool."), 
			_ => LocHelper.GetLocalizedOrDefault("Item", "item_wire_spool_desc", "Electrical wire wound onto a spool."), 
		};
	}

	public static string MaterialName(Kind kind)
	{
		return kind.materialId switch
		{
			"scrap_metal" => LocHelper.GetLocalizedItem("item_scrap_metal_name"), 
			"common_electronic" => LocHelper.GetLocalizedItem("item_common_electronic_name"), 
			"junk" => LocHelper.GetLocalizedItem("item_junk_name"), 
			"nuts_metal" => LocHelper.GetLocalizedItem("item_nuts_metal_name"), 
			"printer_plastic" => LocHelper.GetLocalizedItem("item_printer_plastic_name"), 
			_ => LocHelper.GetLocalizedItem("item_wire_name"), 
		};
	}

	public static int GetCount(GameItem compacted)
	{
		return Mathf.Clamp(compacted.GetTagReadonly("COMPACTED_MATERIAL_COUNT_INT").GetInt(), 1, 20);
	}

	private static void SetCount(GameItem compacted, int count)
	{
		compacted.ModifyTag("COMPACTED_MATERIAL_COUNT_INT", delegate(TagState state)
		{
			state.Enable().SetInt(count);
		});
		compacted.Validate();
	}

	public static GameGridInventory GetGrid(GameItem tool)
	{
		List<GameGridInventory> list = GraphUtils.FindChildrenType<GameGridInventory>(tool);
		if (list.Count <= 0)
		{
			return null;
		}
		return list[0];
	}

	private static List<GameItem> GetCompactedItems(GameGridInventory grid, Kind kind)
	{
		return GraphUtils.FindChildrenType(grid, (GameItem item) => kind.compactedId.Equals(item.identifier));
	}

	public static bool IsPackable(Kind kind, GameItem material)
	{
		if (kind == null || material == null)
		{
			return false;
		}
		if (!kind.materialId.Equals(material.identifier))
		{
			return false;
		}
		if (!GeneralHelper.IsItemOwned(material))
		{
			return false;
		}
		if (StolenHelper.IsStolenItem(material))
		{
			return false;
		}
		if (material.itemFeatures != null)
		{
			foreach (ItemFeature itemFeature in material.itemFeatures)
			{
				if (itemFeature != null && !itemFeature.isDisabled && itemFeature.GetValueStage() == ItemFeature.ValueStage.Innate && (itemFeature.GetActualValueModifier() != 0 || itemFeature.GetCurrentValueMod() != 0))
				{
					return false;
				}
			}
		}
		return true;
	}

	public static bool HasRoom(GameItem tool, Kind kind, GameItem leaving = null)
	{
		GameGridInventory grid = GetGrid(tool);
		if (grid == null)
		{
			return false;
		}
		foreach (GameItem compactedItem in GetCompactedItems(grid, kind))
		{
			if (GetCount(compactedItem) < 20)
			{
				return true;
			}
		}
		return HasFreeBlock(grid, 3, 3, leaving);
	}

	private static bool HasFreeBlock(GameGridInventory grid, int width, int height, GameItem ignored)
	{
		GridShape inventoryShape = grid.inventoryShape;
		if (inventoryShape == null)
		{
			return false;
		}
		List<GameItem> items = GraphUtils.FindChildrenType(grid, (GameItem item) => item != ignored);
		for (int i = 0; i + height <= inventoryShape.height; i++)
		{
			for (int j = 0; j + width <= inventoryShape.width; j++)
			{
				if (IsBlockFree(inventoryShape, items, j, i, width, height))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool IsBlockFree(GridShape mask, List<GameItem> items, int originX, int originY, int width, int height)
	{
		for (int i = originY; i < originY + height; i++)
		{
			for (int j = originX; j < originX + width; j++)
			{
				if (mask.Get(j, i) != 0)
				{
					return false;
				}
				foreach (GameItem item in items)
				{
					if (item.modifiedShape != null && item.modifiedShape.Intersects(j, i))
					{
						return false;
					}
				}
			}
		}
		return true;
	}

	public static bool TryPackUnit(GameItem tool, Kind kind, long unitValue)
	{
		return TryPackUnitInto(GetGrid(tool), kind, unitValue);
	}

	public static bool TryPackUnitInto(GameGridInventory grid, Kind kind, long unitValue)
	{
		if (grid == null || kind == null)
		{
			return false;
		}
		foreach (GameItem compactedItem in GetCompactedItems(grid, kind))
		{
			int count = GetCount(compactedItem);
			if (count < 20 && GeneralHelper.IsItemOwned(compactedItem))
			{
				compactedItem.unitValue += unitValue;
				SetCount(compactedItem, count + 1);
				return true;
			}
		}
		if (!HasFreeBlock(grid, 3, 3, null))
		{
			return false;
		}
		GameItem gameItem = DirectoryMaster.Item(kind.compactedId);
		gameItem.unitValue = unitValue;
		GraphUtils.TryAcceptAll(grid, gameItem);
		if (!GraphUtils.DestroyIfUnplaced(gameItem))
		{
			return false;
		}
		SetCount(gameItem, 1);
		return true;
	}

	public static bool TryAbsorb(GameItem tool, GameItem material)
	{
		Kind kind = ((material == null) ? null : KindOfToolFor(tool, material.identifier));
		if (kind == null)
		{
			return false;
		}
		if (!TryPackUnit(tool, kind, material.unitValue))
		{
			return false;
		}
		material.Destroy();
		return true;
	}

	private static bool MayLeaveItsInventory(GameItem material)
	{
		if (material.parentInventory != null)
		{
			return material.MayRemove();
		}
		return true;
	}

	private static Kind PackingKind(GameItem tool, GameItem target)
	{
		Kind kind = ((target == null) ? null : KindOfToolFor(tool, target.identifier));
		if (!IsPackable(kind, target) || !MayLeaveItsInventory(target))
		{
			return null;
		}
		return kind;
	}

	public static bool MayToolTarget(GameItem tool, GameItem target)
	{
		if (target == null || !GeneralHelper.IsItemOwned(tool, target))
		{
			return false;
		}
		if (KindOfTool(tool) == null)
		{
			return false;
		}
		if (PackingKind(tool, target) != null)
		{
			return true;
		}
		if (KindOfPackedTarget(tool, target) != null)
		{
			return true;
		}
		if (IsSalvageTarget(tool, target))
		{
			return true;
		}
		return false;
	}

	public static bool CanToolTarget(GameItem tool, GameItem target)
	{
		if (!MayToolTarget(tool, target))
		{
			return false;
		}
		Kind kind = PackingKind(tool, target);
		if (kind != null)
		{
			return HasRoom(tool, kind, target);
		}
		if (KindOfPackedTarget(tool, target) != null)
		{
			return CanTakeIn(tool, target);
		}
		if (IsAccessPanelToPry(target) && IsHeldShut(target))
		{
			return false;
		}
		return true;
	}

	public static void OnToolTarget(GameItem tool, GameItem target)
	{
		if (!MayToolTarget(tool, target))
		{
			return;
		}
		Kind kind = PackingKind(tool, target);
		if (kind != null)
		{
			if (HasRoom(tool, kind, target))
			{
				long unitValue = target.unitValue;
				target.Destroy();
				if (!TryPackUnit(tool, kind, unitValue))
				{
					GameItem gameItem = DirectoryMaster.Item(kind.materialId);
					gameItem.unitValue = unitValue;
					GraphUtils.EmporiumTryAdd(tool.parentInventory, gameItem);
				}
				else
				{
					EmporiumAudioPlayer.Instance.ratchet.Play();
				}
			}
		}
		else if (KindOfPackedTarget(tool, target) != null)
		{
			TakeIn(tool, target);
		}
		else if ("scrap_compactor".Equals(tool.identifier))
		{
			if (target.IsTag("RUINED_MACHINE_V2_TAG"))
			{
				RuinedMachineHelper.RequestDismantle(target, tool);
			}
			else if (!IsAccessPanelToPry(target))
			{
				RuinedMachineHelper.OnWelderUsed(target, tool);
			}
			else if (!IsHeldShut(target))
			{
				RuinedMachineHelper.PryAccessPanel(target, tool);
			}
		}
		else if ("parts_organizer".Equals(tool.identifier))
		{
			if (ToolDirectory.IsScrewdriverJob(target))
			{
				ToolDirectory.DoScrewdriverJob(tool, target);
			}
			else
			{
				RuinedMachineHelper.OnScrewdriverUsed(target, tool);
			}
		}
		else if ("wire_spooler".Equals(tool.identifier))
		{
			if (CutsConnectedWires(tool))
			{
				RuinedMachineHelper.OnWireSpoolerUsed(target, tool);
			}
			else
			{
				RuinedMachineHelper.OnWireCutterUsed(target, tool);
			}
		}
	}

	private static Kind KindOfPackedTarget(GameItem tool, GameItem target)
	{
		Kind kind = KindOfCompacted(target);
		if (kind == null || tool == null || !kind.toolId.Equals(tool.identifier))
		{
			return null;
		}
		return kind;
	}

	private static List<GameItem> GetPackedWithRoom(GameGridInventory grid, Kind kind, GameItem packed)
	{
		return GraphUtils.FindChildrenType(grid, (GameItem item) => item != packed && kind.compactedId.Equals(item.identifier) && GetCount(item) < 20);
	}

	public static bool CanTakeIn(GameItem tool, GameItem packed)
	{
		Kind kind = KindOfPackedTarget(tool, packed);
		GameGridInventory grid = GetGrid(tool);
		if (kind == null || grid == null)
		{
			return false;
		}
		if (GetPackedWithRoom(grid, kind, packed).Count > 0)
		{
			return true;
		}
		if (packed.parentInventory != grid)
		{
			return GraphUtils.CanAccept(grid, packed);
		}
		return false;
	}

	public static void TakeIn(GameItem tool, GameItem packed)
	{
		if (!CanTakeIn(tool, packed))
		{
			return;
		}
		Kind kind = KindOfPackedTarget(tool, packed);
		GameGridInventory grid = GetGrid(tool);
		foreach (GameItem item in GetPackedWithRoom(grid, kind, packed))
		{
			int count = GetCount(packed);
			int count2 = GetCount(item);
			int num = Mathf.Min(count, 20 - count2);
			long num2 = ((num == count) ? packed.unitValue : (packed.unitValue / count * num));
			item.unitValue += num2;
			SetCount(item, count2 + num);
			if (num == count)
			{
				packed.Destroy();
				EmporiumAudioPlayer.Instance.ratchet.Play();
				return;
			}
			packed.unitValue -= num2;
			SetCount(packed, count - num);
		}
		if (packed.parentInventory != grid && GraphUtils.CanAccept(grid, packed))
		{
			GraphUtils.TryAcceptAll(grid, packed);
		}
		EmporiumAudioPlayer.Instance.ratchet.Play();
	}

	public static bool CutsConnectedWires(GameItem spooler)
	{
		return !spooler.IsTag("WIRE_SPOOLER_SINGLE_WIRE_TAG");
	}

	private static void SetupSpoolerToggle(GameItem spooler)
	{
		spooler.mayToggleSlotItemFunc = (GameItem self, GameInventory _, SlotMarker _) => GeneralHelper.IsItemOwned(self);
		spooler.canToggleSlotItemFunc = (GameItem self, GameInventory _, SlotMarker _) => GeneralHelper.IsItemOwned(self);
		spooler.onToggleSlotItemFunc = delegate(GameItem self, GameInventory _, SlotMarker _)
		{
			if (CutsConnectedWires(self))
			{
				self.EnableTag("WIRE_SPOOLER_SINGLE_WIRE_TAG");
			}
			else
			{
				self.DisableTag("WIRE_SPOOLER_SINGLE_WIRE_TAG");
			}
			EmporiumAudioPlayer.Instance.ratchet.Play();
			self.Validate();
		};
	}

	private static bool IsSalvageTarget(GameItem tool, GameItem target)
	{
		if ("scrap_compactor".Equals(tool.identifier))
		{
			if (!target.IsTag("RUINED_STRUCTURAL_PANEL_TAG") && !IsAccessPanelToPry(target))
			{
				return RuinedMachineHelper.CanDismantleWith(tool, target);
			}
			return true;
		}
		if ("wire_spooler".Equals(tool.identifier))
		{
			return target.IsTag("RUINED_WIRE_TAG");
		}
		if ("parts_organizer".Equals(tool.identifier))
		{
			if (!RuinedMachineHelper.IsScrewdriverTarget(target))
			{
				return ToolDirectory.IsScrewdriverJob(target);
			}
			return true;
		}
		return false;
	}

	private static bool IsAccessPanelToPry(GameItem target)
	{
		if (target.IsTag("RUINED_ACCESS_PANEL_TAG"))
		{
			return !RuinedMachineHelper.IsRemoved(target);
		}
		return false;
	}

	private static bool IsHeldShut(GameItem panel)
	{
		if (panel.parentInventory != null)
		{
			return RuinedMachineHelper.IsFrozenInPlace(panel);
		}
		return false;
	}

	private static LooseUse GetLooseUse(Kind kind)
	{
		if (LOOSE_USES.TryGetValue(kind.materialId, out var value))
		{
			return value;
		}
		LooseUse looseUse = new LooseUse();
		GameItem gameItem = DirectoryMaster.Create<GameItem>(kind.materialId);
		if (gameItem == null)
		{
			return looseUse;
		}
		looseUse.may = gameItem.mayThisTargetItemFunc;
		looseUse.can = gameItem.canThisTargetItemFunc;
		looseUse.may = (Func<GameItem, GameItem, bool>)Delegate.Remove(looseUse.may, new Func<GameItem, GameItem, bool>(MayAddLooseTo));
		looseUse.can = (Func<GameItem, GameItem, bool>)Delegate.Remove(looseUse.can, new Func<GameItem, GameItem, bool>(CanAddLooseTo));
		gameItem.Destroy();
		LOOSE_USES[kind.materialId] = looseUse;
		return looseUse;
	}

	public static bool CanUseUnitOn(GameItem compacted, GameItem target)
	{
		Kind kind = KindOfCompacted(compacted);
		if (kind == null || target == null || target == compacted)
		{
			return false;
		}
		if (!GeneralHelper.IsItemOwned(compacted, target))
		{
			return false;
		}
		LooseUse looseUse = GetLooseUse(kind);
		if (looseUse.may == null)
		{
			return false;
		}
		if (!looseUse.may.InvokeAllReduce(compacted, target, InvokeFuncExtensions.BoolReduceOR))
		{
			return false;
		}
		if (looseUse.can != null)
		{
			return looseUse.can.InvokeAllReduce(compacted, target, InvokeFuncExtensions.BoolReduceOR);
		}
		return true;
	}

	private static long ShareOf(GameItem compacted, out int count)
	{
		count = GetCount(compacted);
		return compacted.unitValue / count;
	}

	public static void UseUnitOn(GameItem compacted, GameItem target)
	{
		if (CanUseUnitOn(compacted, target))
		{
			Kind kind = KindOfCompacted(compacted);
			int count;
			long num = ShareOf(compacted, out count);
			GameItem gameItem = DirectoryMaster.Item(kind.materialId);
			gameItem.unitValue = num;
			if (gameItem.MayTarget(target) && gameItem.CanTarget(target))
			{
				gameItem.Target(target);
			}
			if (!(gameItem is GameItemElement gameItemElement) || !gameItemElement.IsDestroyed())
			{
				gameItem.Destroy();
			}
			else
			{
				RemoveUnit(compacted, count, num);
			}
		}
	}

	private static void RemoveUnit(GameItem compacted, int count, long share)
	{
		if (count <= 1)
		{
			compacted.Destroy();
			return;
		}
		compacted.unitValue -= share;
		SetCount(compacted, count - 1);
	}

	public static long ConsumeUnit(GameItem compacted)
	{
		if (KindOfCompacted(compacted) == null)
		{
			return 0L;
		}
		int count;
		long num = ShareOf(compacted, out count);
		RemoveUnit(compacted, count, num);
		return num;
	}

	public static string MaterialIdOf(GameItem item)
	{
		Kind kind = KindOfCompacted(item);
		if (kind == null)
		{
			return item.identifier;
		}
		return kind.materialId;
	}

	public static int UnitsOf(GameItem item, string materialId)
	{
		if (item == null || materialId == null)
		{
			return 0;
		}
		if (materialId.Equals(item.identifier))
		{
			return 1;
		}
		Kind kind = KindOfCompacted(item);
		if (kind == null || !kind.materialId.Equals(materialId))
		{
			return 0;
		}
		return GetCount(item);
	}

	public static bool IsMaterialOrPacked(GameItem item, string materialId)
	{
		return UnitsOf(item, materialId) > 0;
	}

	public static int CountUnits(List<GameItem> items, string materialId)
	{
		int num = 0;
		if (items != null)
		{
			foreach (GameItem item in items)
			{
				num += UnitsOf(item, materialId);
			}
		}
		return num;
	}

	public static List<GameItem> PickUnits(List<GameItem> items, string materialId, int count, bool fromEnd = true)
	{
		List<GameItem> list = new List<GameItem>();
		if (items == null)
		{
			return list;
		}
		for (int i = 0; i < items.Count; i++)
		{
			if (list.Count >= count)
			{
				break;
			}
			GameItem item = items[fromEnd ? (items.Count - 1 - i) : i];
			int num = UnitsOf(item, materialId);
			for (int j = 0; j < num; j++)
			{
				if (list.Count >= count)
				{
					break;
				}
				list.Add(item);
			}
		}
		return list;
	}

	public static void ConsumeInput(GameItem item)
	{
		if (item != null)
		{
			if (KindOfCompacted(item) != null)
			{
				ConsumeUnit(item);
			}
			else
			{
				item.Destroy();
			}
		}
	}

	public static bool IsUsableOnTargets(Kind kind)
	{
		if (kind != null)
		{
			return GetLooseUse(kind).may != null;
		}
		return false;
	}

	public static bool CanAddByHand(Kind kind)
	{
		if (kind != null)
		{
			return !"scrap_compactor".Equals(kind.toolId);
		}
		return false;
	}

	public static bool MayAddLooseTo(GameItem material, GameItem compacted)
	{
		Kind kind = KindOfCompacted(compacted);
		if (!CanAddByHand(kind))
		{
			return false;
		}
		if (!GeneralHelper.IsItemOwned(compacted))
		{
			return false;
		}
		if (IsPackable(kind, material))
		{
			return MayLeaveItsInventory(material);
		}
		return false;
	}

	public static bool CanAddLooseTo(GameItem material, GameItem compacted)
	{
		if (MayAddLooseTo(material, compacted))
		{
			return GetCount(compacted) < 20;
		}
		return false;
	}

	public static void AddLooseTo(GameItem material, GameItem compacted)
	{
		if (CanAddLooseTo(material, compacted))
		{
			long unitValue = material.unitValue;
			material.Destroy();
			compacted.unitValue += unitValue;
			SetCount(compacted, GetCount(compacted) + 1);
			EmporiumAudioPlayer.Instance.ratchet.Play();
		}
	}

	public static void SetupAddByHand(GameItem material)
	{
		material.maySelectSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => true;
		material.canSelectSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => true;
		material.mayThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(material.mayThisTargetItemFunc, new Func<GameItem, GameItem, bool>(MayAddLooseTo));
		material.canThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(material.canThisTargetItemFunc, new Func<GameItem, GameItem, bool>(CanAddLooseTo));
		material.onThisTargetItemFunc = (Action<GameItem, GameItem>)Delegate.Combine(material.onThisTargetItemFunc, new Action<GameItem, GameItem>(AddLooseTo));
	}

	public static void TakeOneOut(GameItem compacted)
	{
		Kind kind = KindOfCompacted(compacted);
		if (kind != null && GeneralHelper.IsItemOwned(compacted))
		{
			int count;
			long num = ShareOf(compacted, out count);
			GameItem gameItem = DirectoryMaster.Item(kind.materialId);
			gameItem.unitValue = num;
			GameItem gameItem2 = GraphUtils.FindParentType<GameItem>(compacted);
			bool flag = gameItem2 != null && gameItem2.IsTag("MATERIAL_COMPACTOR_TOOL_TAG") && gameItem2.parentInventory != null;
			if (flag)
			{
				GraphUtils.TryAcceptAll(compacted.parentInventory, gameItem);
			}
			if (gameItem.parentInventory == null)
			{
				GraphUtils.EmporiumTryAdd(flag ? gameItem2.parentInventory : compacted.parentInventory, gameItem);
			}
			if (gameItem.parentInventory != null)
			{
				RemoveUnit(compacted, count, num);
				EmporiumAudioPlayer.Instance.ratchet.Play();
			}
		}
	}

	public static GameItem CreateTool(string toolId)
	{
		Kind kind = KindByToolId(toolId);
		GameGridInventory gameGridInventory = new GameGridInventory(6, 3);
		gameGridInventory.mayInventoryAddItemFunc = (GameItem item, GameInventory _) => GeneralHelper.IsItemOwned(item) && IsStoredByTool(toolId, item.identifier);
		PixelWindow contentWindow = MachineHelper.CreateMachineryWindow(true, MachineHelper.Panel(LocHelper.GetLocalizedMechanic("mech_cassette_player_label_storage"), gameGridInventory, "storage"));
		GameItem gameItem = ItemDirectory.CreateEmptyItem().SetContentWindow(contentWindow).SetSpriteAndShape("Items/items_broken_machine", kind.toolSprite);
		gameItem.name = ToolName(kind);
		gameItem.shortDescription = ToolDescription(kind);
		gameItem.SetGameItemType("TOOL");
		gameItem.unitValue = 250L;
		gameItem.EnableTag("MATERIAL_COMPACTOR_TOOL_TAG");
		gameItem.maySelectSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => true;
		gameItem.canSelectSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => true;
		gameItem.mayThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(gameItem.mayThisTargetItemFunc, (Func<GameItem, GameItem, bool>)((GameItem s, GameItem t) => MayToolTarget(s, t)));
		gameItem.canThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(gameItem.canThisTargetItemFunc, (Func<GameItem, GameItem, bool>)((GameItem s, GameItem t) => CanToolTarget(s, t)));
		gameItem.onThisTargetItemFunc = (Action<GameItem, GameItem>)Delegate.Combine(gameItem.onThisTargetItemFunc, (Action<GameItem, GameItem>)delegate(GameItem s, GameItem t)
		{
			OnToolTarget(s, t);
		});
		AudioHelper.InitMetalMachine(gameItem);
		ContainerHelper.AddContainerTooltipTag(gameItem);
		if ("wire_spooler".Equals(toolId))
		{
			SetupSpoolerToggle(gameItem);
		}
		return gameItem;
	}

	public static GameItem CreateCompacted(string compactedId)
	{
		Kind kind = KindByCompactedId(compactedId);
		GameItem gameItem = ItemDirectory.CreateEmptyItem().SetSpriteAndShape("Items/items_broken_machine", kind.compactedSprite);
		gameItem.name = CompactedName(kind);
		gameItem.shortDescription = CompactedDescription(kind);
		gameItem.SetGameItemType("MATERIAL");
		gameItem.EnableTag("COMPACTED_MATERIAL_TAG");
		gameItem.ModifyTag("COMPACTED_MATERIAL_COUNT_INT", delegate(TagState state)
		{
			state.Enable().SetInt(1);
		});
		gameItem.unitValue = kind.materialValue;
		gameItem.mayActivateSlotItemFunc = (GameItem self, GameInventory _, SlotMarker _) => GeneralHelper.IsItemOwned(self);
		gameItem.canActivateSlotItemFunc = (GameItem self, GameInventory _, SlotMarker _) => GeneralHelper.IsItemOwned(self);
		gameItem.onActivateSlotItemFunc = delegate(GameItem self, GameInventory _, SlotMarker _)
		{
			TakeOneOut(self);
		};
		if (IsUsableOnTargets(kind))
		{
			gameItem.maySelectSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => true;
			gameItem.canSelectSlotItemFunc = (GameItem _, GameInventory _, SlotMarker _) => true;
			gameItem.mayThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(gameItem.mayThisTargetItemFunc, (Func<GameItem, GameItem, bool>)((GameItem self, GameItem target) => CanUseUnitOn(self, target)));
			gameItem.canThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(gameItem.canThisTargetItemFunc, (Func<GameItem, GameItem, bool>)((GameItem self, GameItem target) => CanUseUnitOn(self, target)));
			gameItem.onThisTargetItemFunc = (Action<GameItem, GameItem>)Delegate.Combine(gameItem.onThisTargetItemFunc, (Action<GameItem, GameItem>)delegate(GameItem self, GameItem target)
			{
				UseUnitOn(self, target);
			});
		}
		if ("compacted_scrap_metal".Equals(compactedId) || "compacted_junk".Equals(compactedId))
		{
			AudioHelper.InitScrapMetal(gameItem);
		}
		else if ("screw_box".Equals(compactedId))
		{
			AudioHelper.InitTinyMetal(gameItem);
		}
		else
		{
			AudioHelper.InitSmallModule(gameItem);
		}
		return gameItem;
	}

	public static GameItem CreateCompactedFull(string compactedId)
	{
		Kind kind = KindByCompactedId(compactedId);
		GameItem gameItem = DirectoryMaster.Item(compactedId);
		gameItem.unitValue = (long)kind.materialValue * 20L;
		gameItem.ModifyTag("COMPACTED_MATERIAL_COUNT_INT", delegate(TagState state)
		{
			state.Enable().SetInt(20);
		});
		return gameItem;
	}

	public static void CreateTooltip(RichTextBuilder builder, GameItem item)
	{
		Kind kind = KindOfCompacted(item);
		if (kind != null)
		{
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_compacted_tooltip_count", "{0}: {1}/{2}", MaterialName(kind), GetCount(item), 20), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
			if (IsUsableOnTargets(kind))
			{
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_compacted_tooltip_use", "Works in place of {0}, in machines and when used on items, one at a time.", MaterialName(kind)), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
			}
			else
			{
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_compacted_tooltip_machines", "Works in place of {0} in machines, one at a time.", MaterialName(kind)), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
			}
			if (CanAddByHand(kind))
			{
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_compacted_tooltip_add", "Use {0} on it to add one.", MaterialName(kind)), ignoreEmpty: true, RenderHandler.ColorPalette.LightGray, bold: false, italic: true);
			}
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_compacted_tooltip_take_out", "Activate to take one out."), ignoreEmpty: true, RenderHandler.ColorPalette.LightGray, bold: false, italic: true);
			return;
		}
		Kind kind2 = KindOfTool(item);
		if (kind2 == null)
		{
			return;
		}
		Kind kind3 = (kind2.toolId.Equals("parts_organizer") ? (KindOfToolFor(item, "nuts_metal") ?? kind2) : kind2);
		builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_packing_tool_tooltip_scavenge", "While carrying this, scavenging in the Dumping Grounds yields {0}% more {1}.", 10, MaterialName(kind3)), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
		if (kind2.toolId.Equals("scrap_compactor"))
		{
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_scrap_compactor_tooltip", "Also cuts the structural panels of a Ruined Machine, like a Plasma Cutter, and pries its access panels open."), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
		}
		else if (kind2.toolId.Equals("parts_organizer"))
		{
			builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_parts_organizer_screwdriver_tooltip", "Also works as a Screwdriver."), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
		}
		else if (kind2.toolId.Equals("wire_spooler"))
		{
			if (CutsConnectedWires(item))
			{
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_wire_spooler_tooltip_all", "Also cuts the wires of a Ruined Machine: the wire it is used on and every wire connected to it, in one cut."), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_wire_spooler_tooltip_all_hint", "Toggle to cut one wire at a time."), ignoreEmpty: true, RenderHandler.ColorPalette.LightGray, bold: false, italic: true);
			}
			else
			{
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_wire_spooler_tooltip_single", "Also cuts the wires of a Ruined Machine, one wire at a time, like a Wire Cutter."), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
				builder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_rm_wire_spooler_tooltip_single_hint", "Toggle to cut every connected wire in one cut."), ignoreEmpty: true, RenderHandler.ColorPalette.LightGray, bold: false, italic: true);
			}
		}
	}
}
