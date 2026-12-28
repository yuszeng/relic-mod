using System;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;

namespace RelicArchive.Items
{
    /// <summary>
    /// 冰块遗物实用化修复机制：
    /// 消耗 5 个真品「古代电子组件」与 5 个真品「古代金属零件」，
    /// 将非仿制的「古代能源电池」或「古代神经接口模块」修复为：
    /// 「古代能量电池（300 kJ / 20 kW，每晚自充能 +10 kJ）」或「古代全能系统模组（全属性 +50%）」。
    /// </summary>
    internal static class RelicRepairHelper
    {
        public const int RepairedBatteryEnergy = 300;
        public const int RepairedBatteryBandwidth = 20;
        public const int RepairedBatterySelfChargePerNight = 6;
        private const string TagBatterySelfCharge = "RELIC_BATTERY_SELF_CHARGE";

        public static void ApplyBatteryQualityStats(GameItem repaired, RelicQuality sourceQuality)
        {
            if (repaired == null || repaired.identifier != RelicItemIds.RepairedEnergyCell)
            {
                return;
            }

            int maxEnergy;
            int selfCharge;
            long value;
            switch (sourceQuality)
            {
                case RelicQuality.Perfect:
                    maxEnergy = 360;
                    selfCharge = 8;
                    value = 450;
                    break;
                case RelicQuality.Damaged:
                case RelicQuality.Counterfeit:
                    maxEnergy = 240;
                    selfCharge = 4;
                    value = 280;
                    break;
                default:
                    maxEnergy = RepairedBatteryEnergy;
                    selfCharge = RepairedBatterySelfChargePerNight;
                    value = 350;
                    break;
            }

            repaired.unitValue = value;
            repaired.ModifyTag("power_source_item_max_energy", s => s.Enable().SetInt(maxEnergy), skipValidate: true);
            repaired.ModifyTag("power_source_item_energy", s => s.Enable().SetInt(maxEnergy), skipValidate: true);
            repaired.ModifyTag(TagBatterySelfCharge, s => s.Enable().SetInt(selfCharge), skipValidate: true);
            repaired.SyncModifiedState();
        }
        public const int RepairedModuleBonusPct = 50;
        public const int RequiredRepairCount = 5;
        private const string TagRepairComps = "relic_repair_comp_count";
        private const string TagRepairParts = "relic_repair_part_count";

        public static (int comps, int parts) GetRepairProgress(GameItem relic)
        {
            if (relic == null)
            {
                return (0, 0);
            }
            int comps = Math.Clamp(relic.ReadTagInt(TagRepairComps), 0, RequiredRepairCount);
            int parts = Math.Clamp(relic.ReadTagInt(TagRepairParts), 0, RequiredRepairCount);
            return (comps, parts);
        }

        public static void InstallPatches(Harmony harmony)
        {
            if (harmony == null)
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
                    harmony.Patch(mayMethod, postfix: new HarmonyMethod(typeof(RelicRepairHelper), nameof(MayTargetPostfix)));
                }
                if (canMethod != null)
                {
                    harmony.Patch(canMethod, postfix: new HarmonyMethod(typeof(RelicRepairHelper), nameof(CanTargetPostfix)));
                }
                if (targetMethod != null)
                {
                    harmony.Patch(targetMethod, prefix: new HarmonyMethod(typeof(RelicRepairHelper), nameof(OnTargetPrefix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicRepairHelper InstallPatches failed: " + ex);
            }
        }

        public static GameItem CreateRepairedEnergyCell()
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.RepairedEnergyCell}_name", "古代能量电池"));

            ModContext.ApplySpriteWithFallback(item, RelicItemIds.IceEnergyCell, "Items/items_tool", "battery_dis100", 1, 2);
            item.SetShape(new GridShapeBuilder(1, 2).SetDataFill(1, 2, 1));
            item.shortDescription = LocUtil.Get(
                $"item_{RelicItemIds.RepairedEnergyCell}_desc",
                "经古代材料修复激活的旧时代高密度储能单元，容量 300 kJ、输出 20 kW，且每晚自动恢复 +6 kJ 电量。");
            item.flavorText = LocUtil.Get(
                $"item_{RelicItemIds.RepairedEnergyCell}_flavor",
                "指示灯重新亮起沉稳的幽蓝光芒，内部微型冷核仍在缓慢自发聚能。");
            item.unitValue = 350;
            PowerHelper.InitPowerSourceItem(item, RepairedBatteryEnergy, RepairedBatteryBandwidth);
            item.onCycleEndSlotItemFunc = (curItem, _, __) =>
            {
                if (curItem == null)
                {
                    return;
                }
                int cur = curItem.ReadTagInt("power_source_item_energy");
                int max = curItem.ReadTagInt("power_source_item_max_energy");
                if (cur < max)
                {
                    int charge = curItem.IsTag(TagBatterySelfCharge)
                        ? Math.Max(1, curItem.ReadTagInt(TagBatterySelfCharge))
                        : RepairedBatterySelfChargePerNight;
                    PowerHelper.ChargeBattery(curItem, charge, ignoreBlackout: true);
                }
            };
            return item;
        }

        public static GameItem CreateRepairedNeuralModule()
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.RepairedNeuralModule}_name", "古代全能系统模组"));

            ModContext.ApplySpriteWithFallback(item, RelicItemIds.IceNeuralLink, "Items/items_module", "module_yellow_2", 2, 2);
            item.SetShape(new GridShapeBuilder(2, 2).SetDataFill(2, 2, 1));
            item.shortDescription = LocUtil.Get(
                $"item_{RelicItemIds.RepairedNeuralModule}_desc",
                "经古代电子组件修复的旧时代神经桥接模组，可插入任意通用机器模组槽：性能 +50%、效率 +50%、质量 +50%。");
            item.flavorText = LocUtil.Get(
                $"item_{RelicItemIds.RepairedNeuralModule}_flavor",
                "微型冷却鳍片与金手指重新恢复导通，远超废土现有的一切改装模块。");
            item.unitValue = 550;
            ModuleHelper.InitModuleItem(
                item,
                "MODULE_TYPE_UNIVERSAL",
                RepairedModuleBonusPct,
                RepairedModuleBonusPct,
                RepairedModuleBonusPct);
            return item;
        }

        private static bool IsRepairComponent(GameItem item)
        {
            return item != null &&
                   (item.identifier == RelicItemIds.IceElecComp
                    || item.identifier == RelicItemIds.IceMetalPart
                    || item.identifier == RelicItemIds.CompactedElecComp
                    || item.identifier == RelicItemIds.CompactedMetalPart);
        }

        private static bool IsElecComponent(GameItem item)
        {
            return item != null
                && (item.identifier == RelicItemIds.IceElecComp || item.identifier == RelicItemIds.CompactedElecComp);
        }

        private static bool IsMetalComponent(GameItem item)
        {
            return item != null
                && (item.identifier == RelicItemIds.IceMetalPart || item.identifier == RelicItemIds.CompactedMetalPart);
        }

        private static string GetRepairedOutputId(GameItem target)
        {
            if (target == null)
            {
                return null;
            }
            if (target.identifier == RelicItemIds.IceEnergyCell)
            {
                return RelicItemIds.RepairedEnergyCell;
            }
            if (target.identifier == RelicItemIds.IceNeuralLink)
            {
                return RelicItemIds.RepairedNeuralModule;
            }
            return null;
        }

        private static bool IsGenuine(GameItem item)
        {
            if (item == null)
            {
                return false;
            }
            if (RelicCompactorHelper.IsCompactedPack(item))
            {
                return RelicCompactorHelper.GetCount(item) > 0;
            }
            return RelicStateHelper.GetQuality(item) != RelicQuality.Counterfeit;
        }

        private static bool ResolveRepairPair(GameItem source, GameItem target, out GameItem componentItem, out GameItem relicTarget)
        {
            if (IsRepairComponent(source) && GetRepairedOutputId(target) != null)
            {
                componentItem = source;
                relicTarget = target;
                return true;
            }
            if (GetRepairedOutputId(source) != null && IsRepairComponent(target))
            {
                componentItem = target;
                relicTarget = source;
                return true;
            }
            componentItem = null;
            relicTarget = null;
            return false;
        }

        private static void MayTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (!__result && ResolveRepairPair(__instance, targetItem, out _, out _))
            {
                __result = true;
            }
        }

        private static void CanTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (ResolveRepairPair(__instance, targetItem, out GameItem compItem, out GameItem relicTarget))
            {
                if (!GeneralHelper.IsItemOwned(compItem) || !GeneralHelper.IsItemOwned(relicTarget)
                    || !IsGenuine(compItem) || !IsGenuine(relicTarget))
                {
                    __result = false;
                    return;
                }
                (int comps, int parts) = GetRepairProgress(relicTarget);
                __result = IsElecComponent(compItem)
                    ? comps < RequiredRepairCount
                    : parts < RequiredRepairCount;
            }
        }

        private static bool OnTargetPrefix(GameItem __instance, GameItem targetItem)
        {
            if (!ResolveRepairPair(__instance, targetItem, out GameItem compItem, out GameItem relicTarget))
            {
                return true;
            }

            string outputId = GetRepairedOutputId(relicTarget);
            if (outputId == null)
            {
                return true;
            }

            if (!GeneralHelper.IsItemOwned(compItem) || !GeneralHelper.IsItemOwned(relicTarget)
                || !IsGenuine(compItem) || !IsGenuine(relicTarget))
            {
                return false;
            }

            try
            {
                (int comps, int parts) = GetRepairProgress(relicTarget);
                if (IsElecComponent(compItem))
                {
                    if (comps >= RequiredRepairCount)
                    {
                        return false;
                    }
                    comps++;
                    relicTarget.ModifyTag(TagRepairComps, s => s.Enable().SetInt(comps), skipValidate: true);
                }
                else if (IsMetalComponent(compItem))
                {
                    if (parts >= RequiredRepairCount)
                    {
                        return false;
                    }
                    parts++;
                    relicTarget.ModifyTag(TagRepairParts, s => s.Enable().SetInt(parts), skipValidate: true);
                }
                else
                {
                    return false;
                }

                if (RelicCompactorHelper.IsCompactedPack(compItem))
                {
                    RelicCompactorHelper.ConsumeOneUnit(compItem);
                }
                else
                {
                    compItem.Destroy();
                }

                if (comps < RequiredRepairCount || parts < RequiredRepairCount)
                {
                    relicTarget.SyncModifiedState();
                    AudioManager.Instance?.Play3("module_insert");
                    return false;
                }

                GameInventory targetInv = relicTarget.parentInventory;
                RelicQuality sourceQuality = RelicStateHelper.GetQuality(relicTarget);
                GameItem repaired = DirectoryMaster.Item(outputId);
                if (repaired == null)
                {
                    return false;
                }
                if (outputId == RelicItemIds.RepairedEnergyCell)
                {
                    ApplyBatteryQualityStats(repaired, sourceQuality);
                }

                relicTarget.Destroy();

                if (targetInv != null && GraphUtils.TryAcceptAll(targetInv, repaired) == 0)
                {
                    AudioManager.Instance?.Play3("repair");
                    return false;
                }

                if (EmporiumEntry.Instance?.invElement != null &&
                    GraphUtils.TryAcceptAll(EmporiumEntry.Instance.invElement, repaired) == 0)
                {
                    AudioManager.Instance?.Play3("repair");
                    return false;
                }

                if (EmporiumEntry.Instance?.backInvinvElement != null)
                {
                    GraphUtils.TryAcceptAll(EmporiumEntry.Instance.backInvinvElement, repaired);
                }
                AudioManager.Instance?.Play3("repair");
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicRepairHelper OnTargetPrefix failed: " + ex);
            }

            return false;
        }
    }
}
