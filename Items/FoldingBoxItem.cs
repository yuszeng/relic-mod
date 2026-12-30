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
                .SetName(LocUtil.Get($"item_{RelicItemIds.AncientFoldingBox}_name"));

            ModContext.ApplySpriteWithFallback(item, RelicItemIds.AncientFoldingBox, "Items/items_tool", "battery", 3, 2);
            item.SetShape(new GridShapeBuilder(3, 2).SetDataFill(3, 2, 1));
            item.shortDescription = LocUtil.Get($"item_{RelicItemIds.AncientFoldingBox}_desc");
            item.flavorText = LocUtil.Get($"item_{RelicItemIds.AncientFoldingBox}_flavor");
            item.unitValue = AncientBasePrice;
            item.SetGameItemType(RelicItemIds.TypeRelic);
            item.EnableTag(RelicItemIds.TagRelic);
            item.EnableTag("IMPORTANT_TAG");
            item.EnableTag(RelicItemIds.TagFoldingBoxLocked);

            item.mayActivateSlotItemFunc = (curItem, _, __) => GeneralHelper.IsItemOwned(curItem);
            item.canActivateSlotItemFunc = (curItem, _, __) => GeneralHelper.IsItemOwned(curItem);
            item.onActivateSlotItemFunc = (curItem, _, __) =>
            {
                StoreUIManager.Instance?.Notify(LocUtil.Get("msg_folding_box_locked"));
            };

            item.SyncModifiedState();
            return item;
        }

        public static GameItem CreateSimpleFoldingBox()
        {
            GameGridInventory innerGrid = new GameGridInventory(SimpleInnerW, SimpleInnerH);
            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.Panel(LocUtil.Get("simple_folding_box_panel"), innerGrid, "folding_box"));

            GameItem box = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.SimpleFoldingBox}_name"));

            ModContext.ApplySpriteWithFallback(box, RelicItemIds.SimpleFoldingBox, "Items/items_tool", "battery", 3, 2);
            box.SetShape(new GridShapeBuilder(3, 2).SetDataFill(3, 2, 1));
            box.shortDescription = LocUtil.Get($"item_{RelicItemIds.SimpleFoldingBox}_desc");
            box.flavorText = LocUtil.Get($"item_{RelicItemIds.SimpleFoldingBox}_flavor");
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
