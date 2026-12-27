using System;
using RelicArchive.Items;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 古代充能炉扩容与提速升级：
    /// 拖动真品「古代合金锭」到充能炉上即可累积升级点数（4 / 8 块），
    /// 等级 0(10×4, +10/晚) -> 1(10×6, +18/晚) -> 2(10×8, +26/晚)。
    /// </summary>
    internal static class ChargerUpgrade
    {
        public const string TagLevel = "relic_charger_upgrade_level";
        public const string TagPoints = "relic_charger_upgrade_points";
        public const int MaxLevel = 2;
        public const int BaseGridWidth = 10;
        public const int BaseGridHeight = 4;
        public const int HeightPerLevel = 2;
        public const int BaseChargePerNight = 10;
        public const int ChargeBonusPerLevel = 8;

        private static readonly AlloyUpgradeTrack Track = new AlloyUpgradeTrack(
            RelicItemIds.ChargerMachine,
            TagLevel,
            TagPoints,
            new[] { 4, 8 });

        public static event Action<GameItem> Upgraded
        {
            add => Track.Upgraded += value;
            remove => Track.Upgraded -= value;
        }

        public static void Register()
        {
            Track.Register();
        }

        public static int GetLevel(GameItem machine) => Track.GetLevel(machine);

        public static int GetPoints(GameItem machine) => Track.GetPoints(machine);

        public static int GetGridHeight(GameItem machine) => BaseGridHeight + GetLevel(machine) * HeightPerLevel;

        public static int GetChargePerNight(GameItem machine) => BaseChargePerNight + GetLevel(machine) * ChargeBonusPerLevel;

        public static int GetNextLevelRequirement(int level) => Track.GetNextLevelRequirement(level);
    }
}
