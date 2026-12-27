using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 做旧机扩容与提速升级：
    /// 拖动任意真品「地脉系凡品遗物」（古钱币/矿工油灯/补给券/历史文献）到做旧机上累积升级点数（4 / 8 点，共 2 级）：
    /// Lv.0(6×4, 3%/晚 保底+5) -> Lv.1(8×5, 4%/晚 保底+6) -> Lv.2(10×6, 5%/晚 保底+8)。
    /// </summary>
    internal static class AgingUpgrade
    {
        public const string TagLevel = "relic_aging_upgrade_level";
        public const string TagPoints = "relic_aging_upgrade_points";
        public const int MaxLevel = 2;
        private static readonly int[] LevelRequirements = { 4, 8 };
        private static bool patchesInstalled;

        public static event Action<GameItem> Upgraded;

        public static void InstallPatches(Harmony harmony)
        {
            if (harmony == null || patchesInstalled)
            {
                return;
            }

            try
            {
                var mayMethod = AccessTools.Method(typeof(GameItem), nameof(GameItem.MayTarget), new[] { typeof(GameItem) });
                var canMethod = AccessTools.Method(typeof(GameItem), nameof(GameItem.CanTarget), new[] { typeof(GameItem) });
                var targetMethod = AccessTools.Method(typeof(GameItem), nameof(GameItem.Target), new[] { typeof(GameItem) });

                if (mayMethod != null)
                {
                    harmony.Patch(mayMethod, postfix: new HarmonyMethod(typeof(AgingUpgrade), nameof(MayTargetPostfix)));
                }
                if (canMethod != null)
                {
                    harmony.Patch(canMethod, postfix: new HarmonyMethod(typeof(AgingUpgrade), nameof(CanTargetPostfix)));
                }
                if (targetMethod != null)
                {
                    harmony.Patch(targetMethod, prefix: new HarmonyMethod(typeof(AgingUpgrade), nameof(OnTargetPrefix)));
                }
                patchesInstalled = true;
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("AgingUpgrade InstallPatches failed: " + ex);
            }
        }

        public static int GetLevel(GameItem machine)
        {
            return machine != null ? Math.Clamp(machine.ReadTagInt(TagLevel), 0, MaxLevel) : 0;
        }

        public static int GetPoints(GameItem machine)
        {
            return machine != null ? Math.Max(0, machine.ReadTagInt(TagPoints)) : 0;
        }

        public static int GetNextLevelRequirement(int level)
        {
            return level >= 0 && level < LevelRequirements.Length ? LevelRequirements[level] : 0;
        }

        public static (int width, int height) GetGridSize(GameItem machine)
        {
            switch (GetLevel(machine))
            {
                case 1: return (8, 5);
                case 2: return (10, 6);
                default: return (6, 4);
            }
        }

        public static int GetRatePercent(GameItem machine)
        {
            switch (GetLevel(machine))
            {
                case 1: return 4;
                case 2: return 5;
                default: return 3;
            }
        }

        public static long GetMinPerNight(GameItem machine)
        {
            switch (GetLevel(machine))
            {
                case 1: return 6L;
                case 2: return 8L;
                default: return 5L;
            }
        }

        private static bool IsUpgradeRelic(GameItem item)
        {
            if (item == null || !RelicStateHelper.IsAuthentic(item))
            {
                return false;
            }
            return item.identifier == RelicItemIds.EarthCoin
                || item.identifier == RelicItemIds.EarthOreLantern
                || item.identifier == RelicItemIds.EarthSupplyVoucher
                || item.identifier == RelicItemIds.EarthHistDoc;
        }

        private static bool IsAgingMachine(GameItem item)
        {
            return item != null && item.identifier == RelicItemIds.AgingMachine;
        }

        private static void MayTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (__result || !IsUpgradeRelic(__instance) || !IsAgingMachine(targetItem))
            {
                return;
            }
            if (GetLevel(targetItem) < MaxLevel)
            {
                __result = true;
            }
        }

        private static void CanTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (!IsUpgradeRelic(__instance) || !IsAgingMachine(targetItem))
            {
                return;
            }
            __result = GetLevel(targetItem) < MaxLevel;
        }

        private static bool OnTargetPrefix(GameItem __instance, GameItem targetItem)
        {
            if (!IsUpgradeRelic(__instance) || !IsAgingMachine(targetItem))
            {
                return true;
            }

            int oldLevel = GetLevel(targetItem);
            if (oldLevel >= MaxLevel)
            {
                return true;
            }

            if (TryAddPoint(targetItem))
            {
                __instance.Destroy();
                int newLevel = GetLevel(targetItem);
                AudioManager.Instance?.Play3(newLevel > oldLevel ? "scanner_activate" : "module_insert");
                return false;
            }

            return true;
        }

        private static bool TryAddPoint(GameItem machine)
        {
            int level = GetLevel(machine);
            if (level >= MaxLevel)
            {
                return false;
            }

            int points = GetPoints(machine) + 1;
            while (level < MaxLevel)
            {
                int req = LevelRequirements[level];
                if (points < req)
                {
                    break;
                }
                points -= req;
                level++;
            }

            if (level >= MaxLevel)
            {
                points = 0;
            }

            machine.ModifyTag(TagLevel, s => s.Enable().SetInt(level), skipValidate: true);
            machine.ModifyTag(TagPoints, s => s.Enable().SetInt(points), skipValidate: true);
            machine.SyncModifiedState();
            machine.Validate();
            Upgraded?.Invoke(machine);
            return true;
        }
    }

    /// <summary>
    /// 做旧机（Phase 4）：
    /// - 每晚固定为仓内未达上限的非消耗品遗物增加 1 晚做旧（上限 10 晚）。
    /// - 可拖入真品地脉系凡品遗物升级扩容与提速。
    /// 面板顺序（发布后不可变更）：电源(0) / 做旧仓(1) / 状态(2) / 便签(3)。
    /// </summary>
    internal static class AgingMachine
    {
        public const int Price = 500;
        private const int PowerDraw = 3;
        private const int GridW = 6;
        private const int GridH = 4;

        public static GameItem Create()
        {
            GameSlotInventory batterySlot = new GameSlotInventory();
            GameGridInventory chamberGrid = new GameGridInventory(GridW, GridH);
            GameSlotInventory noteSlot = new GameSlotInventory();
            MachineryText statusText = new MachineryText(null, 6, TMPro.HorizontalAlignmentOptions.Left, false).SetFillWidth(false);

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.PowerPanel(batterySlot),
                MachineHelper.Panel(LocUtil.Get("mech_label_aging_chamber", "做旧仓"), chamberGrid, "chamber"),
                MachineHelper.Panel(LocUtil.Get("mech_label_status", "状态"), statusText, "status"),
                MachineHelper.NotePanel(noteSlot));

            GameItem machine = RelicMachineCommon.CreateShell(
                RelicItemIds.AgingMachine,
                "Items/items_furniture",
                "dna_manipulator",
                3,
                3,
                Price,
                window);

            MachineryHelper.InitMachinery(machine, PowerDraw);
            MachineHelper.SetupBatterySlot(batterySlot, machine);

            ContainerHelper.AllowOnlyOwnedItemsExcludeContainers(chamberGrid);
            Func<GameItem, GameInventory, bool> prevRule = chamberGrid.mayInventoryAddItemFunc;
            chamberGrid.mayInventoryAddItemFunc = (item, inv) =>
                item != null
                && item.IsTag(RelicItemIds.TagRelic)
                && !item.IsTag(RelicItemIds.TagUseCharges)
                && (prevRule == null || prevRule(item, inv));
            RelicMachineCommon.RefuseTurboBoosters(chamberGrid);

            RelicMachineCommon.SetupGuideNote(machine, noteSlot, "mech_note_aging_name", "mech_note_aging_body");

            AgingEngine engine = new AgingEngine(machine, batterySlot, chamberGrid, statusText);
            RelicMachineCommon.BindStatusRefresh(engine.RefreshStatus, batterySlot, chamberGrid);
            Action syncCapacity = () =>
            {
                (int targetW, int targetH) = AgingUpgrade.GetGridSize(machine);
                if (chamberGrid.inventoryShape == null || chamberGrid.inventoryShape.width != targetW || chamberGrid.inventoryShape.height != targetH)
                {
                    chamberGrid.SetShape(targetW, targetH);
                }
                engine.RefreshStatus();
            };
            machine.onLoaded = (Action<GameItem>)Delegate.Combine(
                machine.onLoaded,
                (Action<GameItem>)(_ => syncCapacity()));
            AgingUpgrade.Upgraded += upgraded =>
            {
                if (ReferenceEquals(upgraded, machine))
                {
                    syncCapacity();
                }
            };
            ModHook.OnGameLoadedLate += syncCapacity;
            window.AddInventoryStateChangeAction(engine.RefreshStatus);
            machine.onCycleEndSlotItemFunc = (item, parentInventory, slot) => engine.RunCycle();
            engine.RefreshStatus();
            RelicMachineAnimator.SetActiveChecker(machine, () =>
                RelicMachineCommon.IsPowered(machine, batterySlot)
                && chamberGrid.childItems != null
                && chamberGrid.childItems.Count > 0);
            return machine;
        }
    }

    internal sealed class AgingEngine
    {
        private readonly GameItem machine;
        private readonly GameSlotInventory batterySlot;
        private readonly GameGridInventory chamberGrid;
        private readonly MachineryText statusText;

        public AgingEngine(
            GameItem machine,
            GameSlotInventory batterySlot,
            GameGridInventory chamberGrid,
            MachineryText statusText)
        {
            this.machine = machine;
            this.batterySlot = batterySlot;
            this.chamberGrid = chamberGrid;
            this.statusText = statusText;
        }

        public void RunCycle()
        {
            try
            {
                if (machine == null)
                {
                    return;
                }

                List<GameItem> relics = GetAgeableRelicsInChamber();
                if (relics.Count == 0)
                {
                    RefreshStatus();
                    return;
                }

                if (!RelicMachineCommon.TryDrawCyclePower(machine, batterySlot))
                {
                    RefreshStatus();
                    return;
                }

                int ratePct = AgingUpgrade.GetRatePercent(machine);
                long minPerNight = AgingUpgrade.GetMinPerNight(machine);
                foreach (GameItem relic in relics)
                {
                    RelicStateHelper.AddAgingNight(relic, 1, ratePct, minPerNight);
                }

                ModContext.Log?.Log($"AgingMachine aged {relics.Count} relic(s) by 1 night (+{ratePct}%/ea, min +{minPerNight}).");
                RefreshStatus();
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("AgingEngine RunCycle failed: " + ex);
            }
        }

        public void RefreshStatus()
        {
            if (statusText == null || machine == null)
            {
                return;
            }

            int level = AgingUpgrade.GetLevel(machine);
            int points = AgingUpgrade.GetPoints(machine);
            int req = AgingUpgrade.GetNextLevelRequirement(level);
            (int gridW, int gridH) = AgingUpgrade.GetGridSize(machine);
            int ratePct = AgingUpgrade.GetRatePercent(machine);
            long minPerNight = AgingUpgrade.GetMinPerNight(machine);

            List<GameItem> relics = GetAgeableRelicsInChamber();
            string header = LocUtil.Format(
                "machine_aging_header_v2",
                "等级 Lv.{0}/{1} | 仓容 {2}×{3} | +{4}%/晚 (保底+{5}, 上限 {6} 晚)",
                level, AgingUpgrade.MaxLevel, gridW, gridH, ratePct, minPerNight, RelicStateHelper.MaxAgingNights);
            string upgradeLine = level >= AgingUpgrade.MaxLevel
                ? LocUtil.Get("machine_aging_upgrade_max", "扩容升级: 已满级")
                : LocUtil.Format("machine_aging_upgrade_progress", "扩容升级: {0}/{1}（拖入真品地脉凡品遗物）", points, req);

            if (relics.Count == 0)
            {
                machine.ModifyTag(RelicMachineAnimator.AgingActiveTag, s => s.Enable().SetInt(0));
                bool hasAnyRelic = chamberGrid?.childItems != null && chamberGrid.childItems.Count > 0;
                string idleLine = hasAnyRelic
                    ? LocUtil.Get("machine_aging_maxed", "待机: 仓内遗物均已达到做旧上限")
                    : LocUtil.Get(RelicTextKeys.MachineAgingIdle, "待机: 请放入非消耗品遗物");
                statusText.SetText(header + "\n" + upgradeLine + "\n" + idleLine);
                return;
            }

            bool powered = RelicMachineCommon.IsPowered(machine, batterySlot);
            machine.ModifyTag(RelicMachineAnimator.AgingActiveTag, s => s.Enable().SetInt(powered ? 1 : 0));
            string powerLine = powered
                ? LocUtil.Format(RelicTextKeys.MachineAgingRunning, "运行中: 仓内 {0} 件遗物将在今晚做旧", relics.Count)
                : LocUtil.Format(RelicTextKeys.MachineAgingNoPower, "缺少电力: 仓内 {0} 件遗物暂停做旧", relics.Count);
            statusText.SetText(header + "\n" + upgradeLine + "\n" + powerLine);
        }

        private List<GameItem> GetAgeableRelicsInChamber()
        {
            List<GameItem> result = new List<GameItem>();
            List<GameItem> items = chamberGrid?.childItems;
            if (items == null)
            {
                return result;
            }
            foreach (GameItem item in items)
            {
                if (RelicStateHelper.CanAgeFurther(item))
                {
                    result.Add(item);
                }
            }
            return result;
        }
    }
}
