using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Story;

namespace RelicArchive.Domain
{
    public enum SamRouteStatus
    {
        Undecided = 0,
        Protected = 1,
        Betrayed = 2,
    }

    /// <summary>
    /// 山姆·高剧情路线状态持久化接口（Phase 5 预留门控，Phase 8 接入完整剧情）。
    /// </summary>
    public static class SamRouteState
    {
        private const string SaveKey = "sam_route_status";

        public static SamRouteStatus GetStatus()
        {
            int raw = RelicSaveData.GetInt(SaveKey, (int)SamRouteStatus.Undecided);
            switch (raw)
            {
                case (int)SamRouteStatus.Protected:
                    return SamRouteStatus.Protected;
                case (int)SamRouteStatus.Betrayed:
                    return SamRouteStatus.Betrayed;
                default:
                    return SamRouteStatus.Undecided;
            }
        }

        public static void SetStatus(SamRouteStatus status)
        {
            RelicSaveData.SetInt(SaveKey, (int)status);
        }

        /// <summary>
        /// 顶级芯片仅在保护山姆路线下可购买；普通（低/中/高）芯片不受此限制。
        /// </summary>
        public static bool CanPurchaseChip(RelicTier tier)
        {
            if (tier != RelicTier.Top)
            {
                return true;
            }
            return GetStatus() == SamRouteStatus.Protected;
        }

        /// <summary>
        /// 出卖山姆路线下，需艾琳娜继承意志并出售顶级芯片后才可制造顶级遗物；保护路线可制造全部遗物。
        /// </summary>
        public static bool CanFabricate(RelicTier tier)
        {
            if (tier != RelicTier.Top)
            {
                return true;
            }
            return GetStatus() == SamRouteStatus.Protected || RelicQuestState.HasResearcherSoldTopChipsOnce();
        }
    }

    /// <summary>
    /// 制作机 8 套通用材料配方、工作量与芯片价格表（对应 MOD_PLAN 第 7.3 节）。
    /// </summary>
    public static class RelicFabricationRecipe
    {
        private static readonly List<(string itemId, int count)> IceLow = new List<(string, int)>
        {
            ("common_electronic", 1),
            ("printer_plastic", 1),
        };

        private static readonly List<(string itemId, int count)> IceMid = new List<(string, int)>
        {
            ("common_electronic", 1),
            ("printer_plastic", 2),
        };

        private static readonly List<(string itemId, int count)> IceHigh = new List<(string, int)>
        {
            ("metal_ingot", 1),
            ("common_electronic", 1),
            ("printer_plastic", 1),
        };

        private static readonly List<(string itemId, int count)> IceTop = new List<(string, int)>
        {
            ("metal_ingot", 2),
            ("common_electronic", 2),
            ("printer_plastic", 1),
        };

        private static readonly List<(string itemId, int count)> EarthLow = new List<(string, int)>
        {
            ("scrap_metal", 1),
            ("printer_plastic", 1),
        };

        private static readonly List<(string itemId, int count)> EarthMid = new List<(string, int)>
        {
            ("scrap_metal", 2),
            ("printer_plastic", 1),
        };

        private static readonly List<(string itemId, int count)> EarthHigh = new List<(string, int)>
        {
            ("metal_ingot", 2),
            ("printer_plastic", 1),
        };

        private static readonly List<(string itemId, int count)> EarthTop = new List<(string, int)>
        {
            ("metal_ingot", 3),
            ("printer_plastic", 2),
        };

        public static List<(string itemId, int count)> GetMaterials(RelicCategory category, RelicTier tier)
        {
            if (category == RelicCategory.TechIce)
            {
                switch (tier)
                {
                    case RelicTier.Low: return new List<(string, int)>(IceLow);
                    case RelicTier.Mid: return new List<(string, int)>(IceMid);
                    case RelicTier.High: return new List<(string, int)>(IceHigh);
                    case RelicTier.Top: return new List<(string, int)>(IceTop);
                }
            }
            else
            {
                switch (tier)
                {
                    case RelicTier.Low: return new List<(string, int)>(EarthLow);
                    case RelicTier.Mid: return new List<(string, int)>(EarthMid);
                    case RelicTier.High: return new List<(string, int)>(EarthHigh);
                    case RelicTier.Top: return new List<(string, int)>(EarthTop);
                }
            }

            return new List<(string, int)>(IceLow);
        }

        public static int GetWorkload(RelicTier tier)
        {
            switch (tier)
            {
                case RelicTier.Low: return 12;
                case RelicTier.Mid: return 24;
                case RelicTier.High: return 48;
                case RelicTier.Top: return 72;
                default: return 12;
            }
        }

        public static int GetChipPrice(RelicTier tier)
        {
            switch (tier)
            {
                case RelicTier.Low: return 60;
                case RelicTier.Mid: return 140;
                case RelicTier.High: return 320;
                case RelicTier.Top: return 650;
                default: return 60;
            }
        }
    }
}
