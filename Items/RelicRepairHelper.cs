using System;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;

namespace RelicArchive.Items
{
    /// <summary>
    /// 冰块遗物实用化修复机制：
    /// 将「古代电子组件」拖拽至非仿制的「古代能源电池」或「古代神经接口模块」上，
    /// 消耗两者并修复为可实际使用的「古代超大容量电池（2000 kJ / 20 kW）」或「古代全能系统模组（全属性 +50%）」。
    /// </summary>
    internal static class RelicRepairHelper
    {
        public const int RepairedBatteryEnergy = 2000;
        public const int RepairedBatteryBandwidth = 20;
        public const int RepairedModuleBonusPct = 50;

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
                .SetName(LocUtil.Get($"item_{RelicItemIds.RepairedEnergyCell}_name", "古代超大容量电池"));

            ModContext.ApplySpriteWithFallback(item, RelicItemIds.IceEnergyCell, "Items/items_tool", "battery_dis100", 1, 2);
            item.SetShape(new GridShapeBuilder(1, 2).SetDataFill(1, 2, 1));
            item.shortDescription = LocUtil.Get(
                $"item_{RelicItemIds.RepairedEnergyCell}_desc",
                "经古代电子组件修复激活的旧时代高密度储能单元，拥有 2000 kJ 超大容量与 20 kW 输出功率，可正常充放电。");
            item.flavorText = LocUtil.Get(
                $"item_{RelicItemIds.RepairedEnergyCell}_flavor",
                "指示灯重新亮起沉稳的幽蓝光芒，足以支撑多台机器连续运转。");
            item.unitValue = 500;
            PowerHelper.InitPowerSourceItem(item, RepairedBatteryEnergy, RepairedBatteryBandwidth);
            return item;
        }

        public static GameItem CreateRepairedNeuralModule()
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.RepairedNeuralModule}_name", "古代全能系统模组"));

            ModContext.ApplySpriteWithFallback(item, RelicItemIds.IceNeuralLink, "Items/items_module", "module_yellow_2", 1, 1);
            item.SetShape(new GridShapeBuilder(1, 1).SetDataFill(1, 1, 1));
            item.shortDescription = LocUtil.Get(
                $"item_{RelicItemIds.RepairedNeuralModule}_desc",
                "经古代电子组件修复的旧时代神经桥接模组，可插入任意通用机器模组槽：性能 +50%、效率 +50%、质量 +50%。");
            item.flavorText = LocUtil.Get(
                $"item_{RelicItemIds.RepairedNeuralModule}_flavor",
                "微型冷却鳍片与金手指重新恢复导通，远超废土现有的一切改装模块。");
            item.unitValue = 800;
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
            return item != null && item.identifier == RelicItemIds.IceElecComp;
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
            return item != null && RelicStateHelper.GetQuality(item) != RelicQuality.Counterfeit;
        }

        private static void MayTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (!__result && IsRepairComponent(__instance) && GetRepairedOutputId(targetItem) != null)
            {
                __result = true;
            }
        }

        private static void CanTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (IsRepairComponent(__instance) && GetRepairedOutputId(targetItem) != null)
            {
                __result = IsGenuine(__instance) && IsGenuine(targetItem);
            }
        }

        private static bool OnTargetPrefix(GameItem __instance, GameItem targetItem)
        {
            if (!IsRepairComponent(__instance))
            {
                return true;
            }

            string outputId = GetRepairedOutputId(targetItem);
            if (outputId == null)
            {
                return true;
            }

            if (!IsGenuine(__instance) || !IsGenuine(targetItem))
            {
                return false;
            }

            try
            {
                GameInventory targetInv = targetItem.parentInventory;
                GameItem repaired = DirectoryMaster.Item(outputId);
                if (repaired == null)
                {
                    return false;
                }

                __instance.Destroy();
                targetItem.Destroy();

                if (targetInv != null && GraphUtils.TryAcceptAll(targetInv, repaired) > 0)
                {
                    AudioManager.Instance?.Play3("repair");
                    return false;
                }

                if (EmporiumEntry.Instance?.invElement != null &&
                    GraphUtils.TryAcceptAll(EmporiumEntry.Instance.invElement, repaired) > 0)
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
