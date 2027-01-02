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
        private const string ClaimRewardActionId = "claim_encyclopedia_reward";
        private const string FullRewardClaimedKey = "encyclopedia_full_reward_claimed";
        private const int FullCollectionReward = 8888;
        private const int RelicsPerPage = 4;

        private static PaperBookData cachedTemplate;

        public static void InstallPatches(Harmony harmony)
        {
            ModHook.OnGameLoadedLate -= RefreshEntryData;
            ModHook.OnGameLoadedLate += RefreshEntryData;
            ModHook.OnPaperOpened -= OnPaperOpened;
            ModHook.OnPaperOpened += OnPaperOpened;
            RefreshEntryData();
        }

        private static void OnPaperOpened(string fullId, PaperUI ui)
        {
            if (fullId != EncyclopediaFullId || ui == null)
            {
                return;
            }
            try
            {
                ui.OnAction(ClaimRewardActionId, ClaimFullCollectionReward);
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicEncyclopediaService OnPaperOpened failed: " + ex);
            }
        }

        private static void ClaimFullCollectionReward()
        {
            int total = RelicCatalog.Relics.Count;
            int unlockedCount = RelicCollectionTracker.CountUnlocked(RelicCatalog.Relics);
            int specialTotal = SpecialEntryIds.Length;
            int specialUnlocked = CountSpecialUnlocked();
            if (unlockedCount + specialUnlocked < total + specialTotal)
            {
                return;
            }
            if (RelicSaveData.GetBool(FullRewardClaimedKey, false))
            {
                return;
            }
            RelicSaveData.SetBool(FullRewardClaimedKey, true);
            PlayerStore.Instance?.PayMoney(-FullCollectionReward, playRegisterSound: true);
            StoreUIManager.Instance?.Notify(LocUtil.Format("msg_encyclopedia_reward_claimed", null, FullCollectionReward));
            RefreshEntryData();
        }

        private static readonly string[] SpecialEntryIds =
        {
            RelicItemIds.ChargerMachine,
            RelicItemIds.FurnaceMachine,
            RelicItemIds.LeylineInfuserMachine,
            RelicItemIds.HydroponicMachine,
            RelicItemIds.AncientFoldingBox,
            RelicItemIds.AncientScapegoatDoll,
            RelicItemIds.AncientSoulDice,
            RelicItemIds.IceCouplerHalf,
            RelicItemIds.EarthDynastyPedestal,
            RelicItemIds.HeteroRechargerMachine,
            RelicItemIds.IceOverloadTeslaTube,
            RelicItemIds.EarthWeakPhoenixFlame,
            RelicItemIds.NirvanaThunderCore,
        };

        public static int UnlockAllForDebug()
        {
            var ids = new List<string>(RelicCatalog.Relics.Count + SpecialEntryIds.Length);
            for (int i = 0; i < RelicCatalog.Relics.Count; i++)
            {
                RelicDefinition def = RelicCatalog.Relics[i];
                if (def != null && !string.IsNullOrEmpty(def.Id))
                {
                    ids.Add(def.Id);
                }
            }
            for (int i = 0; i < SpecialEntryIds.Length; i++)
            {
                if (!string.IsNullOrEmpty(SpecialEntryIds[i]))
                {
                    ids.Add(SpecialEntryIds[i]);
                }
            }
            int count = RelicCollectionTracker.MarkUnlockedBatch(ids);
            RefreshEntryData();
            return count;
        }

        private static int CountSpecialUnlocked()
        {
            int count = 0;
            for (int i = 0; i < SpecialEntryIds.Length; i++)
            {
                if (RelicCollectionTracker.IsUnlocked(SpecialEntryIds[i]))
                {
                    count++;
                }
            }
            return count;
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
            int specialTotal = SpecialEntryIds.Length;
            int specialUnlocked = CountSpecialUnlocked();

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

            List<PaperPageData> specialPages = BuildSpecialDevicePages();
            if (specialPages.Count > 0)
            {
                data.pages.AddRange(specialPages);
            }
            else if (specialPage != null)
            {
                ApplyPageSilhouetteState(specialPage);
                data.pages.Add(specialPage);
            }

            PaperPageData storySpecialPage = BuildStorySpecialPage();
            if (storySpecialPage != null)
            {
                data.pages.Add(storySpecialPage);
            }

            PaperPageData heteroPage = BuildHeteroPage();
            if (heteroPage != null)
            {
                data.pages.Add(heteroPage);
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
            int specialPageStart = brokerPageNum + 1;
            int specialPageEnd = specialPageStart + 1;
            int storyPageNum = specialPageEnd + 1;
            int heteroPageNum = storyPageNum + 1;
            string iceCatName = LocUtil.Get("cat_tech_ice");
            string earthCatName = LocUtil.Get("cat_history_earth");

            int allUnlocked = unlockedCount + specialUnlocked;
            int allTotal = total + specialTotal;
            bool isComplete = allTotal > 0 && allUnlocked >= allTotal;
            bool claimed = RelicSaveData.GetBool(FullRewardClaimedKey, false);
            int pct = allTotal > 0 ? (int)Math.Round(allUnlocked * 100.0 / allTotal, MidpointRounding.AwayFromZero) : 0;

            for (int i = 0; i < coverPage.elements.Count; i++)
            {
                PaperElementData el = coverPage.elements[i];
                if (el != null && el.id == "encyclopedia_progress")
                {
                    el.loc = null;
                    el.y = 216f;
                    el.h = 122f;
                    el.fontSize = 8.6f;
                    string brokerLine = brokerCount > 0
                        ? "\n" + LocUtil.Format("encyclopedia_cover_broker_page", null,
                            brokerPageNum,
                            brokerCount)
                        : string.Empty;
                    // 封面进度与页码随收录状态动态变化，必须走 CSV，避免韩语等第三方语言被中英硬编码覆盖。
                    el.text = LocUtil.Format("encyclopedia_cover_total_bar_label", null,
                            allUnlocked,
                            allTotal,
                            pct)
                        + "\n"
                        + LocUtil.Format("encyclopedia_cover_progress", null,
                            unlockedCount,
                            total,
                            specialUnlocked,
                            specialTotal)
                        + "\n\n"
                        + LocUtil.Format("encyclopedia_cover_ice_pages", null,
                            iceStart,
                            iceEnd,
                            iceCatName,
                            iceCount)
                        + "\n"
                        + LocUtil.Format("encyclopedia_cover_earth_pages", null,
                            earthStart,
                            earthEnd,
                            earthCatName,
                            earthCount)
                        + brokerLine
                        + "\n"
                        + LocUtil.Format("encyclopedia_cover_special_page", null,
                            specialPageStart,
                            specialPageEnd)
                        + "\n"
                        + LocUtil.Format("encyclopedia_cover_story_page", null,
                            storyPageNum)
                        + "\n"
                        + LocUtil.Format("encyclopedia_cover_hetero_page", null,
                            heteroPageNum);
                    break;
                }
            }

            // 进度条（轨道 + 填充）
            const float barX1 = 57f;
            const float barW = 200f;
            const float barY = 204f;
            coverPage.elements.Add(new PaperElementData
            {
                type = "line",
                id = "encyclopedia_bar_bg",
                x = barX1,
                y = barY,
                x2 = barX1 + barW,
                y2 = barY,
                thickness = 8f,
                color = "#cfc3ae"
            });

            if (allTotal > 0 && allUnlocked > 0)
            {
                float ratio = Math.Min(1f, (float)allUnlocked / allTotal);
                float fillW = Math.Max(4f, barW * ratio);
                coverPage.elements.Add(new PaperElementData
                {
                    type = "line",
                    id = "encyclopedia_bar_fill",
                    x = barX1,
                    y = barY,
                    x2 = barX1 + fillW,
                    y2 = barY,
                    thickness = 8f,
                    color = isComplete ? "#d49b27" : "#2f7d6d"
                });
            }

            if (isComplete && !claimed)
            {
                coverPage.elements.Add(new PaperElementData
                {
                    type = "button",
                    id = "encyclopedia_btn_claim_reward",
                    x = 67f,
                    y = 340f,
                    w = 180f,
                    h = 24f,
                    text = LocUtil.Format("encyclopedia_reward_claim_btn", null, FullCollectionReward),
                    action = ClaimRewardActionId
                });
            }
            else
            {
                coverPage.elements.Add(new PaperElementData
                {
                    type = "text",
                    id = "encyclopedia_reward_status",
                    x = 23f,
                    y = 342f,
                    w = 268f,
                    h = 22f,
                    autoHeight = false,
                    fontSize = 8.4f,
                    align = "center",
                    style = "caption",
                    color = claimed ? "#2f7d6d" : "#6c5d49",
                    text = claimed
                        ? LocUtil.Format("encyclopedia_reward_claimed", null, FullCollectionReward)
                        : LocUtil.Format("encyclopedia_reward_hint", null, FullCollectionReward)
                });
            }
        }

        private static PaperPageData BuildBrokerExclusivePage(List<RelicDefinition> brokerRelics)
        {
            if (brokerRelics == null || brokerRelics.Count == 0)
            {
                return null;
            }

            string headerText = LocUtil.Get("enc_broker_header");
            string subtitleText = LocUtil.Get("enc_broker_subtitle");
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
                    : LocUtil.Get("encyclopedia_locked_title");
                string descText = unlocked
                    ? ResolveRelicDesc(def)
                    : LocUtil.Get("enc_broker_locked_desc");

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
                ? LocUtil.Get("cat_tech_ice")
                : LocUtil.Get("cat_history_earth");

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
                        titleText = LocUtil.Get("encyclopedia_locked_title");
                        descText = LocUtil.Get("encyclopedia_locked_desc");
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
                case RelicTier.Low: return LocUtil.Get("tier_low");
                case RelicTier.Mid: return LocUtil.Get("tier_mid");
                case RelicTier.High: return LocUtil.Get("tier_high");
                case RelicTier.Top: return LocUtil.Get("tier_top");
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
                        page.elements[i + 1].text = LocUtil.Get("encyclopedia_locked_title");
                    }
                    if (i + 2 < page.elements.Count && page.elements[i + 2] != null && page.elements[i + 2].IsText)
                    {
                        page.elements[i + 2].loc = "encyclopedia_locked_desc";
                        page.elements[i + 2].text = LocUtil.Get("encyclopedia_locked_desc");
                    }
                }
            }
        }

        private static List<PaperPageData> BuildSpecialDevicePages()
        {
            string[] ids =
            {
                RelicItemIds.ChargerMachine,
                RelicItemIds.FurnaceMachine,
                RelicItemIds.LeylineInfuserMachine,
                RelicItemIds.HydroponicMachine,
            };

            const int perPage = 2;
            int totalPages = (ids.Length + perPage - 1) / perPage;
            string baseHeader = LocUtil.Get("enc_p10_header");
            var pages = new List<PaperPageData>(totalPages);

            for (int pageIdx = 0; pageIdx < totalPages; pageIdx++)
            {
                string headerText = $"{baseHeader} ({pageIdx + 1}/{totalPages})";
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

                int start = pageIdx * perPage;
                int end = Math.Min(ids.Length, start + perPage);
                for (int i = start; i < end; i++)
                {
                    int slot = i - start;
                    string id = ids[i];
                    bool unlocked = RelicCollectionTracker.IsUnlocked(id);
                    float yBase = 74f + slot * 142f;

                    page.elements.Add(new PaperElementData
                    {
                        type = "image",
                        x = 23f,
                        y = yBase + 4f,
                        w = 48f,
                        h = 48f,
                        sprite = SpritePrefix + id,
                        fit = "fit",
                        silhouette = !unlocked
                    });

                    string titleText = unlocked
                        ? LocUtil.Get($"enc_{id}_title", LocUtil.Get($"item_{id}_name", id))
                        : LocUtil.Get("encyclopedia_locked_title");
                    string descText = unlocked
                        ? LocUtil.Get($"enc_{id}_desc", LocUtil.Get($"item_{id}_desc", string.Empty))
                        : LocUtil.Get("encyclopedia_locked_desc");

                    page.elements.Add(new PaperElementData
                    {
                        x = 80f,
                        y = yBase,
                        w = 211f,
                        h = 18f,
                        autoHeight = false,
                        fontSize = 10.5f,
                        align = "left",
                        style = "subheader",
                        text = titleText
                    });

                    page.elements.Add(new PaperElementData
                    {
                        x = 80f,
                        y = yBase + 20f,
                        w = 211f,
                        h = 108f,
                        autoHeight = false,
                        fontSize = 8.4f,
                        align = "left",
                        text = descText
                    });
                }

                pages.Add(page);
            }

            return pages;
        }

        private static PaperPageData BuildStorySpecialPage()
        {
            string[] ids =
            {
                RelicItemIds.AncientFoldingBox,
                RelicItemIds.AncientScapegoatDoll,
                RelicItemIds.AncientSoulDice,
            };

            string headerText = LocUtil.Get("enc_story_special_header");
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
                text = LocUtil.Get("enc_story_special_subtitle")
            });

            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                bool unlocked = RelicCollectionTracker.IsUnlocked(id);
                float yBase = 84f + i * 92f;

                page.elements.Add(new PaperElementData
                {
                    type = "image",
                    x = 23f,
                    y = yBase + 6f,
                    w = 42f,
                    h = 42f,
                    sprite = SpritePrefix + id,
                    fit = "fit",
                    silhouette = !unlocked
                });

                string titleText = unlocked
                    ? LocUtil.Get($"item_{id}_name", id)
                    : LocUtil.Get("encyclopedia_locked_title");
                string descText = unlocked
                    ? LocUtil.Get($"enc_{id}_desc", LocUtil.Get($"item_{id}_desc", string.Empty))
                    : LocUtil.Get("enc_story_special_locked_desc");

                page.elements.Add(new PaperElementData
                {
                    x = 74f,
                    y = yBase,
                    w = 217f,
                    h = 18f,
                    autoHeight = false,
                    fontSize = 10.5f,
                    align = "left",
                    style = "subheader",
                    text = titleText
                });

                page.elements.Add(new PaperElementData
                {
                    x = 74f,
                    y = yBase + 19f,
                    w = 217f,
                    h = 62f,
                    autoHeight = false,
                    fontSize = 8.2f,
                    align = "left",
                    text = descText
                });
            }

            return page;
        }

        private static PaperPageData BuildHeteroPage()
        {
            string[] ids =
            {
                RelicItemIds.IceCouplerHalf,
                RelicItemIds.EarthDynastyPedestal,
                RelicItemIds.HeteroRechargerMachine,
                RelicItemIds.IceOverloadTeslaTube,
                RelicItemIds.EarthWeakPhoenixFlame,
                RelicItemIds.NirvanaThunderCore,
            };

            string headerText = LocUtil.Get("enc_hetero_header");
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

            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                bool unlocked = RelicCollectionTracker.IsUnlocked(id);
                float yOffset = i * 50f;

                page.elements.Add(new PaperElementData
                {
                    type = "image",
                    x = 23f,
                    y = 60f + yOffset,
                    w = 34f,
                    h = 34f,
                    sprite = SpritePrefix + id,
                    fit = "fit",
                    silhouette = !unlocked
                });

                string titleText = unlocked
                    ? LocUtil.Get($"item_{id}_name", id)
                    : LocUtil.Get("encyclopedia_locked_title");
                string descText = unlocked
                    ? LocUtil.Get($"enc_{id}_desc", string.Empty)
                    : LocUtil.Get("enc_hetero_locked_desc");

                page.elements.Add(new PaperElementData
                {
                    x = 64f,
                    y = 58f + yOffset,
                    w = 227f,
                    h = 15f,
                    autoHeight = false,
                    fontSize = 10f,
                    align = "left",
                    style = "subheader",
                    text = titleText
                });

                page.elements.Add(new PaperElementData
                {
                    x = 64f,
                    y = 73f + yOffset,
                    w = 227f,
                    h = 32f,
                    autoHeight = false,
                    fontSize = 7.6f,
                    align = "left",
                    text = descText
                });
            }

            return page;
        }

        private static bool IsCollectibleSprite(string spriteId)
        {
            if (string.IsNullOrEmpty(spriteId))
            {
                return false;
            }
            return RelicCatalog.TryGetRelic(spriteId, out _)
                || HeteroRelicSystem.IsHeteroItem(spriteId)
                || spriteId == RelicItemIds.ChargerMachine
                || spriteId == RelicItemIds.FurnaceMachine
                || spriteId == RelicItemIds.LeylineInfuserMachine
                || spriteId == RelicItemIds.HydroponicMachine
                || spriteId == RelicItemIds.AncientFoldingBox
                || spriteId == RelicItemIds.AncientScapegoatDoll
                || spriteId == RelicItemIds.AncientSoulDice;
        }
    }
}
