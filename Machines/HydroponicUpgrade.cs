using System;
using RelicArchive.Items;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 寒星古代水培机输出仓扩容升级（不提升性能）：
    /// 基础输出仓容 9×9（原版 9×6 的 1.5 倍面积）。
    /// 拖动真品「古代合金锭」到水培机上即可累积升级点数（4 / 8 块），
    /// 等级 0(9×9) -> 1(11×9) -> 2(13×9)。
    /// </summary>
    internal static class HydroponicUpgrade
    {
        public const string TagLevel = "relic_hydroponic_upgrade_level";
        public const string TagPoints = "relic_hydroponic_upgrade_points";
        public const int MaxLevel = 2;
        public const int BaseGridWidth = 9;
        public const int BaseGridHeight = 9; // 原版 9×6 的 1.5 倍（81 格 vs 54 格）
        public const int WidthPerLevel = 2;

        private static readonly AlloyUpgradeTrack Track = new AlloyUpgradeTrack(
            RelicItemIds.HydroponicMachine,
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

        public static int GetGridWidth(GameItem machine) => BaseGridWidth + GetLevel(machine) * WidthPerLevel;

        public static int GetNextLevelRequirement(int level) => Track.GetNextLevelRequirement(level);
    }
}
