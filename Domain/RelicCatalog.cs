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
    /// 冰块系 14 种（4 低 / 4 中 / 4 高 / 2 顶）、土块系 15 种（4 低 / 3 中 / 6 高 / 2 顶）与 8 种封存块集中在此定义。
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
            // ---- 冰块科技遗物（14 种：4 低 / 4 中 / 4 高 / 2 顶） ----
            new RelicDefinition(RelicItemIds.IceElecComp, RelicCategory.TechIce, RelicTier.Low, 80, 3, 2, "Items/items_material", "common_electronic"),
            new RelicDefinition(RelicItemIds.IceEnergyCell, RelicCategory.TechIce, RelicTier.Low, 120, 1, 2, "Items/items_tool", "powerblock"),
            new RelicDefinition(RelicItemIds.IceMetalPart, RelicCategory.TechIce, RelicTier.Low, 100, 3, 2, "Items/items_material", "scrap_metal"),
            new RelicDefinition(RelicItemIds.IceAlloyIngot, RelicCategory.TechIce, RelicTier.Low, 140, 2, 1, "Items/items_material", "scrap_metal"),
            new RelicDefinition(RelicItemIds.IceMechHand, RelicCategory.TechIce, RelicTier.Mid, 280, 2, 1, "Items/items_tool", "wrench"),
            new RelicDefinition(RelicItemIds.IceBionicEye, RelicCategory.TechIce, RelicTier.Mid, 310, 1, 1, "Items/items_material", "common_electronic"),
            new RelicDefinition(RelicItemIds.IceMemoryChip, RelicCategory.TechIce, RelicTier.Mid, 350, 1, 1, "Items/items_material", "common_electronic"),
            new RelicDefinition(RelicItemIds.IceMechHeart, RelicCategory.TechIce, RelicTier.Mid, 420, 2, 2, "Items/items_tool", "powerblock"),
            new RelicDefinition(RelicItemIds.IceFrozenFruit, RelicCategory.TechIce, RelicTier.High, 720, 1, 1, "Items/items_food", "apple"),
            new RelicDefinition(RelicItemIds.IceNeuralLink, RelicCategory.TechIce, RelicTier.High, 820, 1, 1, "Items/items_tool", "desequencer"),
            new RelicDefinition(RelicItemIds.IceNeuralOverclockPowder, RelicCategory.TechIce, RelicTier.High, 900, 1, 1, "Items/items_amenities", "perfume1"),
            new RelicDefinition(RelicItemIds.IceHighEnergyCore, RelicCategory.TechIce, RelicTier.High, 1050, 2, 2, "Items/items_tool", "powerblock"),
            new RelicDefinition(RelicItemIds.IceZeroGenePlant, RelicCategory.TechIce, RelicTier.Top, 1350, 2, 2, "Items/items_amenities", "plant1"),
            new RelicDefinition(RelicItemIds.IceQuantumDataCore, RelicCategory.TechIce, RelicTier.Top, 1600, 2, 2, "Items/items_tool", "desequencer"),

            // ---- 土块历史收藏品（15 种：4 低 / 3 中 / 6 高 / 2 顶，基础价值整体高于同档次冰块遗物） ----
            new RelicDefinition(RelicItemIds.EarthCoin, RelicCategory.HistoryEarth, RelicTier.Low, 110, 1, 1, "Items/itematlas", "coin"),
            new RelicDefinition(RelicItemIds.EarthOreLantern, RelicCategory.HistoryEarth, RelicTier.Low, 145, 1, 2, "Items/items_tool2", "flashlight"),
            new RelicDefinition(RelicItemIds.EarthSupplyVoucher, RelicCategory.HistoryEarth, RelicTier.Low, 160, 2, 2, "Items/itematlas", "newspaper"),
            new RelicDefinition(RelicItemIds.EarthHistDoc, RelicCategory.HistoryEarth, RelicTier.Low, 195, 2, 3, "Items/itematlas", "codebook"),
            new RelicDefinition(RelicItemIds.EarthPocketWatch, RelicCategory.HistoryEarth, RelicTier.Mid, 480, 1, 1, "Items/itematlas", "coin"),
            new RelicDefinition(RelicItemIds.EarthAstroCrystal, RelicCategory.HistoryEarth, RelicTier.Mid, 540, 2, 2, "Items/items_amenities", "perfume1"),
            new RelicDefinition(RelicItemIds.EarthMinePact, RelicCategory.HistoryEarth, RelicTier.Mid, 580, 2, 2, "Items/itematlas", "codebook"),
            new RelicDefinition(RelicItemIds.EarthLeylineCompass, RelicCategory.HistoryEarth, RelicTier.High, 950, 1, 1, "Items/itematlas", "coin"),
            new RelicDefinition(RelicItemIds.EarthRoyalGoldCoin, RelicCategory.HistoryEarth, RelicTier.High, 880, 1, 1, "Items/itematlas", "coin"),
            new RelicDefinition(RelicItemIds.EarthBronzeVessel, RelicCategory.HistoryEarth, RelicTier.High, 1100, 3, 2, "Items/items_amenities", "perfume1"),
            new RelicDefinition(RelicItemIds.EarthIllusionOintment, RelicCategory.HistoryEarth, RelicTier.High, 1050, 1, 1, "Items/items_amenities", "perfume2"),
            new RelicDefinition(RelicItemIds.EarthGoldStatue, RelicCategory.HistoryEarth, RelicTier.High, 1350, 2, 2, "Items/items_amenities", "perfume2"),
            new RelicDefinition(RelicItemIds.EarthEternalFire, RelicCategory.HistoryEarth, RelicTier.High, 1450, 2, 2, "Items/items_amenities", "perfume2"),
            new RelicDefinition(RelicItemIds.EarthImperialSeal, RelicCategory.HistoryEarth, RelicTier.Top, 1700, 2, 2, "Items/itematlas", "scav_medal"),
            new RelicDefinition(RelicItemIds.EarthLostCrown, RelicCategory.HistoryEarth, RelicTier.Top, 2000, 2, 2, "Items/itematlas", "scav_medal"),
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
