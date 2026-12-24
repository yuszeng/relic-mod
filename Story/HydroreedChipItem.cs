using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Items;

namespace RelicArchive.Story
{
    /// <summary>
    /// 阶段 8 研究家最终技术奖励：古代九头蛇过滤器 3D 打印芯片。
    /// </summary>
    internal static class HydroreedChipItem
    {
        public const int Price = 400;
        private const int Workload = 48;

        public static GameItem Create()
        {
            GameItem chip = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.HydroreedFilterChip}_name", "3D打印芯片 (海德拉净水器)"));

            ModContext.ApplySpriteWithFallback(chip, RelicItemIds.HydroreedFilterChip, "Items/items_tool", "printer_chip_pistol", 1, 1);
            chip.shortDescription = LocUtil.Get(
                $"item_{RelicItemIds.HydroreedFilterChip}_desc",
                "古代水培过滤技术复现芯片。放入原版 3D 打印机即可打印原版海德拉净水器。");
            chip.unitValue = Price;
            chip.EnableTag(MachinePrinter.PRINTER_CHIP_TAG);

            MachineProgressHelper.InitProgressSourceItem(chip, Workload, "hydroreed_filter", useDefaultTooltip: true, targetItemCount: 1);
            MachineProgressHelper.SetAdditionalRequiredItems(chip, new List<(string itemID, int count)>
            {
                ("printer_plastic", 2),
                ("common_electronic", 1),
            });
            AudioHelper.InitSmallModule(chip);
            return chip;
        }
    }
}
