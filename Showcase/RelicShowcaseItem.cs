using System;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Showcase
{
    /// <summary>
    /// 阶段 7：遗物展示柜（橱窗 3×3，内部 5×5）与通用遗物灯牌。
    /// </summary>
    internal static class RelicShowcaseItem
    {
        public const int ShowcasePrice = 350;
        public const int SignPrice = 150;
        private const int InnerW = 5;
        private const int InnerH = 5;

        public static GameItem CreateShowcase()
        {
            GameGridInventory innerGrid = new GameGridInventory(InnerW, InnerH);
            ContainerHelper.AllowOnlyOwnedItemsExcludeContainers(innerGrid);
            Func<GameItem, GameInventory, bool> prevRule = innerGrid.mayInventoryAddItemFunc;
            innerGrid.mayInventoryAddItemFunc = (item, inv) =>
                item != null
                && item.IsTag(RelicItemIds.TagRelic)
                && (prevRule == null || prevRule(item, inv));

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.Panel(LocUtil.Get("relic_showcase_panel", "展示空间 (5×5)"), innerGrid, "showcase"));

            GameItem showcase = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.RelicShowcase}_name", "遗物展示柜"));
            ModContext.ApplySpriteWithFallback(showcase, RelicItemIds.RelicShowcase, "Items/items_furniture", "display_case", 3, 3);
            showcase.SetShape(new GridShapeBuilder(3, 3).SetDataFill(3, 3, 1));
            showcase.shortDescription = LocUtil.Get(
                $"item_{RelicItemIds.RelicShowcase}_desc",
                "放入橱窗占用 3×3 格，内部提供 5×5 遗物展示空间。不提供鉴定，不改变品质与售价，内部遗物计入橱窗统计。");
            showcase.flavorText = LocUtil.Get(
                $"item_{RelicItemIds.RelicShowcase}_flavor",
                "防尘玻璃与柔光灯条构成的古董展柜。");
            showcase.unitValue = ShowcasePrice;
            showcase.SetGameItemType("FURNITURE");
            showcase.SetContentWindow(window);
            showcase.EnableTag("CONTAINER_TAG");
            showcase.EnableTag("IMPORTANT_TAG");
            return showcase;
        }

        public static GameItem CreateSign()
        {
            GameItem sign = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.RelicSign}_name", "遗物灯牌"));
            ModContext.ApplySpriteWithFallback(sign, RelicItemIds.RelicSign, "Items/items_sign", "water_sign", 2, 2);
            sign.SetShape(new GridShapeBuilder(2, 2).SetDataFill(2, 2, 1));
            sign.shortDescription = LocUtil.Get(
                $"item_{RelicItemIds.RelicSign}_desc",
                "放入橱窗可吸引对旧时代遗物感兴趣的买家（冰块与土块遗物共用）。不改变售价，不提供鉴定。");
            sign.unitValue = SignPrice;
            sign.EnableTag("IMPORTANT_TAG");
            ShowcaseHelper.InitShowcaseSpecialItem(sign, RelicItemIds.TypeRelic);
            return sign;
        }

        public static GameGridInventory GetInnerGrid(GameItem showcase)
        {
            if (showcase == null || showcase.identifier != RelicItemIds.RelicShowcase)
            {
                return null;
            }
            return MachineHelper.GetBodyStorage(showcase, 0) as GameGridInventory;
        }
    }
}
