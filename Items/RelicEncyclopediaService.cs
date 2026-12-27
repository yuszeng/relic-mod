using System;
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
            if (data?.pages == null)
            {
                return;
            }

            int total = RelicCatalog.Relics.Count;
            int unlockedCount = RelicCollectionTracker.CountUnlocked(RelicCatalog.Relics);
            int specialTotal = 2;
            int specialUnlocked = (RelicCollectionTracker.IsUnlocked(RelicItemIds.ChargerMachine) ? 1 : 0)
                + (RelicCollectionTracker.IsUnlocked(RelicItemIds.FurnaceMachine) ? 1 : 0);

            foreach (PaperPageData page in data.pages)
            {
                if (page?.elements == null)
                {
                    continue;
                }

                for (int i = 0; i < page.elements.Count; i++)
                {
                    PaperElementData el = page.elements[i];
                    if (el == null)
                    {
                        continue;
                    }

                    if (el.id == "encyclopedia_progress")
                    {
                        el.loc = null;
                        el.text = LocUtil.Format(
                            "encyclopedia_cover_progress",
                            "已收录遗物：{0} / {1}　|　特殊装置：{2} / {3}\n\n第 2～5 页　寒星遗迹（16 件科技遗物）\n第 6～9 页　地脉遗迹（16 件历史收藏）\n第 10 页　特殊古代装置（充能炉 / 熔炉）\n\n未收录的条目仅显示轮廓，通过遗物切开机获得后自动解锁。",
                            unlockedCount,
                            total,
                            specialUnlocked,
                            specialTotal);
                        continue;
                    }

                    if (!el.IsImage || string.IsNullOrEmpty(el.sprite) || !el.sprite.StartsWith(SpritePrefix, StringComparison.Ordinal))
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
        }

        private static bool IsCollectibleSprite(string spriteId)
        {
            if (string.IsNullOrEmpty(spriteId))
            {
                return false;
            }
            return RelicCatalog.TryGetRelic(spriteId, out _)
                || spriteId == RelicItemIds.ChargerMachine
                || spriteId == RelicItemIds.FurnaceMachine;
        }
    }
}
