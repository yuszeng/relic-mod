using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Core
{
    /// <summary>
    /// 四大顶级遗物唯一光环统一管理器：
    /// - 全局规则：仅真品生效，同类顶级遗物全店最多 1 件生效（不可叠加），持有即生效。
    /// - 古代零号基因原株：每天结算 25% 概率产出 1 份随机原版食物（按 dayCounter 幂等）。
    /// - 古代量子数据核心：每天按 dayCounter 确定性生成全店通电机器效率波动 (-10% ~ +35%)。
    /// - 古代失落文明王冠：常驻提升店铺吸引力 (+150)。
    /// - 古代秘银天平：过夜结算且违禁品涉案金额 > 0 时，按 dayCounter 确定性消除 0~500 信用点记录。
    /// </summary>
    internal static class RelicAuraManager
    {
        public const int CrownAttractivenessBonus = 150;

        private const string ZeroGeneDayKey = "aura_zero_gene_day";
        private const string QuantumCoreDayKey = "aura_quantum_core_day";
        private const string MithrilScaleDayKey = "aura_mithril_scale_day";

        private static readonly string[] VanillaFoodPool =
        {
            "processed_milk",
            "processed_juice",
            "processed_meat",
            "cup_noodle",
            "water_ration",
            "processed_cheese",
            "cat_bar",
            "li_eat_snackbar",
            "beis_icecream",
        };

        private static Harmony harmony;

        public static void Install()
        {
            if (harmony != null)
            {
                return;
            }

            ModHook.OnWakingUpLate += OnMorningSettlement;

            try
            {
                harmony = new Harmony("com.relicarchive.auras");

                var attractMethod = AccessTools.Method(typeof(PlayerStore), nameof(PlayerStore.GetCurrentStoreAttractiveness));
                if (attractMethod != null)
                {
                    harmony.Patch(attractMethod, postfix: new HarmonyMethod(typeof(RelicAuraManager), nameof(AttractivenessPostfix)));
                }

                var moduleMethod = AccessTools.Method(
                    typeof(ModuleHelper),
                    nameof(ModuleHelper.ApplyBasicModuleEffect),
                    new[] { typeof(GameInventory), typeof(GameItem), typeof(GameItem) });
                if (moduleMethod != null)
                {
                    harmony.Patch(moduleMethod, postfix: new HarmonyMethod(typeof(RelicAuraManager), nameof(ApplyBasicModuleEffectPostfix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicAuraManager Install failed: " + ex);
            }
        }

        public static void Uninstall()
        {
            ModHook.OnWakingUpLate -= OnMorningSettlement;
            harmony?.UnpatchAll(harmony.Id);
            harmony = null;
        }

        public static bool HasAuthenticTopRelic(string relicId)
        {
            if (string.IsNullOrEmpty(relicId) || PlayerStore.Instance == null)
            {
                return false;
            }

            List<GameItem> owned = PlayerStore.Instance.FindAllItem(true);
            if (owned != null)
            {
                foreach (GameItem item in owned)
                {
                    if (item != null && item.identifier == relicId && RelicStateHelper.IsAuthentic(item))
                    {
                        return true;
                    }
                }
            }

            List<GameItem> parked = HiddenStashHelper.GetParkedItems();
            if (parked != null)
            {
                foreach (GameItem item in parked)
                {
                    if (item != null && item.identifier == relicId && RelicStateHelper.IsAuthentic(item))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public static int GetQuantumEfficiencyDeltaPercent()
        {
            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            return GetQuantumEfficiencyDeltaPercent(day);
        }

        public static int GetQuantumEfficiencyDeltaPercent(int day)
        {
            unchecked
            {
                uint h = (uint)(day * 747796405 + 2891336453);
                h ^= h >> 16;
                h *= 2246822519u;
                h ^= h >> 13;
                return (int)(h % 46u) - 10; // [-10, +35]
            }
        }

        public static int GetMithrilScaleReduction(int day)
        {
            unchecked
            {
                uint h = (uint)(day * 1597334677 + 3812015801);
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                return (int)(h % 501u); // [0, 500]
            }
        }

        private static void OnMorningSettlement()
        {
            try
            {
                if (PlayerStore.Instance == null || StoreStation.Instance == null)
                {
                    return;
                }

                int day = StoreStation.Instance.dayCounter;

                SettleZeroGenePlant(day);
                SettleQuantumDataCore(day);
                SettleMithrilScale(day);
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicAuraManager OnMorningSettlement failed: " + ex);
            }
        }

        private static void SettleZeroGenePlant(int day)
        {
            if (RelicSaveData.GetInt(ZeroGeneDayKey, -1) == day)
            {
                return;
            }
            if (!HasAuthenticTopRelic(RelicItemIds.IceZeroGenePlant))
            {
                return;
            }

            RelicSaveData.SetInt(ZeroGeneDayKey, day);
            if (UnityEngine.Random.Range(0, 100) >= 25)
            {
                return;
            }

            string foodId = VanillaFoodPool[UnityEngine.Random.Range(0, VanillaFoodPool.Length)];
            GameItem food = ItemSpawner.Spawn(foodId);
            if (food == null)
            {
                return;
            }

            GraphUtils.EmporiumTryAdd(food);
            StoreUIManager.Instance?.Notify(LocUtil.Format(
                "msg_aura_zero_gene_food",
                "古代零号基因原株今晨结出了营养组织，店铺仓库新增 1 份「{0}」。",
                food.name));
        }

        private static void SettleQuantumDataCore(int day)
        {
            if (RelicSaveData.GetInt(QuantumCoreDayKey, -1) == day)
            {
                return;
            }
            if (!HasAuthenticTopRelic(RelicItemIds.IceQuantumDataCore))
            {
                return;
            }

            RelicSaveData.SetInt(QuantumCoreDayKey, day);
            int delta = GetQuantumEfficiencyDeltaPercent(day);
            string sign = delta >= 0 ? "+" : string.Empty;
            StoreUIManager.Instance?.Notify(LocUtil.Format(
                "msg_aura_quantum_core_morning",
                "古代量子数据核心算力波动：今日全店通电机器效率 {0}{1}%。",
                sign,
                delta));
        }

        private static void SettleMithrilScale(int day)
        {
            if (RelicSaveData.GetInt(MithrilScaleDayKey, -1) == day)
            {
                return;
            }
            if (!HasAuthenticTopRelic(RelicItemIds.EarthImperialSeal))
            {
                return;
            }

            SecData sec = PlayerStore.Instance?.secData;
            if (sec == null || sec.crimeTypes == null || sec.crimeAmount == null)
            {
                return;
            }

            int totalContraband = sec.GetContrabandTotalCrimeValue();
            RelicSaveData.SetInt(MithrilScaleDayKey, day);

            // 本来就是 0 时静默不刷屏
            if (totalContraband <= 0)
            {
                return;
            }

            int roll = GetMithrilScaleReduction(day);
            if (roll <= 0)
            {
                StoreUIManager.Instance?.Notify(LocUtil.Get(
                    "msg_aura_mithril_scale_zero",
                    "古代秘银天平的指针今日纹丝不动，未消除任何违禁品涉案记录。"));
                return;
            }

            int remaining = roll;
            int reduced = 0;
            for (int i = 0; i < sec.crimeTypes.Count && i < sec.crimeAmount.Count && remaining > 0; i++)
            {
                if (!sec.IsContrabandCrime(sec.crimeTypes[i]) || sec.crimeAmount[i] <= 0)
                {
                    continue;
                }
                int cut = Math.Min(sec.crimeAmount[i], remaining);
                sec.crimeAmount[i] -= cut;
                remaining -= cut;
                reduced += cut;
            }

            if (reduced > 0)
            {
                StoreUIManager.Instance?.Notify(LocUtil.Format(
                    "msg_aura_mithril_scale_reduced",
                    "古代秘银天平悄然倾斜，昨夜消除了 {0} 信用点的违禁品涉案记录。",
                    reduced));
            }
        }

        private static void AttractivenessPostfix(ref int __result)
        {
            if (HasAuthenticTopRelic(RelicItemIds.EarthLostCrown))
            {
                __result += CrownAttractivenessBonus;
            }
        }

        private static void ApplyBasicModuleEffectPostfix(GameInventory invModule, GameItem item, GameItem system)
        {
            if (system == null || !HasAuthenticTopRelic(RelicItemIds.IceQuantumDataCore))
            {
                return;
            }

            if (!system.IsGameItemType("MACHINE") || MachineryHelper.GetMachinePowerUsage(system) <= 0)
            {
                return;
            }

            int speed = system.GetTagReadonly(MachineProgressHelper.CURRENT_PROCESSING_SPEED_TAG).GetInt();
            if (speed <= 0)
            {
                return;
            }

            int delta = GetQuantumEfficiencyDeltaPercent();
            if (delta == 0)
            {
                return;
            }

            int adjusted = Math.Max(1, (int)Math.Round(speed * (100 + delta) / 100.0, MidpointRounding.AwayFromZero));
            system.ModifyTag(MachineProgressHelper.CURRENT_PROCESSING_SPEED_TAG, s => s.SetInt(adjusted));
        }
    }
}
