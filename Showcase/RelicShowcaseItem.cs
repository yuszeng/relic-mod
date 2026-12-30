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
                .SetName(LocUtil.Get($"item_{RelicItemIds.RelicSign}_name"));
            ModContext.ApplySpriteWithFallback(sign, RelicItemIds.RelicSign, "Items/items_sign", "water_sign", 2, 2);
            sign.SetShape(new GridShapeBuilder(2, 2).SetDataFill(2, 2, 1));
            sign.shortDescription = LocUtil.Get($"item_{RelicItemIds.RelicSign}_desc");
            sign.unitValue = SignPrice;
            sign.EnableTag("IMPORTANT_TAG");
            ShowcaseHelper.InitShowcaseSpecialItem(sign, RelicItemIds.TypeRelic);
            return sign;
        }

        public static GameItem CreateBuySign()
        {
            GameItem sign = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.RelicBuySign}_name"));
            ModContext.ApplySpriteWithFallback(sign, RelicItemIds.RelicBuySign, "Items/items_sign", "material_sign", 2, 2);
            sign.SetShape(new GridShapeBuilder(2, 2).SetDataFill(2, 2, 1));
            sign.shortDescription = LocUtil.Get($"item_{RelicItemIds.RelicBuySign}_desc");
            sign.unitValue = BuySignPrice;
            sign.EnableTag("IMPORTANT_TAG");
            ShowcaseHelper.InitShowcaseSpecialItem(sign, RelicItemIds.TypeRelic);
            return sign;
        }
    }
}
