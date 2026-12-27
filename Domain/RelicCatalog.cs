using System.Collections.Generic;
using RelicArchive.Items;

namespace RelicArchive.Domain
{
    public enum RelicRole
    {
        Collectible = 0,
        CoreMaterial = 1,
        Consumable = 2
    }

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
        public RelicRole Role { get; }
        public int DropWeight { get; }

        public RelicDefinition(
            string id,
            RelicCategory category,
            RelicTier tier,
            long baseValue,
            int gridW = 1,
            int gridH = 1,
            string fallbackAtlas = "Items/itematlas",
            string fallbackSprite = "coin",
            RelicRole role = RelicRole.Collectible,
            int dropWeight = 100)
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
            Role = role;
            DropWeight = dropWeight;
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
    /// 冰块系 20 种（4 低 / 7 中 / 7 高 / 2 顶）、土块系 20 种（4 低 / 7 中 / 7 高 / 2 顶）与 8 种封存块集中在此定义。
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
            // ---- 冰块科技遗物（20 种：4 低 / 7 中 / 7 高 / 2 顶） ----
            new RelicDefinition(RelicItemIds.IceElecComp, RelicCategory.TechIce, RelicTier.Low, 50, 3, 2, "Items/items_material", "common_electronic", RelicRole.CoreMaterial, 125),
            new RelicDefinition(RelicItemIds.IceEnergyCell, RelicCategory.TechIce, RelicTier.Low, 65, 1, 2, "Items/items_tool", "powerblock"),
            new RelicDefinition(RelicItemIds.IceMetalPart, RelicCategory.TechIce, RelicTier.Low, 60, 3, 2, "Items/items_material", "scrap_metal", RelicRole.CoreMaterial, 125),
            new RelicDefinition(RelicItemIds.IceAlloyIngot, RelicCategory.TechIce, RelicTier.Low, 75, 3, 2, "Items/items_material", "scrap_metal", RelicRole.CoreMaterial, 125),
            new RelicDefinition(RelicItemIds.IceMechHand, RelicCategory.TechIce, RelicTier.Mid, 145, 2, 3, "Items/items_tool", "wrench"),
            new RelicDefinition(RelicItemIds.IceBionicEye, RelicCategory.TechIce, RelicTier.Mid, 165, 1, 1, "Items/items_material", "common_electronic"),
            new RelicDefinition(RelicItemIds.IceMemoryChip, RelicCategory.TechIce, RelicTier.Mid, 195, 1, 1, "Items/items_material", "common_electronic"),
            new RelicDefinition(RelicItemIds.IceMechHeart, RelicCategory.TechIce, RelicTier.Mid, 225, 2, 2, "Items/items_tool", "powerblock"),
            new RelicDefinition(RelicItemIds.IceGrowthSyringe, RelicCategory.TechIce, RelicTier.Mid, 205, 1, 2, "Items/items_amenities", "perfume2", RelicRole.Consumable),
            new RelicDefinition(RelicItemIds.IceBatteryJuice, RelicCategory.TechIce, RelicTier.Mid, 230, 1, 2, "Items/items_amenities", "perfume1", RelicRole.Consumable),
            new RelicDefinition(RelicItemIds.IceStarProjector, RelicCategory.TechIce, RelicTier.Mid, 210, 2, 2, "Items/items_tool2", "projector"),
            new RelicDefinition(RelicItemIds.IceFrozenFruit, RelicCategory.TechIce, RelicTier.High, 310, 2, 2, "Items/items_food", "apple", RelicRole.Consumable),
            new RelicDefinition(RelicItemIds.IceNeuralLink, RelicCategory.TechIce, RelicTier.High, 350, 2, 2, "Items/items_tool", "desequencer"),
            new RelicDefinition(RelicItemIds.IceNeuralOverclockPowder, RelicCategory.TechIce, RelicTier.High, 395, 1, 1, "Items/items_amenities", "perfume1", RelicRole.Consumable),
            new RelicDefinition(RelicItemIds.IceHighEnergyCore, RelicCategory.TechIce, RelicTier.High, 445, 2, 2, "Items/items_tool", "powerblock"),
            new RelicDefinition(RelicItemIds.IceCryoCatalyst, RelicCategory.TechIce, RelicTier.High, 360, 1, 2, "Items/items_amenities", "perfume1", RelicRole.Consumable),
            new RelicDefinition(RelicItemIds.IceBatteryBlueprint, RelicCategory.TechIce, RelicTier.High, 350, 2, 2, "Items/itematlas", "codebook"),
            new RelicDefinition(RelicItemIds.IceWeatherBlackbox, RelicCategory.TechIce, RelicTier.High, 430, 2, 2, "Items/items_tool", "desequencer"),
            new RelicDefinition(RelicItemIds.IceZeroGenePlant, RelicCategory.TechIce, RelicTier.Top, 800, 2, 2, "Items/items_amenities", "plant1"),
            new RelicDefinition(RelicItemIds.IceQuantumDataCore, RelicCategory.TechIce, RelicTier.Top, 920, 3, 2, "Items/items_tool", "desequencer"),

            // ---- 土块历史收藏品（20 种：4 低 / 7 中 / 7 高 / 2 顶，基础价值整体高于同档次冰块遗物） ----
            new RelicDefinition(RelicItemIds.EarthCoin, RelicCategory.HistoryEarth, RelicTier.Low, 50, 1, 1, "Items/itematlas", "coin"),
            new RelicDefinition(RelicItemIds.EarthOreLantern, RelicCategory.HistoryEarth, RelicTier.Low, 65, 2, 3, "Items/items_tool2", "flashlight"),
            new RelicDefinition(RelicItemIds.EarthSupplyVoucher, RelicCategory.HistoryEarth, RelicTier.Low, 75, 2, 2, "Items/itematlas", "newspaper"),
            new RelicDefinition(RelicItemIds.EarthHistDoc, RelicCategory.HistoryEarth, RelicTier.Low, 85, 2, 3, "Items/itematlas", "codebook"),
            new RelicDefinition(RelicItemIds.EarthPocketWatch, RelicCategory.HistoryEarth, RelicTier.Mid, 180, 2, 2, "Items/itematlas", "coin"),
            new RelicDefinition(RelicItemIds.EarthAstroCrystal, RelicCategory.HistoryEarth, RelicTier.Mid, 210, 2, 2, "Items/items_amenities", "perfume1"),
            new RelicDefinition(RelicItemIds.EarthMinePact, RelicCategory.HistoryEarth, RelicTier.Mid, 240, 2, 3, "Items/itematlas", "codebook"),
            new RelicDefinition(RelicItemIds.EarthLeylineGunpowder, RelicCategory.HistoryEarth, RelicTier.Mid, 200, 0, 0, "Items/items_reload", "gun_powder", RelicRole.Consumable),
            new RelicDefinition(RelicItemIds.EarthLeylineCenser, RelicCategory.HistoryEarth, RelicTier.Mid, 195, 2, 2, "Items/items_amenities", "perfume1"),
            new RelicDefinition(RelicItemIds.EarthAgingSand, RelicCategory.HistoryEarth, RelicTier.Mid, 175, 1, 2, "Items/items_amenities", "perfume2", RelicRole.Consumable),
            new RelicDefinition(RelicItemIds.EarthSpiritDew, RelicCategory.HistoryEarth, RelicTier.Mid, 220, 1, 2, "Items/items_amenities", "perfume1", RelicRole.Consumable),
            new RelicDefinition(RelicItemIds.EarthLeylineCompass, RelicCategory.HistoryEarth, RelicTier.High, 335, 2, 2, "Items/itematlas", "coin", RelicRole.Consumable),
            new RelicDefinition(RelicItemIds.EarthRoyalGoldCoin, RelicCategory.HistoryEarth, RelicTier.High, 315, 1, 1, "Items/itematlas", "coin"),
            new RelicDefinition(RelicItemIds.EarthBronzeVessel, RelicCategory.HistoryEarth, RelicTier.High, 390, 3, 2, "Items/items_amenities", "perfume1"),
            new RelicDefinition(RelicItemIds.EarthIllusionOintment, RelicCategory.HistoryEarth, RelicTier.High, 365, 2, 2, "Items/items_amenities", "perfume2", RelicRole.Consumable),
            new RelicDefinition(RelicItemIds.EarthGoldStatue, RelicCategory.HistoryEarth, RelicTier.High, 420, 2, 2, "Items/items_amenities", "perfume2"),
            new RelicDefinition(RelicItemIds.EarthEternalFire, RelicCategory.HistoryEarth, RelicTier.High, 450, 2, 2, "Items/items_amenities", "perfume2"),
            new RelicDefinition(RelicItemIds.EarthInfusionConduit, RelicCategory.HistoryEarth, RelicTier.High, 400, 2, 2, "Items/items_tool", "powerblock"),
            new RelicDefinition(RelicItemIds.EarthImperialSeal, RelicCategory.HistoryEarth, RelicTier.Top, 840, 3, 2, "Items/itematlas", "scav_medal"),
            new RelicDefinition(RelicItemIds.EarthLostCrown, RelicCategory.HistoryEarth, RelicTier.Top, 950, 3, 2, "Items/itematlas", "scav_medal"),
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
