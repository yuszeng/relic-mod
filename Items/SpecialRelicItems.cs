using RelicArchive.Core;

namespace RelicArchive.Items
{
    /// <summary>
    /// 特殊顶级遗物（剧情拓展道具）：
    /// - 土块：超古代互换骰子、古代替罪泥偶（与古代特殊幻尘同属 4 号土块）
    /// - 冰块：古代空间折叠匣（4 号冰块）
    /// </summary>
    internal static class SpecialRelicItems
    {
        public const int BasePrice = 1000;

        public static GameItem CreateSoulDice()
        {
            return CreateSpecialRelic(
                RelicItemIds.AncientSoulDice,
                "Items/items_toy",
                "dice",
                2,
                2);
        }

        public static GameItem CreateScapegoatDoll()
        {
            return CreateSpecialRelic(
                RelicItemIds.AncientScapegoatDoll,
                "Items/items_amenities",
                "perfume2",
                2,
                2);
        }

        private static GameItem CreateSpecialRelic(
            string id,
            string fallbackSheet,
            string fallbackSprite,
            int gridW,
            int gridH)
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{id}_name"));

            ModContext.ApplySpriteWithFallback(item, id, fallbackSheet, fallbackSprite, gridW, gridH);
            var shape = new GridShapeBuilder(gridW, gridH);
            for (int x = 1; x <= gridW; x++)
            {
                for (int y = 1; y <= gridH; y++)
                {
                    shape.SetDataFill(x, y, 1);
                }
            }
            item.SetShape(shape);
            item.shortDescription = LocUtil.Get($"item_{id}_desc");
            item.flavorText = LocUtil.Get($"item_{id}_flavor");
            item.unitValue = BasePrice;
            item.SetGameItemType(RelicItemIds.TypeRelic);
            item.EnableTag(RelicItemIds.TagRelic);
            item.EnableTag("IMPORTANT_TAG");
            return item;
        }
    }
}
