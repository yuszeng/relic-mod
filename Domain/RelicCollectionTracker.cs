using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Items;

namespace RelicArchive.Domain
{
    /// <summary>
    /// 遗物收集图鉴解锁记录：
    /// 每次通过遗物切开机获得遗物时记录对应 ID，供「遗物收藏图鉴」打开时动态检测解锁状态。
    /// </summary>
    internal static class RelicCollectionTracker
    {
        private const string KeyPrefix = "relic_collected_";

        public static void MarkUnlocked(string relicId)
        {
            if (string.IsNullOrEmpty(relicId))
            {
                return;
            }
            bool wasUnlocked = RelicSaveData.GetBool(KeyPrefix + relicId, false);
            RelicSaveData.SetBool(KeyPrefix + relicId, true);
            if (!wasUnlocked)
            {
                RelicEncyclopediaService.RefreshEntryData();
            }
        }

        public static int MarkUnlockedBatch(IEnumerable<string> relicIds)
        {
            if (relicIds == null)
            {
                return 0;
            }
            int count = 0;
            bool changed = false;
            foreach (string relicId in relicIds)
            {
                if (string.IsNullOrEmpty(relicId))
                {
                    continue;
                }
                if (!RelicSaveData.GetBool(KeyPrefix + relicId, false))
                {
                    RelicSaveData.SetBool(KeyPrefix + relicId, true);
                    changed = true;
                }
                count++;
            }
            if (changed)
            {
                RelicEncyclopediaService.RefreshEntryData();
            }
            return count;
        }

        public static bool IsUnlocked(string relicId)
        {
            return !string.IsNullOrEmpty(relicId) && RelicSaveData.GetBool(KeyPrefix + relicId, false);
        }

        public static int CountUnlocked(IEnumerable<RelicDefinition> defs)
        {
            if (defs == null)
            {
                return 0;
            }
            int count = 0;
            foreach (RelicDefinition def in defs)
            {
                if (def != null && IsUnlocked(def.Id))
                {
                    count++;
                }
            }
            return count;
        }
    }
}
