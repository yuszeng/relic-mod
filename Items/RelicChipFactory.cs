using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Domain;

namespace RelicArchive.Items
{
    /// <summary>
    /// 阶段 5：20 种遗物制作芯片工厂。
    /// 芯片购买后不消耗，可重复放入遗物制作机生产对应仿制品。
    /// </summary>
    internal static class RelicChipFactory
    {
        public static GameItem CreateChip(RelicDefinition def)
        {
            string relicName = LocUtil.Get($"item_{def.Id}_name", def.Id);
            string nameFormat = LocUtil.Get("item_relic_chip_fmt", "遗物制作芯片 ({0})");
            string defaultName = string.Format(nameFormat, relicName);

            GameItem chip = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{def.ChipId}_name", defaultName));

            string fallbackSprite = GetFallbackChipSprite(def.Tier);
            ModContext.ApplySpriteWithFallback(chip, def.ChipId, "Items/items_tool", fallbackSprite, 1, 1);

            chip.shortDescription = LocUtil.Get(
                "item_relic_chip_desc",
                "放入遗物制作机即可制造对应仿制遗物。购买后不会消耗，可重复使用。");
            chip.unitValue = RelicFabricationRecipe.GetChipPrice(def.Tier);
            chip.SetGameItemType("TOOL");

            chip.EnableTag(RelicItemIds.TagRelicChip);
            chip.EnableTag(def.Category == RelicCategory.TechIce
                ? RelicItemIds.TagIceCategory
                : RelicItemIds.TagEarthCategory);
            chip.ModifyTag(RelicItemIds.TagChipTargetRelic, t => t.Enable().SetString(def.Id), skipValidate: true);
            chip.ModifyTag(RelicItemIds.TagTier, t => t.Enable().SetInt((int)def.Tier), skipValidate: true);

            int workload = RelicFabricationRecipe.GetWorkload(def.Tier);
            List<(string itemID, int count)> materials = RelicFabricationRecipe.GetMaterials(def.Category, def.Tier);
            MachineProgressHelper.InitProgressSourceItem(chip, workload, def.Id, useDefaultTooltip: true, targetItemCount: 1);
            MachineProgressHelper.SetAdditionalRequiredItems(chip, materials);
            AudioHelper.InitSmallModule(chip);
            chip.SyncModifiedState();
            return chip;
        }

        private static string GetFallbackChipSprite(RelicTier tier)
        {
            return "printer_chip_pistol";
        }
    }
}
