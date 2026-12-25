using System;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;

namespace RelicArchive.Items
{
    /// <summary>
    /// 古代地脉火药与原版压弹机（MachineAmmoPress / AmmoPressHelper）联动补丁：
    /// - 仅真品「古代地脉火药」可放入压弹机火药槽，提供 4 次压弹耐久。
    /// - 每次成功压制子弹消耗 1 次耐久（4 次耗尽后销毁）。
    /// - 产出的子弹/弹药盒附加「地脉装药」词条，单价显著提升（+100% 或至少 +80），并保留原版弹药类型。
    /// </summary>
    internal static class RelicAmmoPressHelper
    {
        public const int MaxCharges = 4;
        public const string LeylineAmmoFeatureId = "relic_leyline_charged_ammo";
        private const string TagPressLeylinePending = "RELIC_PRESS_LEYLINE_PENDING_TAG";

        private static bool consumingLeylineInCurrentRound;
        private static bool consumedLeylineThisRound;
        private static bool pendingLeylineOutput;

        public static void InstallPatches(Harmony harmony)
        {
            if (harmony == null)
            {
                return;
            }

            try
            {
                var mayEnter = AccessTools.Method(typeof(AmmoPressHelper), nameof(AmmoPressHelper.MayEnterGrid), new[] { typeof(GameItem), typeof(string) });
                var isComp = AccessTools.Method(typeof(AmmoPressHelper), nameof(AmmoPressHelper.IsComponent), new[] { typeof(GameItem), typeof(string) });
                var getUses = AccessTools.Method(typeof(AmmoPressHelper), nameof(AmmoPressHelper.GetUsesLeft), new[] { typeof(GameItem) });
                var refreshVal = AccessTools.Method(typeof(AmmoPressHelper), nameof(AmmoPressHelper.RefreshComponentValue), new[] { typeof(GameItem) });
                var consumeUse = AccessTools.Method(typeof(AmmoPressHelper), "ConsumeUse", new[] { typeof(GameItem) });
                var startRound = AccessTools.Method(typeof(AmmoPressHelper), "StartRound", new[] { typeof(GameItem), typeof(AmmoPressHelper.Round) });
                var placeOutput = AccessTools.Method(typeof(AmmoPressHelper), "PlaceOutput", new[] { typeof(GameItem), typeof(GameInventory) });
                var placeOrSpill = AccessTools.Method(typeof(AmmoPressHelper), "PlaceOrSpill", new[] { typeof(GameInventory), typeof(GameItem), typeof(string) });
                var packageBox = AccessTools.Method(typeof(AmmoBoxHelper), nameof(AmmoBoxHelper.Package), new[] { typeof(GameItem) });

                if (mayEnter != null)
                {
                    harmony.Patch(mayEnter, prefix: new HarmonyMethod(typeof(RelicAmmoPressHelper), nameof(MayEnterGridPrefix)));
                }
                if (isComp != null)
                {
                    harmony.Patch(isComp, prefix: new HarmonyMethod(typeof(RelicAmmoPressHelper), nameof(IsComponentPrefix)));
                }
                if (getUses != null)
                {
                    harmony.Patch(getUses, prefix: new HarmonyMethod(typeof(RelicAmmoPressHelper), nameof(GetUsesLeftPrefix)));
                }
                if (refreshVal != null)
                {
                    harmony.Patch(refreshVal, prefix: new HarmonyMethod(typeof(RelicAmmoPressHelper), nameof(RefreshComponentValuePrefix)));
                }
                if (consumeUse != null)
                {
                    harmony.Patch(consumeUse, prefix: new HarmonyMethod(typeof(RelicAmmoPressHelper), nameof(ConsumeUsePrefix)));
                }
                if (startRound != null)
                {
                    harmony.Patch(
                        startRound,
                        prefix: new HarmonyMethod(typeof(RelicAmmoPressHelper), nameof(StartRoundPrefix)),
                        finalizer: new HarmonyMethod(typeof(RelicAmmoPressHelper), nameof(StartRoundFinalizer)));
                }
                if (placeOutput != null)
                {
                    harmony.Patch(
                        placeOutput,
                        prefix: new HarmonyMethod(typeof(RelicAmmoPressHelper), nameof(PlaceOutputPrefix)),
                        finalizer: new HarmonyMethod(typeof(RelicAmmoPressHelper), nameof(PlaceOutputFinalizer)));
                }
                if (placeOrSpill != null)
                {
                    harmony.Patch(placeOrSpill, prefix: new HarmonyMethod(typeof(RelicAmmoPressHelper), nameof(PlaceOrSpillPrefix)));
                }
                if (packageBox != null)
                {
                    harmony.Patch(packageBox, postfix: new HarmonyMethod(typeof(RelicAmmoPressHelper), nameof(PackageBoxPostfix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicAmmoPressHelper InstallPatches failed: " + ex);
            }
        }

        private static bool IsLeylineGunpowder(GameItem item)
        {
            return item != null && item.identifier == RelicItemIds.EarthLeylineGunpowder;
        }

        private static bool IsUsableLeylineGunpowder(GameItem item)
        {
            return IsLeylineGunpowder(item)
                && RelicStateHelper.IsAuthentic(item)
                && RelicConsumableTargetHelper.GetRemainingCharges(item, MaxCharges) > 0;
        }

        private static bool MayEnterGridPrefix(GameItem item, string kind, ref bool __result)
        {
            if (kind == "powder" && IsLeylineGunpowder(item))
            {
                __result = GeneralHelper.IsItemOwned(item) && IsUsableLeylineGunpowder(item);
                return false;
            }
            return true;
        }

        private static bool IsComponentPrefix(GameItem item, string kind, ref bool __result)
        {
            if (kind == "powder" && IsLeylineGunpowder(item))
            {
                __result = IsUsableLeylineGunpowder(item);
                return false;
            }
            return true;
        }

        private static bool GetUsesLeftPrefix(GameItem component, ref int __result)
        {
            if (IsLeylineGunpowder(component))
            {
                __result = RelicStateHelper.IsAuthentic(component)
                    ? RelicConsumableTargetHelper.GetRemainingCharges(component, MaxCharges)
                    : 0;
                return false;
            }
            return true;
        }

        private static bool RefreshComponentValuePrefix(GameItem component)
        {
            return !IsLeylineGunpowder(component);
        }

        private static bool ConsumeUsePrefix(GameItem component)
        {
            if (!IsLeylineGunpowder(component))
            {
                return true;
            }

            if (consumingLeylineInCurrentRound)
            {
                if (!consumedLeylineThisRound)
                {
                    consumedLeylineThisRound = true;
                    RelicConsumableTargetHelper.ConsumeCharge(component, MaxCharges);
                }
                return false;
            }

            RelicConsumableTargetHelper.ConsumeCharge(component, MaxCharges);
            return false;
        }

        private static void StartRoundPrefix(GameItem press, AmmoPressHelper.Round round)
        {
            consumingLeylineInCurrentRound = true;
            consumedLeylineThisRound = false;

            if (press == null)
            {
                return;
            }

            bool usesLeyline = IsLeylineGunpowder(round.powder)
                || (round.powderUses != null && round.powderUses.Exists(IsLeylineGunpowder));

            if (usesLeyline)
            {
                press.EnableTag(TagPressLeylinePending, skipValidate: true);
            }
            else
            {
                press.DisableTag(TagPressLeylinePending, skipValidate: true);
            }
        }

        private static void StartRoundFinalizer()
        {
            consumingLeylineInCurrentRound = false;
            consumedLeylineThisRound = false;
        }

        private static void PlaceOutputPrefix(GameItem press)
        {
            pendingLeylineOutput = press != null && press.IsTag(TagPressLeylinePending);
            if (press != null && pendingLeylineOutput)
            {
                press.DisableTag(TagPressLeylinePending, skipValidate: true);
            }
        }

        private static void PlaceOutputFinalizer(GameItem press)
        {
            pendingLeylineOutput = false;
            if (press != null && press.IsTag(TagPressLeylinePending))
            {
                press.DisableTag(TagPressLeylinePending, skipValidate: true);
            }
        }

        private static void PlaceOrSpillPrefix(GameItem made)
        {
            if (!pendingLeylineOutput || made == null)
            {
                return;
            }

            ApplyLeylineAmmoFeature(made);
        }

        private static void PackageBoxPostfix(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            var children = GraphUtils.FindAllChildrenType<GameItem>(item);
            if (children == null || children.Count == 0)
            {
                return;
            }

            bool hasLeyline = false;
            long totalValue = 0;
            foreach (GameItem child in children)
            {
                if (child == null)
                {
                    continue;
                }
                totalValue += child.unitValue;
                if (child.IsTag(RelicItemIds.TagLeylineChargedAmmo))
                {
                    hasLeyline = true;
                }
            }

            if (hasLeyline)
            {
                item.unitValue = Math.Max(item.unitValue, totalValue);
                AttachLeylineFeature(item);
                item.SyncModifiedState();
            }
        }

        public static void ApplyLeylineAmmoFeature(GameItem ammo)
        {
            if (ammo == null || ammo.IsTag(RelicItemIds.TagLeylineChargedAmmo))
            {
                return;
            }

            ammo.EnableTag(RelicItemIds.TagLeylineChargedAmmo, skipValidate: true);
            long bonus = Math.Max(80L, (long)Math.Round(ammo.unitValue * 0.5));
            ammo.unitValue += bonus;
            AttachLeylineFeature(ammo);
            ammo.SyncModifiedState();
        }

        private static void AttachLeylineFeature(GameItem item)
        {
            ItemFeature feature = item.FindItemFeatureByID(LeylineAmmoFeatureId);
            if (feature == null)
            {
                feature = new ItemFeature(ItemFeature.FeatureType.Normale);
                feature.identifier = LeylineAmmoFeatureId;
                feature.category = LeylineAmmoFeatureId;
                feature.valueStage = ItemFeature.ValueStage.Innate;
                item.AddItemFeature(feature);
            }

            string display = LocUtil.Get("item_feature_leyline_charged_ammo", "地脉装药");
            feature.isDisabled = false;
            feature.SetPublicDisplay(display);
            feature.SetActualDisplay(display);
            feature.isFeatureMatch = true;
            feature.isExposable = false;
            feature.SetPreExposedValueMod(0);
        }
    }
}
