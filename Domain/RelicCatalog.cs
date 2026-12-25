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
    /// 冰块系 16 种（4 低 / 5 中 / 5 高 / 2 顶）、土块系 16 种（4 低 / 4 中 / 6 高 / 2 顶）与 8 种封存块集中在此定义。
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
            // ---- 冰块科技遗物（16 种：4 低 / 5 中 / 5 高 / 2 顶） ----
            new RelicDefinition(RelicItemIds.IceElecComp, RelicCategory.TechIce, RelicTier.Low, 40, 3, 2, "Items/items_material", "common_electronic"),
            new RelicDefinition(RelicItemIds.IceEnergyCell, RelicCategory.TechIce, RelicTier.Low, 55, 1, 2, "Items/items_tool", "powerblock"),
            new RelicDefinition(RelicItemIds.IceMetalPart, RelicCategory.TechIce, RelicTier.Low, 50, 3, 2, "Items/items_material", "scrap_metal"),
            new RelicDefinition(RelicItemIds.IceAlloyIngot, RelicCategory.TechIce, RelicTier.Low, 65, 3, 2, "Items/items_material", "scrap_metal"),
            new RelicDefinition(RelicItemIds.IceMechHand, RelicCategory.TechIce, RelicTier.Mid, 120, 2, 3, "Items/items_tool", "wrench"),
            new RelicDefinition(RelicItemIds.IceBionicEye, RelicCategory.TechIce, RelicTier.Mid, 140, 1, 1, "Items/items_material", "common_electronic"),
            new RelicDefinition(RelicItemIds.IceMemoryChip, RelicCategory.TechIce, RelicTier.Mid, 165, 1, 1, "Items/items_material", "common_electronic"),
            new RelicDefinition(RelicItemIds.IceMechHeart, RelicCategory.TechIce, RelicTier.Mid, 190, 2, 2, "Items/items_tool", "powerblock"),
            new RelicDefinition(RelicItemIds.IceGrowthSyringe, RelicCategory.TechIce, RelicTier.Mid, 175, 1, 2, "Items/items_amenities", "perfume2"),
            new RelicDefinition(RelicItemIds.IceFrozenFruit, RelicCategory.TechIce, RelicTier.High, 320, 2, 2, "Items/items_food", "apple"),
            new RelicDefinition(RelicItemIds.IceNeuralLink, RelicCategory.TechIce, RelicTier.High, 370, 2, 2, "Items/items_tool", "desequencer"),
            new RelicDefinition(RelicItemIds.IceNeuralOverclockPowder, RelicCategory.TechIce, RelicTier.High, 420, 1, 1, "Items/items_amenities", "perfume1"),
            new RelicDefinition(RelicItemIds.IceHighEnergyCore, RelicCategory.TechIce, RelicTier.High, 480, 2, 2, "Items/items_tool", "powerblock"),
            new RelicDefinition(RelicItemIds.IceCryoCatalyst, RelicCategory.TechIce, RelicTier.High, 380, 1, 2, "Items/items_amenities", "perfume1"),
            new RelicDefinition(RelicItemIds.IceZeroGenePlant, RelicCategory.TechIce, RelicTier.Top, 850, 2, 2, "Items/items_amenities", "plant1"),
            new RelicDefinition(RelicItemIds.IceQuantumDataCore, RelicCategory.TechIce, RelicTier.Top, 1000, 3, 2, "Items/items_tool", "desequencer"),

            // ---- 土块历史收藏品（16 种：4 低 / 4 中 / 6 高 / 2 顶，基础价值整体高于同档次冰块遗物） ----
            new RelicDefinition(RelicItemIds.EarthCoin, RelicCategory.HistoryEarth, RelicTier.Low, 50, 1, 1, "Items/itematlas", "coin"),
            new RelicDefinition(RelicItemIds.EarthOreLantern, RelicCategory.HistoryEarth, RelicTier.Low, 65, 2, 3, "Items/items_tool2", "flashlight"),
            new RelicDefinition(RelicItemIds.EarthSupplyVoucher, RelicCategory.HistoryEarth, RelicTier.Low, 75, 2, 2, "Items/itematlas", "newspaper"),
            new RelicDefinition(RelicItemIds.EarthHistDoc, RelicCategory.HistoryEarth, RelicTier.Low, 85, 2, 3, "Items/itematlas", "codebook"),
            new RelicDefinition(RelicItemIds.EarthPocketWatch, RelicCategory.HistoryEarth, RelicTier.Mid, 180, 2, 2, "Items/itematlas", "coin"),
            new RelicDefinition(RelicItemIds.EarthAstroCrystal, RelicCategory.HistoryEarth, RelicTier.Mid, 210, 2, 2, "Items/items_amenities", "perfume1"),
            new RelicDefinition(RelicItemIds.EarthMinePact, RelicCategory.HistoryEarth, RelicTier.Mid, 240, 2, 3, "Items/itematlas", "codebook"),
            new RelicDefinition(RelicItemIds.EarthLeylineGunpowder, RelicCategory.HistoryEarth, RelicTier.Mid, 200, 0, 0, "Items/items_reload", "gun_powder"),
            new RelicDefinition(RelicItemIds.EarthLeylineCompass, RelicCategory.HistoryEarth, RelicTier.High, 410, 2, 2, "Items/itematlas", "coin"),
            new RelicDefinition(RelicItemIds.EarthRoyalGoldCoin, RelicCategory.HistoryEarth, RelicTier.High, 380, 1, 1, "Items/itematlas", "coin"),
            new RelicDefinition(RelicItemIds.EarthBronzeVessel, RelicCategory.HistoryEarth, RelicTier.High, 480, 3, 2, "Items/items_amenities", "perfume1"),
            new RelicDefinition(RelicItemIds.EarthIllusionOintment, RelicCategory.HistoryEarth, RelicTier.High, 450, 2, 2, "Items/items_amenities", "perfume2"),
            new RelicDefinition(RelicItemIds.EarthGoldStatue, RelicCategory.HistoryEarth, RelicTier.High, 520, 2, 2, "Items/items_amenities", "perfume2"),
            new RelicDefinition(RelicItemIds.EarthEternalFire, RelicCategory.HistoryEarth, RelicTier.High, 560, 2, 2, "Items/items_amenities", "perfume2"),
            new RelicDefinition(RelicItemIds.EarthImperialSeal, RelicCategory.HistoryEarth, RelicTier.Top, 1050, 3, 2, "Items/itematlas", "scav_medal"),
            new RelicDefinition(RelicItemIds.EarthLostCrown, RelicCategory.HistoryEarth, RelicTier.Top, 1200, 3, 2, "Items/itematlas", "scav_medal"),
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
