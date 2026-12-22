using System.Collections.Generic;
using RelicArchive.Items;

namespace RelicArchive.Domain
{
    public sealed class RelicDefinition
    {
        public string Id { get; }
        public string ChipId { get; }
        public RelicCategory Category { get; }
        public RelicTier Tier { get; }
        public long BaseValue { get; }
        public int GridW { get; }
        public int GridH { get; }
        public string FallbackAtlas { get; }
        public string FallbackSprite { get; }

        public RelicDefinition(
            string id,
            RelicCategory category,
            RelicTier tier,
            long baseValue,
            int gridW = 1,
            int gridH = 1,
            string fallbackAtlas = "Items/itematlas",
            string fallbackSprite = "coin")
        {
            Id = id;
            ChipId = id + "_chip";
            Category = category;
            Tier = tier;
            BaseValue = baseValue;
            GridW = gridW;
            GridH = gridH;
            FallbackAtlas = fallbackAtlas;
            FallbackSprite = fallbackSprite;
        }
    }

    public sealed class SealedBlockDefinition
    {
        public string Id { get; }
        public RelicCategory Category { get; }
        public SealedGrade Grade { get; }
        public int GridW { get; }
        public int GridH { get; }
        public string FallbackAtlas { get; }
        public string FallbackSprite { get; }

        public SealedBlockDefinition(
            string id,
            RelicCategory category,
            SealedGrade grade,
            int gridW = 3,
            int gridH = 3,
            string fallbackAtlas = "Items/itematlas",
            string fallbackSprite = "cardboard_box")
        {
            Id = id;
            Category = category;
            Grade = grade;
            GridW = gridW;
            GridH = gridH;
            FallbackAtlas = fallbackAtlas;
            FallbackSprite = fallbackSprite;
        }
    }

    /// <summary>
    /// 数据驱动的遗物与封存块目录：
    /// 所有 20 种遗物与 8 种封存块集中在此定义，后续新增遗物只需在表中追加一行。
    /// </summary>
    public static class RelicCatalog
    {
        public static readonly IReadOnlyList<SealedBlockDefinition> SealedBlocks = new[]
        {
            new SealedBlockDefinition(RelicItemIds.IceBlock1, RelicCategory.TechIce, SealedGrade.Grade1),
            new SealedBlockDefinition(RelicItemIds.IceBlock2, RelicCategory.TechIce, SealedGrade.Grade2),
            new SealedBlockDefinition(RelicItemIds.IceBlock3, RelicCategory.TechIce, SealedGrade.Grade3),
            new SealedBlockDefinition(RelicItemIds.IceBlock4, RelicCategory.TechIce, SealedGrade.Grade4),
            new SealedBlockDefinition(RelicItemIds.EarthBlock1, RelicCategory.HistoryEarth, SealedGrade.Grade1),
            new SealedBlockDefinition(RelicItemIds.EarthBlock2, RelicCategory.HistoryEarth, SealedGrade.Grade2),
            new SealedBlockDefinition(RelicItemIds.EarthBlock3, RelicCategory.HistoryEarth, SealedGrade.Grade3),
            new SealedBlockDefinition(RelicItemIds.EarthBlock4, RelicCategory.HistoryEarth, SealedGrade.Grade4),
        };

        public static readonly IReadOnlyList<RelicDefinition> Relics = new[]
        {
            // ---- 冰块科技遗物（10 种） ----
            new RelicDefinition(RelicItemIds.IceElecComp, RelicCategory.TechIce, RelicTier.Low, 80, 3, 2, "Items/items_material", "common_electronic"),
            new RelicDefinition(RelicItemIds.IceEnergyCell, RelicCategory.TechIce, RelicTier.Low, 120, 1, 2, "Items/items_tool", "powerblock"),
            new RelicDefinition(RelicItemIds.IceDataDisk, RelicCategory.TechIce, RelicTier.Low, 150, 2, 1, "Items/itematlas", "codebook"),
            new RelicDefinition(RelicItemIds.IceMetalPart, RelicCategory.TechIce, RelicTier.Low, 100, 3, 2, "Items/items_material", "scrap_metal"),
            new RelicDefinition(RelicItemIds.IceCommChip, RelicCategory.TechIce, RelicTier.Mid, 250, 1, 1, "Items/items_material", "common_electronic"),
            new RelicDefinition(RelicItemIds.IceTechCore, RelicCategory.TechIce, RelicTier.High, 700, 2, 2, "Items/items_tool2", "projector"),
            new RelicDefinition(RelicItemIds.IceHighEnergyCore, RelicCategory.TechIce, RelicTier.High, 850, 2, 2, "Items/items_tool", "powerblock"),
            new RelicDefinition(RelicItemIds.IceQuantumDataCore, RelicCategory.TechIce, RelicTier.High, 1000, 2, 2, "Items/items_tool", "desequencer"),
            new RelicDefinition(RelicItemIds.IceCentralCore, RelicCategory.TechIce, RelicTier.Top, 1200, 3, 2, "Items/itematlas", "mirage_generator"),
            new RelicDefinition(RelicItemIds.IceQuantumStarmap, RelicCategory.TechIce, RelicTier.Top, 1500, 2, 2, "Items/items_tool2", "projector"),

            // ---- 土块历史收藏品（10 种） ----
            new RelicDefinition(RelicItemIds.EarthCoin, RelicCategory.HistoryEarth, RelicTier.Low, 80, 1, 1, "Items/itematlas", "coin"),
            new RelicDefinition(RelicItemIds.EarthGlassOrnament, RelicCategory.HistoryEarth, RelicTier.Low, 100, 2, 2, "Items/items_material", "glass_cullet"),
            new RelicDefinition(RelicItemIds.EarthSupplyVoucher, RelicCategory.HistoryEarth, RelicTier.Low, 120, 2, 2, "Items/itematlas", "newspaper"),
            new RelicDefinition(RelicItemIds.EarthHistDoc, RelicCategory.HistoryEarth, RelicTier.Low, 150, 2, 3, "Items/itematlas", "codebook"),
            new RelicDefinition(RelicItemIds.EarthMusicDisc, RelicCategory.HistoryEarth, RelicTier.Mid, 300, 2, 2, "Items/items_furniture", "cassette_player"),
            new RelicDefinition(RelicItemIds.EarthRoyalGoldCoin, RelicCategory.HistoryEarth, RelicTier.High, 650, 1, 1, "Items/itematlas", "coin"),
            new RelicDefinition(RelicItemIds.EarthBronzeVessel, RelicCategory.HistoryEarth, RelicTier.High, 800, 3, 2, "Items/items_amenities", "perfume1"),
            new RelicDefinition(RelicItemIds.EarthGoldStatue, RelicCategory.HistoryEarth, RelicTier.High, 1000, 2, 2, "Items/items_amenities", "perfume2"),
            new RelicDefinition(RelicItemIds.EarthImperialSeal, RelicCategory.HistoryEarth, RelicTier.Top, 1200, 2, 2, "Items/itematlas", "scav_medal"),
            new RelicDefinition(RelicItemIds.EarthLostCrown, RelicCategory.HistoryEarth, RelicTier.Top, 1500, 2, 2, "Items/itematlas", "scav_medal"),
        };

        private static readonly Dictionary<string, RelicDefinition> relicById = BuildRelicMap();
        private static readonly Dictionary<string, SealedBlockDefinition> blockById = BuildBlockMap();

        private static Dictionary<string, RelicDefinition> BuildRelicMap()
        {
            var map = new Dictionary<string, RelicDefinition>(Relics.Count);
            foreach (RelicDefinition def in Relics)
            {
                map[def.Id] = def;
            }
            return map;
        }

        private static Dictionary<string, SealedBlockDefinition> BuildBlockMap()
        {
            var map = new Dictionary<string, SealedBlockDefinition>(SealedBlocks.Count);
            foreach (SealedBlockDefinition def in SealedBlocks)
            {
                map[def.Id] = def;
            }
            return map;
        }

        public static bool TryGetRelic(string id, out RelicDefinition def)
        {
            if (string.IsNullOrEmpty(id))
            {
                def = null;
                return false;
            }
            return relicById.TryGetValue(id, out def);
        }

        public static bool TryGetSealedBlock(string id, out SealedBlockDefinition def)
        {
            if (string.IsNullOrEmpty(id))
            {
                def = null;
                return false;
            }
            return blockById.TryGetValue(id, out def);
        }
    }
}
