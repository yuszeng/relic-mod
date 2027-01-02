using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Domain;
using UnityEngine;

namespace RelicArchive.Items
{
    /// <summary>
    /// 古代基因催长针、变异鼠（巨硕/畸变）、鼠笼过夜吞噬与警官搜查补丁，以及「变异肉」派生肉类定义。
    /// </summary>
    internal static class RelicHusbandryHelper
    {
        public const int GoodTargetNights = 3;
        public const int BadTargetNights = 4;
        public const int MatureOverdueKillNights = 2;
        public const string MutantMeatFeatureId = "relic_mutant_meat_prion";
        public const string SpriteGiantGrowing = "relic_rat_giant_growing";
        public const string SpriteGiantMature = "relic_rat_giant_mature";
        public const string SpriteMutantGrowing = "relic_rat_mutant_growing";
        public const string SpriteMutantMature = "relic_rat_mutant_mature";

        public static void InstallPatches(Harmony harmony)
        {
            if (harmony == null)
            {
                return;
            }

            try
            {
                var handleHunger = AccessTools.Method(typeof(HusbandryHelper), nameof(HusbandryHelper.HandleHunger), new[] { typeof(GameItem) });
                var tryFeed = AccessTools.Method(typeof(HusbandryHelper), nameof(HusbandryHelper.TryFeed), new[] { typeof(GameItem), typeof(GameInventory) });
                var onDayEnd = AccessTools.Method(typeof(HusbandryHelper), nameof(HusbandryHelper.OnAnimalItemDayEnd), new[] { typeof(GameItem), typeof(GameInventory) });
                var canMate = AccessTools.Method(typeof(HusbandryHelper), nameof(HusbandryHelper.CanMate), new[] { typeof(GameItem) });
                var onPregnant = AccessTools.Method(typeof(HusbandryHelper), nameof(HusbandryHelper.OnPregnant), new[] { typeof(GameItem), typeof(GameItem) });
                var createButcherCuts = AccessTools.Method(typeof(HusbandryHelper), nameof(HusbandryHelper.CreateButcherCuts), new[] { typeof(GameItem) });
                var createTooltip = AccessTools.Method(typeof(HusbandryHelper), nameof(HusbandryHelper.CreateItemTooltip), new[] { typeof(RichTextBuilder), typeof(GameItem) });
                var tryChangeSprite = AccessTools.Method(typeof(HusbandryHelper), nameof(HusbandryHelper.TryChangeSprite), new[] { typeof(GameItem) });
                var recursiveInspect = AccessTools.Method(typeof(ContrabandHelper), nameof(ContrabandHelper.RecursiveInspect), new[] { typeof(GameItem), typeof(List<GameItem>), typeof(List<GameItem>) });

                if (handleHunger != null)
                {
                    harmony.Patch(handleHunger, postfix: new HarmonyMethod(typeof(RelicHusbandryHelper), nameof(HandleHungerPostfix)));
                }
                if (tryFeed != null)
                {
                    harmony.Patch(tryFeed, postfix: new HarmonyMethod(typeof(RelicHusbandryHelper), nameof(TryFeedPostfix)));
                }
                if (onDayEnd != null)
                {
                    harmony.Patch(onDayEnd, postfix: new HarmonyMethod(typeof(RelicHusbandryHelper), nameof(OnAnimalItemDayEndPostfix)));
                }
                if (canMate != null)
                {
                    harmony.Patch(canMate, postfix: new HarmonyMethod(typeof(RelicHusbandryHelper), nameof(CanMatePostfix)));
                }
                if (onPregnant != null)
                {
                    harmony.Patch(onPregnant, prefix: new HarmonyMethod(typeof(RelicHusbandryHelper), nameof(OnPregnantPrefix)));
                }
                if (createButcherCuts != null)
                {
                    harmony.Patch(createButcherCuts, prefix: new HarmonyMethod(typeof(RelicHusbandryHelper), nameof(CreateButcherCutsPrefix)));
                }
                if (createTooltip != null)
                {
                    harmony.Patch(createTooltip, postfix: new HarmonyMethod(typeof(RelicHusbandryHelper), nameof(CreateAnimalTooltipPostfix)));
                }
                if (tryChangeSprite != null)
                {
                    harmony.Patch(tryChangeSprite, prefix: new HarmonyMethod(typeof(RelicHusbandryHelper), nameof(TryChangeSpritePrefix)));
                }
                if (recursiveInspect != null)
                {
                    harmony.Patch(recursiveInspect, postfix: new HarmonyMethod(typeof(RelicHusbandryHelper), nameof(RecursiveInspectPostfix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicHusbandryHelper InstallPatches failed: " + ex);
            }
        }

        public static bool IsMutantRat(GameItem item)
        {
            return item != null && (item.IsTag(RelicItemIds.TagMutantGood) || item.IsTag(RelicItemIds.TagMutantBad));
        }

        private static bool HasModSprite(string modSpriteKey)
        {
            if (string.IsNullOrEmpty(modSpriteKey))
            {
                return false;
            }
            LoadedMod loadedMod = ModLoader.Mods.Find(m => m.Manifest != null && m.Manifest.ID == ModContext.ModId);
            return loadedMod != null && loadedMod.Sprites != null && loadedMod.Sprites.ContainsKey(modSpriteKey);
        }

        private static void GetMutantRatSpriteKeys(GameItem rat, out string modSpriteKey, out string fallbackSprite)
        {
            int progress = Math.Max(0, rat.ReadTagInt(RelicItemIds.TagMutantGrowth));
            bool isGood = rat.IsTag(RelicItemIds.TagMutantGood);
            int target = isGood ? GoodTargetNights : BadTargetNights;
            bool isMature = progress >= target;

            string baseKey = isGood
                ? (isMature ? SpriteGiantMature : SpriteGiantGrowing)
                : (isMature ? SpriteMutantMature : SpriteMutantGrowing);

            string sex = rat.GetTagReadonly("ANIMAL_SEXE_TAG").GetString() == "MALE" ? "m" : "f";
            string deadSuffix = HusbandryHelper.IsAnimalDead(rat) ? "_d" : string.Empty;
            modSpriteKey = baseKey + deadSuffix;
            fallbackSprite = "rat_xxl_" + sex + deadSuffix;
        }

        /// <summary>
        /// 注射后第 1 晚起直接切换至最大体型与对应动态贴图；若鼠笼空间不足则自动尝试寻位，仍放不下则安全回退。
        /// </summary>
        public static bool TryApplyMutantRatAppearance(GameItem rat, bool allowRelocate)
        {
            if (!IsMutantRat(rat))
            {
                return true;
            }

            int progress = Math.Max(0, rat.ReadTagInt(RelicItemIds.TagMutantGrowth));
            if (progress < 1)
            {
                return true;
            }

            GetMutantRatSpriteKeys(rat, out string modSpriteKey, out string fallbackSprite);
            bool modSpriteExists = HasModSprite(modSpriteKey);
            bool alreadyApplied = modSpriteExists
                ? (rat.useSpriteFromMod && rat.spritePath == modSpriteKey)
                : (!rat.useSpriteFromMod && rat.spritePath == fallbackSprite);

            if (alreadyApplied
                && (rat.parentInventory == null || rat.parentInventory.CheckInventorySlotStillValid(rat, rat.modifiedShape, rat.modifiedState)))
            {
                return true;
            }

            string prevAtlas = rat.spriteAtlasPath;
            string prevSprite = rat.spritePath;
            bool prevUseMod = rat.useSpriteFromMod;
            GridShape prevShape = rat.shape != null ? rat.shape.Clone() : null;

            ModContext.ApplySpriteWithFallback(
                rat,
                modSpriteKey,
                "Items/items_husbandry",
                fallbackSprite,
                4,
                2);

            if (rat.parentInventory == null
                || rat.parentInventory.CheckInventorySlotStillValid(rat, rat.modifiedShape, rat.modifiedState))
            {
                rat.SyncModifiedState();
                return true;
            }

            if (allowRelocate && rat.parentInventory is GameGridInventory grid && grid.inventoryShape != null)
            {
                List<(int x, int y)> candidates = new List<(int, int)>();
                for (int y = 0; y < grid.inventoryShape.height; y++)
                {
                    for (int x = 0; x < grid.inventoryShape.width; x++)
                    {
                        candidates.Add((x, y));
                    }
                }
                for (int i = candidates.Count - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
                }

                foreach (var c in candidates)
                {
                    GridShape tempShape = new GridShapeBuilder(rat.modifiedShape).SetPosition(c.x, c.y).Build();
                    SlotMarker marker = grid.TryInventorySlot(rat, tempShape);
                    if (marker.numTransfer > 0)
                    {
                        marker.TryAcceptOnce();
                        rat.SyncModifiedState();
                        return true;
                    }
                }
            }

            // 鼠笼剩余空间不足或非鼠笼容器：安全回退旧体型与贴图，避免重叠或卡死
            if (prevUseMod)
            {
                rat.SetSpriteAndShapeFromMod(prevAtlas, prevSprite);
            }
            else if (!string.IsNullOrEmpty(prevAtlas) && !string.IsNullOrEmpty(prevSprite))
            {
                rat.useSpriteFromMod = false;
                rat.SetSpriteAndShape(prevAtlas, prevSprite);
            }
            rat.useSpriteFromMod = prevUseMod;
            if (prevShape != null)
            {
                rat.SetShape(prevShape);
            }
            rat.SyncModifiedState();
            return false;
        }

        private static void ZeroOutReproductionStats(GameItem rat)
        {
            if (rat == null)
            {
                return;
            }

            rat.ModifyTag("ANIMAL_FERTILITY_TAG_ALLELE_A", state => state.Enable().SetFloat(0f), skipValidate: true);
            rat.ModifyTag("ANIMAL_FERTILITY_TAG_ALLELE_B", state => state.Enable().SetFloat(0f), skipValidate: true);
            rat.ModifyTag("ANIMAL_FERTILITY_TAG", state => state.Enable().SetFloat(0f), skipValidate: true);
            rat.ModifyTag("ANIMAL_FERTILITY_TAG_BONUS", state => state.Disable().SetFloat(0f), skipValidate: true);
            rat.ModifyTag("ANIMAL_FERTILITY_TAG_BONUS_PERCENT", state => state.Disable().SetFloat(0f), skipValidate: true);
            rat.ModifyTag("ANIMAL_CURRENT_FERTILITY_TAG", state => state.Enable().SetFloat(0f), skipValidate: true);

            rat.ModifyTag("ANIMAL_LITTER_SIZE_TAG_ALLELE_A", state => state.Enable().SetFloat(0f), skipValidate: true);
            rat.ModifyTag("ANIMAL_LITTER_SIZE_TAG_ALLELE_B", state => state.Enable().SetFloat(0f), skipValidate: true);
            rat.ModifyTag("ANIMAL_LITTER_SIZE_TAG", state => state.Enable().SetFloat(0f), skipValidate: true);
            rat.ModifyTag("ANIMAL_LITTER_SIZE_TAG_BONUS", state => state.Disable().SetFloat(0f), skipValidate: true);
            rat.ModifyTag("ANIMAL_LITTER_SIZE_TAG_BONUS_PERCENT", state => state.Disable().SetFloat(0f), skipValidate: true);
        }

        public static void SyncLoadedMutantRat(GameItem item)
        {
            if (!IsMutantRat(item))
            {
                return;
            }

            ZeroOutReproductionStats(item);

            if (Math.Max(0, item.ReadTagInt(RelicItemIds.TagMutantGrowth)) >= 1)
            {
                TryApplyMutantRatAppearance(item, allowRelocate: true);
            }
            else if (item.useSpriteFromMod || item.spriteAtlasPath == ModContext.ModId)
            {
                item.useSpriteFromMod = false;
                item.spriteAtlasPath = "Items/items_husbandry";
                string animalSprite = HusbandryHelper.GetAnimalSprite(item);
                if (!string.IsNullOrEmpty(animalSprite))
                {
                    item.SetSpriteAndShape("Items/items_husbandry", animalSprite);
                    item.SyncModifiedState();
                }
            }
        }

        private static bool TryChangeSpritePrefix(GameItem gameItem, ref bool __result)
        {
            if (!IsMutantRat(gameItem) || Math.Max(0, gameItem.ReadTagInt(RelicItemIds.TagMutantGrowth)) < 1)
            {
                if (gameItem != null && (gameItem.useSpriteFromMod || gameItem.spriteAtlasPath == ModContext.ModId))
                {
                    gameItem.useSpriteFromMod = false;
                    gameItem.spriteAtlasPath = "Items/items_husbandry";
                }
                return true;
            }

            __result = TryApplyMutantRatAppearance(gameItem, allowRelocate: true);
            return false;
        }

        public static void InjectGrowthSyringe(GameItem rat, RelicQuality quality = RelicQuality.Normal)
        {
            if (rat == null)
            {
                return;
            }

            int goodChance;
            switch (quality)
            {
                case RelicQuality.Damaged:
                    goodChance = 35;
                    break;
                case RelicQuality.Perfect:
                    goodChance = 75;
                    break;
                default:
                    goodChance = 50;
                    break;
            }
            bool isGood = UnityEngine.Random.Range(0, 100) < goodChance;
            rat.ModifyTag(RelicItemIds.TagMutantGrowth, t => t.Enable().SetInt(0), skipValidate: true);
            rat.ModifyTag("ANIMAL_HUNGER_TAG", state => state.SetFloat(0f));
            rat.EnableTag("ANIMAL_NEUTERED_TAG", skipValidate: true);
            ZeroOutReproductionStats(rat);

            if (isGood)
            {
                rat.EnableTag(RelicItemIds.TagMutantGood, skipValidate: true);
                rat.SyncModifiedState();
                AudioManager.Instance?.Play3("repair");
                StoreUIManager.Instance?.Notify(LocUtil.Get("msg_syringe_mutant_good"));
            }
            else
            {
                rat.EnableTag(RelicItemIds.TagMutantBad, skipValidate: true);
                rat.EnableTag("ANIMAL_NEUTERED_TAG", skipValidate: true);
                ContrabandHelper.InitContrabandItem(rat, 2);
                rat.SyncModifiedState();
                AudioManager.Instance?.Play3("repair");
                StoreUIManager.Instance?.Notify(LocUtil.Get("msg_syringe_mutant_bad"));
            }
        }

        public static GameItem CreateMutantMeat()
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get("item_relic_mutant_meat_name"));

            ModContext.ApplySpriteWithFallback(
                item,
                RelicItemIds.MutantMeat,
                "Items/items_food",
                "raw_meat",
                3,
                2);

            item.shortDescription = LocUtil.Get("item_relic_mutant_meat_desc");
            item.flavorText = LocUtil.Get("item_relic_mutant_meat_flavor");

            item.unitValue = 215L;
            item.SetGameItemType("FOOD");
            item.SetGameItemType("LUXURY_ITEM");
            FoodItemHelper.InitFoodItem(item, 1500, isCanned: false, isMeat: true);
            FoodItemHelper.InitFreshFood(item, 10);
            AudioHelper.InitFoodAudio(item);
            ContrabandHelper.InitContrabandItem(item, 2);

            item.EnableTag("ANIMAL_PRION_TAG");
            ItemFeature feature = new ItemFeature(ItemFeature.FeatureType.Special);
            feature.identifier = MutantMeatFeatureId;
            feature.category = MutantMeatFeatureId;
            feature.valueStage = ItemFeature.ValueStage.Innate;
            string featDisplay = LocUtil.Get("item_feature_mutant_meat_prion");
            feature.SetPublicDisplay(featDisplay);
            feature.SetActualDisplay(featDisplay);
            feature.isFeatureMatch = true;
            feature.isExposable = false;
            feature.SetPreExposedValueMod(0);
            item.AddItemFeature(feature);

            item.SyncModifiedState();
            return item;
        }

        private static void HandleHungerPostfix(GameItem item)
        {
            if (item == null || !IsMutantRat(item))
            {
                return;
            }

            // 变异鼠每晚入夜饱食度归零，必须每晚喂食（或由畸变鼠吞噬同类补回饱食度）
            item.ModifyTag("ANIMAL_HUNGER_TAG", state => state.SetFloat(0f));
        }

        private static void TryFeedPostfix(GameItem item, GameInventory inventory)
        {
            if (item == null || !IsMutantRat(item) || HusbandryHelper.IsAnimalDead(item))
            {
                return;
            }

            float maxHunger = HusbandryHelper.GetMaxHunger(item);
            float requiredRatio = item.IsTag(RelicItemIds.TagMutantBad) ? 0.70f : 0.50f;
            float requiredHunger = maxHunger * requiredRatio;
            float currentHunger = item.GetTagReadonly("ANIMAL_HUNGER_TAG").GetFloat();

            // 原版 TryFeed 每晚只吃 1 份食物；若单份热量不足，继续吃笼内其他食物直到满足最低食量
            if (currentHunger < requiredHunger && inventory?.childItems != null)
            {
                List<GameItem> extraFoods = new List<GameItem>();
                foreach (GameItem child in inventory.childItems)
                {
                    if (child != null
                        && !GutterflowPelletHelper.IsPellet(child)
                        && !IndustrialFishFeedHelper.IsFeed(child)
                        && child.IsTag("CALORIE_VALUE_TAG")
                        && !child.IsTag("CANNED_FOOD_TAG"))
                    {
                        extraFoods.Add(child);
                    }
                }

                foreach (GameItem food in extraFoods)
                {
                    if (currentHunger >= requiredHunger)
                    {
                        break;
                    }
                    string meatType = food.GetTagReadonly("MEAT_TYPE_TAG").GetString();
                    string species = item.GetTagReadonly("ANIMAL_SPECIES_TAG").GetString();
                    if (!string.IsNullOrEmpty(meatType) && meatType.Equals(species))
                    {
                        HusbandryHelper.CheckCannibalism(item, species, food.IsTag("ANIMAL_PRION_TAG"));
                    }
                    float calories = food.GetTagReadonly("CALORIE_VALUE_TAG").GetInt();
                    food.Destroy();
                    currentHunger = Mathf.Min(maxHunger, currentHunger + calories);
                    item.ModifyTag("ANIMAL_HUNGER_TAG", state => state.SetFloat(currentHunger));
                }
            }

            if (currentHunger >= requiredHunger)
            {
                return;
            }

            // 畸变鼠食量不足：尝试吞噬同笼内 1 只其他活体老鼠
            if (item.IsTag(RelicItemIds.TagMutantBad))
            {
                GameItem victim = null;
                if (inventory?.childItems != null)
                {
                    foreach (GameItem child in inventory.childItems)
                    {
                        if (child != null
                            && child != item
                            && child.IsTag("ANIMAL_ITEM_TAG")
                            && !HusbandryHelper.IsAnimalDead(child)
                            && child.GetTagReadonly("ANIMAL_SPECIES_TAG").GetString() == "ANIMAL_RAT")
                        {
                            victim = child;
                            break;
                        }
                    }
                }

                if (victim != null)
                {
                    inventory.Expel(victim);
                    victim.Destroy();
                    float restored = Mathf.Min(maxHunger, maxHunger * 0.75f);
                    item.ModifyTag("ANIMAL_HUNGER_TAG", state => state.SetFloat(restored));
                    item.DisableTag("ANIMAL_IS_STARVING_TAG");
                    StoreUIManager.Instance?.Notify(LocUtil.Get("msg_mutant_rat_cannibalized"));
                    return;
                }
            }

            // 未吃够最低食量也未吞噬同类：当晚直接饿死并翻面（标记腐败死亡，屠宰不出肉）
            item.EnableTag(RelicItemIds.TagMutantSpoiledDead, skipValidate: true);
            HusbandryHelper.OnAnimalDead(item);
            TryApplyMutantRatAppearance(item, allowRelocate: false);
            item.SyncModifiedState();
            StoreUIManager.Instance?.Notify(LocUtil.Get("msg_mutant_rat_starved_dead"));
        }

        private static void OnAnimalItemDayEndPostfix(GameItem item)
        {
            if (item == null || HusbandryHelper.IsAnimalDead(item) || !IsMutantRat(item))
            {
                return;
            }

            int target = item.IsTag(RelicItemIds.TagMutantGood) ? GoodTargetNights : BadTargetNights;
            int current = Math.Max(0, item.ReadTagInt(RelicItemIds.TagMutantGrowth));

            // 已成熟但连续 2 晚未屠宰：器官衰竭死亡
            if (current >= target)
            {
                int nextOverdue = current + 1;
                item.ModifyTag(RelicItemIds.TagMutantGrowth, t => t.Enable().SetInt(nextOverdue), skipValidate: true);
                if (nextOverdue >= target + MatureOverdueKillNights)
                {
                    item.EnableTag(RelicItemIds.TagMutantSpoiledDead, skipValidate: true);
                    HusbandryHelper.OnAnimalDead(item);
                    TryApplyMutantRatAppearance(item, allowRelocate: false);
                    item.SyncModifiedState();
                    StoreUIManager.Instance?.Notify(LocUtil.Get("msg_mutant_rat_overdue_dead"));
                }
                else
                {
                    item.SyncModifiedState();
                }
                return;
            }

            if (item.IsTag("ANIMAL_IS_STARVING_TAG") || item.GetTagReadonly("ANIMAL_HUNGER_TAG").GetFloat() <= 0f)
            {
                return;
            }

            int next = current + 1;
            item.ModifyTag(RelicItemIds.TagMutantGrowth, t => t.Enable().SetInt(next), skipValidate: true);
            if (!TryApplyMutantRatAppearance(item, allowRelocate: true))
            {
                item.ModifyTag(RelicItemIds.TagMutantGrowth, t => t.Enable().SetInt(current), skipValidate: true);
                item.SyncModifiedState();
                StoreUIManager.Instance?.Notify(LocUtil.Get("msg_mutant_rat_cage_full"));
                return;
            }
            item.SyncModifiedState();
        }

        private static void CanMatePostfix(GameItem item, ref bool __result)
        {
            if (__result && IsMutantRat(item))
            {
                __result = false;
            }
        }

        private static bool OnPregnantPrefix(GameItem female, GameItem male)
        {
            if (IsMutantRat(female) || IsMutantRat(male))
            {
                return false;
            }
            return true;
        }

        private static bool CreateButcherCutsPrefix(GameItem gameItem, ref List<GameItem> __result)
        {
            if (gameItem == null)
            {
                return true;
            }

            // 仅饿死 / 成熟逾期衰竭死亡的腐败尸体不出肉；玩家用刀先杀后切时 ANIMAL_IS_DEAD_TAG 也会为 true，必须放行
            if (IsMutantRat(gameItem) && gameItem.IsTag(RelicItemIds.TagMutantSpoiledDead))
            {
                __result = new List<GameItem>();
                return false;
            }

            if (gameItem.IsTag(RelicItemIds.TagMutantGood))
            {
                int progress = Math.Max(0, gameItem.ReadTagInt(RelicItemIds.TagMutantGrowth));
                string speciesId = gameItem.GetTagReadonly("ANIMAL_SPECIES_TAG").GetString();
                var cuts = new List<GameItem>();

                if (progress >= GoodTargetNights)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        cuts.Add(SpawnVanillaRatMeat("raw_meat", speciesId));
                    }
                }
                else
                {
                    string cutId = progress >= 1 ? "raw_meat" : "small_raw_meat";
                    cuts.Add(SpawnVanillaRatMeat(cutId, speciesId));
                }

                __result = cuts;
                return false;
            }

            if (gameItem.IsTag(RelicItemIds.TagMutantBad))
            {
                int progress = Math.Max(0, gameItem.ReadTagInt(RelicItemIds.TagMutantGrowth));
                int count = progress >= BadTargetNights ? 3 : (progress >= 2 ? 2 : 1);
                var cuts = new List<GameItem>(count);
                for (int i = 0; i < count; i++)
                {
                    GameItem meat = ItemSpawner.Spawn(RelicItemIds.MutantMeat);
                    if (meat != null)
                    {
                        cuts.Add(meat);
                    }
                }

                __result = cuts;
                return false;
            }

            return true;
        }

        private static GameItem SpawnVanillaRatMeat(string itemId, string speciesId)
        {
            GameItem meat = ItemSpawner.Spawn(itemId);
            if (meat != null && !string.IsNullOrEmpty(speciesId))
            {
                meat.ModifyTag("MEAT_TYPE_TAG", state => state.Enable().SetString(speciesId));
            }
            return meat;
        }

        private static void CreateAnimalTooltipPostfix(RichTextBuilder builder, GameItem item)
        {
            if (builder == null || item == null)
            {
                return;
            }

            if (item.IsTag(RelicItemIds.TagMutantGood))
            {
                int raw = Math.Max(0, item.ReadTagInt(RelicItemIds.TagMutantGrowth));
                int progress = Math.Min(GoodTargetNights, raw);
                string line;
                bool isSpoiledDead = item.IsTag(RelicItemIds.TagMutantSpoiledDead);
                if (isSpoiledDead)
                {
                    line = LocUtil.Get("tt_mutant_dead_unusable");
                }
                else if (raw >= GoodTargetNights)
                {
                    int left = Math.Max(1, GoodTargetNights + MatureOverdueKillNights - raw);
                    line = LocUtil.Format("tt_mutant_good_mature_countdown", null, left);
                }
                else
                {
                    line = LocUtil.Format("tt_mutant_good_growing", null, progress, GoodTargetNights);
                }
                builder.AddLine(line, ignoreEmpty: true, isSpoiledDead ? RenderHandler.ColorPalette.LightRed : RenderHandler.ColorPalette.LightGreen);
            }
            else if (item.IsTag(RelicItemIds.TagMutantBad))
            {
                int raw = Math.Max(0, item.ReadTagInt(RelicItemIds.TagMutantGrowth));
                int progress = Math.Min(BadTargetNights, raw);
                string line;
                if (item.IsTag(RelicItemIds.TagMutantSpoiledDead))
                {
                    line = LocUtil.Get("tt_mutant_dead_unusable");
                }
                else if (raw >= BadTargetNights)
                {
                    int left = Math.Max(1, BadTargetNights + MatureOverdueKillNights - raw);
                    line = LocUtil.Format("tt_mutant_bad_mature_countdown", null, left);
                }
                else
                {
                    line = LocUtil.Format("tt_mutant_bad_growing", null, progress, BadTargetNights);
                }
                builder.AddLine(line, ignoreEmpty: true, RenderHandler.ColorPalette.LightRed);
            }
        }

        private static void RecursiveInspectPostfix(GameItem gameItem, List<GameItem> contraband, List<GameItem> concealed)
        {
            if (gameItem == null || contraband == null || !gameItem.IsTag("CAGE_TAG") || ContrabandHelper.IsBlockSearchContainer(gameItem))
            {
                return;
            }

            GameGridInventory cageInv = AnimalCage.GetCageInventory(gameItem);
            if (cageInv?.childItems == null)
            {
                return;
            }

            foreach (GameItem child in cageInv.childItems)
            {
                if (child == null)
                {
                    continue;
                }
                if (ContrabandHelper.InspectItem(child))
                {
                    if (!contraband.Contains(child))
                    {
                        contraband.Add(child);
                    }
                }
                else if (ContrabandHelper.IsConcealedFromInspection(child) && concealed != null && !concealed.Contains(child))
                {
                    concealed.Add(child);
                }
            }
        }
    }
}
