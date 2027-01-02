using System;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 切开机电子元件拖拽升级：
    /// 等级 0(初始 25%) -> 1(15%) -> 2(5%) -> 3(最高级 0%)。
    /// 将普通电子元件/线缆(1点)或高科技电子元件(2点)拖到切开机上即可累积升级点数（2 / 3 / 4 点）。
    /// </summary>
    internal static class CutterUpgrade
    {
        public const string TagLevel = "relic_cutter_upgrade_level";
        public const string TagPoints = "relic_cutter_upgrade_points";
        public const int MaxLevel = 3;

        private static readonly int[] LevelRequirements = { 3, 6, 9 };

        public static event Action<GameItem> Upgraded;

        internal static void ClearSubscribers()
        {
            Upgraded = null;
        }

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

                if (mayMethod != null)
                {
                    harmony.Patch(mayMethod, postfix: new HarmonyMethod(typeof(CutterUpgrade), nameof(MayTargetPostfix)));
                }
                if (canMethod != null)
                {
                    harmony.Patch(canMethod, postfix: new HarmonyMethod(typeof(CutterUpgrade), nameof(CanTargetPostfix)));
                }
                if (targetMethod != null)
                {
                    harmony.Patch(targetMethod, prefix: new HarmonyMethod(typeof(CutterUpgrade), nameof(OnTargetPrefix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("CutterUpgrade InstallPatches failed: " + ex);
            }
        }

        public static int GetLevel(GameItem machine)
        {
            if (machine == null)
            {
                return 0;
            }
            return Math.Clamp(machine.ReadTagInt(TagLevel), 0, MaxLevel);
        }

        public static int GetPoints(GameItem machine)
        {
            return machine != null ? Math.Max(0, machine.ReadTagInt(TagPoints)) : 0;
        }

        public static int GetNextLevelRequirement(int level)
        {
            if (level < 0 || level >= LevelRequirements.Length)
            {
                return 0;
            }
            return LevelRequirements[level];
        }

        private static bool IsCutterMachine(GameItem item)
        {
            return item != null && item.identifier == RelicItemIds.CutterMachine;
        }

        private static int GetPartPoints(GameItem item, int currentLevel)
        {
            if (item == null || currentLevel >= MaxLevel)
            {
                return 0;
            }

            if (item.identifier == RelicItemIds.IceElecComp)
            {
                return RelicStateHelper.IsAuthentic(item) ? 3 : 0;
            }
            if (item.identifier == RelicItemIds.CompactedElecComp)
            {
                return RelicCompactorHelper.GetCount(item) > 0 ? 3 : 0;
            }

            if (currentLevel >= 2)
            {
                return 0;
            }

            string matId = MaterialCompactorHelper.MaterialIdOf(item);
            if (matId == "common_electronic" || matId == "wire")
            {
                return 1;
            }
            return 0;
        }

        private static void MayTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (!__result && IsCutterMachine(targetItem) && GetPartPoints(__instance, GetLevel(targetItem)) > 0)
            {
                __result = true;
            }
        }

        private static void CanTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (IsCutterMachine(targetItem) && GetPartPoints(__instance, GetLevel(targetItem)) > 0)
            {
                __result = GetLevel(targetItem) < MaxLevel;
            }
        }

        private static bool OnTargetPrefix(GameItem __instance, GameItem targetItem)
        {
            if (!IsCutterMachine(targetItem))
            {
                return true;
            }

            int oldLevel = GetLevel(targetItem);
            int pts = GetPartPoints(__instance, oldLevel);
            if (pts <= 0 || oldLevel >= MaxLevel)
            {
                return true;
            }

            if (TryAddPoints(targetItem, pts))
            {
                ConsumePart(__instance);
                int newLevel = GetLevel(targetItem);
                AudioManager.Instance?.Play3(newLevel > oldLevel ? "scanner_activate" : "module_insert");
                return false;
            }

            return true;
        }

        private static bool TryAddPoints(GameItem machine, int addPoints)
        {
            int level = GetLevel(machine);
            if (level >= MaxLevel || addPoints <= 0)
            {
                return false;
            }

            int points = GetPoints(machine) + addPoints;
            while (level < MaxLevel)
            {
                int req = LevelRequirements[level];
                if (points < req)
                {
                    break;
                }
                points -= req;
                level++;
            }

            if (level >= MaxLevel)
            {
                points = 0;
            }

            machine.ModifyTag(TagLevel, s => s.Enable().SetInt(level), skipValidate: true);
            machine.ModifyTag(TagPoints, s => s.Enable().SetInt(points), skipValidate: true);
            machine.SyncModifiedState();
            Upgraded?.Invoke(machine);
            return true;
        }

        private static void ConsumePart(GameItem part)
        {
            if (part == null)
            {
                return;
            }
            if (RelicCompactorHelper.IsCompactedPack(part))
            {
                RelicCompactorHelper.ConsumeOneUnit(part);
                return;
            }
            if (MaterialCompactorHelper.KindOfCompacted(part) != null)
            {
                MaterialCompactorHelper.ConsumeInput(part);
                return;
            }
            part.Destroy();
        }
    }
}
