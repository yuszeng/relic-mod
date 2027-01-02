using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Machines;
using RelicArchive.Story;

namespace RelicArchive.Items
{
    /// <summary>
    /// 阶段 1 模块：注册 8 种封存物品与 20 种旧时代遗物，
    /// 并负责遗物与封存块的 Tooltip 展示（类别、档次、品质、做旧晚数）与 RELIC 类型本地化补丁。
    /// </summary>
    public sealed class RelicItemModule : IRelicModule
    {
        private Harmony harmony;

        public string ModuleName => "RelicItems";

        public void RegisterItems(ModItemDirectory directory)
        {
            foreach (SealedBlockDefinition block in RelicCatalog.SealedBlocks)
            {
                SealedBlockDefinition captured = block;
                directory.Add(captured.Id, () => CreateSealedBlock(captured));
            }

            foreach (RelicDefinition relic in RelicCatalog.Relics)
            {
                RelicDefinition captured = relic;
                directory.Add(captured.Id, () => CreateRelic(captured));
                if (captured.AllowFabrication)
                {
                    directory.Add(captured.ChipId, () => RelicChipFactory.CreateChip(captured));
                }
            }

            directory.Add(RelicItemIds.RepairedEnergyCell, RelicRepairHelper.CreateRepairedEnergyCell);
            directory.Add(RelicItemIds.RepairedNeuralModule, RelicRepairHelper.CreateRepairedNeuralModule);
            directory.Add(RelicItemIds.MutantMeat, RelicHusbandryHelper.CreateMutantMeat);
            directory.Add(RelicItemIds.CompactedElecComp, RelicCompactorHelper.CreateCompactedElecComp);
            directory.Add(RelicItemIds.CompactedMetalPart, RelicCompactorHelper.CreateCompactedMetalPart);
            directory.Add(RelicItemIds.ProgrammableRelicChip, RelicProgrammableChipHelper.Create);
            directory.Add(RelicItemIds.AncientNutrifruitSeed, RelicAncientSeedHelper.CreateSeed);
            directory.Add(RelicItemIds.AncientNutrifruit, RelicAncientSeedHelper.CreateFruit);
            directory.Add(RelicItemIds.IceBatteryJuice, CreateRetiredIceBatteryJuiceStub);
            directory.Add(RelicItemIds.IceBatteryBlueprint, CreateRetiredIceBatteryBlueprintStub);
            HeteroRelicSystem.RegisterItems(directory);
        }

        private static readonly RelicDefinition RetiredIceBatteryJuiceDef = new RelicDefinition(
            RelicItemIds.IceBatteryJuice,
            RelicCategory.TechIce,
            RelicTier.Mid,
            230,
            1,
            2,
            "Items/items_amenities",
            "perfume1",
            RelicRole.Consumable);

        private static readonly RelicDefinition RetiredIceBatteryBlueprintDef = new RelicDefinition(
            RelicItemIds.IceBatteryBlueprint,
            RelicCategory.TechIce,
            RelicTier.High,
            420,
            2,
            2,
            "Items/itematlas",
            "codebook");

        private static GameItem CreateRetiredIceBatteryJuiceStub()
        {
            return CreateRelic(RetiredIceBatteryJuiceDef);
        }

        private static GameItem CreateRetiredIceBatteryBlueprintStub()
        {
            return CreateRelic(RetiredIceBatteryBlueprintDef);
        }

        private const string OverclockLastDayKey = "overclock_powder_last_day";
        private const string OverclockPendingDayKey = "overclock_powder_pending_day";

        public void OnEnable()
        {
            ModHook.OnCreateTooltipLate += AppendTooltip;
            ModHook.OnGameLoadedLate += NormalizeAllSavedRelics;
            ModHook.OnShutterClosedLate += ApplyPendingOverclockPowder;
            try
            {
                harmony = new Harmony("com.relicarchive.items");
                RelicRepairHelper.InstallPatches(harmony);
                RelicCompactorHelper.InstallPatches(harmony);
                RelicConsumableTargetHelper.InstallPatches(harmony);
                RelicBioFilterHelper.InstallPatches(harmony);
                RelicAmmoPressHelper.InstallPatches(harmony);
                RelicHusbandryHelper.InstallPatches(harmony);
                RelicEncyclopediaService.InstallPatches(harmony);
                HeteroRelicSystem.InstallPatches(harmony);
                RelicItemBadgeOverlay.InstallPatches(harmony);
                var mechMethod = AccessTools.Method(typeof(LocHelper), nameof(LocHelper.GetLocalizedMechanic), new[] { typeof(string), typeof(object[]) });
                if (mechMethod != null)
                {
                    harmony.Patch(mechMethod, prefix: new HarmonyMethod(typeof(RelicItemModule), nameof(LocalizedMechanicPrefix)));
                }
                var sweptVisibleMethod = AccessTools.Method(typeof(ItemMultiSelectHandler), "IsSweptPartVisible");
                if (sweptVisibleMethod != null)
                {
                    harmony.Patch(sweptVisibleMethod, postfix: new HarmonyMethod(typeof(RelicItemModule), nameof(IsSweptPartVisiblePostfix)));
                }
                var validateSelectMethod = AccessTools.Method(typeof(GameItemElement), nameof(GameItemElement.ValidateSelect), new[] { typeof(bool) });
                if (validateSelectMethod != null)
                {
                    harmony.Patch(validateSelectMethod, postfix: new HarmonyMethod(typeof(RelicItemModule), nameof(SyncSolidRectHitTestPostfix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicItemModule LocalizedMechanicPrefix failed: " + ex);
            }
        }

        public void OnDisable()
        {
            ModHook.OnCreateTooltipLate -= AppendTooltip;
            ModHook.OnGameLoadedLate -= NormalizeAllSavedRelics;
            ModHook.OnShutterClosedLate -= ApplyPendingOverclockPowder;
            harmony?.UnpatchAll(harmony.Id);
            harmony = null;
        }

        private static void NormalizeAllSavedRelics()
        {
            if (EmporiumEntry.Instance == null)
            {
                return;
            }
            var items = EmporiumEntry.Instance.GetAllItems();
            if (items != null)
            {
                foreach (GameItem item in items)
                {
                    NormalizeSavedModSprite(item);
                    NormalizeLegacySingleUseConsumable(item);
                    RelicStateHelper.NormalizeSavedRelic(item);
                    RelicBioFilterHelper.NormalizeSavedFilter(item);
                    RelicHusbandryHelper.SyncLoadedMutantRat(item);
                    RelicCompactorHelper.NormalizeSavedPack(item);
                    if (HeteroRelicSystem.IsNirvanaCore(item))
                    {
                        HeteroRelicSystem.SyncCoreStateAndSprite(item);
                    }
                    RelicConsumableTargetHelper.SyncDepletedVisual(item);
                }
            }
            var parked = HiddenStashHelper.GetParkedItems();
            if (parked != null)
            {
                foreach (GameItem item in parked)
                {
                    NormalizeSavedModSprite(item);
                    NormalizeLegacySingleUseConsumable(item);
                    RelicStateHelper.NormalizeSavedRelic(item);
                    RelicBioFilterHelper.NormalizeSavedFilter(item);
                    RelicHusbandryHelper.SyncLoadedMutantRat(item);
                    RelicCompactorHelper.NormalizeSavedPack(item);
                    if (HeteroRelicSystem.IsNirvanaCore(item))
                    {
                        HeteroRelicSystem.SyncCoreStateAndSprite(item);
                    }
                    RelicConsumableTargetHelper.SyncDepletedVisual(item);
                }
            }
            CleanupRetiredBatteryItems();
            if (RelicSaveData.GetBool(AncientHydroponicMachine.DroppedSaveKey, false))
            {
                RelicCollectionTracker.MarkUnlocked(RelicItemIds.HydroponicMachine);
            }
        }

        private static void CleanupRetiredBatteryItems()
        {
            var retiredPackers = new List<GameItem>();
            var retiredJuices = new List<GameItem>();
            var retiredBlueprints = new List<GameItem>();
            var seen = new HashSet<GameItem>();

            void Collect(IEnumerable<GameItem> source)
            {
                if (source == null)
                {
                    return;
                }
                foreach (GameItem item in source)
                {
                    if (item == null || !seen.Add(item))
                    {
                        continue;
                    }
                    if (item.identifier == RelicItemIds.BatteryPackerMachine)
                    {
                        retiredPackers.Add(item);
                    }
                    else if (item.identifier == RelicItemIds.IceBatteryJuice)
                    {
                        retiredJuices.Add(item);
                    }
                    else if (item.identifier == RelicItemIds.IceBatteryBlueprint)
                    {
                        retiredBlueprints.Add(item);
                    }
                }
            }

            Collect(EmporiumEntry.Instance?.GetAllItems());
            Collect(HiddenStashHelper.GetParkedItems());

            bool pendingPackerDelivery = RelicQuestState.IsResearcherPackerReady() && !RelicQuestState.IsBatteryPackerUnlocked();

            if (retiredPackers.Count == 0 && retiredJuices.Count == 0 && retiredBlueprints.Count == 0 && !pendingPackerDelivery)
            {
                return;
            }

            int totalRefund = 0;
            int removedCount = 0;

            foreach (GameItem machine in retiredPackers)
            {
                try
                {
                    // 先把机器内部（电池槽、模组槽、输入/输出格等）的玩家物品安全弹出，避免吞东西。
                    var nestedItems = GraphUtils.FindAllChildrenType<GameItem>(machine);
                    if (nestedItems != null)
                    {
                        foreach (GameItem child in nestedItems)
                        {
                            if (child == null || child == machine)
                            {
                                continue;
                            }
                            if (child.identifier == RelicItemIds.IceBatteryJuice)
                            {
                                if (seen.Add(child))
                                {
                                    retiredJuices.Add(child);
                                }
                                continue;
                            }
                            if (child.identifier == RelicItemIds.IceBatteryBlueprint)
                            {
                                if (seen.Add(child))
                                {
                                    retiredBlueprints.Add(child);
                                }
                                continue;
                            }
                            if (child.identifier == "postit" || child.IsTag("MACHINE_MANUAL_TAG") || child.IsTag("NOTE_TAG") || child.identifier == "note" || child.name == LocUtil.Get("mech_note_battery_packer_name"))
                            {
                                continue;
                            }
                            child.parentInventory?.Expel(child);
                            GraphNodeStorage backTable = EmporiumEntry.Instance?.backInvinvElement;
                            if (backTable != null)
                            {
                                GraphUtils.EmporiumTryAdd(backTable, child);
                            }
                            else
                            {
                                GraphUtils.EmporiumTryAdd(child);
                            }
                        }
                    }

                    int refund = machine.unitValue > 0 ? (int)machine.unitValue : BatteryPackerMachine.Price;
                    totalRefund += refund;
                    removedCount++;
                    machine.parentInventory?.Expel(machine);
                    machine.Destroy();
                }
                catch (Exception ex)
                {
                    ModContext.Log?.Error("CleanupRetiredBatteryItems packer failed: " + ex);
                }
            }

            foreach (GameItem juice in retiredJuices)
            {
                try
                {
                    int refund = juice.unitValue > 0 ? (int)juice.unitValue : (int)RetiredIceBatteryJuiceDef.BaseValue;
                    totalRefund += refund;
                    removedCount++;
                    juice.parentInventory?.Expel(juice);
                    juice.Destroy();
                }
                catch (Exception ex)
                {
                    ModContext.Log?.Error("CleanupRetiredBatteryItems juice failed: " + ex);
                }
            }

            foreach (GameItem blueprint in retiredBlueprints)
            {
                try
                {
                    int refund = blueprint.unitValue > 0 ? (int)blueprint.unitValue : (int)RetiredIceBatteryBlueprintDef.BaseValue;
                    totalRefund += refund;
                    removedCount++;
                    blueprint.parentInventory?.Expel(blueprint);
                    blueprint.Destroy();
                }
                catch (Exception ex)
                {
                    ModContext.Log?.Error("CleanupRetiredBatteryItems blueprint failed: " + ex);
                }
            }

            if (pendingPackerDelivery)
            {
                RelicQuestState.UnlockBatteryPacker();
                totalRefund += BatteryPackerMachine.Price;
            }

            if (removedCount > 0 || pendingPackerDelivery)
            {
                if (totalRefund > 0)
                {
                    PlayerStore.Instance?.PayMoney(-totalRefund, playRegisterSound: false);
                }
                SpawnAuthorCompensationNote(removedCount, totalRefund, pendingPackerDelivery);
                ModContext.Log?.Log($"Cleaned up {removedCount} retired battery item(s) (pendingDelivery={pendingPackerDelivery}), refunded {totalRefund}.");
                StoreUIManager.Instance?.Notify(LocUtil.Format("msg_retired_battery_refund", null, removedCount, totalRefund));
            }
        }

        private static void SpawnAuthorCompensationNote(int removedCount, int totalRefund, bool pendingPackerDelivery)
        {
            try
            {
                GameItem note = DirectoryMaster.Item("postit");
                if (note == null)
                {
                    return;
                }
                note.name = LocUtil.Get("note_retired_battery_author_name");
                note.shortDescription = LocUtil.Format(
                    "note_retired_battery_author_body",
                    null,
                    totalRefund,
                    removedCount,
                    pendingPackerDelivery ? LocUtil.Get("note_retired_battery_author_pending_extra") : string.Empty);
                note.flavorText = LocUtil.Get("note_retired_battery_author_flavor");
                note.SetGameItemType("DOCUMENT");
                note.unitValue = 0;
                GeneralHelper.SetItemOwned(note, true);

                GraphNodeStorage backTable = EmporiumEntry.Instance?.backInvinvElement;
                if (backTable != null)
                {
                    GraphUtils.EmporiumTryAdd(backTable, note);
                }
                else
                {
                    GraphUtils.EmporiumTryAdd(note);
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("SpawnAuthorCompensationNote failed: " + ex);
            }
        }

        private static void NormalizeLegacySingleUseConsumable(GameItem item)
        {
            if (item == null)
            {
                return;
            }
            if (!RelicConsumableTargetHelper.IsSingleUseConsumableId(item.identifier))
            {
                return;
            }
            if (!item.IsTag(RelicItemIds.TagUseCharges))
            {
                return;
            }
            item.DisableTag(RelicItemIds.TagUseCharges, skipValidate: true);
            if (RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition def))
            {
                item.unitValue = def.BaseValue;
            }
            item.SyncModifiedState();
        }

        private static void NormalizeSavedModSprite(GameItem item)
        {
            if (item == null || string.IsNullOrEmpty(item.identifier))
            {
                return;
            }
            if (item.identifier == RelicItemIds.NirvanaThunderCore)
            {
                string desiredKey = !HeteroRelicSystem.IsCoreFull(item)
                    ? HeteroRelicSystem.CoreSpriteDepleted
                    : HeteroRelicSystem.CoreSpriteFull;
                if (item.useSpriteFromMod
                    && (item.spriteAtlasPath != ModContext.ModId || item.spritePath != desiredKey)
                    && ModContext.TryGetModSprite(desiredKey, out _))
                {
                    item.SetSpriteAndShapeFromMod(ModContext.ModId, desiredKey);
                }
                return;
            }
            if (item.useSpriteFromMod
                && item.spriteAtlasPath != ModContext.ModId
                && ModContext.TryGetModSprite(item.identifier, out _))
            {
                item.SetSpriteAndShapeFromMod(ModContext.ModId, item.identifier);
                if (RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition def) && def.GridW > 0 && def.GridH > 0)
                {
                    item.SetShape(new GridShapeBuilder(def.GridW, def.GridH).SetDataFill(def.GridW, def.GridH, 1));
                }
            }
        }

        private static void IsSweptPartVisiblePostfix(GameItemElement element, UnityEngine.Vector2 sweptCenter, ref bool __result)
        {
            if (__result || element == null || element.middle == null || element.middle.rectTransform == null)
            {
                return;
            }
            GridShape shape = element.modifiedShape;
            if (shape == null)
            {
                return;
            }
            // 原版仅对第一个重叠格的中心做单点射线检测，贴图边角透明像素较多或被轻微遮挡时会误判为不可见；
            // 这里对所有物品补充逐格中心点检测，确保只要任意实体格实际露在最顶层即可被框选。
            UnityEngine.Vector3 pos = element.middle.rectTransform.position;
            UnityEngine.Vector3 scale = element.middle.rectTransform.lossyScale;
            float cellW = (float)UISettings.current.gridSize * scale.x;
            float cellH = (float)UISettings.current.gridSize * scale.y;
            for (int y = 0; y < shape.height; y++)
            {
                for (int x = 0; x < shape.width; x++)
                {
                    if (shape.GetLocal(x, y) == 0)
                    {
                        continue;
                    }
                    var transformed = shape.ForwardTransform(x, y);
                    float left = pos.x + (transformed.Item1 - shape.minX) * cellW;
                    float top = pos.y - (transformed.Item2 - shape.minY) * cellH;
                    UnityEngine.Vector2 cellCenter = new UnityEngine.Vector2(left + cellW * 0.5f, top - cellH * 0.5f);
                    if (RenderHandler.RaycastElement<GameItem>(cellCenter) == element)
                    {
                        __result = true;
                        return;
                    }
                }
            }
        }

        private static void SyncSolidRectHitTestPostfix(GameItemElement __instance)
        {
            if (__instance == null
                || __instance.background == null
                || __instance.background.image == null
                || !__instance.useSpriteFromMod
                || __instance.spriteAtlasPath != ModContext.ModId)
            {
                return;
            }

            // 原版对物品贴图启用了 alphaHitTestMinimumThreshold = 1e-5，透明像素无法响应点击/悬停/拖拽；
            // 对本模组中「完整矩形且贴图尺寸与网格一致」的物品关闭透明像素穿透，确保格子内边角也可直接选中。
            float targetThreshold = IsSolidRectMatchingSprite(__instance) ? 0f : 1E-05f;
            if (__instance.background.image.alphaHitTestMinimumThreshold != targetThreshold)
            {
                __instance.background.image.alphaHitTestMinimumThreshold = targetThreshold;
            }
        }

        private static bool IsSolidRectMatchingSprite(GameItemElement element)
        {
            // 使用未旋转的 base shape 与未旋转的 sprite.rect 比较，兼容 90°/180°/270° 旋转。
            GridShape shape = element.shape;
            UnityEngine.Sprite sprite = element.background.image.sprite;
            if (shape == null || sprite == null || shape.width <= 0 || shape.height <= 0)
            {
                return false;
            }
            int gridSize = UISettings.current != null ? UISettings.current.gridSize : 16;
            UnityEngine.Rect rect = sprite.rect;
            if (UnityEngine.Mathf.Abs(rect.width - shape.width * gridSize) > 0.5f
                || UnityEngine.Mathf.Abs(rect.height - shape.height * gridSize) > 0.5f)
            {
                return false;
            }
            for (int y = 0; y < shape.height; y++)
            {
                for (int x = 0; x < shape.width; x++)
                {
                    if (shape.GetLocal(x, y) == 0)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private static bool LocalizedMechanicPrefix(string key, ref string __result)
        {
            if (key == "type_relic")
            {
                __result = LocUtil.Get("type_relic_display");
                return false;
            }
            return true;
        }

        public void OnGameReady()
        {
            RelicStateHelper.RegisterLabelerConditions();
            RelicAncientSeedHelper.RegisterPlantDefinition();
            RelicEncyclopediaService.RefreshEntryData();
        }

        private static GameItem CreateSealedBlock(SealedBlockDefinition def)
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{def.Id}_name", def.Id));

            ModContext.ApplySpriteWithFallback(
                item,
                def.Id,
                def.FallbackAtlas,
                def.FallbackSprite,
                def.GridW,
                def.GridH);

            item.shortDescription = LocUtil.Get($"item_{def.Id}_desc", string.Empty);
            item.flavorText = LocUtil.Get($"item_{def.Id}_flavor", string.Empty);
            item.unitValue = RelicBalance.GetScavengerPrice(def.Grade);

            item.EnableTag(RelicItemIds.TagSealedBlock);
            item.EnableTag(def.Category == RelicCategory.TechIce
                ? RelicItemIds.TagIceCategory
                : RelicItemIds.TagEarthCategory);
            item.ModifyTag(RelicItemIds.TagCategory, t => t.valueInt = (int)def.Category, skipValidate: true);
            item.ModifyTag(RelicItemIds.TagSealedGrade, t => t.valueInt = (int)def.Grade, skipValidate: true);
            item.SyncModifiedState();

            return item;
        }

        private static GameItem CreateRelic(RelicDefinition def)
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{def.Id}_name", def.Id));

            ModContext.ApplySpriteWithFallback(
                item,
                def.Id,
                def.FallbackAtlas,
                def.FallbackSprite,
                def.GridW,
                def.GridH);

            item.shortDescription = LocUtil.Get($"item_{def.Id}_desc", string.Empty);
            item.flavorText = LocUtil.Get($"item_{def.Id}_flavor", string.Empty);
            item.SetGameItemType(RelicItemIds.TypeRelic);

            item.EnableTag(RelicItemIds.TagRelic);
            item.EnableTag(def.Category == RelicCategory.TechIce
                ? RelicItemIds.TagIceCategory
                : RelicItemIds.TagEarthCategory);

            RelicStateHelper.ApplyState(item, def, RelicQuality.Normal, 0);

            if (def.Id == RelicItemIds.IceFrozenFruit)
            {
                item.mayActivateSlotItemFunc = (curItem, _, __) => GeneralHelper.IsItemOwned(curItem) && RelicStateHelper.IsAuthentic(curItem);
                item.canActivateSlotItemFunc = (curItem, _, __) => GeneralHelper.IsItemOwned(curItem) && RelicStateHelper.IsAuthentic(curItem);
                item.onActivateSlotItemFunc = (curItem, curInv, _) => ConsumeFrozenFruit(curItem, curInv);
            }
            else if (def.Id == RelicItemIds.IceNeuralOverclockPowder)
            {
                item.mayActivateSlotItemFunc = (curItem, _, __) => GeneralHelper.IsItemOwned(curItem) && RelicStateHelper.IsAuthentic(curItem);
                item.canActivateSlotItemFunc = (curItem, _, __) => GeneralHelper.IsItemOwned(curItem) && RelicStateHelper.IsAuthentic(curItem);
                item.onActivateSlotItemFunc = (curItem, curInv, _) => ConsumeOverclockPowder(curItem, curInv);
            }
            else if (def.Id == RelicItemIds.EarthLeylineCompass
                || def.Id == RelicItemIds.EarthIllusionOintment
                || def.Id == RelicItemIds.IceCryoCatalyst
                || def.Id == RelicItemIds.EarthAgingSand
                || def.Id == RelicItemIds.EarthSpiritDew)
            {
                RelicConsumableTargetHelper.InitCharges(item, RelicConsumableTargetHelper.DefaultCharges);
                if (def.Id == RelicItemIds.EarthLeylineCompass)
                {
                    item.maySelectSlotItemFunc = (curItem, _, __) => GeneralHelper.IsItemOwned(curItem);
                    item.canSelectSlotItemFunc = (curItem, _, __) =>
                        GeneralHelper.IsItemOwned(curItem)
                        && RelicStateHelper.IsAuthentic(curItem)
                        && RelicConsumableTargetHelper.GetRemainingCharges(curItem) > 0;
                }
            }
            else if (def.Id == RelicItemIds.EarthLeylineGunpowder)
            {
                RelicConsumableTargetHelper.InitCharges(item, RelicAmmoPressHelper.MaxCharges);
            }
            else if (def.Id == RelicItemIds.IceBioFilter)
            {
                RelicBioFilterHelper.ConfigureFilterItem(item);
                item.SyncModifiedState();
            }

            return item;
        }

        private static void ConsumeFrozenFruit(GameItem item, GameInventory inventory)
        {
            if (item == null || !GeneralHelper.IsItemOwned(item) || !RelicStateHelper.IsAuthentic(item))
            {
                return;
            }

            bool isAuthentic = RelicStateHelper.IsAuthentic(item);
            inventory?.Expel(item);
            item.Destroy();

            if (isAuthentic)
            {
                if (UnityEngine.Random.Range(0, 100) < 20)
                {
                    if (PlayerStore.Instance?.healthData != null)
                    {
                        PlayerStore.Instance.healthData.luck += 5;
                    }
                    StoreUIManager.Instance?.Notify(LocUtil.Get("msg_frozen_fruit_luck"));
                }
                else
                {
                    StoreUIManager.Instance?.Notify(LocUtil.Get("msg_frozen_fruit_normal"));
                }
            }
            else
            {
                StoreUIManager.Instance?.Notify(LocUtil.Get("msg_frozen_fruit_fake"));
            }
        }

        private static void ConsumeOverclockPowder(GameItem item, GameInventory inventory)
        {
            if (item == null || !GeneralHelper.IsItemOwned(item) || !RelicStateHelper.IsAuthentic(item))
            {
                return;
            }

            int today = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            if (RelicSaveData.GetInt(OverclockLastDayKey, -1) == today)
            {
                StoreUIManager.Instance?.Notify(LocUtil.Get("msg_overclock_powder_limit"));
                return;
            }

            bool isAuthentic = RelicStateHelper.IsAuthentic(item);
            inventory?.Expel(item);
            item.Destroy();

            if (isAuthentic)
            {
                RelicSaveData.SetInt(OverclockLastDayKey, today);
                if (PlayerStore.Instance != null)
                {
                    if (PlayerStore.Instance.storeState == PlayerStore.StoreState.CLOSED)
                    {
                        PlayerStore.Instance.visitLeftTonight += 1;
                    }
                    else
                    {
                        RelicSaveData.SetInt(OverclockPendingDayKey, today);
                    }
                }
                StoreUIManager.Instance?.Notify(LocUtil.Get("msg_overclock_powder_used"));
            }
            else
            {
                StoreUIManager.Instance?.Notify(LocUtil.Get("msg_overclock_powder_fake"));
            }
        }

        private static void ApplyPendingOverclockPowder()
        {
            if (PlayerStore.Instance == null || StoreStation.Instance == null)
            {
                return;
            }
            int today = StoreStation.Instance.dayCounter;
            if (RelicSaveData.GetInt(OverclockPendingDayKey, -1) == today)
            {
                PlayerStore.Instance.visitLeftTonight += 1;
                RelicSaveData.SetInt(OverclockPendingDayKey, -1);
            }
        }

        private static void AppendTooltip(RichTextBuilder builder, GameItem item)
        {
            if (builder == null || item == null)
            {
                return;
            }

            if (TryAppendMachineUpgradeTooltip(builder, item))
            {
                return;
            }

            if (HeteroRelicSystem.IsNirvanaCore(item))
            {
                HeteroRelicSystem.AppendCoreTooltip(builder, item);
                return;
            }

            if (item.identifier == RelicItemIds.IceCouplerHalf
                || item.identifier == RelicItemIds.EarthDynastyPedestal
                || item.identifier == RelicItemIds.IceOverloadTeslaTube
                || item.identifier == RelicItemIds.EarthWeakPhoenixFlame)
            {
                HeteroRelicSystem.AppendPartTooltip(builder, item);
                return;
            }

            if (item.identifier == RelicItemIds.AncientSoulDice
                && Story.SwapDiceStory.GetStage() == 5
                && Story.SwapDiceStory.IsDiceReturned())
            {
                builder.AddLine(
                    LocUtil.Get("tt_swap_dice_unlocked"),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.Yellow);
                builder.AddLine(
                    LocUtil.Get("tt_swap_dice_ability"),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightGreen);
                int remaining = Story.SwapDiceStory.GetDiceCooldownRemainingDays();
                int totalDays = Story.SwapDiceStory.DiceSwapCooldownDays;
                int charged = Math.Clamp(totalDays - remaining, 0, totalDays);
                if (remaining <= 0)
                {
                    builder.Add(LocUtil.Get("tt_swap_dice_charge_label"), RenderHandler.ColorPalette.LightCyan);
                    builder.AddProgressBar(1f, 8, RenderHandler.ColorPalette.LightCyan, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
                    builder.AddLine(LocUtil.Get("tt_swap_dice_ready_short"), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                }
                else
                {
                    builder.Add(LocUtil.Get("tt_swap_dice_charge_label"), RenderHandler.ColorPalette.Yellow);
                    builder.AddProgressBar((float)charged / totalDays, 8, RenderHandler.ColorPalette.Yellow, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
                    builder.AddLine(LocUtil.Format("tt_swap_dice_cooldown_short", null, charged, totalDays), ignoreEmpty: true, RenderHandler.ColorPalette.Yellow);
                }
            }

            if (RelicStateHelper.IsSealedBlock(item) &&
                RelicCatalog.TryGetSealedBlock(item.identifier, out SealedBlockDefinition block))
            {
                string catText = GetCategoryLabel(block.Category);
                builder.AddLine(LocUtil.Format("tt_sealed_info", null, catText, (int)block.Grade), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                if (item.IsTag(RelicItemIds.TagLeylineResonant))
                {
                    builder.AddLine(LocUtil.Get("tt_sealed_leyline_resonant"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                if (item.IsTag("TAG_CONSIGN_TARGET_ID"))
                {
                    string consignTargetId = item.ReadTagString("TAG_CONSIGN_TARGET_ID");
                    RelicQuality consignQuality = (RelicQuality)item.ReadTagInt("TAG_CONSIGN_TARGET_QUALITY");
                    string consignName = LocUtil.Get($"item_{consignTargetId}_name", consignTargetId);
                    string consignQualityLabel = RelicStateHelper.GetQualityDisplay(consignQuality);
                    builder.AddLine(LocUtil.Format("tt_sealed_consign_info", null, consignName, consignQualityLabel), ignoreEmpty: true, RenderHandler.ColorPalette.Yellow);
                }
                return;
            }

            if (RelicStateHelper.IsRelic(item) &&
                RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition relic))
            {
                RelicQuality realQuality = RelicStateHelper.GetQuality(item);
                RelicQuality displayedQuality = RelicStateHelper.GetDisplayedQuality(item);
                bool unexposedMismatch = RelicStateHelper.IsUnexposedDeceptiveLabel(item);
                bool isOwned = GeneralHelper.IsItemOwned(item);
                bool scannerActive = RelicScannerHelper.IsScannerActive();
                // 严格对齐原版基因扫描仪体验：
                // 1. 未买下的柜台遗物：Tooltip 绝不显示真实品质/真伪（仅保留原版 [标签]），需拖鉴定仪扫描；
                // 2. 已拥有的遗物：仅当手持鉴定仪切换开启时，Tooltip 才显示真实品质/真伪，关闭或未持有时不显示。
                bool showRealQualityInTooltip = isOwned && scannerActive;

                int agingNights = RelicStateHelper.GetAgingNights(item);
                string catText = GetCategoryLabel(relic.Category);
                string tierText = GetTierLabel(relic.Tier);

                builder.AddLine(LocUtil.Format("tt_relic_meta", null, catText, tierText), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);

                if (item.IsTag("TAG_CONSIGN_RELIC"))
                {
                    RelicQuality expectedQ = (RelicQuality)item.ReadTagInt("TAG_CONSIGN_RELIC");
                    string expectedLabel = RelicStateHelper.GetQualityDisplay(expectedQ);
                    if (realQuality == RelicQuality.Damaged)
                    {
                        builder.AddLine(
                            LocUtil.Format("tt_relic_consign_damaged_mark", null, expectedLabel),
                            ignoreEmpty: true,
                            RenderHandler.ColorPalette.LightRed);
                    }
                    else
                    {
                        builder.AddLine(
                            LocUtil.Format("tt_relic_consign_mark", null, expectedLabel),
                            ignoreEmpty: true,
                            RenderHandler.ColorPalette.Yellow);
                    }
                }

                int researcherStage = Story.RelicQuestState.GetResearcherStage();
                if (researcherStage < 3
                    && Story.RelicQuestState.GetResearcherAssignedStage() == researcherStage
                    && item.identifier == Story.RelicQuestState.GetOrRollResearcherTarget())
                {
                    builder.AddLine(
                        LocUtil.Get("tt_relic_quest_target_researcher"),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.Yellow);
                }

                int collectorStage = Story.RelicQuestState.GetCollectorStage();
                if (collectorStage < 3
                    && Story.RelicQuestState.GetCollectorAssignedStage() == collectorStage
                    && item.identifier == Story.RelicQuestState.GetOrRollCollectorTarget())
                {
                    builder.AddLine(
                        LocUtil.Get("tt_relic_quest_target_collector"),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.Yellow);
                }
                else if (collectorStage >= 3
                    && !Story.RelicQuestState.IsLeylineInfuserUnlocked()
                    && (item.identifier == RelicItemIds.EarthInfusionConduit
                        || item.identifier == RelicItemIds.EarthSpiritDew))
                {
                    builder.AddLine(
                        LocUtil.Get("tt_relic_quest_target_infuser"),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.Yellow);
                }

                if (showRealQualityInTooltip)
                {
                    if (RelicStateHelper.IsTopTier(relic))
                    {
                        bool genuine = realQuality != RelicQuality.Counterfeit;
                        string authText = genuine
                            ? LocUtil.Get("tt_relic_auth_genuine")
                            : LocUtil.Get("tt_relic_auth_counterfeit");
                        builder.AddLine(
                            LocUtil.Format("tt_relic_auth_line", null, authText),
                            ignoreEmpty: true,
                            genuine ? RenderHandler.ColorPalette.LightGreen : RenderHandler.ColorPalette.LightRed);
                    }
                    else
                    {
                        string qualityText = GetQualityLabel(realQuality);
                        var qualityColor = realQuality == RelicQuality.Perfect
                            ? RenderHandler.ColorPalette.LightGreen
                            : (realQuality == RelicQuality.Normal
                                ? RenderHandler.ColorPalette.LightCyan
                                : RenderHandler.ColorPalette.LightRed);
                        builder.AddLine(LocUtil.Format("tt_relic_quality", null, qualityText), ignoreEmpty: true, qualityColor);
                    }

                    if (unexposedMismatch)
                    {
                        string fakeText = GetQualityLabel(displayedQuality);
                        builder.AddLine(
                            LocUtil.Format("tt_relic_owned_label_mismatch", null, fakeText),
                            ignoreEmpty: true,
                            RenderHandler.ColorPalette.Yellow);
                    }
                }

                if (agingNights > 0)
                {
                    long bonus = item.lateUnitValue > 0
                        ? item.lateUnitValue
                        : (long)agingNights * RelicStateHelper.GetAgingValuePerNight(relic);
                    builder.AddLine(LocUtil.Format("tt_relic_aging", null, agingNights, bonus), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                }
                if (relic.Id == RelicItemIds.IceEnergyCell)
                {
                    AppendRepairProgressTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_repair_battery"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceNeuralLink)
                {
                    AppendRepairProgressTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_repair_module"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceFrozenFruit)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_frozen_fruit"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceNeuralOverclockPowder)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_overclock_powder"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthLeylineCompass)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_leyline_compass"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthIllusionOintment)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_illusion_ointment"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthAgingSand)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_aging_sand"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthSpiritDew)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_spirit_dew"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthInfusionConduit)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_infusion_conduit"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthLeylineGunpowder)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_leyline_gunpowder"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceCryoCatalyst)
                {
                    AppendUseCountTooltip(builder, item);
                    builder.AddLine(LocUtil.Get("tt_relic_cryo_catalyst"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceGrowthSyringe)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_growth_syringe"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceSeedReviver)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_seed_reviver"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceBioFilter)
                {
                    // 描述与自清洁说明已由 item_relic_ice_bio_filter_desc 提供，避免与 tt_relic_ice_bio_filter 重复
                }
                else if (relic.Id == RelicItemIds.IceQuantumDataCore)
                {
                    builder.AddLine(LocUtil.Format("tt_relic_quantum_aura", null, RelicAuraManager.QuantumPerfectBonusPercent), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.IceZeroGenePlant)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_zero_gene_aura"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthLostCrown)
                {
                    builder.AddLine(LocUtil.Format("tt_relic_crown_aura", null, RelicAuraManager.CrownAttractivenessBonus), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthImperialSeal)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_mithril_scale_aura"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                else if (relic.Id == RelicItemIds.EarthEternalFire || relic.Id == RelicItemIds.IceHighEnergyCore)
                {
                    builder.AddLine(LocUtil.Get("tt_relic_charger_core"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                }
                return;
            }

            if (item.identifier == RelicItemIds.AncientFoldingBox && FoldingBoxItem.IsLocked(item))
            {
                builder.AddLine(LocUtil.Get("tt_ancient_folding_box_locked"), ignoreEmpty: true, RenderHandler.ColorPalette.LightRed);
                return;
            }

            if (item.identifier == RelicItemIds.SimpleFoldingBox)
            {
                builder.AddLine(LocUtil.Get("tt_simple_folding_box_desc"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                return;
            }

            if (RelicCompactorHelper.IsCompactedPack(item))
            {
                int count = RelicCompactorHelper.GetCount(item);
                string targetRelicId = RelicCompactorHelper.GetRelicIdForPack(item.identifier);
                string targetName = LocUtil.Get($"item_{targetRelicId}_name", targetRelicId);
                builder.AddLine(LocUtil.Format("tt_compacted_relic_count", null, targetName, count, RelicCompactorHelper.MaxPackCount), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                string usageLine = item.identifier == RelicItemIds.CompactedElecComp
                    ? LocUtil.Get("tt_compacted_elec_usage")
                    : LocUtil.Get("tt_compacted_metal_usage");
                builder.AddLine(usageLine, ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
                return;
            }

            if (item.IsTag(RelicItemIds.TagRelicChip))
            {
                RelicProgrammableChipHelper.CreateTooltip(builder, item);
                string targetId = item.GetTagReadonly(RelicItemIds.TagChipTargetRelic).GetString();
                if (RelicCatalog.TryGetRelic(targetId, out RelicDefinition targetRelic))
                {
                    string catText = GetCategoryLabel(targetRelic.Category);
                    string tierText = GetTierLabel(targetRelic.Tier);
                    builder.AddLine(LocUtil.Format("tt_chip_meta", null, catText, tierText), ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
                    if (targetRelic.Tier == RelicTier.Top && !SamRouteState.CanFabricate(targetRelic.Tier))
                    {
                        builder.AddLine(LocUtil.Get("tt_chip_sam_blocked"), ignoreEmpty: true, RenderHandler.ColorPalette.LightRed);
                    }
                }
            }
        }

        private static bool TryAppendMachineUpgradeTooltip(RichTextBuilder builder, GameItem item)
        {
            if (item.identifier == RelicItemIds.CutterMachine)
            {
                int level = CutterUpgrade.GetLevel(item);
                int cur = CutterUpgrade.GetPoints(item);
                int req = CutterUpgrade.GetNextLevelRequirement(level);
                AppendUpgradeProgressBar(builder, level, CutterUpgrade.MaxLevel, cur, req);

                int damagePct = RelicDropTable.GetDamageChancePercent(level);
                builder.AddLine(
                    LocUtil.Format("tt_cutter_effect_damage", null, damagePct),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightCyan);

                int qualityBonus = item.GetTagReadonly("TOTAL_PERCENTAGE_QUALITY_BONUS_INT").GetInt();
                int qualityTier = RelicBalance.GetCutterQualityTier(qualityBonus);
                string bonusStr = qualityBonus >= 0 ? $"+{qualityBonus}" : qualityBonus.ToString();
                builder.AddLine(
                    LocUtil.Format(
                        qualityTier > 0 ? "tt_cutter_effect_quality" : "tt_cutter_effect_quality_idle",
                        null,
                        bonusStr,
                        qualityTier),
                    ignoreEmpty: true,
                    qualityTier > 0 ? RenderHandler.ColorPalette.LightGreen : RenderHandler.ColorPalette.LightCyan);

                if (level >= 3)
                {
                    builder.AddLine(
                        LocUtil.Get("tt_cutter_effect_empty_lv3"),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.LightGreen);
                }
                else
                {
                    builder.AddLine(
                        LocUtil.Get("tt_cutter_effect_empty_base"),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.LightCyan);
                    string matHint = level >= 2
                        ? LocUtil.Get("tt_cutter_mat_lv2")
                        : LocUtil.Get("tt_cutter_mat_low");
                    builder.AddLine(matHint, ignoreEmpty: true, RenderHandler.ColorPalette.Yellow);
                }
                return true;
            }

            if (item.identifier == RelicItemIds.AgingMachine)
            {
                int level = AgingUpgrade.GetLevel(item);
                int cur = AgingUpgrade.GetPoints(item);
                int req = AgingUpgrade.GetNextLevelRequirement(level);
                AppendUpgradeProgressBar(builder, level, AgingUpgrade.MaxLevel, cur, req);

                (int gridW, int gridH) = AgingUpgrade.GetGridSize(item);
                int ratePct = AgingUpgrade.GetRatePercent(item);
                long minPerNight = AgingUpgrade.GetMinPerNight(item);
                builder.AddLine(
                    LocUtil.Format("tt_aging_effect", null, gridW, gridH, ratePct, minPerNight),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightCyan);

                if (level < AgingUpgrade.MaxLevel)
                {
                    builder.AddLine(
                        LocUtil.Get("tt_aging_mat"),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.Yellow);
                }
                return true;
            }

            if (item.identifier == RelicItemIds.ChargerMachine)
            {
                int level = ChargerUpgrade.GetLevel(item);
                int cur = ChargerUpgrade.GetPoints(item);
                int req = ChargerUpgrade.GetNextLevelRequirement(level);
                AppendUpgradeProgressBar(builder, level, ChargerUpgrade.MaxLevel, cur, req);

                int gridW = ChargerUpgrade.BaseGridWidth;
                int gridH = ChargerUpgrade.GetGridHeight(item);
                int chargePerNight = ChargerUpgrade.GetChargePerNight(item);
                builder.AddLine(
                    LocUtil.Format("tt_charger_effect", null, gridW, gridH, chargePerNight),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightCyan);

                if (level < ChargerUpgrade.MaxLevel)
                {
                    builder.AddLine(
                        LocUtil.Get("tt_alloy_upgrade_mat"),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.Yellow);
                }
                return true;
            }

            if (item.identifier == RelicItemIds.FurnaceMachine)
            {
                int level = FurnaceUpgrade.GetLevel(item);
                int cur = FurnaceUpgrade.GetPoints(item);
                int req = FurnaceUpgrade.GetNextLevelRequirement(level);
                AppendUpgradeProgressBar(builder, level, FurnaceUpgrade.MaxLevel, cur, req);

                int gridW = FurnaceUpgrade.BaseGridWidth;
                int gridH = FurnaceUpgrade.GetGridHeight(item);
                builder.AddLine(
                    LocUtil.Format("tt_furnace_effect", null, gridW, gridH),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightCyan);

                if (level < FurnaceUpgrade.MaxLevel)
                {
                    builder.AddLine(
                        LocUtil.Get("tt_alloy_upgrade_mat"),
                        ignoreEmpty: true,
                        RenderHandler.ColorPalette.Yellow);
                }
                return true;
            }

            return false;
        }

        private static void AppendUpgradeProgressBar(RichTextBuilder builder, int level, int maxLevel, int cur, int req)
        {
            builder.Add(LocUtil.Format("tt_machine_upgrade_level", null, level, maxLevel).TrimEnd() + " ", RenderHandler.ColorPalette.LightCyan);
            if (level >= maxLevel)
            {
                builder.AddProgressBar(1f, 8, RenderHandler.ColorPalette.LightGreen, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
                builder.AddLine(LocUtil.Get("tt_machine_upgrade_max"), ignoreEmpty: true, RenderHandler.ColorPalette.LightGreen);
            }
            else
            {
                float ratio = req > 0 ? Math.Clamp((float)cur / req, 0f, 1f) : 0f;
                builder.AddProgressBar(ratio, 8, RenderHandler.ColorPalette.LightCyan, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
                builder.AddLine($"({cur}/{req})", ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
            }
        }

        private static void AppendUseCountTooltip(RichTextBuilder builder, GameItem item)
        {
            int maxCharges = RelicConsumableTargetHelper.GetMaxChargesForQuality(item, RelicStateHelper.GetQuality(item));
            int charges = RelicConsumableTargetHelper.GetRemainingCharges(item, maxCharges);
            if (charges <= 0)
            {
                builder.Add(LocHelper.GetLocalizedMechanic("mech_use_count_use_left"), RenderHandler.ColorPalette.LightRed);
                builder.AddProgressBar(0f, 10, RenderHandler.ColorPalette.LightRed, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
                builder.AddLine(LocUtil.Format("tt_consumable_depleted", null, maxCharges), ignoreEmpty: true, RenderHandler.ColorPalette.LightRed);
                builder.AddLine(LocUtil.Get("tt_consumable_depleted_hint"), ignoreEmpty: true, RenderHandler.ColorPalette.Yellow);
                return;
            }
            builder.Add(LocHelper.GetLocalizedMechanic("mech_use_count_use_left"), RenderHandler.ColorPalette.LightCyan);
            builder.AddProgressBar((float)charges / maxCharges, 10, RenderHandler.ColorPalette.LightCyan, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
            builder.AddLine($"({charges}/{maxCharges})", ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
        }

        private static void AppendRepairProgressTooltip(RichTextBuilder builder, GameItem item)
        {
            (int comps, int parts) = RelicRepairHelper.GetRepairProgress(item);
            builder.Add(LocUtil.Get("tt_relic_repair_comp_label").TrimEnd() + " ", RenderHandler.ColorPalette.LightCyan);
            builder.AddProgressBar(comps / 5f, 10, RenderHandler.ColorPalette.LightCyan, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
            builder.AddLine($"({comps}/5)", ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);

            builder.Add(LocUtil.Get("tt_relic_repair_part_label").TrimEnd() + " ", RenderHandler.ColorPalette.LightCyan);
            builder.AddProgressBar(parts / 5f, 10, RenderHandler.ColorPalette.LightCyan, RenderHandler.ColorPalette.VeryDarkCyan, null, " ");
            builder.AddLine($"({parts}/5)", ignoreEmpty: true, RenderHandler.ColorPalette.LightCyan);
        }

        private static string GetCategoryLabel(RelicCategory category)
        {
            return category == RelicCategory.TechIce
                ? LocUtil.Get("cat_tech_ice")
                : LocUtil.Get("cat_history_earth");
        }

        private static string GetTierLabel(RelicTier tier)
        {
            switch (tier)
            {
                case RelicTier.Low: return LocUtil.Get("tier_low");
                case RelicTier.Mid: return LocUtil.Get("tier_mid");
                case RelicTier.High: return LocUtil.Get("tier_high");
                default: return LocUtil.Get("tier_top");
            }
        }

        private static string GetQualityLabel(RelicQuality quality)
        {
            switch (quality)
            {
                case RelicQuality.Damaged: return LocUtil.Get("quality_damaged");
                case RelicQuality.Counterfeit: return LocUtil.Get("quality_counterfeit");
                case RelicQuality.Normal: return LocUtil.Get("quality_normal");
                default: return LocUtil.Get("quality_perfect");
            }
        }
    }
}
