using RelicArchive.Core;

namespace RelicArchive.Items
{
    /// <summary>
    /// 特殊顶级遗物（剧情拓展道具）：
    /// - 土块：超古代互换骰子（与古代特殊幻尘同属 4 号土块）
    /// - 冰块：古代永恒毒株、古代方舟反应堆（同属 4 号冰块）
    /// </summary>
    internal static class SpecialRelicItems
    {
        public const int BasePrice = 1500;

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

        public static GameItem CreateEternalStrain()
        {
            return CreateSpecialRelic(
                RelicItemIds.AncientEternalStrain,
                "古代永恒毒株",
                "封存在玻璃罩里、幽幽冒着蓝光的奇异植物。产出的花粉只需一点点就能让人中毒身亡；但在中毒过程中若持续吸入花粉，反而会激活体内的修复能力化险为夷——既能改良成救命良药，也能被当成致命毒物。",
                "玻璃罩内壁凝结着细密的蓝光孢子，危险与生机就隔着这一层薄薄的晶体。",
                "Items/items_plant",
                "plant1",
                2,
                3);
        }

        public static GameItem CreateArkReactor()
        {
            return CreateSpecialRelic(
                RelicItemIds.AncientArkReactor,
                "古代方舟反应堆",
                "形似旧时代单兵胸口反应炉的微型高能核心，听说是整座空间站能源系统的原型机。可惜在极寒冰层中封存太久已经损坏，或许有什么方法可以修复它。",
                "环状线圈里还残存着一丝微弱的蓝光脉冲，仿佛随时能再次点燃整座街区。",
                "Items/items_tool",
                "battery",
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
