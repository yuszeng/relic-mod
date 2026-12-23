using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RelicArchive.Core;

namespace RelicArchive.Trade
{
    /// <summary>
    /// NPC 鉴定机属性与仿制品防伪判定（Phase 6）：
    /// 沿用原版 ItemFeature / StoreClient.CanClientExposeThisFeature 链路，
    /// 仅当 NPC 携带鉴定机时才识破仿制遗物，不携带则按原版水交易逻辑处理。
    /// </summary>
    internal static class RelicAppraisalService
    {
        public const string RelicAuthenticityCategory = "CATEGORY_RELIC_AUTHENTICITY";

        private sealed class AppraisalFlag
        {
            public bool HasDevice;
        }

        private static readonly ConditionalWeakTable<StoreClient, AppraisalFlag> ClientFlags =
            new ConditionalWeakTable<StoreClient, AppraisalFlag>();

        public static void SetAppraiserDevice(StoreClient client, bool hasDevice)
        {
            if (client == null)
            {
                return;
            }
            AppraisalFlag flag = ClientFlags.GetOrCreateValue(client);
            flag.HasDevice = hasDevice;
        }

        public static bool HasAppraiserDevice(StoreClient client)
        {
            if (client == null)
            {
                return false;
            }
            if (ClientFlags.TryGetValue(client, out AppraisalFlag flag))
            {
                return flag.HasDevice;
            }
            return false;
        }

        public static void InstallPatches(Harmony harmony)
        {
            if (harmony == null)
            {
                return;
            }

            try
            {
                var method = AccessTools.Method(
                    typeof(StoreClient),
                    nameof(StoreClient.CanClientExposeThisFeature),
                    new[] { typeof(ItemFeature) });
                if (method != null)
                {
                    harmony.Patch(method, postfix: new HarmonyMethod(typeof(RelicAppraisalService), nameof(CanExposePostfix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicAppraisalService InstallPatches failed: " + ex);
            }
        }

        private static void CanExposePostfix(StoreClient __instance, ItemFeature itemFeature, ref bool __result)
        {
            if (__instance == null || itemFeature == null)
            {
                return;
            }

            bool isRelicFeature =
                string.Equals(itemFeature.category, RelicAuthenticityCategory, StringComparison.Ordinal) ||
                string.Equals(itemFeature.category, RelicArchive.Domain.RelicStateHelper.QualityFeatureCategory, StringComparison.Ordinal);
            if (!isRelicFeature)
            {
                return;
            }

            if (itemFeature.isDisabled || itemFeature.IsExposed() || itemFeature.IsFeatureMatch())
            {
                __result = false;
                return;
            }

            __result = HasAppraiserDevice(__instance);
        }
    }
}
