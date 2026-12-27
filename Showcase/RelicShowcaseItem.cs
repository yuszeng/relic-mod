using RelicArchive.Core;
using RelicArchive.Items;

namespace RelicArchive.Showcase
{
    /// <summary>
    /// 阶段 7：封块霓虹灯牌与遗物收购灯牌。
    /// </summary>
    internal static class RelicShowcaseItem
    {
        public const int SignPrice = 150;
        public const int BuySignPrice = 250;

        public static GameItem CreateSign()
        {
            GameItem sign = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.RelicSign}_name", "封块霓虹灯牌"));
            ModContext.ApplySpriteWithFallback(sign, RelicItemIds.RelicSign, "Items/items_sign", "water_sign", 2, 2);
            sign.SetShape(new GridShapeBuilder(2, 2).SetDataFill(2, 2, 1));
            sign.shortDescription = LocUtil.Get(
                $"item_{RelicItemIds.RelicSign}_desc",
                "将其放置在橱窗中，可吸引出售封存冰块与土块的挖掘师");
            sign.unitValue = SignPrice;
            sign.EnableTag("IMPORTANT_TAG");
            ShowcaseHelper.InitShowcaseSpecialItem(sign, RelicItemIds.TypeRelic);
            return sign;
        }

        public static GameItem CreateBuySign()
        {
            GameItem sign = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.RelicBuySign}_name", "遗物收购灯牌"));
            ModContext.ApplySpriteWithFallback(sign, RelicItemIds.RelicBuySign, "Items/items_sign", "material_sign", 2, 2);
            sign.SetShape(new GridShapeBuilder(2, 2).SetDataFill(2, 2, 1));
            sign.shortDescription = LocUtil.Get(
                $"item_{RelicItemIds.RelicBuySign}_desc",
                "将其放置在橱窗中，可吸引携带常规遗物与低级修复材料上门出售的贩子");
            sign.unitValue = BuySignPrice;
            sign.EnableTag("IMPORTANT_TAG");
            ShowcaseHelper.InitShowcaseSpecialItem(sign, RelicItemIds.TypeRelic);
            return sign;
        }
    }
}
