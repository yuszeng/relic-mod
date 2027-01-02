using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Story;
using UnityEngine;
using UnityEngine.UI;

namespace RelicArchive.Items
{
    /// <summary>
    /// 在物品格右下角绘制轻量圆形徽标（32×32 高清纹理缩放显示为 7×px，边缘圆滑、字符清晰），用于区分：
    /// - 代切委托封存块 / 完好代切遗物（琥珀金圆标，白色「?」）
    /// - 已切坏的代切遗物（珊瑚红圆标，白色「×」）
    /// - 艾琳娜（研究家·寒星）帮找目标遗物（冷色调冰青圆标，白色「!」）
    /// - 伊芙琳（收藏家·地脉，含地脉注能机材料）帮找目标遗物（暖色调琥珀橙圆标，白色「!」）
    /// 同步挂在 middle 与 fakeMiddle 上，拖拽移动时角标会跟随物品。
    /// </summary>
    internal static class RelicItemBadgeOverlay
    {
        private const string BadgeNodeName = "RelicCornerBadge";

        private enum BadgeKind
        {
            None = 0,
            Consign = 1,
            ConsignDamaged = 2,
            QuestResearcher = 3,
            QuestCollector = 4,
        }

        private sealed class BadgeCacheEntry
        {
            public TreeNodeRender MainNode;
            public TreeNodeRender FakeNode;
            public BadgeKind Kind;
            public int LastGridSize;
            public bool MainVisible;
            public bool FakeVisible;
            public bool IsVisible;
        }

        private readonly struct QuestBadgeContext
        {
            public readonly string ResearcherTargetId;
            public readonly string CollectorTargetId;
            public readonly bool NeedInfuserMaterials;

            public QuestBadgeContext(string researcherTargetId, string collectorTargetId, bool needInfuserMaterials)
            {
                ResearcherTargetId = researcherTargetId;
                CollectorTargetId = collectorTargetId;
                NeedInfuserMaterials = needInfuserMaterials;
            }
        }

        private static readonly ConditionalWeakTable<GameItemElement, BadgeCacheEntry> BadgeCache =
            new ConditionalWeakTable<GameItemElement, BadgeCacheEntry>();

        private static readonly ConditionalWeakTable<GameItemElement, object> TrackedMap =
            new ConditionalWeakTable<GameItemElement, object>();

        private static readonly List<WeakReference<GameItemElement>> TrackedElements =
            new List<WeakReference<GameItemElement>>();

        private static readonly object TrackedSentinel = new object();
        private static int nextPruneThreshold = 128;
        private static bool isRefreshing;

        private static readonly AccessTools.FieldRef<GameItemElement, bool> FakePinOverlayVisibleRef =
            SafeFieldRef<bool>("fakePinOverlayVisible");

        private static readonly AccessTools.FieldRef<GameItemElement, bool> MarkHiddenWithBackgroundRef =
            SafeFieldRef<bool>("markHiddenWithBackground");

        private static AccessTools.FieldRef<GameItemElement, T> SafeFieldRef<T>(string fieldName)
        {
            try
            {
                return AccessTools.FieldRefAccess<GameItemElement, T>(fieldName);
            }
            catch
            {
                return null;
            }
        }

        private static Sprite consignSprite;
        private static Sprite consignDamagedSprite;
        private static Sprite questResearcherSprite;
        private static Sprite questCollectorSprite;

        public static void InstallPatches(Harmony harmony)
        {
            if (harmony == null)
            {
                return;
            }

            MethodInfo updatePin = AccessTools.Method(typeof(GameItemElement), "UpdatePinOverlay");
            if (updatePin != null)
            {
                harmony.Patch(
                    updatePin,
                    postfix: new HarmonyMethod(typeof(RelicItemBadgeOverlay), nameof(UpdatePinOverlayPostfix)));
            }
        }

        private static void UpdatePinOverlayPostfix(GameItemElement __instance)
        {
            try
            {
                if (__instance == null)
                {
                    return;
                }

                TrackElement(__instance);
                ApplyBadge(__instance, hasContext: false, default);
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicItemBadgeOverlay UpdatePinOverlayPostfix failed: " + ex);
            }
        }

        private static void TrackElement(GameItemElement element)
        {
            if (element == null || element.isDebugMenu)
            {
                return;
            }

            if (TrackedMap.TryGetValue(element, out _))
            {
                return;
            }

            if (!IsTrackableCandidate(element))
            {
                return;
            }

            if (TrackedElements.Count >= nextPruneThreshold)
            {
                PruneDeadTrackedElements();
                nextPruneThreshold = Math.Max(128, TrackedElements.Count * 2);
            }

            TrackedMap.Add(element, TrackedSentinel);
            TrackedElements.Add(new WeakReference<GameItemElement>(element));
        }

        private static void PruneDeadTrackedElements()
        {
            for (int i = TrackedElements.Count - 1; i >= 0; i--)
            {
                if (!TrackedElements[i].TryGetTarget(out GameItemElement element)
                    || element == null
                    || element.middle == null
                    || element.middle.gameObject == null)
                {
                    TrackedElements.RemoveAt(i);
                }
            }
        }

        private static QuestBadgeContext CaptureQuestBadgeContext()
        {
            string rTarget = null;
            int rStage = RelicQuestState.GetResearcherStage();
            if (rStage < 3 && RelicQuestState.GetResearcherAssignedStage() == rStage)
            {
                rTarget = RelicQuestState.GetOrRollResearcherTarget();
            }

            string cTarget = null;
            int cStage = RelicQuestState.GetCollectorStage();
            if (cStage < 3 && RelicQuestState.GetCollectorAssignedStage() == cStage)
            {
                cTarget = RelicQuestState.GetOrRollCollectorTarget();
            }

            bool needInfuser = cStage >= 3 && !RelicQuestState.IsLeylineInfuserUnlocked();
            return new QuestBadgeContext(rTarget, cTarget, needInfuser);
        }

        private static bool IsTrackableCandidate(GameItem item)
        {
            if (item == null || string.IsNullOrEmpty(item.identifier))
            {
                return false;
            }

            return RelicStateHelper.IsRelic(item)
                || item.IsTag("TAG_CONSIGN_TARGET_ID")
                || item.IsTag("TAG_CONSIGN_RELIC")
                || item.identifier == RelicItemIds.EarthInfusionConduit
                || item.identifier == RelicItemIds.EarthSpiritDew;
        }

        /// <summary>
        /// 在委托接取、推进阶段、更换目标或解锁机器后，立即刷新场上所有已存在遗物物品的角标。
        /// </summary>
        public static void RefreshAllBadges()
        {
            if (isRefreshing)
            {
                return;
            }

            isRefreshing = true;
            try
            {
                // 批量刷新时只读取一次存档任务状态，避免对每个物品重复查询
                QuestBadgeContext ctx = CaptureQuestBadgeContext();
                for (int i = TrackedElements.Count - 1; i >= 0; i--)
                {
                    if (!TrackedElements[i].TryGetTarget(out GameItemElement element)
                        || element == null
                        || element.middle == null
                        || element.middle.gameObject == null)
                    {
                        TrackedElements.RemoveAt(i);
                        continue;
                    }

                    ApplyBadge(element, hasContext: true, ctx);
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicItemBadgeOverlay RefreshAllBadges failed: " + ex);
            }
            finally
            {
                isRefreshing = false;
            }
        }

        private static void ApplyBadge(GameItemElement __instance, bool hasContext, QuestBadgeContext ctx)
        {
            BadgeKind kind = __instance.isDebugMenu ? BadgeKind.None : ResolveBadgeKind(__instance, hasContext, ctx);
            if (kind == BadgeKind.None)
            {
                if (BadgeCache.TryGetValue(__instance, out BadgeCacheEntry existingEntry) && existingEntry.IsVisible)
                {
                    SetBadgeEnabled(existingEntry.MainNode, false);
                    SetBadgeEnabled(existingEntry.FakeNode, false);
                    existingEntry.Kind = BadgeKind.None;
                    existingEntry.MainVisible = false;
                    existingEntry.FakeVisible = false;
                    existingEntry.IsVisible = false;
                }
                return;
            }

            Sprite sprite = GetSprite(kind);
            if (sprite == null || __instance.modifiedShape == null || UISettings.current == null)
            {
                return;
            }

            bool fakeVisible = FakePinOverlayVisibleRef != null && FakePinOverlayVisibleRef(__instance);
            bool hiddenWithBg = MarkHiddenWithBackgroundRef != null && MarkHiddenWithBackgroundRef(__instance);
            bool mainVisible = !hiddenWithBg;

            int gridSize = UISettings.current.gridSize;
            BadgeCacheEntry entry = BadgeCache.GetOrCreateValue(__instance);
            // 状态与网格尺寸均未变化时跳过 RectTransform/Canvas 写入，避免无谓 UI 重建
            if (entry.Kind == kind
                && entry.LastGridSize == gridSize
                && entry.MainVisible == mainVisible
                && entry.FakeVisible == fakeVisible
                && entry.MainNode != null
                && entry.MainNode.gameObject != null)
            {
                return;
            }

            int px = Mathf.Max(1, gridSize / 16);
            int badgeSize = 7 * px;
            Vector2 cornerPos = ComputeBottomRightCellPosition(__instance.modifiedShape, gridSize, badgeSize);

            entry.MainNode = PlaceBadge(__instance.middle, entry.MainNode, sprite, badgeSize, cornerPos, mainVisible);
            entry.FakeNode = PlaceBadge(__instance.fakeMiddle, entry.FakeNode, sprite, badgeSize, cornerPos, fakeVisible);
            entry.Kind = kind;
            entry.LastGridSize = gridSize;
            entry.MainVisible = mainVisible;
            entry.FakeVisible = fakeVisible;
            entry.IsVisible = mainVisible || fakeVisible;
        }

        private static void SetBadgeEnabled(TreeNodeRender badgeNode, bool enabled)
        {
            if (badgeNode != null && badgeNode.image != null)
            {
                badgeNode.image.enabled = enabled;
            }
        }

        private static TreeNodeRender PlaceBadge(
            TreeNodeRender parent,
            TreeNodeRender cachedNode,
            Sprite sprite,
            int badgeSize,
            Vector2 cornerPos,
            bool visible)
        {
            if (parent == null || parent.gameObject == null)
            {
                return cachedNode;
            }

            TreeNodeRender badgeNode = cachedNode;
            if (badgeNode == null || badgeNode.gameObject == null)
            {
                Transform existing = parent.gameObject.transform.Find(BadgeNodeName);
                if (existing != null)
                {
                    badgeNode = existing.GetComponent<TreeNodeRender>();
                }
                else
                {
                    badgeNode = TreeNodeRender.Instantiate().SetParent(parent);
                    badgeNode.gameObject.name = BadgeNodeName;
                    badgeNode.rectTransform.anchorMin = new Vector2(0f, 1f);
                    badgeNode.rectTransform.anchorMax = new Vector2(0f, 1f);
                    badgeNode.rectTransform.pivot = new Vector2(0f, 1f);
                    badgeNode.rectTransform.localRotation = Quaternion.identity;
                    badgeNode.rectTransform.localScale = Vector3.one;
                    badgeNode.image.raycastTarget = false;
                    badgeNode.image.type = Image.Type.Simple;
                    badgeNode.image.preserveAspect = false;
                    badgeNode.image.useSpriteMesh = false;
                }
            }

            if (badgeNode == null)
            {
                return null;
            }

            badgeNode.image.sprite = sprite;
            badgeNode.image.color = Color.white;
            badgeNode.image.type = Image.Type.Simple;
            badgeNode.image.useSpriteMesh = false;
            badgeNode.image.enabled = visible;
            badgeNode.rectTransform.localScale = Vector3.one;
            badgeNode.rectTransform.sizeDelta = new Vector2(badgeSize, badgeSize);
            badgeNode.rectTransform.anchoredPosition = cornerPos;
            if (badgeNode.rectTransform.GetSiblingIndex() != parent.gameObject.transform.childCount - 1)
            {
                badgeNode.rectTransform.SetAsLastSibling();
            }
            return badgeNode;
        }

        private static BadgeKind ResolveBadgeKind(GameItem item, bool hasContext, QuestBadgeContext ctx)
        {
            if (item == null || string.IsNullOrEmpty(item.identifier))
            {
                return BadgeKind.None;
            }

            if (item.IsTag("TAG_CONSIGN_TARGET_ID"))
            {
                return BadgeKind.Consign;
            }

            if (item.IsTag("TAG_CONSIGN_RELIC"))
            {
                return RelicStateHelper.GetQuality(item) == RelicQuality.Damaged
                    ? BadgeKind.ConsignDamaged
                    : BadgeKind.Consign;
            }

            if (RelicStateHelper.IsRelic(item)
                || item.identifier == RelicItemIds.EarthInfusionConduit
                || item.identifier == RelicItemIds.EarthSpiritDew)
            {
                return ResolveQuestBadgeKind(item.identifier, hasContext, ctx);
            }

            return BadgeKind.None;
        }

        private static BadgeKind ResolveQuestBadgeKind(string itemId, bool hasContext, QuestBadgeContext ctx)
        {
            if (hasContext)
            {
                if (!string.IsNullOrEmpty(ctx.ResearcherTargetId) && itemId == ctx.ResearcherTargetId)
                {
                    return BadgeKind.QuestResearcher;
                }

                if (!string.IsNullOrEmpty(ctx.CollectorTargetId) && itemId == ctx.CollectorTargetId)
                {
                    return BadgeKind.QuestCollector;
                }

                if (ctx.NeedInfuserMaterials
                    && (itemId == RelicItemIds.EarthInfusionConduit
                        || itemId == RelicItemIds.EarthSpiritDew))
                {
                    return BadgeKind.QuestCollector;
                }

                return BadgeKind.None;
            }

            int rStage = RelicQuestState.GetResearcherStage();
            if (rStage < 3
                && RelicQuestState.GetResearcherAssignedStage() == rStage
                && itemId == RelicQuestState.GetOrRollResearcherTarget())
            {
                return BadgeKind.QuestResearcher;
            }

            int cStage = RelicQuestState.GetCollectorStage();
            if (cStage < 3
                && RelicQuestState.GetCollectorAssignedStage() == cStage
                && itemId == RelicQuestState.GetOrRollCollectorTarget())
            {
                return BadgeKind.QuestCollector;
            }

            if (cStage >= 3
                && !RelicQuestState.IsLeylineInfuserUnlocked()
                && (itemId == RelicItemIds.EarthInfusionConduit
                    || itemId == RelicItemIds.EarthSpiritDew))
            {
                return BadgeKind.QuestCollector;
            }

            return BadgeKind.None;
        }

        private static Vector2 ComputeBottomRightCellPosition(GridShape shape, int gridSize, int badgeSize)
        {
            int bestX = shape.maxX;
            int bestY = shape.maxY;
            bool found = false;

            for (int y = shape.maxY; y >= shape.minY && !found; y--)
            {
                for (int x = shape.maxX; x >= shape.minX; x--)
                {
                    if (shape.Get(x, y) != 0)
                    {
                        bestX = x;
                        bestY = y;
                        found = true;
                        break;
                    }
                }
            }

            float cellLeft = (bestX - shape.minX) * gridSize;
            float cellTop = -(bestY - shape.minY) * gridSize;
            return new Vector2(cellLeft + gridSize - badgeSize, cellTop - gridSize + badgeSize);
        }

        private static Sprite GetSprite(BadgeKind kind)
        {
            switch (kind)
            {
                case BadgeKind.Consign:
                    if (consignSprite == null)
                    {
                        consignSprite = BuildQuestionBadge(
                            new Color32(0x29, 0x1A, 0x06, 0xFF),
                            new Color32(0xE6, 0xA1, 0x17, 0xFF),
                            new Color32(0xFF, 0xFF, 0xFF, 0xFF));
                    }
                    return consignSprite;

                case BadgeKind.ConsignDamaged:
                    if (consignDamagedSprite == null)
                    {
                        consignDamagedSprite = BuildDamagedBadge(
                            new Color32(0x28, 0x08, 0x08, 0xFF),
                            new Color32(0xE8, 0x3F, 0x3F, 0xFF),
                            new Color32(0xFF, 0xF2, 0xF2, 0xFF));
                    }
                    return consignDamagedSprite;

                case BadgeKind.QuestResearcher:
                    if (questResearcherSprite == null)
                    {
                        questResearcherSprite = BuildExclamationBadge(
                            new Color32(0x0B, 0x1B, 0x26, 0xFF),
                            new Color32(0x3D, 0xD6, 0xFF, 0xFF),
                            new Color32(0xFF, 0xFF, 0xFF, 0xFF));
                    }
                    return questResearcherSprite;

                case BadgeKind.QuestCollector:
                    if (questCollectorSprite == null)
                    {
                        questCollectorSprite = BuildExclamationBadge(
                            new Color32(0x2A, 0x12, 0x06, 0xFF),
                            new Color32(0xFF, 0x8C, 0x3B, 0xFF),
                            new Color32(0xFF, 0xFF, 0xFF, 0xFF));
                    }
                    return questCollectorSprite;

                default:
                    return null;
            }
        }

        private static Sprite BuildQuestionBadge(Color32 outline, Color32 fill, Color32 glyph)
        {
            return BakeCircleBadge(outline, fill, glyph, (x, y) =>
            {
                // 问号上部圆弧（略下移缩小，留出上下边距）
                float dx = x - 16f;
                float dy = y - 12.2f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d >= 2.0f && d <= 5.2f && !(dy > 1.0f && dx < -0.2f))
                {
                    return true;
                }
                // 问号竖颈（连接到圆弧右下）
                if (dy >= 1.6f && dy <= 6.2f && Mathf.Abs(dx - 0.1f) <= 1.8f && (y >= 14.0f || x >= 14.8f))
                {
                    return true;
                }
                // 问号底部圆点
                float dotD = Mathf.Sqrt((x - 16f) * (x - 16f) + (y - 22.8f) * (y - 22.8f));
                return dotD <= 2.15f;
            });
        }

        private static Sprite BuildDamagedBadge(Color32 outline, Color32 fill, Color32 glyph)
        {
            return BakeCircleBadge(outline, fill, glyph, (x, y) =>
            {
                float dx = x - 16f;
                float dy = y - 16f;
                if (Mathf.Abs(dx) > 7.2f || Mathf.Abs(dy) > 7.2f)
                {
                    return false;
                }
                float distA = Mathf.Abs(dx - dy) / 1.4142135f;
                float distB = Mathf.Abs(dx + dy) / 1.4142135f;
                return distA <= 2.1f || distB <= 2.1f;
            });
        }

        private static Sprite BuildExclamationBadge(Color32 outline, Color32 fill, Color32 glyph)
        {
            return BakeCircleBadge(outline, fill, glyph, (x, y) =>
            {
                float dx = x - 16f;
                if (y >= 6.8f && y <= 18.2f && Mathf.Abs(dx) <= 2.2f)
                {
                    return true;
                }
                float dotD = Mathf.Sqrt(dx * dx + (y - 23.0f) * (y - 23.0f));
                return dotD <= 2.35f;
            });
        }

        private static Sprite BakeCircleBadge(
            Color32 outline,
            Color32 fill,
            Color32 glyph,
            Func<float, float, bool> isGlyph)
        {
            const int size = 32;
            const int sub = 2; // 2x2 超采样抗锯齿
            const float center = 16f;
            const float outerR = 14.8f;
            const float innerR = 11.4f;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            Color outCol = outline;
            Color fillCol = fill;
            Color glyphCol = glyph;

            for (int py = 0; py < size; py++)
            {
                // Unity Texture2D y=0 在底部，翻转到屏幕坐标 top=0
                float baseY = (size - 1 - py);
                for (int px = 0; px < size; px++)
                {
                    float r = 0f, g = 0f, b = 0f, a = 0f;
                    for (int sy = 0; sy < sub; sy++)
                    {
                        for (int sx = 0; sx < sub; sx++)
                        {
                            float x = px + (sx + 0.5f) / sub;
                            float y = baseY + (sy + 0.5f) / sub;
                            float dist = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                            if (dist > outerR)
                            {
                                continue;
                            }

                            Color sample;
                            if (dist > innerR)
                            {
                                sample = outCol;
                            }
                            else if (isGlyph(x, y))
                            {
                                sample = glyphCol;
                            }
                            else
                            {
                                sample = fillCol;
                            }

                            r += sample.r;
                            g += sample.g;
                            b += sample.b;
                            a += sample.a;
                        }
                    }

                    const float inv = 1f / (sub * sub);
                    float fa = a * inv;
                    if (fa > 0.001f)
                    {
                        // 避免透明边缘黑晕
                        float invA = 1f / a;
                        tex.SetPixel(px, py, new Color(r * invA, g * invA, b * invA, fa));
                    }
                    else
                    {
                        tex.SetPixel(px, py, Color.clear);
                    }
                }
            }

            tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
            return Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0u,
                SpriteMeshType.FullRect);
        }
    }
}
