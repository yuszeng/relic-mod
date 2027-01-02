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
            "microbe",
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
                var validateMethod = AccessTools.Method(typeof(GameItemElement), nameof(GameItemElement.ValidateSelect), new[] { typeof(bool) });
                if (validateMethod != null)
                {
                    harmony.Patch(validateMethod, postfix: new HarmonyMethod(typeof(RelicConsumableTargetHelper), nameof(ValidateSelectPostfix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicConsumableTargetHelper InstallPatches failed: " + ex);
            }
        }

        public static bool IsSingleUseConsumableId(string id)
        {
            return id == RelicItemIds.IceFrozenFruit
                || id == RelicItemIds.IceNeuralOverclockPowder
                || id == RelicItemIds.IceGrowthSyringe
                || id == RelicItemIds.IceSeedReviver
                || id == RelicItemIds.IceBioFilter;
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
            return DefaultCharges;
        }

        public static bool IsRechargeableConsumable(GameItem item)
        {
            return item != null
                && !IsSingleUseConsumableId(item.identifier)
                && item.IsTag(RelicItemIds.TagUseCharges);
        }

        public static bool IsFullChargesIfConsumable(GameItem item)
        {
            if (item == null || IsSingleUseConsumableId(item.identifier) || !item.IsTag(RelicItemIds.TagUseCharges))
            {
                return true;
            }
            int maxCharges = GetMaxChargesForQuality(item, RelicStateHelper.GetQuality(item));
            int curCharges = GetRemainingCharges(item, maxCharges);
            return curCharges >= maxCharges;
        }

        public static long ComputeValueForCharges(RelicDefinition def, int remaining, int maxCharges)
        {
            if (def == null)
            {
                return 1L;
            }
            if (remaining <= 0)
            {
                return Math.Max(1L, (long)Math.Round(def.BaseValue * (RelicBalance.ConsumableDepletedValuePct / 100.0), MidpointRounding.AwayFromZero));
            }
            if (maxCharges <= 0)
            {
                return def.BaseValue;
            }
            int clamped = Math.Min(maxCharges, remaining);
            return Math.Max(1L, (long)Math.Round(def.BaseValue * (double)clamped / maxCharges, MidpointRounding.AwayFromZero));
        }

        private static readonly Color DepletedTint = new Color(0.52f, 0.52f, 0.55f, 0.86f);

        public static void SyncDepletedVisual(GameItem item)
        {
            if (item is GameItemElement element && element.background != null && element.background.image != null)
            {
                if (item.IsTag(RelicItemIds.TagUseCharges) && GetRemainingCharges(item) <= 0)
                {
                    element.background.image.color = DepletedTint;
                }
                else if (element.background.image.color == DepletedTint)
                {
                    element.background.image.color = Color.white;
                }
            }
        }

        private static void ValidateSelectPostfix(GameItemElement __instance)
        {
            if (__instance == null || !__instance.IsTag(RelicItemIds.TagUseCharges))
            {
                return;
            }
            SyncDepletedVisual(__instance);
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
        private static bool IsSeedReviver(GameItem item) => item != null && item.identifier == RelicItemIds.IceSeedReviver;
        private static bool IsSeedCapsule(GameItem item) => item != null && item.identifier == RelicItemIds.IceSeedCapsule;
        private static bool IsAgingSand(GameItem item) => item != null && item.identifier == RelicItemIds.EarthAgingSand;

        private static bool CanUseSeedReviverOn(GameItem reviver, GameItem target)
        {
            return IsSeedReviver(reviver)
                && GeneralHelper.IsItemOwned(reviver)
                && RelicStateHelper.IsAuthentic(reviver)
                && IsSeedCapsule(target)
                && GeneralHelper.IsItemOwned(target)
                && RelicStateHelper.IsAuthentic(target);
        }

        private const int AgingSandMaxNights = 20;

        private static int GetAgingSandMaxNights()
        {
            return RelicBalance.AgingUnlimitedNights ? 0 : AgingSandMaxNights;
        }

        private static bool CanUseAgingSandOn(GameItem sand, GameItem target)
        {
            return IsAgingSand(sand)
                && GeneralHelper.IsItemOwned(sand)
                && RelicStateHelper.IsAuthentic(sand)
                && GetRemainingCharges(sand) > 0
                && target != null
                && GeneralHelper.IsItemOwned(target)
                && RelicStateHelper.CanAgeFurther(target, GetAgingSandMaxNights());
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
            else if (IsSeedReviver(__instance) && IsSeedCapsule(targetItem))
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
            else if (IsSeedReviver(__instance) && IsSeedCapsule(targetItem))
            {
                __result = CanUseSeedReviverOn(__instance, targetItem);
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
                if (!RelicStateHelper.IsAuthentic(__instance))
                {
                    StoreUIManager.Instance?.Notify(LocUtil.Get("msg_leyline_compass_fake"));
                    return false;
                }
                if (GetRemainingCharges(__instance) <= 0)
                {
                    StoreUIManager.Instance?.Notify(LocUtil.Get("msg_consumable_depleted_hint"));
                    return false;
                }
                if (targetItem.IsTag(RelicItemIds.TagLeylineResonant))
                {
                    StoreUIManager.Instance?.Notify(LocUtil.Get("msg_leyline_compass_already_resonant"));
                    return false;
                }
                if (!CanUseCompassOn(__instance, targetItem))
                {
                    return false;
                }

                targetItem.EnableTag(RelicItemIds.TagLeylineResonant, skipValidate: true);
                targetItem.SyncModifiedState();
                ConsumeCharge(__instance);
                AudioManager.Instance?.Play3("repair");
                StoreUIManager.Instance?.Notify(LocUtil.Get("msg_leyline_compass_applied"));
                return false;
            }

            if (IsOintment(__instance) && targetItem != null && IsOintment(__instance) && GetRemainingCharges(__instance) <= 0)
            {
                StoreUIManager.Instance?.Notify(LocUtil.Get("msg_consumable_depleted_hint"));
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

                string display = LocUtil.Get("item_feature_illusion_coating");
                feature.isDisabled = false;
                feature.SetPublicDisplay(display);
                feature.SetActualDisplay(display);
                feature.isFeatureMatch = true;
                feature.isExposable = false;
                feature.SetPreExposedValueMod(bonusPct);
                targetItem.SyncModifiedState();

                ConsumeCharge(__instance);
                AudioManager.Instance?.Play3("repair");
                StoreUIManager.Instance?.Notify(LocUtil.Format("msg_illusion_ointment_applied", null,
                    targetItem.name,
                    bonusPct));
                return false;
            }

            if (IsCryoCatalyst(__instance) && targetItem != null && targetItem.IsTag("LIQUID_CONTAINER_TAG"))
            {
                if (GetRemainingCharges(__instance) <= 0)
                {
                    StoreUIManager.Instance?.Notify(LocUtil.Get("msg_consumable_depleted_hint"));
                    return false;
                }
                if (!CanUseCryoCatalystOn(__instance, targetItem))
                {
                    return false;
                }

                int totalRemoved = PurifyBlacklistLiquids(targetItem, RelicStateHelper.GetQuality(__instance));
                if (totalRemoved <= 0)
                {
                    StoreUIManager.Instance?.Notify(LocUtil.Get("msg_cryo_catalyst_clean"));
                    return false;
                }

                ConsumeCharge(__instance);
                AudioManager.Instance?.Play3("repair");
                StoreUIManager.Instance?.Notify(LocUtil.Get("msg_cryo_catalyst_purified"));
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

            if (IsSeedReviver(__instance) && IsSeedCapsule(targetItem))
            {
                if (!RelicStateHelper.IsAuthentic(__instance))
                {
                    StoreUIManager.Instance?.Notify(LocUtil.Get("msg_seed_reviver_fake"));
                    return false;
                }
                if (!RelicStateHelper.IsAuthentic(targetItem))
                {
                    StoreUIManager.Instance?.Notify(LocUtil.Get("msg_seed_reviver_target_fake"));
                    return false;
                }
                if (!CanUseSeedReviverOn(__instance, targetItem))
                {
                    return false;
                }

                RelicQuality reviverQuality = RelicStateHelper.GetQuality(__instance);
                GameInventory targetInv = targetItem.parentInventory;
                int originX = targetItem.modifiedShape != null ? targetItem.modifiedShape.minX : -1;
                int originY = targetItem.modifiedShape != null ? targetItem.modifiedShape.minY : -1;

                __instance.parentInventory?.Expel(__instance);
                __instance.Destroy();
                targetInv?.Expel(targetItem);
                targetItem.Destroy();

                GameItem seed = RelicAncientSeedHelper.CreateSeedForReviverQuality(reviverQuality);
                if (seed != null)
                {
                    GeneralHelper.SetItemOwned(seed, true);
                    bool placed = false;
                    if (targetInv is GameGridInventory targetGrid && originX >= 0 && originY >= 0)
                    {
                        GridShape exactShape = new GridShapeBuilder(1, 1)
                            .SetDataFill(1, 1, 1)
                            .SetPosition(originX, originY)
                            .Build();
                        if (targetGrid.CheckShapePlacement(seed, exactShape, new System.Collections.Generic.List<GameItem>()))
                        {
                            SlotMarker exactSlot = new SlotMarker
                            {
                                item = seed,
                                inventory = targetGrid,
                                itemGridShape = exactShape,
                                numTransfer = 1
                            };
                            placed = exactSlot.TryAcceptOnce(1) > 0;
                        }
                    }
                    if (!placed && targetInv != null)
                    {
                        placed = GraphUtils.TryAcceptAll(targetInv, seed) > 0;
                    }
                    if (!placed)
                    {
                        GraphUtils.EmporiumTryAdd(seed);
                    }
                }

                AudioManager.Instance?.Play3("repair");
                StoreUIManager.Instance?.Notify(LocUtil.Get("msg_seed_reviver_success"));
                return false;
            }

            if (IsAgingSand(__instance) && targetItem != null && RelicStateHelper.IsRelic(targetItem))
            {
                if (GetRemainingCharges(__instance) <= 0)
                {
                    StoreUIManager.Instance?.Notify(LocUtil.Get("msg_consumable_depleted_hint"));
                    return false;
                }
                if (!CanUseAgingSandOn(__instance, targetItem))
                {
                    return false;
                }

                RelicQuality sandQuality = RelicStateHelper.GetQuality(__instance);
                int addNights = sandQuality == RelicQuality.Damaged ? 2 : (sandQuality == RelicQuality.Perfect ? 4 : 3);
                int before = RelicStateHelper.GetAgingNights(targetItem);
                RelicStateHelper.AddAgingNight(targetItem, addNights, maxNights: GetAgingSandMaxNights());
                int actualAdded = RelicStateHelper.GetAgingNights(targetItem) - before;
                ConsumeCharge(__instance);
                AudioManager.Instance?.Play3("repair");
                StoreUIManager.Instance?.Notify(LocUtil.Format("msg_aging_sand_applied", null,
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
            int next = Math.Max(0, GetRemainingCharges(item, fallback) - 1);
            item.ModifyTag(RelicItemIds.TagUseCharges, t => t.Enable().SetInt(next), skipValidate: true);
            if (RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition def))
            {
                int maxForQuality = GetMaxChargesForQuality(item, RelicStateHelper.GetQuality(item));
                item.unitValue = ComputeValueForCharges(def, next, maxForQuality);
            }
            item.SyncModifiedState();
            SyncDepletedVisual(item);
            if (next <= 0)
            {
                StoreUIManager.Instance?.Notify(LocUtil.Get("msg_consumable_depleted_hint"));
            }
        }
    }
}
