using System;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using UnityEngine;

namespace RelicArchive.Items
{
    /// <summary>
    /// 常规遗物拖拽目标机制：
    /// - 古代地脉罗盘（真品，3次）：拖至未切开的封存冰块/土块，附加「地脉共鸣」标记。
    /// - 古代幻光魔膏（真品，3次）：拖至任意待售商品，附加「幻光镀层」特性（估价/卖价 +25%~30%）。
    /// - 古代低温催化剂（真品，3次）：拖至装有液体的容器瓶，清除 80%~100% 固定黑名单杂质。
    /// - 古代基因催长针（真品，单次）：拖至活体老鼠注射，即时显性 50% 巨硕 / 50% 畸变。
    /// </summary>
    internal static class RelicConsumableTargetHelper
    {
        public const int DefaultCharges = 3;
        public const string IllusionFeatureId = "relic_illusion_coating";

        private static readonly string[] CryoBlacklistLiquids =
        {
            "heavy_metal",
            "chemical_contaminant",
            "physical_contaminant",
            "organic_waste",
            "chlorine",
        };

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

        public static int GetMaxChargesForQuality(GameItem item, RelicQuality quality)
        {
            if (item != null && item.identifier == RelicItemIds.EarthLeylineGunpowder)
            {
                switch (quality)
                {
                    case RelicQuality.Damaged:
                        return 45;
                    case RelicQuality.Perfect:
                        return 75;
                    default:
                        return RelicAmmoPressHelper.MaxCharges;
                }
            }
            if (item != null && item.identifier == RelicItemIds.IceBatteryJuice)
            {
                switch (quality)
                {
                    case RelicQuality.Damaged:
                        return 1;
                    case RelicQuality.Perfect:
                        return 3;
                    default:
                        return 2;
                }
            }
            switch (quality)
            {
                case RelicQuality.Damaged:
                    return Math.Max(1, DefaultCharges - 1);
                case RelicQuality.Perfect:
                    return DefaultCharges + 1;
                default:
                    return DefaultCharges;
            }
        }

        public static int GetDefaultCharges(GameItem item)
        {
            return item != null && item.identifier == RelicItemIds.IceBatteryJuice ? 2 : DefaultCharges;
        }

        public static int GetRemainingCharges(GameItem item, int defaultCharges = -1)
        {
            if (item == null)
            {
                return 0;
            }
            if (!item.IsTag(RelicItemIds.TagUseCharges))
            {
                return defaultCharges > 0 ? defaultCharges : GetDefaultCharges(item);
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
        private static bool IsCryoCatalyst(GameItem item) => item != null && item.identifier == RelicItemIds.IceCryoCatalyst;
        private static bool IsGrowthSyringe(GameItem item) => item != null && item.identifier == RelicItemIds.IceGrowthSyringe;
        private static bool IsBatteryJuice(GameItem item) => item != null && item.identifier == RelicItemIds.IceBatteryJuice;
        private static bool IsSpiritDew(GameItem item) => item != null && item.identifier == RelicItemIds.EarthSpiritDew;
        private static bool IsAgingSand(GameItem item) => item != null && item.identifier == RelicItemIds.EarthAgingSand;

        internal static bool IsRechargeableConsumableId(string id)
        {
            return id == RelicItemIds.EarthLeylineCompass
                || id == RelicItemIds.EarthIllusionOintment
                || id == RelicItemIds.IceCryoCatalyst
                || id == RelicItemIds.EarthAgingSand
                || id == RelicItemIds.EarthLeylineGunpowder;
        }

        internal static bool CanRechargeBySpiritDew(GameItem target)
        {
            if (target == null || !GeneralHelper.IsItemOwned(target) || !RelicStateHelper.IsAuthentic(target))
            {
                return false;
            }
            if (!IsRechargeableConsumableId(target.identifier))
            {
                return false;
            }
            int max = GetMaxChargesForQuality(target, RelicStateHelper.GetQuality(target));
            int cur = GetRemainingCharges(target, max);
            return cur < max;
        }

        internal static int RechargeConsumableRelic(GameItem target)
        {
            if (!CanRechargeBySpiritDew(target))
            {
                return 0;
            }
            int max = GetMaxChargesForQuality(target, RelicStateHelper.GetQuality(target));
            int cur = GetRemainingCharges(target, max);
            int add = target.identifier == RelicItemIds.EarthLeylineGunpowder ? 20 : 1;
            int next = Math.Min(max, cur + add);
            target.ModifyTag(RelicItemIds.TagUseCharges, t => t.Enable().SetInt(next), skipValidate: true);
            if (RelicCatalog.TryGetRelic(target.identifier, out RelicDefinition def) && max > 0)
            {
                target.unitValue = Math.Max(1L, (long)Math.Round(def.BaseValue * (double)next / max));
            }
            target.SyncModifiedState();
            return next - cur;
        }

        private static bool CanUseBatteryJuiceOn(GameItem juice, GameItem target)
        {
            return IsBatteryJuice(juice)
                && GeneralHelper.IsItemOwned(juice)
                && RelicStateHelper.IsAuthentic(juice)
                && GetRemainingCharges(juice, 2) > 0
                && target != null
                && GeneralHelper.IsItemOwned(target)
                && target.identifier == RelicItemIds.IceEnergyCell;
        }

        private static bool CanUseSpiritDewOn(GameItem dew, GameItem target)
        {
            return IsSpiritDew(dew)
                && GeneralHelper.IsItemOwned(dew)
                && RelicStateHelper.IsAuthentic(dew)
                && GetRemainingCharges(dew) > 0
                && target != null
                && target != dew
                && CanRechargeBySpiritDew(target);
        }

        private static bool CanUseAgingSandOn(GameItem sand, GameItem target)
        {
            return IsAgingSand(sand)
                && GeneralHelper.IsItemOwned(sand)
                && RelicStateHelper.IsAuthentic(sand)
                && GetRemainingCharges(sand) > 0
                && target != null
                && GeneralHelper.IsItemOwned(target)
                && RelicStateHelper.CanAgeFurther(target);
        }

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
                && target.unitValue > 0
                && target.unitValue <= 1000;
        }

        private static bool CanUseCryoCatalystOn(GameItem catalyst, GameItem target)
        {
            return IsCryoCatalyst(catalyst)
                && GeneralHelper.IsItemOwned(catalyst)
                && RelicStateHelper.IsAuthentic(catalyst)
                && GetRemainingCharges(catalyst) > 0
                && target != null
                && GeneralHelper.IsItemOwned(target)
                && target.IsTag("LIQUID_CONTAINER_TAG")
                && !WaterHelper.IsEmpty(target);
        }

        private static bool CanUseGrowthSyringeOn(GameItem syringe, GameItem target)
        {
            return IsGrowthSyringe(syringe)
                && GeneralHelper.IsItemOwned(syringe)
                && RelicStateHelper.IsAuthentic(syringe)
                && target != null
                && GeneralHelper.IsItemOwned(target)
                && target.IsTag("ANIMAL_ITEM_TAG")
                && !HusbandryHelper.IsAnimalDead(target)
                && target.GetTagReadonly("ANIMAL_SPECIES_TAG").GetString() == "ANIMAL_RAT"
                && !RelicHusbandryHelper.IsMutantRat(target);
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
            else if (IsCryoCatalyst(__instance) && targetItem.IsTag("LIQUID_CONTAINER_TAG"))
            {
                __result = true;
            }
            else if (IsGrowthSyringe(__instance) && targetItem.IsTag("ANIMAL_ITEM_TAG"))
            {
                __result = true;
            }
            else if (IsBatteryJuice(__instance) && targetItem.identifier == RelicItemIds.IceEnergyCell)
            {
                __result = true;
            }
            else if (IsSpiritDew(__instance) && IsRechargeableConsumableId(targetItem.identifier))
            {
                __result = true;
            }
            else if (IsAgingSand(__instance) && RelicStateHelper.IsRelic(targetItem) && !targetItem.IsTag(RelicItemIds.TagUseCharges))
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
            else if (IsCryoCatalyst(__instance) && targetItem != null && targetItem.IsTag("LIQUID_CONTAINER_TAG"))
            {
                __result = CanUseCryoCatalystOn(__instance, targetItem);
            }
            else if (IsGrowthSyringe(__instance) && targetItem != null && targetItem.IsTag("ANIMAL_ITEM_TAG"))
            {
                __result = CanUseGrowthSyringeOn(__instance, targetItem);
            }
            else if (IsBatteryJuice(__instance) && targetItem != null && targetItem.identifier == RelicItemIds.IceEnergyCell)
            {
                __result = CanUseBatteryJuiceOn(__instance, targetItem);
            }
            else if (IsSpiritDew(__instance) && targetItem != null && IsRechargeableConsumableId(targetItem.identifier))
            {
                __result = CanUseSpiritDewOn(__instance, targetItem);
            }
            else if (IsAgingSand(__instance) && targetItem != null && RelicStateHelper.IsRelic(targetItem) && !targetItem.IsTag(RelicItemIds.TagUseCharges))
            {
                __result = CanUseAgingSandOn(__instance, targetItem);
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
                RelicQuality quality = RelicStateHelper.GetQuality(__instance);
                int bonusPct;
                switch (quality)
                {
                    case RelicQuality.Damaged:
                        bonusPct = UnityEngine.Random.Range(12, 19);
                        break;
                    case RelicQuality.Perfect:
                        bonusPct = UnityEngine.Random.Range(25, 33);
                        break;
                    default:
                        bonusPct = UnityEngine.Random.Range(20, 26);
                        break;
                }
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

                string display = LocUtil.Get("item_feature_illusion_coating", "幻光镀层");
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

            if (IsCryoCatalyst(__instance) && targetItem != null && targetItem.IsTag("LIQUID_CONTAINER_TAG"))
            {
                if (!CanUseCryoCatalystOn(__instance, targetItem))
                {
                    return false;
                }

                int totalRemoved = PurifyBlacklistLiquids(targetItem, RelicStateHelper.GetQuality(__instance));
                if (totalRemoved <= 0)
                {
                    StoreUIManager.Instance?.Notify(LocUtil.Get(
                        "msg_cryo_catalyst_clean",
                        "瓶内不含重金属、氯或污染物杂质，无需提纯（未消耗次数）。"));
                    return false;
                }

                ConsumeCharge(__instance);
                AudioManager.Instance?.Play3("repair");
                StoreUIManager.Instance?.Notify(LocUtil.Get(
                    "msg_cryo_catalyst_purified",
                    "古代低温催化剂析出了瓶中的重金属与污染物杂质，有效成分完整保留！"));
                return false;
            }

            if (IsGrowthSyringe(__instance) && targetItem != null && targetItem.IsTag("ANIMAL_ITEM_TAG"))
            {
                if (!CanUseGrowthSyringeOn(__instance, targetItem))
                {
                    return false;
                }

                RelicQuality syringeQuality = RelicStateHelper.GetQuality(__instance);
                __instance.parentInventory?.Expel(__instance);
                __instance.Destroy();
                RelicHusbandryHelper.InjectGrowthSyringe(targetItem, syringeQuality);
                return false;
            }

            if (IsBatteryJuice(__instance) && targetItem != null && targetItem.identifier == RelicItemIds.IceEnergyCell)
            {
                if (!CanUseBatteryJuiceOn(__instance, targetItem))
                {
                    return false;
                }

                GameInventory targetInv = targetItem.parentInventory;
                targetInv?.Expel(targetItem);
                targetItem.Destroy();
                ConsumeCharge(__instance, 2);

                GameItem repaired = ItemSpawner.Spawn(RelicItemIds.RepairedEnergyCell);
                if (repaired != null)
                {
                    GeneralHelper.SetItemOwned(repaired, true);
                    if (targetInv == null || GraphUtils.TryAcceptAll(targetInv, repaired) <= 0)
                    {
                        GraphUtils.EmporiumTryAdd(repaired);
                    }
                }
                AudioManager.Instance?.Play3("repair");
                StoreUIManager.Instance?.Notify(LocUtil.Get(
                    "msg_battery_juice_applied",
                    "古代冷核注能液瞬间激活了破损电池，直接凝聚出 1 块满电的「古代能量电池」！"));
                return false;
            }

            if (IsSpiritDew(__instance) && targetItem != null && IsRechargeableConsumableId(targetItem.identifier))
            {
                if (!CanUseSpiritDewOn(__instance, targetItem))
                {
                    return false;
                }

                int restored = RechargeConsumableRelic(targetItem);
                if (restored > 0)
                {
                    ConsumeCharge(__instance);
                    AudioManager.Instance?.Play3("repair");
                    StoreUIManager.Instance?.Notify(LocUtil.Format(
                        "msg_spirit_dew_applied",
                        "古代聚灵晶露渗入「{0}」，已恢复 +{1} 次可用次数！",
                        targetItem.name,
                        restored));
                }
                return false;
            }

            if (IsAgingSand(__instance) && targetItem != null && RelicStateHelper.IsRelic(targetItem))
            {
                if (!CanUseAgingSandOn(__instance, targetItem))
                {
                    return false;
                }

                RelicQuality sandQuality = RelicStateHelper.GetQuality(__instance);
                int addNights = sandQuality == RelicQuality.Damaged ? 3 : (sandQuality == RelicQuality.Perfect ? 5 : 4);
                int before = RelicStateHelper.GetAgingNights(targetItem);
                RelicStateHelper.AddAgingNight(targetItem, addNights);
                int actualAdded = RelicStateHelper.GetAgingNights(targetItem) - before;
                ConsumeCharge(__instance);
                AudioManager.Instance?.Play3("repair");
                StoreUIManager.Instance?.Notify(LocUtil.Format(
                    "msg_aging_sand_applied",
                    "古代陈化晶砂附着在「{0}」表面，立刻增加了 {1} 晚做旧！",
                    targetItem.name,
                    actualAdded));
                return false;
            }

            return true;
        }

        private static int PurifyBlacklistLiquids(GameItem container, RelicQuality quality)
        {
            int totalRemoved = 0;
            foreach (string liquidId in CryoBlacklistLiquids)
            {
                string partTag = Liquid.GetCurrentPartFromId(liquidId);
                if (string.IsNullOrEmpty(partTag))
                {
                    continue;
                }

                int current = container.ReadTagInt(partTag);
                if (current <= 0)
                {
                    continue;
                }

                float ratio;
                switch (quality)
                {
                    case RelicQuality.Damaged:
                        ratio = UnityEngine.Random.Range(0.60f, 0.80f);
                        break;
                    case RelicQuality.Perfect:
                        ratio = 1.00f;
                        break;
                    default:
                        ratio = UnityEngine.Random.Range(0.80f, 0.95f);
                        break;
                }
                int remove = Mathf.Max(1, Mathf.RoundToInt(current * ratio));
                if (remove > current)
                {
                    remove = current;
                }

                int next = current - remove;
                container.ModifyTag(partTag, s => s.Enable().SetInt(next));
                totalRemoved += remove;
            }

            if (totalRemoved > 0)
            {
                WaterFeatureHelper.UpdateWaterFeature(container, isExpose: false);
                WaterHelper.UpdateWaterBottleSound(container);
                container.SyncModifiedState();
            }

            return totalRemoved;
        }

        internal static void ConsumeCharge(GameItem item, int defaultCharges = -1)
        {
            int fallback = defaultCharges > 0 ? defaultCharges : GetDefaultCharges(item);
            int next = GetRemainingCharges(item, fallback) - 1;
            if (next <= 0)
            {
                item.parentInventory?.Expel(item);
                item.Destroy();
                return;
            }
            item.ModifyTag(RelicItemIds.TagUseCharges, t => t.Enable().SetInt(next), skipValidate: true);
            if (RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition def))
            {
                int maxForQuality = GetMaxChargesForQuality(item, RelicStateHelper.GetQuality(item));
                if (maxForQuality > 0)
                {
                    item.unitValue = Math.Max(1L, (long)Math.Round(def.BaseValue * (double)next / maxForQuality));
                }
            }
            item.SyncModifiedState();
        }
    }
}
