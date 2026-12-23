using System;
using HarmonyLib;
using RelicArchive.Core;

namespace RelicArchive.Story
{
    /// <summary>
    /// 阶段 8 研究家最终技术奖励：集水器限制解除技术。
    /// 当研究家第 3 阶段解锁后，移除多台集水器运行时的共享空气输出衰减。
    /// </summary>
    internal static class MoistureLimitPatch
    {
        public static void InstallPatches(Harmony harmony)
        {
            if (harmony == null)
            {
                return;
            }

            try
            {
                var percentMethod = AccessTools.Method(typeof(MachineMoistureFarm), nameof(MachineMoistureFarm.GetSharedAirPercent), new[] { typeof(int) });
                if (percentMethod != null)
                {
                    harmony.Patch(percentMethod, postfix: new HarmonyMethod(typeof(MoistureLimitPatch), nameof(GetSharedAirPercentPostfix)));
                }

                var applyMethod = AccessTools.Method(typeof(MachineMoistureFarm), nameof(MachineMoistureFarm.ApplySharedAir), new[] { typeof(int), typeof(int) });
                if (applyMethod != null)
                {
                    harmony.Patch(applyMethod, postfix: new HarmonyMethod(typeof(MoistureLimitPatch), nameof(ApplySharedAirPostfix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("MoistureLimitPatch InstallPatches failed: " + ex);
            }
        }

        private static void GetSharedAirPercentPostfix(ref int __result)
        {
            if (RelicQuestState.IsMoistureLimitUnlocked())
            {
                __result = 100;
            }
        }

        private static void ApplySharedAirPostfix(int volume, ref int __result)
        {
            if (RelicQuestState.IsMoistureLimitUnlocked())
            {
                __result = volume;
            }
        }
    }
}
