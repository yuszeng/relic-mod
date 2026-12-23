using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Items;
using RelicArchive.Supply;
using RelicArchive.Trade;

namespace RelicArchive.Showcase
{
    /// <summary>
    /// 阶段 7：扩展原版橱窗统计与灯牌吸引逻辑：
    /// 1. GetTypeCount / GetTypeTotalValue 展开 relic_showcase 内部 5×5 容器中的遗物；
    /// 2. GetDisplayCasePrediction 在存在 relic_sign 时显示遗物买家吸引预测。
    /// </summary>
    internal static class RelicShowcasePatches
    {
        public static void InstallPatches(Harmony harmony)
        {
            if (harmony == null)
            {
                return;
            }

            try
            {
                var countMethod = AccessTools.Method(typeof(ShowcaseHelper), nameof(ShowcaseHelper.GetTypeCount), new[] { typeof(string) });
                if (countMethod != null)
                {
                    harmony.Patch(countMethod, postfix: new HarmonyMethod(typeof(RelicShowcasePatches), nameof(GetTypeCountPostfix)));
                }

                var valueMethod = AccessTools.Method(typeof(ShowcaseHelper), nameof(ShowcaseHelper.GetTypeTotalValue), new[] { typeof(string) });
                if (valueMethod != null)
                {
                    harmony.Patch(valueMethod, postfix: new HarmonyMethod(typeof(RelicShowcasePatches), nameof(GetTypeTotalValuePostfix)));
                }

                var predMethod = AccessTools.Method(typeof(ShowcaseHelper), nameof(ShowcaseHelper.GetDisplayCasePrediction));
                if (predMethod != null)
                {
                    harmony.Patch(predMethod, postfix: new HarmonyMethod(typeof(RelicShowcasePatches), nameof(GetDisplayCasePredictionPostfix)));
                }

                var displayTypeMethod = AccessTools.Method(typeof(ShowcaseHelper), nameof(ShowcaseHelper.GetDisplayCaseType));
                if (displayTypeMethod != null)
                {
                    harmony.Patch(displayTypeMethod, postfix: new HarmonyMethod(typeof(RelicShowcasePatches), nameof(GetDisplayCaseTypePostfix)));
                }

                var createByTypeMethod = AccessTools.Method(typeof(ShowcaseHelper), nameof(ShowcaseHelper.CreateClientByStockType), new[] { typeof(string) });
                if (createByTypeMethod != null)
                {
                    harmony.Patch(createByTypeMethod, prefix: new HarmonyMethod(typeof(RelicShowcasePatches), nameof(CreateClientByStockTypePrefix)));
                }

                var typeDisplayMethod = AccessTools.Method(typeof(TypeHelper), nameof(TypeHelper.GetTypeDisplayName), new[] { typeof(string) });
                if (typeDisplayMethod != null)
                {
                    harmony.Patch(typeDisplayMethod, prefix: new HarmonyMethod(typeof(RelicShowcasePatches), nameof(GetTypeDisplayNamePrefix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicShowcasePatches InstallPatches failed: " + ex);
            }
        }

        private static void GetTypeCountPostfix(string type, ref int __result)
        {
            if (string.IsNullOrEmpty(type) || EmporiumEntry.Instance?.showcaseElement?.childItems == null)
            {
                return;
            }

            foreach (GameItem showcase in EmporiumEntry.Instance.showcaseElement.childItems)
            {
                GameGridInventory inner = RelicShowcaseItem.GetInnerGrid(showcase);
                if (inner?.childItems == null)
                {
                    continue;
                }

                foreach (GameItem child in inner.childItems)
                {
                    if (child != null && child.GetGameItemType().Contains(type))
                    {
                        __result++;
                    }
                }
            }
        }

        private static void GetTypeTotalValuePostfix(string type, ref int __result)
        {
            if (string.IsNullOrEmpty(type) || EmporiumEntry.Instance?.showcaseElement?.childItems == null)
            {
                return;
            }

            foreach (GameItem showcase in EmporiumEntry.Instance.showcaseElement.childItems)
            {
                GameGridInventory inner = RelicShowcaseItem.GetInnerGrid(showcase);
                if (inner?.childItems == null)
                {
                    continue;
                }

                foreach (GameItem child in inner.childItems)
                {
                    if (child != null && child.GetGameItemType().Contains(type))
                    {
                        __result += (int)child.GetCurrentValue(
                            useRetailMarkup: false,
                            withChild: true,
                            includeEvents: true,
                            forceMarkup: false,
                            0L);
                    }
                }
            }
        }

        private static void GetDisplayCasePredictionPostfix(ref List<(string, int, string)> __result)
        {
            if (__result == null)
            {
                return;
            }

            bool hasSign = ShowcaseHelper.IsShowcaseContainItemById(RelicItemIds.RelicSign);
            if (hasSign)
            {
                __result.Add((RelicExcavatorNpc.ClientId, 75, RelicItemIds.RelicSign));
            }
        }

        private static void GetDisplayCaseTypePostfix(ref List<string> __result)
        {
            if (__result == null)
            {
                return;
            }

            if (ShowcaseHelper.GetTypeCount(RelicItemIds.TypeRelic) > 0 && !__result.Contains(RelicItemIds.TypeRelic))
            {
                __result.Add(RelicItemIds.TypeRelic);
            }
        }

        private static bool CreateClientByStockTypePrefix(string type, ref string __result)
        {
            if (type != RelicItemIds.TypeRelic)
            {
                return true;
            }

            __result = UnityEngine.Random.Range(0, 100) < 65
                ? RelicBuyerFactory.UpperBuyerId
                : RelicBuyerFactory.NormalBuyerId;
            return false;
        }

        private static bool GetTypeDisplayNamePrefix(string typeConst, ref string __result)
        {
            if (typeConst != RelicItemIds.TypeRelic)
            {
                return true;
            }

            __result = LocUtil.Get("type_relic_display", "旧时代遗物");
            return false;
        }
    }
}
