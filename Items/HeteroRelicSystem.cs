using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;

namespace RelicArchive.Items
{
    /// <summary>
    /// 双文明拼接系统（异构复能机 + 涅槃雷火核）：
    /// - 注册 4 件不可仿制拼接部件与 1 件核心（涅槃雷火核，支持满能/枯竭双贴图切换）；
    /// - 动态唯一性、寒星/地脉 2~4 阶封存块掉落、15 次隐藏保底与补齐优先；
    /// - 拖拽互合：寒星半截耦合舱 ↔ 古王朝铭文座 → 异构复能机；过载特斯拉电管 ↔ 微弱凤焰 → 涅槃雷火核。
    /// </summary>
    internal static class HeteroRelicSystem
    {
        public const int CouplerValue = 420;
        public const int PedestalValue = 420;
        public const int TeslaTubeValue = 380;
        public const int PhoenixFlameValue = 380;
        public const int NirvanaCoreValue = 820;

        public const string CoreSpriteFull = RelicItemIds.NirvanaThunderCore;
        public const string CoreSpriteDepleted = RelicItemIds.NirvanaThunderCore + "_depleted";

        private const string PityIceKey = "hetero_pity_ice";
        private const string PityEarthKey = "hetero_pity_earth";

        private static bool patchesInstalled;

        public static void RegisterItems(ModItemDirectory directory)
        {
            directory.Add(RelicItemIds.IceCouplerHalf, CreateIceCouplerHalf);
            directory.Add(RelicItemIds.EarthDynastyPedestal, CreateEarthDynastyPedestal);
            directory.Add(RelicItemIds.IceOverloadTeslaTube, CreateIceOverloadTeslaTube);
            directory.Add(RelicItemIds.EarthWeakPhoenixFlame, CreateEarthWeakPhoenixFlame);
            directory.Add(RelicItemIds.NirvanaThunderCore, CreateNirvanaThunderCore);
        }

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
                    harmony.Patch(mayMethod, postfix: new HarmonyMethod(typeof(HeteroRelicSystem), nameof(MayTargetPostfix)));
                }
                if (canMethod != null)
                {
                    harmony.Patch(canMethod, postfix: new HarmonyMethod(typeof(HeteroRelicSystem), nameof(CanTargetPostfix)));
                }
                if (targetMethod != null)
                {
                    harmony.Patch(targetMethod, prefix: new HarmonyMethod(typeof(HeteroRelicSystem), nameof(OnTargetPrefix)));
                }
                patchesInstalled = true;
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("HeteroRelicSystem InstallPatches failed: " + ex);
            }
        }

        public static GameItem CreateIceCouplerHalf()
        {
            return CreatePart(RelicItemIds.IceCouplerHalf, "Items/items_tool", "powerblock", 3, 3, CouplerValue, isIce: true);
        }

        public static GameItem CreateEarthDynastyPedestal()
        {
            return CreatePart(RelicItemIds.EarthDynastyPedestal, "Items/items_amenities", "perfume1", 3, 3, PedestalValue, isIce: false);
        }

        public static GameItem CreateIceOverloadTeslaTube()
        {
            return CreatePart(RelicItemIds.IceOverloadTeslaTube, "Items/items_tool", "powerblock", 3, 2, TeslaTubeValue, isIce: true);
        }

        public static GameItem CreateEarthWeakPhoenixFlame()
        {
            return CreatePart(RelicItemIds.EarthWeakPhoenixFlame, "Items/items_amenities", "perfume2", 2, 2, PhoenixFlameValue, isIce: false);
        }

        public static GameItem CreateNirvanaThunderCore()
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.NirvanaThunderCore}_name"));

            ModContext.ApplySpriteWithFallback(item, CoreSpriteFull, "Items/items_tool", "powerblock", 3, 2);
            FillRectShape(item, 3, 2);
            item.shortDescription = LocUtil.Get($"item_{RelicItemIds.NirvanaThunderCore}_desc_full");
            item.flavorText = LocUtil.Get($"item_{RelicItemIds.NirvanaThunderCore}_flavor");
            item.unitValue = NirvanaCoreValue;
            item.SetGameItemType(RelicItemIds.TypeRelic);
            item.EnableTag("IMPORTANT_TAG");
            item.ModifyTag(RelicItemIds.TagNirvanaChargeDays, t => t.Enable().SetInt(0), skipValidate: true);
            item.ModifyTag(RelicItemIds.TagNirvanaTargetDays, t => t.Enable().SetInt(0), skipValidate: true);
            item.SyncModifiedState();
            return item;
        }

        private static GameItem CreatePart(
            string id,
            string fallbackAtlas,
            string fallbackSprite,
            int gridW,
            int gridH,
            int baseValue,
            bool isIce)
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{id}_name"));

            ModContext.ApplySpriteWithFallback(item, id, fallbackAtlas, fallbackSprite, gridW, gridH);
            FillRectShape(item, gridW, gridH);
            item.shortDescription = LocUtil.Get($"item_{id}_desc");
            item.flavorText = LocUtil.Get($"item_{id}_flavor");
            item.unitValue = baseValue;
            item.SetGameItemType(RelicItemIds.TypeRelic);
            item.EnableTag(isIce ? RelicItemIds.TagIceCategory : RelicItemIds.TagEarthCategory);
            item.EnableTag("IMPORTANT_TAG");
            item.SyncModifiedState();
            return item;
        }

        private static void FillRectShape(GameItem item, int gridW, int gridH)
        {
            var shape = new GridShapeBuilder(gridW, gridH);
            for (int x = 1; x <= gridW; x++)
            {
                for (int y = 1; y <= gridH; y++)
                {
                    shape.SetDataFill(x, y, 1);
                }
            }
            item.SetShape(shape);
        }

        // ---- 涅槃雷火核状态与贴图 ----

        public static bool IsNirvanaCore(GameItem item)
        {
            return item != null && item.identifier == RelicItemIds.NirvanaThunderCore;
        }

        public static bool IsCoreDepleted(GameItem core)
        {
            return IsNirvanaCore(core) && core.IsTag(RelicItemIds.TagNirvanaDepleted);
        }

        public static int GetCoreChargeDays(GameItem core)
        {
            return IsNirvanaCore(core) ? Math.Max(0, core.ReadTagInt(RelicItemIds.TagNirvanaChargeDays)) : 0;
        }

        public static int GetCoreTargetDays(GameItem core)
        {
            if (!IsNirvanaCore(core))
            {
                return 0;
            }
            int days = core.ReadTagInt(RelicItemIds.TagNirvanaTargetDays);
            return days > 0 ? days : RelicBalance.HeteroCooldownLowMidDays;
        }

        public static void DepleteCore(GameItem core, int cooldownDays)
        {
            if (!IsNirvanaCore(core))
            {
                return;
            }
            int target = Math.Max(1, cooldownDays);
            core.EnableTag(RelicItemIds.TagNirvanaDepleted, skipValidate: true);
            core.ModifyTag(RelicItemIds.TagNirvanaChargeDays, t => t.Enable().SetInt(0), skipValidate: true);
            core.ModifyTag(RelicItemIds.TagNirvanaTargetDays, t => t.Enable().SetInt(target), skipValidate: true);
            SyncCoreStateAndSprite(core);
        }

        /// <summary>
        /// 推进 1 天蓄能进度；返回 true 表示已完成蓄能恢复满能。
        /// </summary>
        public static bool AdvanceCoreRecovery(GameItem core)
        {
            if (!IsCoreDepleted(core))
            {
                return false;
            }
            int target = GetCoreTargetDays(core);
            int next = GetCoreChargeDays(core) + 1;
            if (next >= target)
            {
                core.DisableTag(RelicItemIds.TagNirvanaDepleted, skipValidate: true);
                core.ModifyTag(RelicItemIds.TagNirvanaChargeDays, t => t.Enable().SetInt(0), skipValidate: true);
                core.ModifyTag(RelicItemIds.TagNirvanaTargetDays, t => t.Enable().SetInt(0), skipValidate: true);
                SyncCoreStateAndSprite(core);
                return true;
            }
            core.ModifyTag(RelicItemIds.TagNirvanaChargeDays, t => t.Enable().SetInt(next), skipValidate: true);
            SyncCoreStateAndSprite(core);
            return false;
        }

        public static void SyncCoreStateAndSprite(GameItem core)
        {
            if (!IsNirvanaCore(core))
            {
                return;
            }
            bool depleted = IsCoreDepleted(core);
            string targetKey = depleted ? CoreSpriteDepleted : CoreSpriteFull;
            core.shortDescription = LocUtil.Get(
                depleted
                    ? $"item_{RelicItemIds.NirvanaThunderCore}_desc_depleted"
                    : $"item_{RelicItemIds.NirvanaThunderCore}_desc_full");
            core.flavorText = LocUtil.Get($"item_{RelicItemIds.NirvanaThunderCore}_flavor");
            ModContext.ApplySpriteWithFallback(core, targetKey, "Items/items_tool", "powerblock", 3, 2);
            core.SyncModifiedState();
        }

        public static string GetCoreStatusLine(GameItem core)
        {
            if (!IsNirvanaCore(core))
            {
                return LocUtil.Get("tt_hetero_no_core");
            }
            if (!IsCoreDepleted(core))
            {
                return LocUtil.Get("tt_nirvana_core_full");
            }
            return LocUtil.Format("tt_nirvana_core_depleted", null, GetCoreChargeDays(core), GetCoreTargetDays(core));
        }

        public static void AppendCoreTooltip(RichTextBuilder builder, GameItem core)
        {
            if (builder == null || !IsNirvanaCore(core))
            {
                return;
            }
            bool depleted = IsCoreDepleted(core);
            if (!depleted)
            {
                builder.AddLine(LocUtil.Get("tt_nirvana_core_full"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                return;
            }
            int cur = GetCoreChargeDays(core);
            int target = GetCoreTargetDays(core);
            float ratio = target > 0 ? Math.Clamp((float)cur / target, 0f, 1f) : 0f;
            builder.Add(LocUtil.Get("tt_nirvana_charge_label"), RenderHandler.ColorPalette.Yellow);
            builder.AddProgressBar(ratio, 8, RenderHandler.ColorPalette.Yellow, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
            builder.AddLine($"({cur}/{target})", ignoreEmpty: true, RenderHandler.ColorPalette.Yellow);
            builder.AddLine(LocUtil.Format("tt_nirvana_core_depleted", null, cur, target), ignoreEmpty: true, RenderHandler.ColorPalette.Yellow);
        }

        public static void AppendPartTooltip(RichTextBuilder builder, GameItem item)
        {
            if (builder == null || item == null)
            {
                return;
            }
            if (item.identifier == RelicItemIds.IceCouplerHalf || item.identifier == RelicItemIds.EarthDynastyPedestal)
            {
                builder.AddLine(LocUtil.Get("tt_hetero_part_machine_hint"), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
            }
            else if (item.identifier == RelicItemIds.IceOverloadTeslaTube || item.identifier == RelicItemIds.EarthWeakPhoenixFlame)
            {
                builder.AddLine(LocUtil.Get("tt_hetero_part_core_hint"), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
            }
        }

        // ---- 动态唯一性、掉落、隐藏保底与补齐优先 ----

        public static HashSet<string> CollectAllOwnedIdentifiers()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (PlayerStore.Instance != null)
            {
                List<GameItem> owned = PlayerStore.Instance.FindAllItem(true);
                if (owned != null)
                {
                    for (int i = 0; i < owned.Count; i++)
                    {
                        GameItem item = owned[i];
                        if (item != null && !string.IsNullOrEmpty(item.identifier))
                        {
                            ids.Add(item.identifier);
                        }
                    }
                }
            }
            if (EmporiumEntry.Instance != null)
            {
                List<GameItem> all = EmporiumEntry.Instance.GetAllItems();
                if (all != null)
                {
                    for (int i = 0; i < all.Count; i++)
                    {
                        GameItem item = all[i];
                        if (item != null && !string.IsNullOrEmpty(item.identifier))
                        {
                            ids.Add(item.identifier);
                        }
                    }
                }
            }
            List<GameItem> parked = HiddenStashHelper.GetParkedItems();
            if (parked != null)
            {
                for (int i = 0; i < parked.Count; i++)
                {
                    GameItem item = parked[i];
                    if (item != null && !string.IsNullOrEmpty(item.identifier))
                    {
                        ids.Add(item.identifier);
                    }
                }
            }
            return ids;
        }

        /// <summary>
        /// 在切开机完成自切封存块时调用（代切委托不调用）。
        /// 返回命中的部件 ID；未命中则返回 null。
        /// </summary>
        public static string TryRollHeteroDrop(SealedBlockDefinition blockDef)
        {
            if (blockDef == null)
            {
                return null;
            }
            int dropChance = RelicBalance.GetHeteroDropChancePercent(blockDef.Grade);
            if (dropChance <= 0)
            {
                return null;
            }

            bool isIce = blockDef.Category == RelicCategory.TechIce;
            HashSet<string> owned = CollectAllOwnedIdentifiers();

            var eligible = new List<string>(2);
            if (isIce)
            {
                if (!owned.Contains(RelicItemIds.IceCouplerHalf) && !owned.Contains(RelicItemIds.HeteroRechargerMachine))
                {
                    eligible.Add(RelicItemIds.IceCouplerHalf);
                }
                if (!owned.Contains(RelicItemIds.IceOverloadTeslaTube) && !owned.Contains(RelicItemIds.NirvanaThunderCore))
                {
                    eligible.Add(RelicItemIds.IceOverloadTeslaTube);
                }
            }
            else
            {
                if (!owned.Contains(RelicItemIds.EarthDynastyPedestal) && !owned.Contains(RelicItemIds.HeteroRechargerMachine))
                {
                    eligible.Add(RelicItemIds.EarthDynastyPedestal);
                }
                if (!owned.Contains(RelicItemIds.EarthWeakPhoenixFlame) && !owned.Contains(RelicItemIds.NirvanaThunderCore))
                {
                    eligible.Add(RelicItemIds.EarthWeakPhoenixFlame);
                }
            }

            if (eligible.Count == 0)
            {
                return null;
            }

            string pityKey = isIce ? PityIceKey : PityEarthKey;
            int prevPity = Math.Max(0, RelicSaveData.GetInt(pityKey, 0));
            int weight = blockDef.Grade == SealedGrade.Grade4 ? RelicBalance.HeteroGrade4PityWeight : 1;

            bool guaranteed = prevPity >= RelicBalance.HeteroPityThreshold;
            bool rolled = guaranteed || UnityEngine.Random.Range(0, 100) < dropChance;

            if (!rolled)
            {
                RelicSaveData.SetInt(pityKey, prevPity + weight);
                return null;
            }

            RelicSaveData.SetInt(pityKey, 0);

            if (eligible.Count == 1)
            {
                return eligible[0];
            }

            // 补齐优先：当本系两件均未拥有时，若另一系已先摸出其中一半，优先掉落能与之配对的那一件
            if (isIce)
            {
                bool hasPedestal = owned.Contains(RelicItemIds.EarthDynastyPedestal) && !owned.Contains(RelicItemIds.HeteroRechargerMachine);
                bool hasFlame = owned.Contains(RelicItemIds.EarthWeakPhoenixFlame) && !owned.Contains(RelicItemIds.NirvanaThunderCore);
                if (hasPedestal && !hasFlame)
                {
                    return RelicItemIds.IceCouplerHalf;
                }
                if (hasFlame && !hasPedestal)
                {
                    return RelicItemIds.IceOverloadTeslaTube;
                }
            }
            else
            {
                bool hasCoupler = owned.Contains(RelicItemIds.IceCouplerHalf) && !owned.Contains(RelicItemIds.HeteroRechargerMachine);
                bool hasTesla = owned.Contains(RelicItemIds.IceOverloadTeslaTube) && !owned.Contains(RelicItemIds.NirvanaThunderCore);
                if (hasCoupler && !hasTesla)
                {
                    return RelicItemIds.EarthDynastyPedestal;
                }
                if (hasTesla && !hasCoupler)
                {
                    return RelicItemIds.EarthWeakPhoenixFlame;
                }
            }

            return eligible[UnityEngine.Random.Range(0, eligible.Count)];
        }

        // ---- 拖拽合成 ----

        private static bool IsMachinePair(GameItem a, GameItem b)
        {
            if (a == null || b == null || a == b)
            {
                return false;
            }
            return (a.identifier == RelicItemIds.IceCouplerHalf && b.identifier == RelicItemIds.EarthDynastyPedestal)
                || (a.identifier == RelicItemIds.EarthDynastyPedestal && b.identifier == RelicItemIds.IceCouplerHalf);
        }

        private static bool IsCorePair(GameItem a, GameItem b)
        {
            if (a == null || b == null || a == b)
            {
                return false;
            }
            return (a.identifier == RelicItemIds.IceOverloadTeslaTube && b.identifier == RelicItemIds.EarthWeakPhoenixFlame)
                || (a.identifier == RelicItemIds.EarthWeakPhoenixFlame && b.identifier == RelicItemIds.IceOverloadTeslaTube);
        }

        private static void MayTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (__result || __instance == null || targetItem == null)
            {
                return;
            }
            if (IsMachinePair(__instance, targetItem) || IsCorePair(__instance, targetItem))
            {
                __result = true;
            }
        }

        private static void CanTargetPostfix(GameItem __instance, GameItem targetItem, ref bool __result)
        {
            if (__instance == null || targetItem == null)
            {
                return;
            }
            if (IsMachinePair(__instance, targetItem) || IsCorePair(__instance, targetItem))
            {
                __result = GeneralHelper.IsItemOwned(__instance) && GeneralHelper.IsItemOwned(targetItem);
            }
        }

        private static bool OnTargetPrefix(GameItem __instance, GameItem targetItem)
        {
            if (__instance == null || targetItem == null)
            {
                return true;
            }

            if (IsMachinePair(__instance, targetItem))
            {
                if (!GeneralHelper.IsItemOwned(__instance) || !GeneralHelper.IsItemOwned(targetItem))
                {
                    return false;
                }
                CraftResult(__instance, targetItem, RelicItemIds.HeteroRechargerMachine, "msg_hetero_crafted_machine");
                return false;
            }

            if (IsCorePair(__instance, targetItem))
            {
                if (!GeneralHelper.IsItemOwned(__instance) || !GeneralHelper.IsItemOwned(targetItem))
                {
                    return false;
                }
                CraftResult(__instance, targetItem, RelicItemIds.NirvanaThunderCore, "msg_hetero_crafted_core");
                return false;
            }

            return true;
        }

        private static void CraftResult(GameItem source, GameItem target, string resultId, string notifyKey)
        {
            GameInventory targetInv = target.parentInventory;
            source.parentInventory?.Expel(source);
            target.parentInventory?.Expel(target);
            source.Destroy();
            target.Destroy();

            GameItem result = ItemSpawner.Spawn(resultId);
            if (result != null)
            {
                GeneralHelper.SetItemOwned(result, true);
                if (targetInv != null)
                {
                    GraphUtils.TryAcceptAll(targetInv, result);
                }
                if (result.parentInventory == null)
                {
                    GraphUtils.EmporiumTryAdd(result);
                }
                RelicCollectionTracker.MarkUnlocked(resultId);
            }

            AudioManager.Instance?.Play3("repair");
            StoreUIManager.Instance?.Notify(LocUtil.Get(notifyKey));
        }

        public static bool IsHeteroItem(string id)
        {
            return id == RelicItemIds.IceCouplerHalf
                || id == RelicItemIds.EarthDynastyPedestal
                || id == RelicItemIds.HeteroRechargerMachine
                || id == RelicItemIds.IceOverloadTeslaTube
                || id == RelicItemIds.EarthWeakPhoenixFlame
                || id == RelicItemIds.NirvanaThunderCore;
        }
    }
}
