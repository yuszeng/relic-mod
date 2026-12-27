using System;
using System.Text;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RelicArchive.Items
{
    /// <summary>
    /// 手持「遗物光谱鉴定仪」：
    /// - 支持像原版基因扫描仪（GeneScanner）一样切换开/关，开启后 Tooltip 才显示已拥有遗物的真实品质；
    /// - 拖至任意遗物（含柜台未购商品）上时，弹出克隆自原版植物分析仪（PlantAnalyserUIManager）的超科技手持大屏页面；
    /// - 对柜台货不对板的遗物支持「当场对质」，对已购假标签遗物支持「校准标签」。
    /// </summary>
    internal static class RelicScannerHelper
    {
        public const int ScannerPrice = 350;
        private const string FallbackWindowId = "relic_spectral_scanner";
        private const float WindowWidth = 460f;
        private const float WindowHeight = 320f;

        private static GameItem currentScannedItem;
        private static GameObject analyserPanel;
        private static TextMeshProUGUI titleTMP;
        private static TextMeshProUGUI row1TMP;
        private static TextMeshProUGUI row2TMP;
        private static TextMeshProUGUI row3TMP;
        private static TextMeshProUGUI row4TMP;
        private static TextMeshProUGUI footerTMP;
        private static Button confrontBtn;
        private static Button matchBtn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            currentScannedItem = null;
            analyserPanel = null;
            titleTMP = null;
            row1TMP = null;
            row2TMP = null;
            row3TMP = null;
            row4TMP = null;
            footerTMP = null;
            confrontBtn = null;
            matchBtn = null;
        }

        public static GameItem CreateScanner()
        {
            GameItem scanner = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.RelicScanner}_name", "遗物光谱鉴定仪"));

            ModContext.ApplySpriteWithFallback(
                scanner,
                RelicItemIds.RelicScanner,
                "Items/items_amenities",
                "chem_scanner",
                2,
                3);
            scanner.SetShape(new GridShapeBuilder(2, 3).SetDataFill(2, 3, 1));

            scanner.shortDescription = LocUtil.Get(
                $"item_{RelicItemIds.RelicScanner}_desc",
                "超科技便携光谱鉴定仪。开启开关后，悬停查看已购遗物时可直接显示真实品质；拖至任意遗物上可打开光谱检测屏，识破假标签并当场对质或校准标签。");
            scanner.flavorText = LocUtil.Get(
                $"item_{RelicItemIds.RelicScanner}_flavor",
                "“肉眼看包浆，光谱看骨头——再高明的仿品也藏不住同位素断层。”");
            scanner.SetGameItemType("TOOL");
            scanner.unitValue = ScannerPrice;
            scanner.EnableTag("IMPORTANT_TAG");
            scanner.EnableTag("CAN_USE_ON_NON_OWNED_TAG");
            AudioHelper.InitSmallMachine(scanner);

            scanner.mayToggleSlotItemFunc = (s, _, __) => GeneralHelper.IsItemOwned(s);
            scanner.canToggleSlotItemFunc = (s, _, __) => GeneralHelper.IsItemOwned(s);
            scanner.onToggleSlotItemFunc = (s, _, __) =>
            {
                AudioManager.Instance?.Play3("scanner_activate");
                if (s.IsTag("IS_ITEM_TOGGLE_ON_TAG"))
                {
                    s.DisableTag("IS_ITEM_TOGGLE_ON_TAG");
                }
                else
                {
                    s.EnableTag("IS_ITEM_TOGGLE_ON_TAG");
                }
                UpdateScannerSprite(s);
            };
            scanner.onLoaded = (Action<GameItem>)Delegate.Combine(scanner.onLoaded, (Action<GameItem>)UpdateScannerSprite);

            scanner.maySelectSlotItemFunc = (s, _, __) => GeneralHelper.IsItemOwned(s);
            scanner.canSelectSlotItemFunc = (s, _, __) => GeneralHelper.IsItemOwned(s);

            scanner.mayThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(
                scanner.mayThisTargetItemFunc,
                (Func<GameItem, GameItem, bool>)((s, t) => GeneralHelper.IsItemOwned(s) && RelicStateHelper.IsRelic(t)));
            scanner.canThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(
                scanner.canThisTargetItemFunc,
                (Func<GameItem, GameItem, bool>)((s, t) => GeneralHelper.IsItemOwned(s) && RelicStateHelper.IsRelic(t)));
            scanner.onThisTargetItemFunc = (Action<GameItem, GameItem>)Delegate.Combine(
                scanner.onThisTargetItemFunc,
                (Action<GameItem, GameItem>)((s, t) => ScanRelic(s, t)));

            return scanner;
        }

        private static void UpdateScannerSprite(GameItem scanner)
        {
            if (scanner == null)
            {
                return;
            }
            bool isOn = scanner.IsTag("IS_ITEM_TOGGLE_ON_TAG");
            string key = isOn ? "relic_scanner_on" : RelicItemIds.RelicScanner;
            string fallback = isOn ? "genetic_scanner_on" : "genetic_scanner";
            ModContext.ApplySpriteWithFallback(scanner, key, "Items/items_amenities", fallback, 2, 3);
            scanner.Validate();
        }

        public static void InstallPatches(Harmony harmony)
        {
            if (harmony == null)
            {
                return;
            }

            try
            {
                var getExposeMethod = AccessTools.Method(typeof(ItemFeature), nameof(ItemFeature.GetExposeDialog));
                if (getExposeMethod != null)
                {
                    harmony.Patch(
                        getExposeMethod,
                        prefix: new HarmonyMethod(typeof(RelicScannerHelper), nameof(GetExposeDialogPrefix)));
                }

                var onBoughtMethod = AccessTools.Method(
                    typeof(PlayerStore),
                    nameof(PlayerStore.OnItemBought),
                    new[] { typeof(GameItem), typeof(int) });
                if (onBoughtMethod != null)
                {
                    harmony.Patch(
                        onBoughtMethod,
                        postfix: new HarmonyMethod(typeof(RelicScannerHelper), nameof(OnItemBoughtPostfix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicScannerHelper InstallPatches failed: " + ex);
            }
        }

        public static void CloseWindow()
        {
            currentScannedItem = null;
            if (analyserPanel != null)
            {
                if (analyserPanel.activeSelf)
                {
                    analyserPanel.SetActive(false);
                    EmporiumAudioPlayer.Instance?.audioButton1?.Play();
                }
            }
            CustomUIManager.Instance?.CloseWindow(FallbackWindowId);
        }

        public static bool IsScannerOwned()
        {
            return PlayerStore.Instance != null
                && PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.RelicScanner);
        }

        public static bool IsScannerActive()
        {
            if (PlayerStore.Instance == null)
            {
                return false;
            }
            var items = PlayerStore.Instance.FindAllItem();
            if (items == null)
            {
                return false;
            }
            for (int i = 0; i < items.Count; i++)
            {
                GameItem item = items[i];
                if (item != null
                    && item.identifier == RelicItemIds.RelicScanner
                    && item.IsTag("IS_ITEM_TOGGLE_ON_TAG"))
                {
                    return true;
                }
            }
            return false;
        }

        public static void ScanRelic(GameItem scanner, GameItem target)
        {
            if (target == null || !RelicStateHelper.IsRelic(target))
            {
                return;
            }

            if (scanner != null && !scanner.IsTag("IS_ITEM_TOGGLE_ON_TAG"))
            {
                scanner.EnableTag("IS_ITEM_TOGGLE_ON_TAG");
                UpdateScannerSprite(scanner);
            }

            AudioManager.Instance?.Play3("scanner_activate");
            target.EnableTag(RelicItemIds.TagRelicScanned);

            ItemFeature feature = target.FindItemFeatureByID(RelicItemIds.TagQuality);
            if (feature != null)
            {
                feature.SetFeatureDiscovered(true);
            }

            OpenWindow(target, playSound: true);
        }

        public static bool CanConfront(GameItem target)
        {
            if (target == null || !RelicStateHelper.IsRelic(target))
            {
                return false;
            }
            if (GeneralHelper.IsItemOwned(target))
            {
                return false;
            }
            if (InspectionUIManager.IsConfrontLocked())
            {
                return false;
            }
            if (PlayerStore.Instance == null || PlayerStore.Instance.currentClientInstance == null)
            {
                return false;
            }
            if (target.IsTag("ALREADY_CONFRONTED_TAG"))
            {
                return false;
            }
            if (!RelicStateHelper.IsUnexposedDeceptiveLabel(target))
            {
                return false;
            }

            ItemFeature feature = target.FindItemFeatureByID(RelicItemIds.TagQuality);
            return feature != null && feature.CanExposeFeature();
        }

        public static bool CanMatch(GameItem target)
        {
            if (target == null || !RelicStateHelper.IsRelic(target))
            {
                return false;
            }
            if (!GeneralHelper.IsItemOwned(target))
            {
                return false;
            }
            ItemFeature feature = target.FindItemFeatureByID(RelicItemIds.TagQuality);
            return feature != null && !feature.isDisabled && !feature.IsFeatureMatch();
        }

        private static void OpenWindow(GameItem target, bool playSound)
        {
            if (target == null)
            {
                return;
            }

            currentScannedItem = target;

            if (EnsureAnalyserPanel())
            {
                RefreshAnalyserPanel(target);
                analyserPanel.SetActive(true);
                PaperPanelFocusStamp.BumpPanel(analyserPanel);
                if (playSound)
                {
                    EmporiumAudioPlayer.Instance?.audioButton1?.Play();
                }
                return;
            }

            OpenFallbackWindow(target, playSound);
        }

        private static bool EnsureAnalyserPanel()
        {
            if (analyserPanel != null)
            {
                return true;
            }

            PlantAnalyserUIManager vanilla = PlantAnalyserUIManager.Instance;
            if (vanilla == null || vanilla.UIPanel == null)
            {
                return false;
            }

            try
            {
                Transform srcRoot = vanilla.UIPanel.transform;
                analyserPanel = UnityEngine.Object.Instantiate(vanilla.UIPanel, srcRoot.parent);
                analyserPanel.name = "RelicSpectralAnalyserPanel";
                analyserPanel.SetActive(false);

                Transform dstRoot = analyserPanel.transform;
                titleTMP = FindClonedComponent<TextMeshProUGUI>(srcRoot, dstRoot, vanilla.titleTMP);
                row1TMP = FindClonedComponent<TextMeshProUGUI>(srcRoot, dstRoot, vanilla.nutrimentRangeTMP);
                row2TMP = FindClonedComponent<TextMeshProUGUI>(srcRoot, dstRoot, vanilla.nutrientUseTMP);
                row3TMP = FindClonedComponent<TextMeshProUGUI>(srcRoot, dstRoot, vanilla.waterUsageTMP);
                row4TMP = FindClonedComponent<TextMeshProUGUI>(srcRoot, dstRoot, vanilla.contaminantSensitivityTMP);
                footerTMP = FindClonedComponent<TextMeshProUGUI>(srcRoot, dstRoot, vanilla.body2TMP);

                Image gs1 = FindClonedComponent<Image>(srcRoot, dstRoot, vanilla.growthScoreImage);
                if (gs1 != null) gs1.gameObject.SetActive(false);
                Image gs2 = FindClonedComponent<Image>(srcRoot, dstRoot, vanilla.growthScoreTilledImage);
                if (gs2 != null) gs2.gameObject.SetActive(false);

                // 重绑原版关闭按钮到我们自己的 CloseWindow，避免误关原版植物分析仪
                Button[] existingBtns = analyserPanel.GetComponentsInChildren<Button>(true);
                foreach (Button btn in existingBtns)
                {
                    if (btn != null)
                    {
                        btn.onClick = new Button.ButtonClickedEvent();
                        btn.onClick.AddListener(CloseWindow);
                    }
                }

                // 将原版绿色手持分析仪机身染为超科技冰青/冷蓝风格
                TintPanelHyperTech(analyserPanel);

                // 去掉所有行内小图标，隐藏第 4 行文字（Grow Rate），并让前 3 行文字左对齐填满空间
                HideRowIcons(dstRoot);
                if (row4TMP != null)
                {
                    row4TMP.text = "";
                    row4TMP.gameObject.SetActive(false);
                    HideRow4Divider(dstRoot, row4TMP);
                }
                ShiftRowTextLeft(row1TMP);
                ShiftRowTextLeft(row2TMP);
                ShiftRowTextLeft(row3TMP);

                if (titleTMP != null)
                {
                    titleTMP.color = new Color(0.40f, 0.90f, 1.00f, 1f);
                }

                // 在底部空白区挂载原版同款「当场对质」与「校准标签」按钮
                BuildActionButtons(dstRoot);

                return titleTMP != null && row1TMP != null && row2TMP != null;
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicScannerHelper EnsureAnalyserPanel failed: " + ex);
                if (analyserPanel != null)
                {
                    UnityEngine.Object.Destroy(analyserPanel);
                    analyserPanel = null;
                }
                return false;
            }
        }

        private static void TintPanelHyperTech(GameObject root)
        {
            // 原版植物分析仪机身 Sprite 本身是橄榄绿，单纯改 Image.color 乘法混合只会变暗绿；
            // 这里按像素将原版绿色外壳与绿边框 Sprite 重着色为超科技钛蓝 + 电光冰青（保留九宫格 border 与 Point 滤波）。
            Image[] images = root.GetComponentsInChildren<Image>(true);
            var spriteCache = new System.Collections.Generic.Dictionary<Sprite, Sprite>();
            foreach (Image img in images)
            {
                if (img == null || img.GetComponent<Button>() != null)
                {
                    continue;
                }

                if (img.sprite != null)
                {
                    if (!spriteCache.TryGetValue(img.sprite, out Sprite recolored))
                    {
                        recolored = RecolorGreenSpriteToHyperTech(img.sprite);
                        spriteCache[img.sprite] = recolored;
                    }
                    if (recolored != null)
                    {
                        img.sprite = recolored;
                    }
                }
            }
        }

        private static Sprite RecolorGreenSpriteToHyperTech(Sprite source)
        {
            if (source == null || source.texture == null)
            {
                return source;
            }

            try
            {
                Rect rect = source.rect;
                int w = Mathf.RoundToInt(rect.width);
                int h = Mathf.RoundToInt(rect.height);
                if (w <= 0 || h <= 0)
                {
                    return source;
                }

                Texture2D srcTex = source.texture;
                RenderTexture tmp = RenderTexture.GetTemporary(
                    srcTex.width,
                    srcTex.height,
                    0,
                    RenderTextureFormat.ARGB32,
                    RenderTextureReadWrite.sRGB);
                Graphics.Blit(srcTex, tmp);

                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = tmp;
                Texture2D readable = new Texture2D(w, h, TextureFormat.RGBA32, false);
                readable.filterMode = FilterMode.Point;
                readable.ReadPixels(new Rect(rect.x, srcTex.height - rect.y - h, w, h), 0, 0);
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(tmp);

                Color32[] pixels = readable.GetPixels32();
                bool changed = false;
                for (int i = 0; i < pixels.Length; i++)
                {
                    Color32 p = pixels[i];
                    if (p.a == 0)
                    {
                        continue;
                    }

                    Color.RGBToHSV(p, out float hh, out float s, out float v);
                    // 原版植物分析仪外壳与边框为黄绿/橄榄绿 (hue ~ 0.16..0.46)
                    if (hh >= 0.15f && hh <= 0.46f && s >= 0.14f)
                    {
                        float newHue = v > 0.55f ? 0.53f : 0.58f; // 高光偏电光冰青，机身偏深空钛蓝
                        float newSat = v > 0.55f ? Mathf.Min(1f, s * 1.15f) : Mathf.Clamp(s * 0.95f, 0.25f, 0.78f);
                        float newVal = v > 0.55f ? Mathf.Min(1f, v * 1.08f) : v * 0.92f;
                        Color c = Color.HSVToRGB(newHue, newSat, newVal);
                        pixels[i] = new Color32(
                            (byte)Mathf.RoundToInt(c.r * 255f),
                            (byte)Mathf.RoundToInt(c.g * 255f),
                            (byte)Mathf.RoundToInt(c.b * 255f),
                            p.a);
                        changed = true;
                    }
                }

                if (!changed)
                {
                    UnityEngine.Object.Destroy(readable);
                    return source;
                }

                readable.SetPixels32(pixels);
                readable.Apply();

                Vector2 pivot = new Vector2(source.pivot.x / w, source.pivot.y / h);
                return Sprite.Create(
                    readable,
                    new Rect(0, 0, w, h),
                    pivot,
                    source.pixelsPerUnit,
                    0,
                    SpriteMeshType.FullRect,
                    source.border);
            }
            catch (Exception ex)
            {
                ModContext.Log?.Warning("RelicScannerHelper RecolorGreenSpriteToHyperTech fallback: " + ex.Message);
                return source;
            }
        }

        private static void BuildActionButtons(Transform dstRoot)
        {
            Transform host = footerTMP != null ? footerTMP.transform.parent : dstRoot;
            WaterScannerUIManager waterUI = WaterScannerUIManager.Instance;

            if (waterUI != null && waterUI.confrontButton != null)
            {
                GameObject cObj = UnityEngine.Object.Instantiate(waterUI.confrontButton.gameObject, host);
                cObj.name = "RelicConfrontButton";
                confrontBtn = cObj.GetComponent<Button>();
                confrontBtn.onClick = new Button.ButtonClickedEvent();
                confrontBtn.onClick.AddListener(() => OnConfrontClicked(currentScannedItem));
                RectTransform crt = cObj.GetComponent<RectTransform>();
                if (crt != null)
                {
                    crt.anchorMin = new Vector2(0.5f, 0f);
                    crt.anchorMax = new Vector2(0.5f, 0f);
                    crt.pivot = new Vector2(0.5f, 0f);
                    crt.anchoredPosition = new Vector2(0f, 44f);
                }
                TextMeshProUGUI cTmp = cObj.GetComponentInChildren<TextMeshProUGUI>(true);
                if (cTmp != null)
                {
                    cTmp.text = LocUtil.Get("ui_relic_scanner_btn_confront", "当场对质");
                }
                cObj.SetActive(false);
            }

            if (waterUI != null && waterUI.matchButton != null)
            {
                GameObject mObj = UnityEngine.Object.Instantiate(waterUI.matchButton.gameObject, host);
                mObj.name = "RelicMatchButton";
                matchBtn = mObj.GetComponent<Button>();
                matchBtn.onClick = new Button.ButtonClickedEvent();
                matchBtn.onClick.AddListener(() => OnMatchClicked(currentScannedItem));
                RectTransform mrt = mObj.GetComponent<RectTransform>();
                if (mrt != null)
                {
                    mrt.anchorMin = new Vector2(0.5f, 0f);
                    mrt.anchorMax = new Vector2(0.5f, 0f);
                    mrt.pivot = new Vector2(0.5f, 0f);
                    mrt.anchoredPosition = new Vector2(0f, 44f);
                }
                TextMeshProUGUI mTmp = mObj.GetComponentInChildren<TextMeshProUGUI>(true);
                if (mTmp != null)
                {
                    mTmp.text = LocUtil.Get("ui_relic_scanner_btn_match", "校准标签");
                }
                mObj.SetActive(false);
            }
        }

        private static void RefreshAnalyserPanel(GameItem target)
        {
            RelicQuality realQuality = RelicStateHelper.GetQuality(target);
            RelicQuality displayedQuality = RelicStateHelper.GetDisplayedQuality(target);
            int agingNights = RelicStateHelper.GetAgingNights(target);
            bool isTopTier = RelicCatalog.TryGetRelic(target.identifier, out RelicDefinition def) && RelicStateHelper.IsTopTier(def);
            bool isMismatch = RelicStateHelper.IsUnexposedDeceptiveLabel(target);
            bool isAuthentic = realQuality != RelicQuality.Counterfeit;

            string labeledText = FormatQualityWithMod(displayedQuality, isTopTier && displayedQuality != RelicQuality.Counterfeit);
            string testedText = FormatQualityWithMod(realQuality, isTopTier && realQuality != RelicQuality.Counterfeit);
            string authText = isAuthentic
                ? LocUtil.Get("tt_relic_auth_genuine", "真品")
                : LocUtil.Get("tt_relic_auth_counterfeit", "仿制");

            if (titleTMP != null)
            {
                titleTMP.text = target.GetDisplayName();
            }

            if (row1TMP != null)
            {
                if (def != null)
                {
                    string catText = def.Category == RelicCategory.TechIce
                        ? LocUtil.Get("cat_tech_ice", "寒星遗迹")
                        : LocUtil.Get("cat_hist_earth", "地脉遗迹");
                    string tierText = GetTierLabel(def.Tier);
                    row1TMP.text = $"{catText} · {tierText}";
                }
                else
                {
                    row1TMP.text = "";
                }
            }

            if (row2TMP != null)
            {
                row2TMP.text = LocUtil.Format("ui_relic_scanner_labeled", "标签: {0}", labeledText);
            }

            if (row3TMP != null)
            {
                row3TMP.text = "<color=#66E5FF>" + LocUtil.Format("ui_relic_scanner_tested", "实测: {0} · {1}", testedText, authText) + "</color>";
            }

            if (footerTMP != null)
            {
                if (isMismatch)
                {
                    int realMod = RelicBalance.GetQualityMultiplierPercent(realQuality);
                    int fakeMod = RelicBalance.GetQualityMultiplierPercent(displayedQuality);
                    footerTMP.text = realMod < fakeMod
                        ? "<color=#FF6B6B>" + LocUtil.Get("ui_relic_scanner_verdict_scam", "警告：伪造标签（低于标签）") + "</color>"
                        : "<color=#6BCB77>" + LocUtil.Get("ui_relic_scanner_verdict_higher", "提示：实测高于标签") + "</color>";
                }
                else
                {
                    footerTMP.text = "<color=#6BCB77>" + LocUtil.Get("ui_relic_scanner_verdict_match", "检测通过：与标签一致") + "</color>";
                }
            }

            if (confrontBtn != null)
            {
                confrontBtn.gameObject.SetActive(CanConfront(target));
            }
            if (matchBtn != null)
            {
                matchBtn.gameObject.SetActive(CanMatch(target));
            }
        }

        private static void HideRowIcons(Transform dstRoot)
        {
            Image[] imgs = dstRoot.GetComponentsInChildren<Image>(true);
            foreach (Image img in imgs)
            {
                if (img == null || img.GetComponent<Button>() != null)
                {
                    continue;
                }
                Rect r = img.rectTransform.rect;
                // 隐藏所有行内近似正方形的小图标（不触碰外框、背景与分隔线）
                if (r.width >= 10f && r.width <= 64f && r.height >= 10f && r.height <= 64f && Mathf.Abs(r.width - r.height) <= 10f)
                {
                    img.gameObject.SetActive(false);
                }
            }
        }

        private static void HideRow4Divider(Transform dstRoot, TextMeshProUGUI row4)
        {
            if (dstRoot == null || row4 == null)
            {
                return;
            }
            float row4Y = row4.rectTransform.position.y;
            Image lowestDividerBelowRow4 = null;
            float bestDist = float.MaxValue;
            Image[] imgs = dstRoot.GetComponentsInChildren<Image>(true);
            foreach (Image img in imgs)
            {
                if (img == null || !img.gameObject.activeSelf)
                {
                    continue;
                }
                Rect r = img.rectTransform.rect;
                if (r.height <= 10f && r.width >= 100f)
                {
                    float dy = row4Y - img.rectTransform.position.y;
                    if (dy >= -25f && dy < bestDist)
                    {
                        bestDist = dy;
                        lowestDividerBelowRow4 = img;
                    }
                }
            }
            if (lowestDividerBelowRow4 != null)
            {
                lowestDividerBelowRow4.gameObject.SetActive(false);
            }
        }

        private static void ShiftRowTextLeft(TextMeshProUGUI tmp)
        {
            if (tmp == null)
            {
                return;
            }
            RectTransform rt = tmp.rectTransform;
            if (rt != null)
            {
                rt.offsetMin = new Vector2(rt.offsetMin.x - 44f, rt.offsetMin.y);
            }
        }

        private static T FindClonedComponent<T>(Transform srcRoot, Transform dstRoot, Component srcComp) where T : Component
        {
            if (srcComp == null)
            {
                return null;
            }
            string path = GetRelativePath(srcRoot, srcComp.transform);
            if (path == null)
            {
                return null;
            }
            Transform found = path.Length == 0 ? dstRoot : dstRoot.Find(path);
            return found != null ? found.GetComponent<T>() : null;
        }

        private static string GetRelativePath(Transform root, Transform child)
        {
            if (root == null || child == null)
            {
                return null;
            }
            if (child == root)
            {
                return "";
            }
            StringBuilder sb = new StringBuilder();
            Transform cur = child;
            while (cur != null && cur != root)
            {
                if (sb.Length > 0)
                {
                    sb.Insert(0, '/');
                }
                sb.Insert(0, cur.name);
                cur = cur.parent;
            }
            return cur == root ? sb.ToString() : null;
        }

        private static void OpenFallbackWindow(GameItem target, bool playSound)
        {
            if (target == null || CustomUIManager.Instance == null)
            {
                return;
            }

            CustomUIWindow existing = CustomUIManager.Instance.GetWindow(FallbackWindowId);
            bool wasAlive = existing?.IsAlive ?? false;
            Vector2? prevPos = wasAlive ? new Vector2?(existing.Rect.anchoredPosition) : null;

            string title = LocUtil.Get("ui_relic_scanner_title", "遗物光谱鉴定仪");
            CustomUIBuilder builder = CustomUIManager.Instance.CreateWindow(
                FallbackWindowId,
                title,
                "overlay",
                style: CustomUIManager.Style.Machinery);
            builder.SetSize(WindowWidth, WindowHeight)
                .SetDraggable(draggable: true)
                .SetCloseOnEscape()
                .OnClose(() => currentScannedItem = null);

            currentScannedItem = target;

            RelicQuality realQuality = RelicStateHelper.GetQuality(target);
            RelicQuality displayedQuality = RelicStateHelper.GetDisplayedQuality(target);
            int agingNights = RelicStateHelper.GetAgingNights(target);
            bool isTopTier = RelicCatalog.TryGetRelic(target.identifier, out RelicDefinition def) && RelicStateHelper.IsTopTier(def);
            bool isMismatch = RelicStateHelper.IsUnexposedDeceptiveLabel(target);
            bool isAuthentic = realQuality != RelicQuality.Counterfeit;

            string itemName = target.GetDisplayName();
            string labeledText = FormatQualityWithMod(displayedQuality, isTopTier && displayedQuality != RelicQuality.Counterfeit);
            string testedText = FormatQualityWithMod(realQuality, isTopTier && realQuality != RelicQuality.Counterfeit);
            string authText = isAuthentic
                ? LocUtil.Get("tt_relic_auth_genuine", "真品")
                : LocUtil.Get("tt_relic_auth_counterfeit", "仿制");

            builder.BeginRow(10f, TextAnchor.MiddleLeft);
            if (ModContext.TryGetModSprite(target.identifier, out Sprite icon) && icon != null)
            {
                builder.AddImage(icon, 44f, 44f);
            }
            builder.AddHeader("<color=#66E5FF>" + itemName + "</color>");
            builder.End();
            builder.AddSeparator();

            if (def != null)
            {
                string catText = def.Category == RelicCategory.TechIce
                    ? LocUtil.Get("cat_tech_ice", "寒星遗迹")
                    : LocUtil.Get("cat_hist_earth", "地脉遗迹");
                string tierText = GetTierLabel(def.Tier);
                builder.AddLabel("<color=#9EE7FF>" + LocUtil.Format("tt_relic_meta", "分类: {0} | 档次: {1}", catText, tierText) + "</color>");
            }

            builder.AddLabel(LocUtil.Format("ui_relic_scanner_labeled", "标签标称: {0}", labeledText));
            builder.AddLabel("<color=#66E5FF>" + LocUtil.Format("ui_relic_scanner_tested", "光谱实测: {0}（{1}）", testedText, authText) + "</color>");

            if (agingNights > 0)
            {
                builder.AddLabel("<color=#B8E994>" + LocUtil.Format("ui_relic_scanner_aging", "做旧层析: {0} 晚", agingNights) + "</color>");
            }

            builder.AddSeparator();

            if (isMismatch)
            {
                int realMod = RelicBalance.GetQualityMultiplierPercent(realQuality);
                int fakeMod = RelicBalance.GetQualityMultiplierPercent(displayedQuality);
                if (realMod < fakeMod)
                {
                    builder.AddLabel("<color=#FF6B6B>" + LocUtil.Get(
                        "ui_relic_scanner_verdict_scam",
                        "警告：检测到伪造标签！实测品质低于标称。") + "</color>");
                }
                else
                {
                    builder.AddLabel("<color=#6BCB77>" + LocUtil.Get(
                        "ui_relic_scanner_verdict_higher",
                        "提示：实测品质高于标称标签。") + "</color>");
                }
            }
            else
            {
                builder.AddLabel("<color=#6BCB77>" + LocUtil.Get(
                    "ui_relic_scanner_verdict_match",
                    "检测通过：实测品质与标称一致。") + "</color>");
            }

            builder.BeginRow(8f, TextAnchor.MiddleLeft);
            if (CanConfront(target))
            {
                builder.AddButton(
                    LocUtil.Get("ui_relic_scanner_btn_confront", "当场对质"),
                    () => OnConfrontClicked(target));
            }
            if (CanMatch(target))
            {
                builder.AddButton(
                    LocUtil.Get("ui_relic_scanner_btn_match", "校准标签"),
                    () => OnMatchClicked(target));
            }
            builder.AddButton(
                LocUtil.Get("ui_relic_scanner_btn_close", "关闭"),
                CloseWindow);
            builder.End();

            if (prevPos.HasValue)
            {
                builder.SetPosition(prevPos.Value);
            }
            else
            {
                builder.Center();
            }

            builder.Show();

            if (playSound)
            {
                EmporiumAudioPlayer.Instance?.audioButton2?.Play();
            }
        }

        private static void OnConfrontClicked(GameItem target)
        {
            if (target == null || !CanConfront(target))
            {
                return;
            }

            ItemFeature feature = target.FindItemFeatureByID(RelicItemIds.TagQuality);
            if (feature == null)
            {
                return;
            }

            RelicQuality realQuality = RelicStateHelper.GetQuality(target);
            RelicQuality fakeQuality = RelicStateHelper.GetDisplayedQuality(target);
            bool isDowngrade = RelicBalance.GetQualityMultiplierPercent(realQuality) < RelicBalance.GetQualityMultiplierPercent(fakeQuality);

            // 立即锁定并揭穿，防止对话启动前连点按钮重复触发对质折扣
            target.EnableTag("ALREADY_CONFRONTED_TAG");
            ExposeRelicFeature(target, feature, isDowngrade);
            if (isDowngrade)
            {
                InspectableHelper.OnConfrontSuccess(target);
            }
            else if (PlayerStore.Instance?.currentClientInstance != null)
            {
                StoreReputation.ModReputation(
                    PlayerStore.Instance.currentClientInstance.GetClientBlueprint().clientFaction,
                    3);
            }

            Dialogue dialogue = BuildConfrontDialogue(target, feature, applyEffectsInStartAction: false);
            if (dialogue != null && DialogUIManager.Instance != null)
            {
                DialogUIManager.Instance.StartDialogue(dialogue);
            }

            NegociationUIManager.Instance?.RefreshUI();
            OpenWindow(target, playSound: false);
        }

        private static void OnMatchClicked(GameItem target)
        {
            if (target == null || !CanMatch(target))
            {
                return;
            }

            RelicStateHelper.MatchQualityLabelToReal(target);
            EmporiumAudioPlayer.Instance?.audioLabeler?.Play();
            OpenWindow(target, playSound: false);
        }

        public static Dialogue BuildConfrontDialogue(GameItem target, ItemFeature feature, bool applyEffectsInStartAction = true)
        {
            if (target == null || feature == null)
            {
                return null;
            }

            RelicQuality realQuality = RelicStateHelper.GetQuality(target);
            RelicQuality fakeQuality = RelicStateHelper.GetDisplayedQuality(target);
            int realMod = RelicBalance.GetQualityMultiplierPercent(realQuality);
            int fakeMod = RelicBalance.GetQualityMultiplierPercent(fakeQuality);

            Dialogue dialogue = new Dialogue();
            if (realMod > fakeMod)
            {
                if (applyEffectsInStartAction)
                {
                    dialogue.SetStartAction(delegate
                    {
                        if (PlayerStore.Instance?.currentClientInstance != null)
                        {
                            StoreReputation.ModReputation(
                                PlayerStore.Instance.currentClientInstance.GetClientBlueprint().clientFaction,
                                3);
                        }
                        ExposeRelicFeature(target, feature, isDowngrade: false);
                    });
                }
                dialogue.SetText("PLAYER", LocUtil.Get("dlg_relic_confront_higher_player", "我刚用光谱仪扫过了，这件遗物的实际成色比你标的还要好。"))
                    .NextDialogue()
                    .SetText("CLIENT", LocUtil.Get("dlg_relic_confront_higher_client", "真的假的？老板你可真够实在的，谢啦！"));
                return dialogue;
            }

            string playerLine = realQuality == RelicQuality.Counterfeit
                ? LocUtil.Get("dlg_relic_confront_fake_player", "光谱读数不会说谎——这根本是件仿制品，你却贴着真品标签卖给我？")
                : LocUtil.Get("dlg_relic_confront_damaged_player", "鉴定仪扫出来了，这件遗物内部早已残缺受损，根本不是你标的成色。");

            string clientLine = realQuality == RelicQuality.Counterfeit
                ? LocUtil.Get("dlg_relic_confront_fake_client", "呃……行吧行吧，算你眼尖！按实价算，我再给你让点利总行了吧！")
                : LocUtil.Get("dlg_relic_confront_damaged_client", "啧，你这家伙还带光谱仪……成，按真实品相重新算价。");

            if (applyEffectsInStartAction)
            {
                dialogue.SetStartAction(delegate
                {
                    ExposeRelicFeature(target, feature, isDowngrade: true);
                });
            }
            dialogue.SetText("PLAYER", playerLine)
                .NextDialogue()
                .SetText("CLIENT", clientLine);
            return dialogue;
        }

        private static void ExposeRelicFeature(GameItem target, ItemFeature feature, bool isDowngrade)
        {
            feature.ExposeFeature(lowkey: false, playBad: isDowngrade);
            RelicStateHelper.SyncContrabandVisibility(target, RelicStateHelper.GetQuality(target));
            target.SyncModifiedState();
            NegociationUIManager.Instance?.RefreshUI();
        }

        private static bool GetExposeDialogPrefix(ItemFeature __instance, ref Dialogue __result)
        {
            if (__instance == null || !string.Equals(__instance.category, RelicStateHelper.QualityFeatureCategory, StringComparison.Ordinal))
            {
                return true;
            }

            GameItem parent = __instance.GetParentItem();
            if (parent == null || !RelicStateHelper.IsRelic(parent))
            {
                return true;
            }

            __result = BuildConfrontDialogue(parent, __instance);
            return false;
        }

        private static void OnItemBoughtPostfix(GameItem gameItem)
        {
            GameItem item = gameItem;
            if (item == null || !RelicStateHelper.IsRelic(item))
            {
                return;
            }

            // 玩家买下遗物后，按真实品质恢复违禁品状态；若窗口正显示该物品则同步刷新
            RelicStateHelper.SyncContrabandVisibility(item, RelicStateHelper.GetQuality(item));
            item.SyncModifiedState();
            if (currentScannedItem == item)
            {
                if (analyserPanel != null && analyserPanel.activeSelf)
                {
                    RefreshAnalyserPanel(item);
                }
                else if (CustomUIManager.Instance != null && CustomUIManager.Instance.IsOpen(FallbackWindowId))
                {
                    OpenFallbackWindow(item, playSound: false);
                }
            }
        }

        private static string FormatQualityWithMod(RelicQuality quality, bool topGenuine)
        {
            if (topGenuine)
            {
                return LocUtil.Get("tt_relic_auth_genuine", "真品");
            }

            string name;
            switch (quality)
            {
                case RelicQuality.Damaged:
                    name = LocUtil.Get("labeler_relic_quality_damaged", "残缺");
                    break;
                case RelicQuality.Counterfeit:
                    name = LocUtil.Get("labeler_relic_quality_counterfeit", "仿制");
                    break;
                case RelicQuality.Perfect:
                    name = LocUtil.Get("labeler_relic_quality_perfect", "完美");
                    break;
                default:
                    name = LocUtil.Get("labeler_relic_quality_normal", "普通");
                    break;
            }

            int mod = RelicBalance.GetQualityMultiplierPercent(quality) - 100;
            if (mod == 0)
            {
                return name;
            }
            string sign = mod > 0 ? "+" : "";
            return $"{name} ({sign}{mod}%)";
        }

        private static string GetTierLabel(RelicTier tier)
        {
            switch (tier)
            {
                case RelicTier.Low: return LocUtil.Get("tier_low", "普通");
                case RelicTier.Mid: return LocUtil.Get("tier_mid", "精良");
                case RelicTier.High: return LocUtil.Get("tier_high", "珍稀");
                case RelicTier.Top: return LocUtil.Get("tier_top", "传世");
                default: return tier.ToString();
            }
        }
    }
}
