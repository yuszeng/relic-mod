using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;

namespace RelicArchive.Items
{
    /// <summary>
    /// 动态渲染「遗物收藏图鉴」：
    /// 每次打开图鉴时动态检测 RelicCollectionTracker 的解锁状态，
    /// 未解锁的遗物仅显示黑色轮廓（PaperElementData.silhouette = true）与「???」提示。
    /// </summary>
    internal static class RelicEncyclopediaService
    {
        private const string EncyclopediaFullId = "relic_archive:relic_encyclopedia";
        private const string SpritePrefix = "relic_archive:";
        private const int RelicsPerPage = 4;

        private static PaperBookData cachedTemplate;

        public static void InstallPatches(Harmony harmony)
        {
            ModHook.OnGameLoadedLate -= RefreshEntryData;
            ModHook.OnGameLoadedLate += RefreshEntryData;
            RefreshEntryData();
        }

        public static void RefreshEntryData()
        {
            try
            {
                PaperBookRegistry.Entry entry = PaperBookRegistry.Resolve(EncyclopediaFullId);
                if (entry == null || entry.data == null)
                {
                    return;
                }

                if (cachedTemplate == null)
                {
                    cachedTemplate = entry.data.Clone();
                }

                if (entry.open != null && entry.open.IsAlive)
                {
                    entry.open.Close();
                    entry.open = null;
                }

                PaperBookData dynamicData = cachedTemplate.Clone();
                ApplyDynamicCollectionState(dynamicData);
                entry.data = dynamicData;
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicEncyclopediaService RefreshEntryData failed: " + ex);
            }
        }

        private static void ApplyDynamicCollectionState(PaperBookData data)
        {
            if (data?.pages == null || data.pages.Count == 0)
            {
                return;
            }

            PaperPageData coverPage = FindCoverPage(data.pages);
            PaperPageData specialPage = FindSpecialPage(data.pages, coverPage);

            var iceRelics = new List<RelicDefinition>();
            var earthRelics = new List<RelicDefinition>();
            var brokerRelics = new List<RelicDefinition>();
            for (int i = 0; i < RelicCatalog.Relics.Count; i++)
            {
                RelicDefinition def = RelicCatalog.Relics[i];
                if (def == null)
                {
                    continue;
                }
                if (def.BrokerExclusive)
                {
                    brokerRelics.Add(def);
                }
                else if (def.Category == RelicCategory.TechIce)
                {
                    iceRelics.Add(def);
                }
                else
                {
                    earthRelics.Add(def);
                }
            }

            List<PaperPageData> icePages = BuildCategoryPages(iceRelics, RelicCategory.TechIce);
            List<PaperPageData> earthPages = BuildCategoryPages(earthRelics, RelicCategory.HistoryEarth);
            PaperPageData brokerPage = BuildBrokerExclusivePage(brokerRelics);

            int total = RelicCatalog.Relics.Count;
            int unlockedCount = RelicCollectionTracker.CountUnlocked(RelicCatalog.Relics);
            int specialTotal = 4;
            int specialUnlocked = (RelicCollectionTracker.IsUnlocked(RelicItemIds.ChargerMachine) ? 1 : 0)
                + (RelicCollectionTracker.IsUnlocked(RelicItemIds.FurnaceMachine) ? 1 : 0)
                + (RelicCollectionTracker.IsUnlocked(RelicItemIds.BatteryPackerMachine) ? 1 : 0)
                + (RelicCollectionTracker.IsUnlocked(RelicItemIds.LeylineInfuserMachine) ? 1 : 0);

            data.pages.Clear();
            if (coverPage != null)
            {
                UpdateCoverPage(coverPage, unlockedCount, total, specialUnlocked, specialTotal, iceRelics.Count, icePages.Count, earthRelics.Count, earthPages.Count, brokerRelics.Count);
                data.pages.Add(coverPage);
            }

            data.pages.AddRange(icePages);
            data.pages.AddRange(earthPages);
            if (brokerPage != null)
            {
                data.pages.Add(brokerPage);
            }

            if (specialPage != null)
            {
                ApplyPageSilhouetteState(specialPage);
                data.pages.Add(specialPage);
            }
        }

        private static PaperPageData FindCoverPage(List<PaperPageData> pages)
        {
            for (int i = 0; i < pages.Count; i++)
            {
                PaperPageData page = pages[i];
                if (page?.elements == null)
                {
                    continue;
                }
                for (int j = 0; j < page.elements.Count; j++)
                {
                    if (page.elements[j]?.id == "encyclopedia_progress")
                    {
                        return page;
                    }
                }
            }
            return pages[0];
        }

        private static PaperPageData FindSpecialPage(List<PaperPageData> pages, PaperPageData coverPage)
        {
            for (int i = pages.Count - 1; i >= 0; i--)
            {
                PaperPageData page = pages[i];
                if (page == null || page == coverPage || page.elements == null)
                {
                    continue;
                }
                for (int j = 0; j < page.elements.Count; j++)
                {
                    PaperElementData el = page.elements[j];
                    if (el != null && (el.loc == "enc_p10_header"
                        || el.sprite == SpritePrefix + RelicItemIds.ChargerMachine
                        || el.sprite == SpritePrefix + RelicItemIds.FurnaceMachine))
                    {
                        return page;
                    }
                }
            }
            return null;
        }

        private static void UpdateCoverPage(
            PaperPageData coverPage,
            int unlockedCount,
            int total,
            int specialUnlocked,
            int specialTotal,
            int iceCount,
            int icePageCount,
            int earthCount,
            int earthPageCount,
            int brokerCount)
        {
            if (coverPage?.elements == null)
            {
                return;
            }

            int iceStart = 2;
            int iceEnd = iceStart + Math.Max(1, icePageCount) - 1;
            int earthStart = iceEnd + 1;
            int earthEnd = earthStart + Math.Max(1, earthPageCount) - 1;
            int brokerPageNum = brokerCount > 0 ? earthEnd + 1 : earthEnd;
            int specialPageNum = brokerPageNum + 1;
            string iceCatName = LocUtil.Get("cat_tech_ice", "寒星遗迹");
            string earthCatName = LocUtil.Get("cat_history_earth", "地脉遗迹");

            for (int i = 0; i < coverPage.elements.Count; i++)
            {
                PaperElementData el = coverPage.elements[i];
                if (el != null && el.id == "encyclopedia_progress")
                {
                    el.loc = null;
                    string brokerLine = brokerCount > 0
                        ? "\n" + LocUtil.Format(
                            "encyclopedia_cover_broker_page",
                            "第 {0} 页　地下赌石秘藏（{1} 件暗标孤品）",
                            brokerPageNum,
                            brokerCount)
                        : string.Empty;
                    // 封面进度与页码随收录状态动态变化，必须走 CSV，避免韩语等第三方语言被中英硬编码覆盖。
                    el.text = LocUtil.Format(
                            "encyclopedia_cover_progress",
                            "已收录遗物：{0} / {1}　|　特殊装置：{2} / {3}",
                            unlockedCount,
                            total,
                            specialUnlocked,
                            specialTotal)
                        + "\n\n"
                        + LocUtil.Format(
                            "encyclopedia_cover_ice_pages",
                            "第 {0}～{1} 页　{2}（{3} 件科技遗物）",
                            iceStart,
                            iceEnd,
                            iceCatName,
                            iceCount)
                        + "\n"
                        + LocUtil.Format(
                            "encyclopedia_cover_earth_pages",
                            "第 {0}～{1} 页　{2}（{3} 件历史收藏）",
                            earthStart,
                            earthEnd,
                            earthCatName,
                            earthCount)
                        + brokerLine
                        + "\n"
                        + LocUtil.Format(
                            "encyclopedia_cover_special_page",
                            "第 {0} 页　特殊古代装置（充能炉 / 熔炉 / 封装机 / 注能仪）",
                            specialPageNum)
                        + "\n\n"
                        + LocUtil.Get(
                            "encyclopedia_cover_hint",
                            "未收录的条目仅显示轮廓，通过遗物切开机或地下切石掮客获得后自动解锁。");
                    break;
                }
            }
        }

        private static PaperPageData BuildBrokerExclusivePage(List<RelicDefinition> brokerRelics)
        {
            if (brokerRelics == null || brokerRelics.Count == 0)
            {
                return null;
            }

            string headerText = LocUtil.Get("enc_broker_header", "地下赌石秘藏");
            string subtitleText = LocUtil.Get("enc_broker_subtitle", "仅于地下切石掮客（9808）高阶暗标局现世的稀世孤品（不可仿制）");
            var page = new PaperPageData
            {
                name = headerText,
                elements = new List<PaperElementData>()
            };

            page.elements.Add(new PaperElementData
            {
                x = 23f,
                y = 30f,
                w = 268f,
                h = 22f,
                autoHeight = false,
                fontSize = 15f,
                align = "left",
                style = "header",
                text = headerText
            });

            page.elements.Add(new PaperElementData
            {
                x = 23f,
                y = 54f,
                w = 268f,
                h = 18f,
                autoHeight = false,
                fontSize = 8.4f,
                align = "left",
                style = "caption",
                text = subtitleText
            });

            for (int i = 0; i < brokerRelics.Count; i++)
            {
                RelicDefinition def = brokerRelics[i];
                bool unlocked = RelicCollectionTracker.IsUnlocked(def.Id);
                float yBase = 84f + i * 136f;

                page.elements.Add(new PaperElementData
                {
                    type = "image",
                    x = 23f,
                    y = yBase + 6f,
                    w = 54f,
                    h = 54f,
                    sprite = SpritePrefix + def.Id,
                    fit = "fit",
                    silhouette = !unlocked
                });

                string titleText = unlocked
                    ? ResolveRelicTitle(def)
                    : LocUtil.Get("encyclopedia_locked_title", "???　[未收录]");
                string descText = unlocked
                    ? ResolveRelicDesc(def)
                    : LocUtil.Get(
                        "enc_broker_locked_desc",
                        "尚未在地下切石掮客（9808）高阶暗标局开出此孤品。\n预约高阶暗标场并在第二刀开出天糊即可解锁此条目。");

                page.elements.Add(new PaperElementData
                {
                    x = 84f,
                    y = yBase,
                    w = 207f,
                    h = 18f,
                    autoHeight = false,
                    fontSize = 11f,
                    align = "left",
                    style = "subheader",
                    text = titleText
                });

                page.elements.Add(new PaperElementData
                {
                    x = 84f,
                    y = yBase + 22f,
                    w = 207f,
                    h = 98f,
                    autoHeight = false,
                    fontSize = 8.6f,
                    align = "left",
                    text = descText
                });
            }

            return page;
        }

        private static List<PaperPageData> BuildCategoryPages(List<RelicDefinition> relics, RelicCategory category)
        {
            var pages = new List<PaperPageData>();
            if (relics == null || relics.Count == 0)
            {
                return pages;
            }

            int totalPages = (relics.Count + RelicsPerPage - 1) / RelicsPerPage;
            string catName = category == RelicCategory.TechIce
                ? LocUtil.Get("cat_tech_ice", "寒星遗迹")
                : LocUtil.Get("cat_history_earth", "地脉遗迹");

            for (int pageIdx = 0; pageIdx < totalPages; pageIdx++)
            {
                int pageNumInCat = pageIdx + 1;
                string headerText = ResolveCategoryPageHeader(category, catName, pageNumInCat, totalPages);
                var page = new PaperPageData
                {
                    name = $"{catName} {pageNumInCat}",
                    elements = new List<PaperElementData>()
                };

                page.elements.Add(new PaperElementData
                {
                    x = 23f,
                    y = 30f,
                    w = 268f,
                    h = 22f,
                    autoHeight = false,
                    fontSize = 15f,
                    align = "left",
                    style = "header",
                    text = headerText
                });

                int start = pageIdx * RelicsPerPage;
                int end = Math.Min(relics.Count, start + RelicsPerPage);
                for (int i = start; i < end; i++)
                {
                    int slot = i - start;
                    float yOffset = slot * 76f;
                    RelicDefinition def = relics[i];
                    bool unlocked = RelicCollectionTracker.IsUnlocked(def.Id);

                    page.elements.Add(new PaperElementData
                    {
                        type = "image",
                        x = 23f,
                        y = 66f + yOffset,
                        w = 38f,
                        h = 38f,
                        sprite = SpritePrefix + def.Id,
                        fit = "fit",
                        silhouette = !unlocked
                    });

                    string titleText;
                    string descText;
                    if (!unlocked)
                    {
                        titleText = LocUtil.Get("encyclopedia_locked_title", "???　[未收录]");
                        descText = LocUtil.Get(
                            "encyclopedia_locked_desc",
                            "尚未从封存块中切出此遗物。\n请通过遗物切开机开启对应文明的封存块以解锁此条目。");
                    }
                    else
                    {
                        titleText = ResolveRelicTitle(def);
                        descText = ResolveRelicDesc(def);
                    }

                    page.elements.Add(new PaperElementData
                    {
                        x = 68f,
                        y = 60f + yOffset,
                        w = 223f,
                        h = 16f,
                        autoHeight = false,
                        fontSize = 10.5f,
                        align = "left",
                        style = "subheader",
                        text = titleText
                    });

                    page.elements.Add(new PaperElementData
                    {
                        x = 68f,
                        y = 77f + yOffset,
                        w = 223f,
                        h = 54f,
                        autoHeight = false,
                        fontSize = 8.3f,
                        align = "left",
                        text = descText
                    });
                }

                pages.Add(page);
            }

            return pages;
        }

        private static string ResolveCategoryPageHeader(RelicCategory category, string catName, int pageNumInCat, int totalPages)
        {
            if (pageNumInCat <= 4)
            {
                string legacyLocKey = category == RelicCategory.TechIce
                    ? $"enc_p{1 + pageNumInCat}_header"
                    : $"enc_p{5 + pageNumInCat}_header";
                string legacy = LocUtil.Get(legacyLocKey, null);
                if (!string.IsNullOrEmpty(legacy))
                {
                    return legacy;
                }
            }
            return $"{catName} ({pageNumInCat}/{totalPages})";
        }

        private static string ResolveRelicTitle(RelicDefinition def)
        {
            string title = LocUtil.Get($"enc_{def.Id}_title", null);
            if (!string.IsNullOrEmpty(title))
            {
                return title;
            }
            string itemName = LocUtil.Get($"item_{def.Id}_name", def.Id);
            string tierLabel = GetTierLabel(def.Tier);
            return $"{itemName}　[{tierLabel}]";
        }

        private static string ResolveRelicDesc(RelicDefinition def)
        {
            string desc = LocUtil.Get($"enc_{def.Id}_desc", null);
            if (!string.IsNullOrEmpty(desc))
            {
                return desc;
            }
            return LocUtil.Get($"item_{def.Id}_desc", string.Empty);
        }

        private static string GetTierLabel(RelicTier tier)
        {
            switch (tier)
            {
                case RelicTier.Low: return LocUtil.Get("tier_low", "凡品");
                case RelicTier.Mid: return LocUtil.Get("tier_mid", "精良");
                case RelicTier.High: return LocUtil.Get("tier_high", "珍稀");
                case RelicTier.Top: return LocUtil.Get("tier_top", "传世");
                default: return string.Empty;
            }
        }

        private static void ApplyPageSilhouetteState(PaperPageData page)
        {
            if (page?.elements == null)
            {
                return;
            }

            for (int i = 0; i < page.elements.Count; i++)
            {
                PaperElementData el = page.elements[i];
                if (el == null || !el.IsImage || string.IsNullOrEmpty(el.sprite) || !el.sprite.StartsWith(SpritePrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                string spriteId = el.sprite.Substring(SpritePrefix.Length);
                if (!IsCollectibleSprite(spriteId))
                {
                    continue;
                }

                bool unlocked = RelicCollectionTracker.IsUnlocked(spriteId);
                el.silhouette = !unlocked;

                if (!unlocked)
                {
                    if (i + 1 < page.elements.Count && page.elements[i + 1] != null && page.elements[i + 1].IsText)
                    {
                        page.elements[i + 1].loc = "encyclopedia_locked_title";
                        page.elements[i + 1].text = LocUtil.Get("encyclopedia_locked_title", "???　[未收录]");
                    }
                    if (i + 2 < page.elements.Count && page.elements[i + 2] != null && page.elements[i + 2].IsText)
                    {
                        page.elements[i + 2].loc = "encyclopedia_locked_desc";
                        page.elements[i + 2].text = LocUtil.Get(
                            "encyclopedia_locked_desc",
                            "尚未从封存块中切出此遗物。\n请通过遗物切开机开启对应文明的封存块以解锁此条目。");
                    }
                }
            }
        }

        private static bool IsCollectibleSprite(string spriteId)
        {
            if (string.IsNullOrEmpty(spriteId))
            {
                return false;
            }
            return RelicCatalog.TryGetRelic(spriteId, out _)
                || spriteId == RelicItemIds.ChargerMachine
                || spriteId == RelicItemIds.FurnaceMachine
                || spriteId == RelicItemIds.BatteryPackerMachine
                || spriteId == RelicItemIds.LeylineInfuserMachine;
        }
    }
}
