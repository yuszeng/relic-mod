using System;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;

namespace RelicArchive.Items
{
    /// <summary>
    /// 常规遗物拖拽目标机制：
    /// - 古代地脉罗盘（真品，3次）：拖至未切开的封存冰块/土块，附加「地脉共鸣」标记。
    /// - 古代幻光魔膏（真品，3次）：拖至任意待售商品，附加「幻光镀层」特性（估价/卖价 +25%~30%）。
    /// </summary>
    internal static class RelicConsumableTargetHelper
    {
        public const int DefaultCharges = 3;
        public const string IllusionFeatureId = "relic_illusion_coating";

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
                    harmony.Patch(mayMethod, postfix: new HarmonyMethod(typeof(RelicConsumableTargetHelper), nameof(MayTargetPostfix)));
                }
                if (canMethod != null)
                {
                    harmony.Patch(canMethod, postfix: new HarmonyMethod(typeof(RelicConsumableTargetHelper), nameof(CanTargetPostfix)));
                }
                if (targetMethod != null)
                {
                    harmony.Patch(targetMethod, prefix: new HarmonyMethod(typeof(RelicConsumableTargetHelper), nameof(OnTargetPrefix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicConsumableTargetHelper InstallPatches failed: " + ex);
            }
        }

        public static int GetRemainingCharges(GameItem item)
        {
            if (item == null)
            {
                return 0;
            }
            if (!item.IsTag(RelicItemIds.TagUseCharges))
            {
                return DefaultCharges;
            }
            return Math.Max(0, item.ReadTagInt(RelicItemIds.TagUseCharges));
        }

        public static void InitCharges(GameItem item, int charges = DefaultCharges)
        {
            if (item == null)
            {
                return;
            }
            item.ModifyTag(RelicItemIds.TagUseCharges, t => t.Enable().SetInt(charges), skipValidate: true);
        }

        private static bool IsCompass(GameItem item) => item != null && item.identifier == RelicItemIds.EarthLeylineCompass;
        private static bool IsOintment(GameItem item) => item != null && item.identifier == RelicItemIds.EarthIllusionOintment;

        private static bool CanUseCompassOn(GameItem compass, GameItem target)
        {
            return IsCompass(compass)
                && GeneralHelper.IsItemOwned(compass)
                && RelicStateHelper.IsAuthentic(compass)
                && GetRemainingCharges(compass) > 0
                && target != null
                && GeneralHelper.IsItemOwned(target)
                && RelicStateHelper.IsSealedBlock(target)
                && !target.IsTag(RelicItemIds.TagLeylineResonant);
        }

        private static bool CanUseOintmentOn(GameItem ointment, GameItem target)
        {
            return IsOintment(ointment)
                && GeneralHelper.IsItemOwned(ointment)
                && RelicStateHelper.IsAuthentic(ointment)
                && GetRemainingCharges(ointment) > 0
                && target != null
                && target != ointment
                && GeneralHelper.IsItemOwned(target)
                && !target.IsTag(RelicItemIds.TagIllusionCoating)
                && !target.IsGameItemType("MACHINE")
                && !target.IsTag("CONTAINER_TAG")
                && target.unitValue > 0;
        }

        private static void MayTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (__result || __instance == null || targetItem == null)
            {
                return;
            }
            if (IsCompass(__instance) && RelicStateHelper.IsSealedBlock(targetItem))
            {
                __result = true;
            }
            else if (IsOintment(__instance) && GeneralHelper.IsItemOwned(targetItem) && !targetItem.IsGameItemType("MACHINE") && !targetItem.IsTag("CONTAINER_TAG"))
            {
                __result = true;
            }
        }

        private static void CanTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (IsCompass(__instance) && RelicStateHelper.IsSealedBlock(targetItem))
            {
                __result = CanUseCompassOn(__instance, targetItem);
            }
            else if (IsOintment(__instance) && targetItem != null)
            {
                if (CanUseOintmentOn(__instance, targetItem))
                {
                    __result = true;
                }
            }
        }

        private static bool OnTargetPrefix(GameItem __instance, GameItem targetItem)
        {
            if (IsCompass(__instance) && RelicStateHelper.IsSealedBlock(targetItem))
            {
                if (!CanUseCompassOn(__instance, targetItem))
                {
                    return false;
                }

                targetItem.EnableTag(RelicItemIds.TagLeylineResonant, skipValidate: true);
                targetItem.SyncModifiedState();
                ConsumeCharge(__instance);
                AudioManager.Instance?.Play3("repair");
                StoreUIManager.Instance?.Notify(LocUtil.Get(
                    "msg_leyline_compass_applied",
                    "地脉罗盘指针剧烈震颤，封存块已附加「地脉共鸣」：切开必不出空且高阶掉落大幅提升！"));
                return false;
            }

            if (IsOintment(__instance) && CanUseOintmentOn(__instance, targetItem))
            {
                int bonusPct = UnityEngine.Random.Range(25, 31);
                targetItem.EnableTag(RelicItemIds.TagIllusionCoating, skipValidate: true);
                targetItem.ModifyTag(RelicItemIds.TagIllusionBonusPct, t => t.Enable().SetInt(bonusPct), skipValidate: true);

                ItemFeature feature = targetItem.FindItemFeatureByID(IllusionFeatureId);
                if (feature == null)
                {
                    feature = new ItemFeature(ItemFeature.FeatureType.Normale);
                    feature.identifier = IllusionFeatureId;
                    feature.category = IllusionFeatureId;
                    feature.valueStage = ItemFeature.ValueStage.Innate;
                    targetItem.AddItemFeature(feature);
                }

                string display = LocUtil.Format("item_feature_illusion_coating", "幻光镀层 (+{0}%)", bonusPct);
                feature.isDisabled = false;
                feature.SetPublicDisplay(display);
                feature.SetActualDisplay(display);
                feature.isFeatureMatch = true;
                feature.isExposable = false;
                feature.SetPreExposedValueMod(bonusPct);
                targetItem.SyncModifiedState();

                ConsumeCharge(__instance);
                AudioManager.Instance?.Play3("repair");
                StoreUIManager.Instance?.Notify(LocUtil.Format(
                    "msg_illusion_ointment_applied",
                    "「{0}」已涂抹幻光镀层，当前估价临时提升 +{1}%！",
                    targetItem.name,
                    bonusPct));
                return false;
            }

            return true;
        }

        private static void ConsumeCharge(GameItem item)
        {
            int next = GetRemainingCharges(item) - 1;
            if (next <= 0)
            {
                item.parentInventory?.Expel(item);
                item.Destroy();
                return;
            }
            item.ModifyTag(RelicItemIds.TagUseCharges, t => t.Enable().SetInt(next), skipValidate: true);
            item.SyncModifiedState();
        }
    }
}
