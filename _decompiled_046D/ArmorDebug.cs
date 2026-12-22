using QFSW.QC;

public static class ArmorDebug
{
	[Command("armor-spawn", "Spawns an armor item (armor_lining, armor_titan10, armor_titan10l, armor_titan10h, armor_titan10s, armor_titan9, armor_vest_edc) with its armor value at a percent of its max, 100 when omitted", Platform.AllPlatforms, MonoTargetType.Single)]
	public static string Spawn(string id, int percent = 100)
	{
		if (!DirectoryMaster.Has<GameItem>(id))
		{
			return "No item named '" + id + "'.";
		}
		GameItem gameItem = ItemSpawner.Spawn(id);
		if (gameItem == null)
		{
			return "Could not spawn '" + id + "'.";
		}
		if (!gameItem.IsTag("armor_item"))
		{
			return "Spawned " + gameItem.name + ", which is not an armor item.";
		}
		int num = gameItem.ReadTagInt("current_max_armor_value");
		percent = ((percent >= 0) ? ((percent > 100) ? 100 : percent) : 0);
		ArmorHelper.SetArmorValue(gameItem, num * percent / 100);
		return string.Format("Spawned {0} at {1}/{2} (sprite {3}).", gameItem.name, gameItem.ReadTagInt("current_armor_value"), num, gameItem.spritePath);
	}
}
