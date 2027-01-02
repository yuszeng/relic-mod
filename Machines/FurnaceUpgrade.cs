using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 古代地脉熔炉扩容升级：
    /// 拖动真品「古代合金锭」到熔炉上即可累积升级点数（4 / 8 块），
    /// 等级 0(12×4) -> 1(12×6) -> 2(12×8)，同步扩大输入格与输出格容量（每次 +2 行）。
    /// </summary>
    internal static class FurnaceUpgrade
    {
        public const string TagLevel = "relic_furnace_upgrade_level";
        public const string TagPoints = "relic_furnace_upgrade_points";
        public const int MaxLevel = 2;
        public const int BaseGridWidth = 12;
        public const int BaseGridHeight = 4;
        public const int HeightPerLevel = 2;

        private static readonly AlloyUpgradeTrack Track = new AlloyUpgradeTrack(
            RelicItemIds.FurnaceMachine,
            TagLevel,
            TagPoints,
            new[] { 4, 8 });

        public static event Action<GameItem> Upgraded
        {
            add => Track.Upgraded += value;
            remove => Track.Upgraded -= value;
        }

        public static void InstallPatches(Harmony harmony)
        {
            Track.Register();
            AlloyUpgradeTrack.InstallPatches(harmony);
        }

        public static int GetLevel(GameItem machine) => Track.GetLevel(machine);

        public static int GetPoints(GameItem machine) => Track.GetPoints(machine);

        public static int GetGridHeight(GameItem machine) => BaseGridHeight + GetLevel(machine) * HeightPerLevel;

        public static int GetNextLevelRequirement(int level) => Track.GetNextLevelRequirement(level);
    }

    /// <summary>
    /// 古代合金锭拖拽升级共用轨道，供熔炉与充能炉复用。
    /// </summary>
    internal sealed class AlloyUpgradeTrack
    {
        private static readonly List<AlloyUpgradeTrack> Tracks = new List<AlloyUpgradeTrack>();
        private static bool patchesInstalled;

        private readonly string machineId;
        private readonly string tagLevel;
        private readonly string tagPoints;
        private readonly int[] levelRequirements;

        public event Action<GameItem> Upgraded;

        internal static void ClearAllSubscribers()
        {
            for (int i = 0; i < Tracks.Count; i++)
            {
                Tracks[i].Upgraded = null;
            }
        }

        public AlloyUpgradeTrack(string machineId, string tagLevel, string tagPoints, int[] levelRequirements)
        {
            this.machineId = machineId;
            this.tagLevel = tagLevel;
            this.tagPoints = tagPoints;
            this.levelRequirements = levelRequirements;
        }

        public int MaxLevel => levelRequirements.Length;

        public void Register()
        {
            if (!Tracks.Contains(this))
            {
                Tracks.Add(this);
            }
        }

        public static void InstallPatches(Harmony harmony)
        {
            if (harmony == null || patchesInstalled)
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
                    harmony.Patch(mayMethod, postfix: new HarmonyMethod(typeof(AlloyUpgradeTrack), nameof(MayTargetPostfix)));
                }
                if (canMethod != null)
                {
                    harmony.Patch(canMethod, postfix: new HarmonyMethod(typeof(AlloyUpgradeTrack), nameof(CanTargetPostfix)));
                }
                if (targetMethod != null)
                {
                    harmony.Patch(targetMethod, prefix: new HarmonyMethod(typeof(AlloyUpgradeTrack), nameof(OnTargetPrefix)));
                }
                patchesInstalled = true;
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("AlloyUpgradeTrack InstallPatches failed: " + ex);
            }
        }

        public int GetLevel(GameItem machine)
        {
            return machine != null ? Math.Clamp(machine.ReadTagInt(tagLevel), 0, MaxLevel) : 0;
        }

        public int GetPoints(GameItem machine)
        {
            return machine != null ? Math.Max(0, machine.ReadTagInt(tagPoints)) : 0;
        }

        public int GetNextLevelRequirement(int level)
        {
            return level >= 0 && level < levelRequirements.Length ? levelRequirements[level] : 0;
        }

        private static AlloyUpgradeTrack FindTrack(GameItem machine)
        {
            if (machine == null)
            {
                return null;
            }
            for (int i = 0; i < Tracks.Count; i++)
            {
                if (Tracks[i].machineId == machine.identifier)
                {
                    return Tracks[i];
                }
            }
            return null;
        }

        private static bool IsUpgradeIngot(GameItem item)
        {
            return item != null
                && item.identifier == RelicItemIds.IceAlloyIngot
                && RelicStateHelper.IsAuthentic(item);
        }

        private static void MayTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (__result || !IsUpgradeIngot(__instance))
            {
                return;
            }
            AlloyUpgradeTrack track = FindTrack(targetItem);
            if (track != null && track.GetLevel(targetItem) < track.MaxLevel)
            {
                __result = true;
            }
        }

        private static void CanTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (!IsUpgradeIngot(__instance))
            {
                return;
            }
            AlloyUpgradeTrack track = FindTrack(targetItem);
            if (track != null)
            {
                __result = track.GetLevel(targetItem) < track.MaxLevel;
            }
        }

        private static bool OnTargetPrefix(GameItem __instance, GameItem targetItem)
        {
            if (!IsUpgradeIngot(__instance))
            {
                return true;
            }
            AlloyUpgradeTrack track = FindTrack(targetItem);
            if (track == null)
            {
                return true;
            }

            int oldLevel = track.GetLevel(targetItem);
            if (oldLevel >= track.MaxLevel)
            {
                return true;
            }

            if (track.TryAddPoint(targetItem))
            {
                __instance.Destroy();
                int newLevel = track.GetLevel(targetItem);
                AudioManager.Instance?.Play3(newLevel > oldLevel ? "scanner_activate" : "module_insert");
                return false;
            }

            return true;
        }

        private bool TryAddPoint(GameItem machine)
        {
            int level = GetLevel(machine);
            if (level >= MaxLevel)
            {
                return false;
            }

            int points = GetPoints(machine) + 1;
            while (level < MaxLevel)
            {
                int req = levelRequirements[level];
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

            machine.ModifyTag(tagLevel, s => s.Enable().SetInt(level), skipValidate: true);
            machine.ModifyTag(tagPoints, s => s.Enable().SetInt(points), skipValidate: true);
            machine.SyncModifiedState();
            machine.Validate();
            Upgraded?.Invoke(machine);
            return true;
        }
    }
}
