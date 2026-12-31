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
    /// 阶段 7：扩展原版橱窗遗物类型与灯牌吸引逻辑：
    /// 1. GetDisplayCasePrediction 在存在 relic_sign 时显示遗物卖家吸引预测；
    /// 2. GetDisplayCaseType / CreateClientByStockType / GetTypeDisplayName 支持 RELIC 类型。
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

                var onRuinedRolledMethod = AccessTools.Method(typeof(ShowcaseHelper), nameof(ShowcaseHelper.OnRuinedMachineSignRolled));
                if (onRuinedRolledMethod != null)
                {
                    harmony.Patch(onRuinedRolledMethod, postfix: new HarmonyMethod(typeof(RelicShowcasePatches), nameof(OnRuinedMachineSignRolledPostfix)));
                }

                if (TypeHelper.MAJOR_TYPES_LIST != null && !TypeHelper.MAJOR_TYPES_LIST.Contains(RelicItemIds.TypeRelic))
                {
                    TypeHelper.MAJOR_TYPES_LIST.Add(RelicItemIds.TypeRelic);
                }

                if (TypeHelper.ALL_TYPES_LIST != null && !TypeHelper.ALL_TYPES_LIST.Contains(RelicItemIds.TypeRelic))
                {
                    TypeHelper.ALL_TYPES_LIST.Add(RelicItemIds.TypeRelic);
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicShowcasePatches InstallPatches failed: " + ex);
            }
        }

        private static void GetDisplayCasePredictionPostfix(ref List<(string, int, string)> __result)
        {
            if (__result == null)
            {
                return;
            }

            bool hasBuySign = ShowcaseHelper.IsShowcaseContainItemById(RelicItemIds.RelicBuySign);
            if (hasBuySign && RelicBalance.EnableNpcDealer)
            {
                __result.Insert(0, (RelicDealerNpc.PickDailyDealerId(), RelicDealerNpc.GetAttractionChance(), RelicItemIds.RelicBuySign));
            }

            bool hasSign = ShowcaseHelper.IsShowcaseContainItemById(RelicItemIds.RelicSign);
            if (hasSign && RelicBalance.EnableNpcExcavator)
            {
                __result.Insert(0, (RelicExcavatorNpc.ClientId, 60, RelicItemIds.RelicSign));
            }
        }

        private static void GetDisplayCaseTypePostfix(ref List<string> __result)
        {
            if (__result == null)
            {
                return;
            }

            int today = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            if (!RelicBalance.EnableNpcBuyers || RelicFraudPenaltyService.IsRelicBuyersBanned(today))
            {
                __result.Remove(RelicItemIds.TypeRelic);
            }
        }

        private static bool CreateClientByStockTypePrefix(string type, ref string __result)
        {
            if (type != RelicItemIds.TypeRelic)
            {
                return true;
            }

            int today = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            if (!RelicBalance.EnableNpcBuyers || RelicFraudPenaltyService.IsRelicBuyersBanned(today))
            {
                __result = null;
                return false;
            }

            if (RelicTradeModule.TryGetShowcaseRelicStats(out int relicCount, out int maxSingleValue, out long totalRelicValue, out _) &&
                relicCount > 0)
            {
                __result = RelicTradeModule.PickDynamicRelicBuyerId(maxSingleValue, totalRelicValue);
            }
            else
            {
                __result = RelicBuyerFactory.NormalBuyerId;
            }
            return false;
        }

        private static void OnRuinedMachineSignRolledPostfix(
            List<(string, int, string)> prediction,
            HashSet<string> spawnedIds)
        {
            bool hasBuySign = prediction != null && prediction.Exists(e => e.Item3 == RelicItemIds.RelicBuySign);
            bool spawnedDealer = spawnedIds != null && (spawnedIds.Contains(RelicDealerNpc.HonestDealerId) || spawnedIds.Contains(RelicDealerNpc.ShadyDealerId));
            RelicDealerNpc.OnRolled(hasBuySign, spawnedDealer);
        }

        private static bool GetTypeDisplayNamePrefix(string typeConst, ref string __result)
        {
            if (typeConst == RelicItemIds.TypeRelic || typeConst == RelicItemIds.TagRelic)
            {
                __result = LocUtil.Get("type_relic_display");
                return false;
            }
            if (typeConst == RelicItemIds.TagIceCategory)
            {
                __result = LocUtil.Get("type_relic_ice_display");
                return false;
            }
            if (typeConst == RelicItemIds.TagEarthCategory)
            {
                __result = LocUtil.Get("type_relic_earth_display");
                return false;
            }
            return true;
        }
    }
}
