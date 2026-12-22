public static class PipetteHelper
{
	public const string IDENTIFIER = "pipette";

	public const int VALUE = 150;

	public const int LARGE_VOLUME_UL = 100;

	public const int SMALL_VOLUME_UL = 50;

	public static void InitPipette(GameItem item)
	{
		WaterHelper.InitLiquidContainerItem(item, 1, 150, isFilterContainer: false, isGraduated: true, isDropper: true);
		SetVolume(item, 100);
		item.mayToggleSlotItemFunc = (GameItem self, GameInventory _, SlotMarker _) => GeneralHelper.IsItemOwned(self);
		item.canToggleSlotItemFunc = (GameItem self, GameInventory _, SlotMarker _) => CanToggleVolume(self);
		item.onToggleSlotItemFunc = delegate(GameItem self, GameInventory _, SlotMarker _)
		{
			ToggleVolume(self);
		};
	}

	public static int GetVolume(GameItem pipette)
	{
		return pipette.ReadTagInt("LIQUID_CONTAINER_CAPACITY");
	}

	public static bool CanToggleVolume(GameItem pipette)
	{
		if (GeneralHelper.IsItemOwned(pipette))
		{
			return WaterHelper.IsEmpty(pipette);
		}
		return false;
	}

	public static void ToggleVolume(GameItem pipette)
	{
		if (CanToggleVolume(pipette))
		{
			SetVolume(pipette, (GetVolume(pipette) == 100) ? 50 : 100);
			AudioManager.Instance.Play3("click_vintage");
			pipette.Validate();
		}
	}

	private static void SetVolume(GameItem pipette, int volumeUl)
	{
		pipette.ModifyTag("LIQUID_CONTAINER_CAPACITY", delegate(TagState state)
		{
			state.Enable().SetInt(volumeUl);
		});
	}
}
