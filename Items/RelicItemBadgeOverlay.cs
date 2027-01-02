using System;
using System.Reflection;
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

        private static readonly FieldInfo FakePinOverlayVisibleField =
            AccessTools.Field(typeof(GameItemElement), "fakePinOverlayVisible");

        private static readonly FieldInfo MarkHiddenWithBackgroundField =
            AccessTools.Field(typeof(GameItemElement), "markHiddenWithBackground");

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

                BadgeKind kind = __instance.isDebugMenu ? BadgeKind.None : ResolveBadgeKind(__instance);
                bool fakeVisible = FakePinOverlayVisibleField != null
                    && (bool)FakePinOverlayVisibleField.GetValue(__instance);
                bool hiddenWithBg = MarkHiddenWithBackgroundField != null
                    && (bool)MarkHiddenWithBackgroundField.GetValue(__instance);

                if (kind == BadgeKind.None)
                {
                    HideBadge(__instance.middle);
                    HideBadge(__instance.fakeMiddle);
                    return;
                }

                Sprite sprite = GetSprite(kind);
                if (sprite == null || __instance.modifiedShape == null || UISettings.current == null)
                {
                    return;
                }

                int gridSize = UISettings.current.gridSize;
                int px = Mathf.Max(1, gridSize / 16);
                int badgeSize = 7 * px;
                Vector2 cornerPos = ComputeBottomRightCellPosition(__instance.modifiedShape, gridSize, badgeSize);

                PlaceBadge(__instance.middle, sprite, badgeSize, cornerPos, !hiddenWithBg);
                PlaceBadge(__instance.fakeMiddle, sprite, badgeSize, cornerPos, fakeVisible);
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicItemBadgeOverlay UpdatePinOverlayPostfix failed: " + ex);
            }
        }

        private static void HideBadge(TreeNodeRender parent)
        {
            if (parent == null || parent.gameObject == null)
            {
                return;
            }

            Transform existing = parent.gameObject.transform.Find(BadgeNodeName);
            if (existing != null)
            {
                Image img = existing.GetComponent<Image>();
                if (img != null)
                {
                    img.enabled = false;
                }
            }
        }

        private static void PlaceBadge(
            TreeNodeRender parent,
            Sprite sprite,
            int badgeSize,
            Vector2 cornerPos,
            bool visible)
        {
            if (parent == null || parent.gameObject == null)
            {
                return;
            }

            Transform existing = parent.gameObject.transform.Find(BadgeNodeName);
            TreeNodeRender badgeNode;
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

            if (badgeNode == null)
            {
                return;
            }

            badgeNode.image.sprite = sprite;
            badgeNode.image.color = Color.white;
            badgeNode.image.type = Image.Type.Simple;
            badgeNode.image.useSpriteMesh = false;
            badgeNode.image.enabled = visible;
            badgeNode.rectTransform.localScale = Vector3.one;
            badgeNode.rectTransform.sizeDelta = new Vector2(badgeSize, badgeSize);
            badgeNode.rectTransform.anchoredPosition = cornerPos;
            badgeNode.rectTransform.SetAsLastSibling();
        }

        private static BadgeKind ResolveBadgeKind(GameItem item)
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

            if (RelicStateHelper.IsRelic(item))
            {
                return ResolveQuestBadgeKind(item.identifier);
            }

            return BadgeKind.None;
        }

        private static BadgeKind ResolveQuestBadgeKind(string itemId)
        {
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
