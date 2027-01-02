using System;
using System.Collections.Generic;
using RelicArchive.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 机器贴图与帧动画控制器：
    /// - 空闲时显示基础贴图（{id}）。
    /// - 工作态（{id}_1 / {id}_2）若存在对应的 {key}__frames.png（或 {id}__frames.png）雪碧图，
    ///   自动按 48×48 网格切片并通过原生 GameItemElement.ApplyAnimationFrame 以 ~8.3 FPS 循环播放，
    ///   不修改 shape 与布局，确保动画播放期间可正常拖拽与存档。
    /// </summary>
    internal sealed class RelicMachineAnimator : MonoBehaviour
    {
        public const string AgingActiveTag = "RELIC_AGING_ACTIVE";
        private const int FrameSize = 48;
        private const float FrameInterval = 0.12f; // ~8.3 FPS，适合 8 帧像素动画
        private const float StateCheckInterval = 0.25f;

        private sealed class MachineEntry
        {
            public WeakReference<GameItem> MachineRef;
            public Func<bool> HasItemChecker;
            public Func<string> KeyResolver;
            public string LastBaseKey;
            public List<Sprite> CachedFrames;
            public int FrameIndex;
            public bool PlayingFrames;
            public bool HasBeenInitialized;
        }

        private static readonly List<MachineEntry> TrackedMachines = new List<MachineEntry>();
        private static readonly Dictionary<string, List<Sprite>> SlicedSheets = new Dictionary<string, List<Sprite>>();
        private static readonly HashSet<string> MissingSheets = new HashSet<string>();

        private float frameTimer;
        private float stateTimer;
        private LoadedMod cachedMod;
        private string cachedModId;
        private RelicMachineAnimator() { }

        public static void Register(GameItem machine, Func<bool> hasItemChecker = null, Func<string> keyResolver = null)
        {
            if (machine == null)
            {
                return;
            }
            for (int i = TrackedMachines.Count - 1; i >= 0; i--)
            {
                MachineEntry entry = TrackedMachines[i];
                if (!entry.MachineRef.TryGetTarget(out GameItem existing) || existing == null)
                {
                    TrackedMachines.RemoveAt(i);
                    continue;
                }
                if (entry.HasBeenInitialized && !IsValidMachineElement(existing, out _))
                {
                    TrackedMachines.RemoveAt(i);
                    continue;
                }
                if (ReferenceEquals(existing, machine))
                {
                    if (hasItemChecker != null)
                    {
                        entry.HasItemChecker = hasItemChecker;
                    }
                    if (keyResolver != null)
                    {
                        entry.KeyResolver = keyResolver;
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

        public static void ClearTrackedMachines()
        {
            TrackedMachines.Clear();
            RelicMachineCommon.ClearLoadCallbacks();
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
            SlicedSheets.Clear();
            MissingSheets.Clear();
            GameObject go = new GameObject("RelicMachineAnimator");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<RelicMachineAnimator>();
        }

        private void OnEnable()
        {
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            SceneManager.activeSceneChanged += OnActiveSceneChanged;
        }

        private void OnDisable()
        {
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        }

        private void OnDestroy()
        {
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            ClearTrackedMachines();
            if (instance == this)
            {
                instance = null;
            }
        }

        private static void OnSceneUnloaded(Scene scene)
        {
            if (string.Equals(scene.name, "InventoryScene", StringComparison.Ordinal))
            {
                ClearTrackedMachines();
                return;
            }
            PruneInvalidEntries();
        }

        private static void OnActiveSceneChanged(Scene previousScene, Scene newScene)
        {
            if (!string.Equals(newScene.name, "InventoryScene", StringComparison.Ordinal))
            {
                ClearTrackedMachines();
                return;
            }
            PruneInvalidEntries();
        }

        private static void PruneInvalidEntries()
        {
            for (int i = TrackedMachines.Count - 1; i >= 0; i--)
            {
                MachineEntry entry = TrackedMachines[i];
                if (!entry.MachineRef.TryGetTarget(out GameItem machine) || machine == null)
                {
                    TrackedMachines.RemoveAt(i);
                    continue;
                }
                if (entry.HasBeenInitialized && !IsValidMachineElement(machine, out _))
                {
                    TrackedMachines.RemoveAt(i);
                }
            }
        }

        private static bool IsValidMachineElement(GameItem machine, out GameItemElement element)
        {
            element = machine as GameItemElement;
            if (element == null || element.IsDestroyed())
            {
                return false;
            }
            if (element.handler == null ||
                element.handler.gameObject == null ||
                element.background == null ||
                element.background.image == null ||
                element.fakeBackground == null ||
                element.fakeBackground.image == null)
            {
                return false;
            }
            return true;
        }

        private void Update()
        {
            if (TrackedMachines.Count == 0)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            frameTimer += dt;
            stateTimer += dt;

            bool advanceFrame = frameTimer >= FrameInterval;
            bool checkState = stateTimer >= StateCheckInterval;
            if (!advanceFrame && !checkState)
            {
                return;
            }
            if (advanceFrame)
            {
                frameTimer = 0f;
            }
            if (checkState)
            {
                stateTimer = 0f;
            }

            string modId = ModContext.ModId;
            if (string.IsNullOrEmpty(modId))
            {
                return;
            }

            if (cachedMod == null || !string.Equals(cachedModId, modId, StringComparison.Ordinal))
            {
                cachedModId = modId;
                cachedMod = null;
                var mods = ModLoader.Mods;
                if (mods != null)
                {
                    for (int m = 0; m < mods.Count; m++)
                    {
                        if (mods[m].Manifest != null && mods[m].Manifest.ID == modId)
                        {
                            cachedMod = mods[m];
                            break;
                        }
                    }
                }
            }
            LoadedMod loadedMod = cachedMod;
            if (loadedMod == null)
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
                if (!IsValidMachineElement(machine, out GameItemElement element))
                {
                    if (entry.HasBeenInitialized)
                    {
                        TrackedMachines.RemoveAt(i);
                    }
                    continue;
                }
                entry.HasBeenInitialized = true;

                // 参照原版 SpriteAnimationHelper.Tick：不可见的机器（如在关闭的窗口或后台区域）不触发状态判定与贴图切换，避免无意义的 UI Canvas 重建
                if (!element.handler.gameObject.activeInHierarchy)
                {
                    continue;
                }

                // 仅在帧推进时钟到达且当前未到状态检查时钟时：空闲机器直接跳过，运行中机器直接推进缓存帧，避免高频重复执行 KeyResolver / HasItemChecker
                if (!checkState && entry.LastBaseKey != null)
                {
                    if (advanceFrame && entry.PlayingFrames && entry.CachedFrames != null && entry.CachedFrames.Count > 0)
                    {
                        entry.FrameIndex = (entry.FrameIndex + 1) % entry.CachedFrames.Count;
                        element.ApplyAnimationFrame(entry.CachedFrames[entry.FrameIndex]);
                    }
                    continue;
                }

                string baseKey;
                if (entry.KeyResolver != null)
                {
                    baseKey = entry.KeyResolver();
                }
                else
                {
                    bool active = IsWorking(machine) || (entry.HasItemChecker != null && entry.HasItemChecker());
                    baseKey = active ? $"{machine.identifier}_1" : machine.identifier;
                }

                if (!IsValidMachineElement(machine, out element))
                {
                    TrackedMachines.RemoveAt(i);
                    continue;
                }

                bool stateChanged = !string.Equals(entry.LastBaseKey, baseKey, StringComparison.Ordinal);
                bool isIdle = string.Equals(baseKey, machine.identifier, StringComparison.Ordinal);
                List<Sprite> frames = isIdle ? null : GetOrSliceFrames(loadedMod, machine.identifier, baseKey);

                if (frames != null && frames.Count > 0)
                {
                    if (stateChanged)
                    {
                        entry.FrameIndex = 0;
                    }
                    else if (advanceFrame)
                    {
                        entry.FrameIndex = (entry.FrameIndex + 1) % frames.Count;
                    }
                    bool shouldApply = stateChanged || advanceFrame || !entry.PlayingFrames;
                    entry.LastBaseKey = baseKey;
                    entry.CachedFrames = frames;
                    entry.PlayingFrames = true;
                    if (shouldApply)
                    {
                        element.ApplyAnimationFrame(frames[entry.FrameIndex]);
                    }
                }
                else
                {
                    entry.CachedFrames = null;
                    if (stateChanged || entry.PlayingFrames)
                    {
                        entry.LastBaseKey = baseKey;
                        entry.PlayingFrames = false;
                        if (loadedMod.Sprites.TryGetValue(baseKey, out Sprite staticSprite) && staticSprite != null)
                        {
                            element.ApplyAnimationFrame(staticSprite);
                        }
                    }
                }
            }
        }

        private static List<Sprite> GetOrSliceFrames(LoadedMod loadedMod, string machineId, string baseKey)
        {
            string sheetKey = baseKey + "__frames";
            if (SlicedSheets.TryGetValue(sheetKey, out List<Sprite> cached))
            {
                return cached;
            }

            if (!MissingSheets.Contains(sheetKey) && loadedMod.Sprites.TryGetValue(sheetKey, out Sprite sheetSprite) && sheetSprite != null)
            {
                List<Sprite> sliced = SliceSheet(sheetSprite);
                SlicedSheets[sheetKey] = sliced;
                return sliced;
            }
            MissingSheets.Add(sheetKey);

            // 单核心机器兼容：{id}__frames 作为 {id}_1 的雪碧图
            if (!string.Equals(baseKey, machineId, StringComparison.Ordinal))
            {
                string fallbackSheetKey = machineId + "__frames";
                if (SlicedSheets.TryGetValue(fallbackSheetKey, out List<Sprite> fallbackCached))
                {
                    return fallbackCached;
                }
                if (!MissingSheets.Contains(fallbackSheetKey) && loadedMod.Sprites.TryGetValue(fallbackSheetKey, out Sprite fbSprite) && fbSprite != null)
                {
                    List<Sprite> sliced = SliceSheet(fbSprite);
                    SlicedSheets[fallbackSheetKey] = sliced;
                    return sliced;
                }
                MissingSheets.Add(fallbackSheetKey);
            }

            return null;
        }

        private static List<Sprite> SliceSheet(Sprite sheetSprite)
        {
            Texture2D tex = sheetSprite.texture;
            if (tex == null || tex.width < FrameSize || tex.height < FrameSize)
            {
                return null;
            }

            int cols = tex.width / FrameSize;
            int rows = tex.height / FrameSize;
            float ppu = sheetSprite.pixelsPerUnit > 0f ? sheetSprite.pixelsPerUnit : 16f;
            List<Sprite> frames = new List<Sprite>(cols * rows);

            for (int r = 0; r < rows; r++)
            {
                int y = tex.height - (r + 1) * FrameSize;
                for (int c = 0; c < cols; c++)
                {
                    int x = c * FrameSize;
                    if (!HasVisiblePixel(tex, x, y, FrameSize, FrameSize))
                    {
                        continue;
                    }

                    Sprite frame = Sprite.Create(
                        tex,
                        new Rect(x, y, FrameSize, FrameSize),
                        new Vector2(0.5f, 0.5f),
                        ppu,
                        0,
                        SpriteMeshType.FullRect);
                    frame.name = $"{sheetSprite.name}_f{frames.Count}";
                    frames.Add(frame);
                }
            }

            return frames.Count > 0 ? frames : null;
        }

        private static bool HasVisiblePixel(Texture2D tex, int rx, int ry, int rw, int rh)
        {
            try
            {
                for (int y = ry; y < ry + rh; y += 4)
                {
                    for (int x = rx; x < rx + rw; x += 4)
                    {
                        if (tex.GetPixel(x, y).a > 0.01f)
                        {
                            return true;
                        }
                    }
                }
                return false;
            }
            catch
            {
                return true;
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
