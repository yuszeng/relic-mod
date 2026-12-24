using System;
using System.Collections.Generic;
using RelicArchive.Core;
using UnityEngine;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 机器静态状态贴图切换器：
    /// 不再循环播放帧动画；当机器运行中或内部放有物品时切换为工作态贴图（{id}_1），否则显示基础贴图（{id}）。
    /// </summary>
    internal sealed class RelicMachineAnimator : MonoBehaviour
    {
        public const string AgingActiveTag = "RELIC_AGING_ACTIVE";
        private const float CheckInterval = 0.25f;

        private sealed class MachineEntry
        {
            public WeakReference<GameItem> MachineRef;
            public Func<bool> HasItemChecker;
            public Func<string> KeyResolver;
        }

        private static readonly List<MachineEntry> TrackedMachines = new List<MachineEntry>();
        private float timer;

        public static void Register(GameItem machine, Func<bool> hasItemChecker = null, Func<string> keyResolver = null)
        {
            if (machine == null)
            {
                return;
            }
            for (int i = 0; i < TrackedMachines.Count; i++)
            {
                if (TrackedMachines[i].MachineRef.TryGetTarget(out GameItem existing) && ReferenceEquals(existing, machine))
                {
                    if (hasItemChecker != null)
                    {
                        TrackedMachines[i].HasItemChecker = hasItemChecker;
                    }
                    if (keyResolver != null)
                    {
                        TrackedMachines[i].KeyResolver = keyResolver;
                    }
                    return;
                }
            }
            TrackedMachines.Add(new MachineEntry
            {
                MachineRef = new WeakReference<GameItem>(machine),
                HasItemChecker = hasItemChecker,
                KeyResolver = keyResolver,
            });
        }

        public static void SetActiveChecker(GameItem machine, Func<bool> hasItemChecker)
        {
            Register(machine, hasItemChecker);
        }

        public static void SetKeyResolver(GameItem machine, Func<string> keyResolver)
        {
            Register(machine, null, keyResolver);
        }

        private static RelicMachineAnimator instance;

        public static void EnsureAttached()
        {
            if (instance != null)
            {
                return;
            }
            GameObject go = new GameObject("RelicMachineAnimator");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<RelicMachineAnimator>();
        }

        private void Update()
        {
            timer += Time.unscaledDeltaTime;
            if (timer < CheckInterval)
            {
                return;
            }
            timer = 0f;

            string modId = ModContext.ModId;
            if (string.IsNullOrEmpty(modId))
            {
                return;
            }

            for (int i = TrackedMachines.Count - 1; i >= 0; i--)
            {
                MachineEntry entry = TrackedMachines[i];
                if (!entry.MachineRef.TryGetTarget(out GameItem machine) || machine == null)
                {
                    TrackedMachines.RemoveAt(i);
                    continue;
                }

                string targetKey;
                if (entry.KeyResolver != null)
                {
                    targetKey = entry.KeyResolver();
                }
                else
                {
                    bool active = IsWorking(machine) || (entry.HasItemChecker != null && entry.HasItemChecker());
                    targetKey = active
                        ? $"{machine.identifier}_1"
                        : machine.identifier;
                }

                if (!string.Equals(machine.spritePath, targetKey, StringComparison.Ordinal))
                {
                    machine.SetSpriteAndShapeFromMod(modId, targetKey);
                    machine.SetShape(new GridShapeBuilder(3, 3).SetDataFill(3, 3, 1));
                }
            }
        }

        private static bool IsWorking(GameItem machine)
        {
            if (machine.identifier == Items.RelicItemIds.AgingMachine)
            {
                return machine.GetTagReadonly(AgingActiveTag).GetInt() > 0;
            }
            return MachineProgressHelper.GetMachineState(machine) == "STATE_WORKING";
        }
    }
}
