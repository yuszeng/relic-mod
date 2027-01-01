using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using UnityEngine;

namespace RelicArchive.Items
{
    /// <summary>
    /// 「古代高级滤水器」（relic_ice_bio_filter）兼容与升级逻辑：
    /// - 挂载原版 WATER_FILTER Tag 与 FILTER / WATER_PURIFICATION_SUPPLY 类型，原生兼容水壶、循环水系统等过滤槽。
    /// - 数值直接对齐原版可恢复高级滤水器（water_filter_adv，耐久 400、每晚恢复 +50、粒径 22）的 1.5 倍：
    ///   普通耐久 600（残 450 / 普 600 / 完 900 / 仿 200 无效），真品每晚自动恢复 +75 耐久（不销毁），
    ///   单步清除量为原版的 1.5 倍；仿制品不恢复且不生效。
    /// </summary>
    internal static class RelicBioFilterHelper
    {
        public const int FilterSize = 22;
        public const int NightlyRegenAmount = 75; // 原版 water_filter_adv (50) 的 1.5 倍

        public static void InstallPatches(Harmony harmony)
        {
            if (harmony == null)
            {
                return;
            }
            try
            {
                var handleFilter = AccessTools.Method(
                    typeof(WaterHelper),
                    nameof(WaterHelper.HandleFilter),
                    new[] { typeof(string), typeof(int), typeof(GameItem), typeof(GameItem) });

                if (handleFilter != null)
                {
                    harmony.Patch(handleFilter, prefix: new HarmonyMethod(typeof(RelicBioFilterHelper), nameof(HandleFilterPrefix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicBioFilterHelper InstallPatches failed: " + ex);
            }
        }

        public static void ConfigureFilterItem(GameItem item)
        {
            if (item == null)
            {
                return;
            }
            // 仅保留隐藏功能标签 WATER_FILTER 以兼容原版过滤槽，不挂日用品/过滤器/净水用品等可见商品类型，只显示「遗物」
            item.EnableTag("WATER_FILTER");
            item.ModifyTag("FILTER_SIZE_TAG", state => state.Enable().SetInt(FilterSize));
            AudioHelper.InitPlasticContainer(item);
            SyncDurabilityForQuality(item, RelicStateHelper.GetQuality(item), resetToMax: true);
            AttachRegenCallback(item);
        }

        public static void NormalizeSavedFilter(GameItem item)
        {
            if (item == null || item.identifier != RelicItemIds.IceBioFilter)
            {
                return;
            }
            item.EnableTag("WATER_FILTER");
            item.ModifyTag("FILTER_SIZE_TAG", state => state.Enable().SetInt(FilterSize));
            AttachRegenCallback(item);

            RelicQuality quality = RelicStateHelper.GetQuality(item);
            int targetMax = GetMaxDurabilityForQuality(quality);
            bool hasDurabilityTag = item.IsTag(DurabilityHelper.DURABILITY_TAG);
            bool hasFeature = item.IsAlreadyContainFeatureWithId(DurabilityHelper.DURABILITY_TAG);
            int currentMax = item.ReadTagInt(DurabilityHelper.MAX_DURABILITY_TAG);
            int realDurability = DurabilityHelper.GetRealDurability(item);

            if (!hasDurabilityTag || !hasFeature || currentMax <= 0 || (realDurability <= 0 && !item.IsTag(DurabilityHelper.DEFAULT_DURABILITY_TAG)))
            {
                DurabilityHelper.InitItemWithDurability(item, targetMax);
                ModContext.Log?.Log($"RelicBioFilterHelper repaired legacy filter durability -> {targetMax}/{targetMax} ({quality}).");
            }
            else
            {
                SyncDurabilityForQuality(item, quality, resetToMax: false);
            }
        }

        private static void AttachRegenCallback(GameItem item)
        {
            item.onCycleEndSlotItemFunc = (curItem, _, __) =>
            {
                if (curItem != null && RelicStateHelper.IsAuthentic(curItem))
                {
                    DurabilityHelper.ChangeDurability(curItem, NightlyRegenAmount);
                }
            };
        }

        public static int GetMaxDurabilityForQuality(RelicQuality quality)
        {
            switch (quality)
            {
                case RelicQuality.Counterfeit:
                    return 200;
                case RelicQuality.Damaged:
                    return 450;
                case RelicQuality.Perfect:
                    return 900;
                default:
                    return 600;
            }
        }

        public static void SyncDurabilityForQuality(GameItem item, RelicQuality quality, bool resetToMax)
        {
            if (item == null)
            {
                return;
            }
            int targetMax = GetMaxDurabilityForQuality(quality);
            int currentMax = item.ReadTagInt(DurabilityHelper.MAX_DURABILITY_TAG);
            bool hasTag = item.IsTag(DurabilityHelper.DURABILITY_TAG);
            bool hasFeature = item.IsAlreadyContainFeatureWithId(DurabilityHelper.DURABILITY_TAG);
            if (currentMax <= 0 || !hasTag || !hasFeature)
            {
                DurabilityHelper.InitItemWithDurability(item, targetMax);
                return;
            }

            if (resetToMax)
            {
                DurabilityHelper.SetDurability(item, targetMax, targetMax, targetMax);
            }
            else if (currentMax != targetMax)
            {
                int cur = DurabilityHelper.GetRealDurability(item);
                float ratio = Mathf.Clamp01((float)cur / currentMax);
                int scaled = Math.Max(1, Mathf.RoundToInt(targetMax * ratio));
                DurabilityHelper.SetDurability(item, Math.Min(targetMax, scaled), targetMax, targetMax);
            }
        }

        private static bool HandleFilterPrefix(string identifier, int amount, GameItem sourceContainer, GameItem filter, ref int __result)
        {
            if (filter == null || filter.identifier != RelicItemIds.IceBioFilter)
            {
                return true;
            }

            if (amount <= 0)
            {
                __result = 0;
                return false;
            }

            if (identifier == "water" || identifier == "microbe")
            {
                __result = amount;
                return false;
            }

            if (!RelicStateHelper.IsAuthentic(filter))
            {
                __result = amount;
                return false;
            }

            int realDurability = DurabilityHelper.GetRealDurability(filter);
            if (realDurability <= 0)
            {
                __result = amount;
                return false;
            }

            Liquid liquid = Liquid.Liquids.Find(l => identifier.Equals(l.identifier));
            if (liquid == null || FilterSize > liquid.particleSize)
            {
                __result = amount;
                return false;
            }

            int originalAmount = amount;
            int minRemaining = (int)(originalAmount * liquid.filterMinimumPurity);
            int volumePerStep = liquid.filterVolumeRemoved > 0 ? Math.Max(1, liquid.filterVolumeRemoved * 3 / 2) : 1500;
            int durabilityPerStep = liquid.filterDurabilityUsage > 0 ? liquid.filterDurabilityUsage : 1;

            int iterations = 0;
            while (realDurability > 0 && amount > minRemaining && iterations < 10000)
            {
                DurabilityHelper.ChangeDurability(filter, -durabilityPerStep);
                realDurability = DurabilityHelper.GetRealDurability(filter);
                amount -= volumePerStep;
                iterations++;
            }

            amount = Mathf.Clamp(amount, minRemaining, originalAmount);

            __result = Math.Max(0, amount);
            return false;
        }
    }
}
