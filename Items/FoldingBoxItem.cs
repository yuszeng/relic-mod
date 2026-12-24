using System;
using RelicArchive.Core;
using UnityEngine;

namespace RelicArchive.Items
{
    /// <summary>
    /// 古代空间折叠匣（锁定原件）与简易空间折叠匣（好结局奖励，小占格 + 4×4 容量 + 内部保鲜）。
    /// </summary>
    internal static class FoldingBoxItem
    {
        public const int AncientBasePrice = 1100;
        public const int SimpleBasePrice = 750;
        private const int SimpleInnerW = 10;
        private const int SimpleInnerH = 10;

        public static GameItem CreateAncientFoldingBox()
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.AncientFoldingBox}_name", "古代空间折叠匣"));

            ModContext.ApplySpriteWithFallback(item, RelicItemIds.AncientFoldingBox, "Items/items_tool", "battery", 3, 2);
            item.SetShape(new GridShapeBuilder(3, 2).SetDataFill(3, 2, 1));
            item.shortDescription = LocUtil.Get(
                $"item_{RelicItemIds.AncientFoldingBox}_desc",
                "通体由银灰折叠合金铸成的旧时代高维储物匣，表面铭刻着上层区某古老家族的族徽。当前处于声纹与密码双重锁定状态，无法开启。");
            item.flavorText = LocUtil.Get(
                $"item_{RelicItemIds.AncientFoldingBox}_flavor",
                "匣盖缝隙间隐约透出冷冽的微光，似乎只有真正的失主才能念出开启密语。");
            item.unitValue = AncientBasePrice;
            item.SetGameItemType(RelicItemIds.TypeRelic);
            item.EnableTag(RelicItemIds.TagRelic);
            item.EnableTag("IMPORTANT_TAG");
            item.EnableTag(RelicItemIds.TagFoldingBoxLocked);

            item.mayActivateSlotItemFunc = (curItem, _, __) => GeneralHelper.IsItemOwned(curItem);
            item.canActivateSlotItemFunc = (curItem, _, __) => GeneralHelper.IsItemOwned(curItem);
            item.onActivateSlotItemFunc = (curItem, _, __) =>
            {
                StoreUIManager.Instance?.Notify(LocUtil.Get(
                    "msg_folding_box_locked",
                    "古代空间折叠匣处于加密锁定状态，需要原主人的密码或声纹才能打开。"));
            };

            item.SyncModifiedState();
            return item;
        }

        public static GameItem CreateSimpleFoldingBox()
        {
            GameGridInventory innerGrid = new GameGridInventory(SimpleInnerW, SimpleInnerH);
            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.Panel(LocUtil.Get("simple_folding_box_panel", "折叠保鲜空间 (10×10)"), innerGrid, "folding_box"));

            GameItem box = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.SimpleFoldingBox}_name", "简易空间折叠匣"));

            ModContext.ApplySpriteWithFallback(box, RelicItemIds.SimpleFoldingBox, "Items/items_tool", "battery", 3, 2);
            box.SetShape(new GridShapeBuilder(3, 2).SetDataFill(3, 2, 1));
            box.shortDescription = LocUtil.Get(
                $"item_{RelicItemIds.SimpleFoldingBox}_desc",
                "艾琳娜根据古代空间折叠匣逆向研制的低配版民用复制品：仅占 3×2 格，却拥有 10×10 内部储物空间，且自带低温保鲜力场。");
            box.flavorText = LocUtil.Get(
                $"item_{RelicItemIds.SimpleFoldingBox}_flavor",
                "无需密码与声纹即可直接开启，食物放进去再久也不会变质。");
            box.unitValue = SimpleBasePrice;
            box.SetGameItemType("MACHINE");
            box.SetContentWindow(window);
            box.EnableTag("IMPORTANT_TAG");
            ContainerHelper.InitContainerItem(innerGrid, box);
            box.DisableTag("CONTAINER_TAG");

            box.onCycleEndSlotItemFunc = (curItem, _, __) => PreserveContents(innerGrid, curItem);
            box.SyncModifiedState();
            return box;
        }

        private static void PreserveContents(GameGridInventory innerGrid, GameItem box)
        {
            if (innerGrid?.childItems == null)
            {
                return;
            }

            foreach (GameItem child in innerGrid.childItems)
            {
                if (child == null)
                {
                    continue;
                }

                if (MachineFridge.IsChillable(child) || child.IsGameItemType("FOOD"))
                {
                    MachineFridge.ChillItem(child);
                }
                if (MachineFridge.IsFreezable(child))
                {
                    MachineFridge.FreezeItem(child);
                }
                if (child.IsTag(FoodItemHelper.FRESHNESS_TAG))
                {
                    int cur = child.ReadTagInt(FoodItemHelper.FRESHNESS_TAG);
                    if (cur < 10)
                    {
                        child.ModifyTag(FoodItemHelper.FRESHNESS_TAG, t => t.Enable().SetInt(10), skipValidate: true);
                    }
                }
            }
        }

        public static bool IsLocked(GameItem item)
        {
            return item != null
                && item.identifier == RelicItemIds.AncientFoldingBox
                && item.IsTag(RelicItemIds.TagFoldingBoxLocked);
        }
    }
}
