using System;
using System.Collections.Generic;
using RelicArchive.Core;
using UnityEngine;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 机器运行帧动画驱动器：
    /// 空闲时显示基础贴图（{id}），运行中按 1..7 帧循环播放（{id}_1 ~ {id}_7）。
    /// </summary>
    internal sealed class RelicMachineAnimator : MonoBehaviour
    {
        public const string AgingActiveTag = "RELIC_AGING_ACTIVE";
        private const int FrameCount = 7;
        private const float FrameInterval = 0.22f;

        private static readonly List<WeakReference<GameItem>> TrackedMachines = new List<WeakReference<GameItem>>();
        private float timer;
        private int frameIndex = 1;

        public static void Register(GameItem machine)
        {
            if (machine == null)
            {
                return;
            }
            TrackedMachines.Add(new WeakReference<GameItem>(machine));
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
            if (timer < FrameInterval)
            {
                return;
            }
            timer = 0f;
            frameIndex = (frameIndex % FrameCount) + 1;

            string modId = ModContext.ModId;
            if (string.IsNullOrEmpty(modId))
            {
                return;
            }

            for (int i = TrackedMachines.Count - 1; i >= 0; i--)
            {
                if (!TrackedMachines[i].TryGetTarget(out GameItem machine) || machine == null)
                {
                    TrackedMachines.RemoveAt(i);
                    continue;
                }

                bool working = IsWorking(machine);
                string targetKey = working
                    ? $"{machine.identifier}_{frameIndex}"
                    : machine.identifier;

                if (!string.Equals(machine.spritePath, targetKey, StringComparison.Ordinal))
                {
                    machine.SetSpriteAndShapeFromMod(modId, targetKey);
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
