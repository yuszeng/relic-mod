using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using UnityEngine;

namespace RelicArchive.Items
{
    /// <summary>
    /// 古代电子组件整理盒 & 古代精密金属零件压块：
    /// - 对接原版压缩工具（parts_organizer / scrap_compactor），仅允许压入真品（禁止仿制品）；
    /// - 支持直接拖拽真品单件追加（上限 20），以及同类压缩包互相合并；
    /// - 累加真实品质折算价值到 unitValue，激活（点击）可按均价对应品质拆出单件（防洗白）；
    /// - 支持直接拖至修复目标或切开机（每次消耗 1 单位，按比例扣减 unitValue）。
    /// </summary>
    internal static class RelicCompactorHelper
    {
        public const int MaxPackCount = 20;

        public static void InstallPatches(Harmony harmony)
        {
            if (harmony == null)
            {
                return;
            }

            try
            {
                var mayMethod = AccessTools.Method(typeof(GameItem), nameof(GameItem.MayTarget), new[] { typeof(GameItem) });
                var canMethod = AccessTools.Method(typeof(GameItem), nameof(GameItem.CanTarget), new[] { typeof(GameItem) });
                var targetMethod = AccessTools.Method(typeof(GameItem), nameof(GameItem.Target), new[] { typeof(GameItem) });
                var storedMethod = AccessTools.Method(typeof(MaterialCompactorHelper), "IsStoredByTool", new[] { typeof(string), typeof(string) });
                var createToolMethod = AccessTools.Method(typeof(MaterialCompactorHelper), nameof(MaterialCompactorHelper.CreateTool), new[] { typeof(string) });

                if (mayMethod != null)
                {
                    harmony.Patch(mayMethod, postfix: new HarmonyMethod(typeof(RelicCompactorHelper), nameof(MayTargetPostfix)));
                }
                if (canMethod != null)
                {
                    harmony.Patch(canMethod, postfix: new HarmonyMethod(typeof(RelicCompactorHelper), nameof(CanTargetPostfix)));
                }
                if (targetMethod != null)
                {
                    harmony.Patch(targetMethod, prefix: new HarmonyMethod(typeof(RelicCompactorHelper), nameof(OnTargetPrefix)));
                }
                if (storedMethod != null)
                {
                    harmony.Patch(storedMethod, postfix: new HarmonyMethod(typeof(RelicCompactorHelper), nameof(IsStoredByToolPostfix)));
                }
                if (createToolMethod != null)
                {
                    harmony.Patch(createToolMethod, postfix: new HarmonyMethod(typeof(RelicCompactorHelper), nameof(CreateToolPostfix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicCompactorHelper InstallPatches failed: " + ex);
            }
        }

        public static GameItem CreateCompactedElecComp()
        {
            return CreateCompactedPack(
                RelicItemIds.CompactedElecComp,
                RelicItemIds.IceElecComp,
                "common_electronic_tray",
                "古代电子组件整理盒",
                "经零件整理盒归类的真品古代电子组件（上限 20 件）。可直接拖入损坏的古代能源电池、古代全能模组或切开机消耗 1 件，激活可取出 1 件，也可整盒出售。");
        }

        public static GameItem CreateCompactedMetalPart()
        {
            return CreateCompactedPack(
                RelicItemIds.CompactedMetalPart,
                RelicItemIds.IceMetalPart,
                "compacted_scrap_metal",
                "古代精密金属零件压块",
                "经废金属压块机压紧的真品古代精密金属零件（上限 20 件）。可直接拖入损坏的古代能源电池或古代全能模组消耗 1 件，激活可取出 1 件，也可整块出售。");
        }

        private static GameItem CreateCompactedPack(
            string packId,
            string targetRelicId,
            string fallbackSprite,
            string defaultName,
            string defaultDesc)
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{packId}_name", defaultName));

            ModContext.ApplySpriteWithFallback(item, packId, "Items/items_broken_machine", fallbackSprite, 3, 3);
            item.SetShape(new GridShapeBuilder(3, 3).SetDataFill(3, 3, 1));
            item.shortDescription = LocUtil.Get($"item_{packId}_desc", defaultDesc);
            item.flavorText = LocUtil.Get($"item_{packId}_flavor", "整齐封存的真品旧时代工业耗材。");
            item.SetGameItemType(RelicItemIds.TypeRelic);
            item.EnableTag(RelicItemIds.TagCompactedRelicPack);
            item.ModifyTag(RelicItemIds.TagCompactedRelicTargetId, t =>
            {
                t.Enable();
                t.valueString = targetRelicId;
            }, skipValidate: true);
            item.ModifyTag(RelicItemIds.TagCompactedRelicCount, t => t.Enable().SetInt(1), skipValidate: true);
            item.unitValue = RelicCatalog.TryGetRelic(targetRelicId, out RelicDefinition def) ? def.BaseValue : 50L;

            item.mayActivateSlotItemFunc = (self, _, __) => GeneralHelper.IsItemOwned(self);
            item.canActivateSlotItemFunc = (self, _, __) => GeneralHelper.IsItemOwned(self);
            item.onActivateSlotItemFunc = (self, _, __) => TakeOneOut(self);

            if (packId == RelicItemIds.CompactedMetalPart)
            {
                AudioHelper.InitScrapMetal(item);
            }
            else
            {
                AudioHelper.InitSmallModule(item);
            }

            item.SyncModifiedState();
            return item;
        }

        public static bool IsCompactedPack(GameItem item)
        {
            return item != null
                && (item.identifier == RelicItemIds.CompactedElecComp || item.identifier == RelicItemIds.CompactedMetalPart);
        }

        public static void NormalizeSavedPack(GameItem item)
        {
            if (!IsCompactedPack(item))
            {
                return;
            }
            bool changed = false;
            if (item.IsGameItemType("MATERIAL"))
            {
                item.RemoveGameItemType("MATERIAL");
                changed = true;
            }
            if (!item.IsGameItemType(RelicItemIds.TypeRelic))
            {
                item.SetGameItemType(RelicItemIds.TypeRelic);
                changed = true;
            }
            if (changed)
            {
                item.SyncModifiedState();
            }
        }

        public static string GetExpectedToolId(string packOrRelicId)
        {
            if (packOrRelicId == RelicItemIds.IceElecComp || packOrRelicId == RelicItemIds.CompactedElecComp)
            {
                return "parts_organizer";
            }
            if (packOrRelicId == RelicItemIds.IceMetalPart || packOrRelicId == RelicItemIds.CompactedMetalPart)
            {
                return "scrap_compactor";
            }
            return null;
        }

        public static string GetPackIdForRelic(string relicId)
        {
            if (relicId == RelicItemIds.IceElecComp) return RelicItemIds.CompactedElecComp;
            if (relicId == RelicItemIds.IceMetalPart) return RelicItemIds.CompactedMetalPart;
            return null;
        }

        public static string GetRelicIdForPack(string packId)
        {
            if (packId == RelicItemIds.CompactedElecComp) return RelicItemIds.IceElecComp;
            if (packId == RelicItemIds.CompactedMetalPart) return RelicItemIds.IceMetalPart;
            return null;
        }

        public static int GetCount(GameItem pack)
        {
            if (!IsCompactedPack(pack))
            {
                return 0;
            }
            return Mathf.Clamp(pack.ReadTagInt(RelicItemIds.TagCompactedRelicCount), 1, MaxPackCount);
        }

        private static void SetCount(GameItem pack, int count)
        {
            pack.ModifyTag(RelicItemIds.TagCompactedRelicCount, t => t.Enable().SetInt(Mathf.Clamp(count, 1, MaxPackCount)), skipValidate: true);
            pack.SyncModifiedState();
        }

        public static long GetTrueUnitValue(GameItem relic)
        {
            if (relic == null || !RelicCatalog.TryGetRelic(relic.identifier, out RelicDefinition def))
            {
                return relic != null ? Math.Max(1L, relic.unitValue) : 1L;
            }
            RelicQuality q = RelicStateHelper.GetQuality(relic);
            int multPct = RelicBalance.GetQualityMultiplierPercent(q);
            long baseVal = (long)Math.Round(def.BaseValue * (multPct / 100.0), MidpointRounding.AwayFromZero);
            long aging = (long)RelicStateHelper.GetAgingNights(relic) * RelicStateHelper.GetAgingValuePerNight(def);
            return Math.Max(1L, baseVal + aging);
        }

        public static bool ConsumeOneUnit(GameItem pack)
        {
            if (!IsCompactedPack(pack))
            {
                return false;
            }
            int count = GetCount(pack);
            if (count <= 0)
            {
                return false;
            }
            if (count <= 1)
            {
                pack.parentInventory?.Expel(pack);
                pack.Destroy();
                return true;
            }

            long perUnit = Math.Max(1L, (long)Math.Round((double)pack.unitValue / count, MidpointRounding.AwayFromZero));
            pack.unitValue = Math.Max(1L, pack.unitValue - perUnit);
            SetCount(pack, count - 1);
            return true;
        }

        public static void TakeOneOut(GameItem pack)
        {
            if (!IsCompactedPack(pack) || !GeneralHelper.IsItemOwned(pack))
            {
                return;
            }

            int count = GetCount(pack);
            if (count <= 0)
            {
                return;
            }

            string relicId = GetRelicIdForPack(pack.identifier);
            if (string.IsNullOrEmpty(relicId) || !RelicCatalog.TryGetRelic(relicId, out RelicDefinition def))
            {
                return;
            }

            long perUnit = Math.Max(1L, (long)Math.Round((double)pack.unitValue / count, MidpointRounding.AwayFromZero));
            RelicQuality unpackedQuality;
            if (perUnit >= (long)Math.Round(def.BaseValue * 1.35, MidpointRounding.AwayFromZero))
            {
                unpackedQuality = RelicQuality.Perfect;
            }
            else if (perUnit >= (long)Math.Round(def.BaseValue * 0.90, MidpointRounding.AwayFromZero))
            {
                unpackedQuality = RelicQuality.Normal;
            }
            else
            {
                unpackedQuality = RelicQuality.Damaged;
            }

            GameItem unpacked = ItemSpawner.Spawn(relicId);
            if (unpacked == null)
            {
                return;
            }
            RelicStateHelper.ApplyState(unpacked, def, unpackedQuality, 0);

            GameItem parentTool = GraphUtils.FindParentType<GameItem>(pack);
            bool inTool = parentTool != null && parentTool.IsTag("MATERIAL_COMPACTOR_TOOL_TAG") && parentTool.parentInventory != null;
            if (inTool && pack.parentInventory != null)
            {
                GraphUtils.TryAcceptAll(pack.parentInventory, unpacked);
            }
            if (unpacked.parentInventory == null)
            {
                GraphUtils.EmporiumTryAdd(inTool ? parentTool.parentInventory : pack.parentInventory, unpacked);
            }
            if (unpacked.parentInventory == null)
            {
                unpacked.Destroy();
                return;
            }

            if (count <= 1)
            {
                pack.parentInventory?.Expel(pack);
                pack.Destroy();
            }
            else
            {
                long deduct = GetTrueUnitValue(unpacked);
                pack.unitValue = Math.Max(1L, pack.unitValue - deduct);
                SetCount(pack, count - 1);
            }
            AudioManager.Instance?.Play3("module_insert");
        }

        private static bool IsAuthenticPackableRelicForTool(GameItem tool, GameItem target)
        {
            if (tool == null || target == null)
            {
                return false;
            }
            string expectedTool = GetExpectedToolId(target.identifier);
            return expectedTool == tool.identifier
                && (target.identifier == RelicItemIds.IceElecComp || target.identifier == RelicItemIds.IceMetalPart)
                && RelicStateHelper.IsAuthentic(target)
                && GeneralHelper.IsItemOwned(tool)
                && GeneralHelper.IsItemOwned(target)
                && !GeneralHelper.IsItemLocked(target);
        }

        private static bool IsMatchingPackForTool(GameItem tool, GameItem pack)
        {
            if (tool == null || !IsCompactedPack(pack))
            {
                return false;
            }
            return GetExpectedToolId(pack.identifier) == tool.identifier
                && GeneralHelper.IsItemOwned(tool)
                && GeneralHelper.IsItemOwned(pack)
                && !GeneralHelper.IsItemLocked(pack);
        }

        private static bool CanManualAddRelicToPack(GameItem relic, GameItem pack)
        {
            if (relic == null || !IsCompactedPack(pack))
            {
                return false;
            }
            string expectedRelicId = GetRelicIdForPack(pack.identifier);
            return relic.identifier == expectedRelicId
                && RelicStateHelper.IsAuthentic(relic)
                && GeneralHelper.IsItemOwned(relic)
                && GeneralHelper.IsItemOwned(pack)
                && !GeneralHelper.IsItemLocked(relic)
                && GetCount(pack) < MaxPackCount;
        }

        private static bool CanMergePacks(GameItem sourcePack, GameItem targetPack)
        {
            if (sourcePack == null || targetPack == null || sourcePack == targetPack)
            {
                return false;
            }
            return IsCompactedPack(sourcePack)
                && sourcePack.identifier == targetPack.identifier
                && GeneralHelper.IsItemOwned(sourcePack)
                && GeneralHelper.IsItemOwned(targetPack)
                && !GeneralHelper.IsItemLocked(sourcePack)
                && GetCount(targetPack) < MaxPackCount;
        }

        private static void CreateToolPostfix(string toolId, GameItem __result)
        {
            if (__result == null)
            {
                return;
            }
            GameGridInventory grid = MaterialCompactorHelper.GetGrid(__result);
            if (grid == null)
            {
                return;
            }
            Func<GameItem, GameInventory, bool> prev = grid.mayInventoryAddItemFunc;
            grid.mayInventoryAddItemFunc = (item, _) =>
                (prev != null && prev(item, _))
                || (item != null
                    && GeneralHelper.IsItemOwned(item)
                    && IsCompactedPack(item)
                    && GetExpectedToolId(item.identifier) == toolId);
        }

        private static void IsStoredByToolPostfix(string toolId, string itemId, ref bool __result)
        {
            if (!__result && !string.IsNullOrEmpty(toolId) && !string.IsNullOrEmpty(itemId))
            {
                if (GetExpectedToolId(itemId) == toolId && (itemId == RelicItemIds.CompactedElecComp || itemId == RelicItemIds.CompactedMetalPart))
                {
                    __result = true;
                }
            }
        }

        private static void MayTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (__result || __instance == null || targetItem == null)
            {
                return;
            }

            if (IsAuthenticPackableRelicForTool(__instance, targetItem)
                || IsMatchingPackForTool(__instance, targetItem)
                || IsMatchingPackForTool(targetItem, __instance)
                || CanManualAddRelicToPack(__instance, targetItem)
                || CanMergePacks(__instance, targetItem))
            {
                __result = true;
            }
        }

        private static void CanTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (__instance == null || targetItem == null)
            {
                return;
            }

            if (IsAuthenticPackableRelicForTool(__instance, targetItem))
            {
                string packId = GetPackIdForRelic(targetItem.identifier);
                __result = HasToolRoomForPack(__instance, packId, targetItem);
                return;
            }

            if (IsMatchingPackForTool(__instance, targetItem))
            {
                __result = CanToolTakeInPack(__instance, targetItem);
                return;
            }

            if (IsMatchingPackForTool(targetItem, __instance))
            {
                __result = CanToolTakeInPack(targetItem, __instance);
                return;
            }

            if (CanManualAddRelicToPack(__instance, targetItem) || CanMergePacks(__instance, targetItem))
            {
                __result = true;
            }
        }

        private static bool OnTargetPrefix(GameItem __instance, GameItem targetItem)
        {
            if (__instance == null || targetItem == null)
            {
                return true;
            }

            if (IsAuthenticPackableRelicForTool(__instance, targetItem))
            {
                string packId = GetPackIdForRelic(targetItem.identifier);
                if (!HasToolRoomForPack(__instance, packId, targetItem))
                {
                    return false;
                }

                long trueVal = GetTrueUnitValue(targetItem);
                targetItem.Destroy();
                if (!TryPackUnitIntoTool(__instance, packId, trueVal))
                {
                    GameItem fallback = DirectoryMaster.Item(GetRelicIdForPack(packId));
                    if (fallback != null)
                    {
                        fallback.unitValue = trueVal;
                        GraphUtils.EmporiumTryAdd(__instance.parentInventory, fallback);
                    }
                }
                else
                {
                    AudioManager.Instance?.Play3("module_insert");
                }
                return false;
            }

            if (IsMatchingPackForTool(__instance, targetItem))
            {
                if (CanToolTakeInPack(__instance, targetItem))
                {
                    ToolTakeInPack(__instance, targetItem);
                }
                return false;
            }

            if (IsMatchingPackForTool(targetItem, __instance))
            {
                if (CanToolTakeInPack(targetItem, __instance))
                {
                    ToolTakeInPack(targetItem, __instance);
                }
                return false;
            }

            if (CanManualAddRelicToPack(__instance, targetItem))
            {
                long trueVal = GetTrueUnitValue(targetItem);
                targetItem.unitValue += trueVal;
                SetCount(targetItem, GetCount(targetItem) + 1);
                __instance.parentInventory?.Expel(__instance);
                __instance.Destroy();
                AudioManager.Instance?.Play3("module_insert");
                return false;
            }

            if (CanMergePacks(__instance, targetItem))
            {
                MergePacks(__instance, targetItem);
                return false;
            }

            return true;
        }

        private static bool HasToolRoomForPack(GameItem tool, string packId, GameItem ignored = null)
        {
            GameGridInventory grid = MaterialCompactorHelper.GetGrid(tool);
            if (grid == null || string.IsNullOrEmpty(packId))
            {
                return false;
            }

            List<GameItem> existing = GraphUtils.FindChildrenType<GameItem>(grid, item => item != null && item.identifier == packId);
            foreach (GameItem pack in existing)
            {
                if (GetCount(pack) < MaxPackCount)
                {
                    return true;
                }
            }

            return HasFreeBlock3x3(grid, ignored);
        }

        private static bool HasFreeBlock3x3(GameGridInventory grid, GameItem ignored)
        {
            GridShape shape = grid.inventoryShape;
            if (shape == null)
            {
                return false;
            }
            List<GameItem> items = GraphUtils.FindChildrenType<GameItem>(grid, item => item != null && item != ignored);
            for (int y = 0; y + 3 <= shape.height; y++)
            {
                for (int x = 0; x + 3 <= shape.width; x++)
                {
                    bool free = true;
                    for (int dy = 0; dy < 3 && free; dy++)
                    {
                        for (int dx = 0; dx < 3 && free; dx++)
                        {
                            if (shape.Get(x + dx, y + dy) != 0)
                            {
                                free = false;
                                break;
                            }
                            foreach (GameItem item in items)
                            {
                                if (item.modifiedShape != null && item.modifiedShape.Intersects(x + dx, y + dy))
                                {
                                    free = false;
                                    break;
                                }
                            }
                        }
                    }
                    if (free)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool TryPackUnitIntoTool(GameItem tool, string packId, long trueValue)
        {
            GameGridInventory grid = MaterialCompactorHelper.GetGrid(tool);
            if (grid == null)
            {
                return false;
            }

            List<GameItem> existing = GraphUtils.FindChildrenType<GameItem>(grid, item => item != null && item.identifier == packId);
            foreach (GameItem pack in existing)
            {
                int count = GetCount(pack);
                if (count < MaxPackCount && GeneralHelper.IsItemOwned(pack))
                {
                    pack.unitValue += trueValue;
                    SetCount(pack, count + 1);
                    return true;
                }
            }

            if (!HasFreeBlock3x3(grid, null))
            {
                return false;
            }

            GameItem created = DirectoryMaster.Item(packId);
            if (created == null)
            {
                return false;
            }
            created.unitValue = trueValue;
            GraphUtils.TryAcceptAll(grid, created);
            if (!GraphUtils.DestroyIfUnplaced(created))
            {
                return false;
            }
            SetCount(created, 1);
            return true;
        }

        private static bool CanToolTakeInPack(GameItem tool, GameItem pack)
        {
            GameGridInventory grid = MaterialCompactorHelper.GetGrid(tool);
            if (grid == null || pack == null || pack.parentInventory == grid)
            {
                return false;
            }

            List<GameItem> existing = GraphUtils.FindChildrenType<GameItem>(grid, item => item != null && item.identifier == pack.identifier);
            foreach (GameItem candidate in existing)
            {
                if (GetCount(candidate) < MaxPackCount)
                {
                    return true;
                }
            }

            return HasFreeBlock3x3(grid, pack);
        }

        private static void ToolTakeInPack(GameItem tool, GameItem pack)
        {
            GameGridInventory grid = MaterialCompactorHelper.GetGrid(tool);
            if (grid == null)
            {
                return;
            }

            List<GameItem> existing = GraphUtils.FindChildrenType<GameItem>(grid, item => item != null && item.identifier == pack.identifier);
            foreach (GameItem candidate in existing)
            {
                if (GetCount(candidate) < MaxPackCount)
                {
                    if (MergePacks(pack, candidate))
                    {
                        return;
                    }
                }
            }

            if (HasFreeBlock3x3(grid, pack))
            {
                pack.parentInventory?.Expel(pack);
                if (GraphUtils.TryAcceptAll(grid, pack) == 0)
                {
                    AudioManager.Instance?.Play3("module_insert");
                }
            }
        }

        private static bool MergePacks(GameItem sourcePack, GameItem targetPack)
        {
            int srcCount = GetCount(sourcePack);
            int dstCount = GetCount(targetPack);
            int room = MaxPackCount - dstCount;
            if (room <= 0 || srcCount <= 0)
            {
                return false;
            }

            bool fullyConsumed = srcCount <= room;
            if (fullyConsumed)
            {
                targetPack.unitValue += sourcePack.unitValue;
                SetCount(targetPack, dstCount + srcCount);
                sourcePack.parentInventory?.Expel(sourcePack);
                sourcePack.Destroy();
            }
            else
            {
                long perUnit = Math.Max(1L, (long)Math.Round((double)sourcePack.unitValue / srcCount, MidpointRounding.AwayFromZero));
                long transferVal = Math.Min(sourcePack.unitValue, perUnit * room);
                targetPack.unitValue += transferVal;
                sourcePack.unitValue = Math.Max(1L, sourcePack.unitValue - transferVal);
                SetCount(targetPack, MaxPackCount);
                SetCount(sourcePack, srcCount - room);
            }
            AudioManager.Instance?.Play3("module_insert");
            return fullyConsumed;
        }
    }
}
