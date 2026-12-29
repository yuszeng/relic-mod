using System;
using HarmonyLib;
using RelicArchive.Core;
using UnityEngine;

namespace RelicArchive.Items
{
    /// <summary>
    /// 古代空间折叠匣（锁定原件）与简易空间折叠匣（好结局奖励，小占格 + 保鲜 + 躲避警官盘查）。
    /// </summary>
    internal static class FoldingBoxItem
    {
        public const int AncientBasePrice = 1100;
        public const int SimpleBasePrice = 750;
        private const int SimpleInnerW = 6;
        private const int SimpleInnerH = 6;

        public static void InstallPatches(Harmony harmony)
        {
            if (harmony == null)
            {
                return;
            }
            try
            {
                var method = AccessTools.Method(typeof(ContrabandHelper), nameof(ContrabandHelper.IsBlockSearchContainer), new[] { typeof(GameItem) });
                if (method != null)
                {
                    harmony.Patch(method, postfix: new HarmonyMethod(typeof(FoldingBoxItem), nameof(IsBlockSearchContainerPostfix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("FoldingBoxItem InstallPatches failed: " + ex);
            }
        }

        private static void IsBlockSearchContainerPostfix(GameItem gameItem, ref bool __result)
        {
            if (!__result && gameItem != null && gameItem.identifier == RelicItemIds.SimpleFoldingBox)
            {
                __result = true;
            }
        }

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
                MachineHelper.Panel(LocUtil.Get("simple_folding_box_panel", "折叠隐蔽空间 (6×6)"), innerGrid, "folding_box"));

            GameItem box = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.SimpleFoldingBox}_name", "简易空间折叠匣"));

            ModContext.ApplySpriteWithFallback(box, RelicItemIds.SimpleFoldingBox, "Items/items_tool", "battery", 3, 2);
            box.SetShape(new GridShapeBuilder(3, 2).SetDataFill(3, 2, 1));
            box.shortDescription = LocUtil.Get(
                $"item_{RelicItemIds.SimpleFoldingBox}_desc",
                "艾琳娜根据古代空间折叠匣逆向研制的低配版民用复制品：仅占 3×2 格，却拥有 6×6 内部折叠储物空间，且放入其中的物品可躲避警官盘查。");
            box.flavorText = LocUtil.Get(
                $"item_{RelicItemIds.SimpleFoldingBox}_flavor",
                "无需密码与声纹即可直接开启，哪怕是违禁品也能藏得严严实实。");
            box.unitValue = SimpleBasePrice;
            box.SetGameItemType("MACHINE");
            box.SetContentWindow(window);
            box.EnableTag("IMPORTANT_TAG");
            ContainerHelper.InitContainerItem(innerGrid, box);
            box.DisableTag("CONTAINER_TAG");

            box.SyncModifiedState();
            return box;
        }

        public static bool IsLocked(GameItem item)
        {
            return item != null
                && item.identifier == RelicItemIds.AncientFoldingBox
                && item.IsTag(RelicItemIds.TagFoldingBoxLocked);
        }
    }
}
