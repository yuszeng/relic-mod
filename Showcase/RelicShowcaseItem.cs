using RelicArchive.Core;
using RelicArchive.Items;

namespace RelicArchive.Showcase
{
    /// <summary>
    /// 阶段 7：通用遗物灯牌。
    /// </summary>
    internal static class RelicShowcaseItem
    {
        public const int SignPrice = 150;

        public static GameItem CreateSign()
        {
            GameItem sign = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.RelicSign}_name", "遗物霓虹灯牌"));
            ModContext.ApplySpriteWithFallback(sign, RelicItemIds.RelicSign, "Items/items_sign", "water_sign", 2, 2);
            sign.SetShape(new GridShapeBuilder(2, 2).SetDataFill(2, 2, 1));
            sign.shortDescription = LocUtil.Get(
                $"item_{RelicItemIds.RelicSign}_desc",
                "将其放置在展示柜中，可吸引出售封存遗物的顾客");
            sign.unitValue = SignPrice;
            sign.EnableTag("IMPORTANT_TAG");
            ShowcaseHelper.InitShowcaseSpecialItem(sign, RelicItemIds.TypeRelic);
            return sign;
        }
    }
}
