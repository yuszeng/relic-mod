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
                "超古代互换骰子",
                "刻着交换图案的神秘骰子，还配套着一只古老的石制骰盅。旧时代科研院留下的违规玩具，摇动后会随机和身边的人发生意想不到的有趣反应。",
                "骰面上的交换符文在指尖微微发烫，石制骰盅内壁似乎还残留着某次实验的焦痕。",
                "Items/items_toy",
                "dice",
                2,
                2);
        }

        public static GameItem CreateScapegoatDoll()
        {
            return CreateSpecialRelic(
                RelicItemIds.AncientScapegoatDoll,
                "古代替罪泥偶",
                "表面涂着粗糙陶泥、底座却刻有旧时代上层区秘纹咒印的古怪泥偶，仿佛专门用来替人承接灾厄与罪责。",
                "底座的刻痕与某个矿工家族的祖传徽章隐约相合，摆在橱窗里或许会引来知情人。",
                "Items/items_amenities",
                "perfume2",
                2,
                2);
        }

        private static GameItem CreateSpecialRelic(
            string id,
            string defaultName,
            string defaultDesc,
            string defaultFlavor,
            string fallbackSheet,
            string fallbackSprite,
            int gridW,
            int gridH)
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{id}_name", defaultName));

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
            item.shortDescription = LocUtil.Get($"item_{id}_desc", defaultDesc);
            item.flavorText = LocUtil.Get($"item_{id}_flavor", defaultFlavor);
            item.unitValue = BasePrice;
            item.SetGameItemType(RelicItemIds.TypeRelic);
            item.EnableTag(RelicItemIds.TagRelic);
            item.EnableTag("IMPORTANT_TAG");
            return item;
        }
    }
}
