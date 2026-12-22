public class TooltipUseHelper
{
	public static void HandleUseTooltip(GameItem sourceItem, GameItem targetItem, RichTextBuilder customBuilder)
	{
		string text = "<u>" + targetItem.GetDisplayName(preferCustomName: true) + "</u>";
		if (IsGunDisassembler(sourceItem) && targetItem.IsTag("ADV_GUN_TAG"))
		{
			customBuilder.Add(LocHelper.GetLocalizedMechanic("mech_drag_disassemble", text), RenderHandler.ColorPalette.LightRed);
		}
		else if (sourceItem.IsID("gun_part") && targetItem.IsTag("ADV_GUN_TAG"))
		{
			int repairChance = GunHelper.GetRepairChance(targetItem);
			customBuilder.Add(LocHelper.GetLocalizedMechanic("mech_drag_refurbish", text, repairChance), RenderHandler.ColorPalette.LightOrange);
		}
		else if (RuinedMachineHelper.CanDismantleWith(sourceItem, targetItem))
		{
			customBuilder.AddLine(LocHelper.GetLocalizedMechanicOrDefault("mech_drag_dismantle", "<b>Dismantle</b> {0}", text), ignoreEmpty: true, RenderHandler.ColorPalette.LightRed);
			customBuilder.Add(LocHelper.GetLocalizedMechanicOrDefault("mech_drag_dismantle_warning", "Anything left inside will be destroyed."), RenderHandler.ColorPalette.Red);
		}
	}

	private static bool IsGunDisassembler(GameItem sourceItem)
	{
		if (!sourceItem.IsID("screwdriver") && !sourceItem.IsID("parts_organizer"))
		{
			return PrecisionToolHelper.IsPrecisionTool(sourceItem);
		}
		return true;
	}

	public static bool HasUseTooltip(GameItem sourceItem, GameItem targetItem)
	{
		if (IsGunDisassembler(sourceItem) && targetItem.IsTag("ADV_GUN_TAG"))
		{
			return true;
		}
		if (sourceItem.IsID("gun_part") && targetItem.IsTag("ADV_GUN_TAG"))
		{
			return true;
		}
		if (RuinedMachineHelper.CanDismantleWith(sourceItem, targetItem))
		{
			return true;
		}
		return false;
	}
}
