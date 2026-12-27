using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Core
{
    /// <summary>
    /// 四大传世遗物特性统一管理器：
    /// - 全局规则：仅真品生效，同类传世遗物全店最多 1 件生效（不可叠加），持有即生效。
    /// - 古代零号基因原株：每天结算 25% 概率产出 1 份随机原版食物（按 dayCounter 幂等）。
    /// - 古代量子数据核心：全店通电机器工作速度稳定 +25%，且每日清晨 25% 概率凝聚 1 份基础零件。
    /// - 古代失落文明王冠：常驻提升店铺吸引力 (+150)。
    /// - 古代量子数据核心：真品持有时，切开机永不切空（任意等级均生效），且完美品质基础出率 +10%。
    /// - 古代秘银天平：过夜结算且违禁品涉案金额 > 0 时，按 dayCounter 确定性消除 0~500 信用点记录。
    /// </summary>
    internal static class RelicAuraManager
    {
        public const int CrownAttractivenessBonus = 150;
        public const int QuantumPerfectBonusPercent = 10;

        private const string ZeroGeneDayKey = "aura_zero_gene_day";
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

        public static bool HasExistingTopRelic(string relicId)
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
                    if (item != null && item.identifier == relicId)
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
                    if (item != null && item.identifier == relicId)
                    {
                        return true;
                    }
                }
            }

            return false;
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

        public static bool HasQuantumScanAura()
        {
            return HasAuthenticTopRelic(RelicItemIds.IceQuantumDataCore);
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

            if (EmporiumEntry.Instance?.showcaseElement != null)
            {
                List<GameItem> showcaseItems = GraphUtils.FindAllChildrenType<GameItem>(EmporiumEntry.Instance.showcaseElement);
                if (showcaseItems != null)
                {
                    int projectorCount = 0;
                    for (int i = 0; i < showcaseItems.Count; i++)
                    {
                        GameItem item = showcaseItems[i];
                        if (item != null
                            && item.identifier == RelicItemIds.IceStarProjector
                            && RelicStateHelper.IsAuthentic(item))
                        {
                            projectorCount++;
                        }
                    }
                    if (projectorCount > 0)
                    {
                        __result += Math.Min(60, projectorCount * 20);
                    }
                }
            }

            int swapStage = Story.SwapDiceStory.GetStage();
            if (swapStage == 5)
            {
                __result += 80;
            }
            else if (swapStage == 6)
            {
                __result += 100;
            }
        }
    }
}
