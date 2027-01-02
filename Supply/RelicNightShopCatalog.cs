using System;
using System.Collections.Generic;
using System.Text;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;
using RelicArchive.Story;
using UnityEngine;

namespace RelicArchive.Supply
{
    public enum NightShopCategory
    {
        Tools = 0,
        Chips = 1,
        Materials = 2,
        SealedBlocks = 3,
        Consumables = 4,
        Rare = 5,
    }

    /// <summary>
    /// 遗物工坊货架条目配置：新增机器、芯片或工具只需在清单中添加一行注册。
    /// </summary>
    public sealed class NightShopEntry
    {
        public string Id;
        public string ItemId;
        public NightShopCategory Category;
        public int? FixedPrice;
        public int DailyStock = 1; // -1 表示无限库存，>0 表示每日限购
        public int? MondayDailyStock; // 周一特供时的每日库存（为空则沿用 DailyStock）
        public int SpawnChance = 100; // 0-100 平日刷新概率
        public int? OwnedSpawnChance; // 已拥有该物品时的平日刷新概率（参考原版博士 25%）
        public int? MondaySpawnChance; // 周一特供时的刷新概率（为空则沿用 SpawnChance）
        public int Weight = 10; // 池内权重
        public Func<bool> IsUnlocked;
        public bool ForceAuthenticRelic;
        public Func<GameItem> CustomFactory;
    }

    /// <summary>
    /// 某一日实际刷新出的工坊货架商品快照。
    /// </summary>
    public sealed class NightShopOffer
    {
        public string EntryId;
        public string ItemId;
        public NightShopCategory Category;
        public int Price;
        public int RemainingStock; // -1 表示无限
        public int MaxStock;
        public bool ForceAuthenticRelic;
        public bool IsSealedBlock;
        public RelicCategory SealedCategory;
        public SealedGrade SealedGrade;
        public RelicQuality RolledQuality = RelicQuality.Normal;
        public bool HasRolledQuality;

        public bool IsSoldOut => MaxStock > 0 && RemainingStock <= 0;

        public string GetDisplayName()
        {
            if (IsSealedBlock)
            {
                string key = SealedCategory == RelicCategory.TechIce
                    ? $"item_relic_ice_block_{(int)SealedGrade}_name"
                    : $"item_relic_earth_block_{(int)SealedGrade}_name";
                return LocUtil.Get(key, ItemId);
            }

            string locKey = $"item_{ItemId}_name";
            string localized = LocUtil.Get(locKey, string.Empty);
            if (!string.IsNullOrEmpty(localized) && localized != locKey)
            {
                return localized;
            }

            try
            {
                GameItem probe = DirectoryMaster.Item(ItemId);
                if (probe != null && !string.IsNullOrEmpty(probe.name))
                {
                    return probe.name;
                }
            }
            catch
            {
            }

            return ItemId;
        }
    }

    /// <summary>
    /// 「遗物工坊」可扩展货架清单与每日刷新/限购持久化管理器。
    /// 后续往工坊添加新物品时，直接在 BuildDefaultEntries() 中追加一条 NightShopEntry，
    /// 或在模块 OnGameReady() 时调用 Register(...) 即可。
    /// </summary>
    public static class RelicNightShopCatalog
    {
        private const string StockDayKey = "workshop_stock_day";
        private const string StockDataKey = "workshop_stock_data";
        private const string StockVersionKey = "workshop_stock_version";
        private const int CurrentStockVersion = 10;
        private const int MinSealedBlocksPerDay = 1;
        private const int MaxSealedBlocksPerDay = 3;
        private const int MondayRareRelicCount = 2;
        private const int MondayTopTierChancePercent = 3;

        private static readonly List<NightShopEntry> entries = new List<NightShopEntry>();
        private static readonly List<NightShopOffer> todayOffers = new List<NightShopOffer>();
        private static bool defaultsRegistered;
        private static int cachedDay = -1;

        public static IReadOnlyList<NightShopEntry> Entries
        {
            get
            {
                EnsureDefaults();
                return entries;
            }
        }

        public static void EnsureDefaults()
        {
            if (defaultsRegistered)
            {
                return;
            }
            defaultsRegistered = true;

            // ---- 1. 机器、设备与工具（全部从博士商店迁入） ----
            Register(new NightShopEntry
            {
                Id = "machine_cutter",
                ItemId = RelicItemIds.CutterMachine,
                Category = NightShopCategory.Tools,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 100,
                OwnedSpawnChance = 25,
                MondaySpawnChance = 100,
                Weight = 10,
                IsUnlocked = WildeMinerService.IsStarterUnlocked,
            });
            Register(new NightShopEntry
            {
                Id = "machine_refurbish",
                ItemId = RelicItemIds.RefurbishMachine,
                Category = NightShopCategory.Tools,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 66,
                OwnedSpawnChance = 25,
                MondaySpawnChance = 100,
                Weight = 10,
                IsUnlocked = RelicQuestState.IsRestorationUnlocked,
            });
            Register(new NightShopEntry
            {
                Id = "machine_aging",
                ItemId = RelicItemIds.AgingMachine,
                Category = NightShopCategory.Tools,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 66,
                OwnedSpawnChance = 25,
                MondaySpawnChance = 100,
                Weight = 10,
                IsUnlocked = RelicQuestState.IsRestorationUnlocked,
            });
            Register(new NightShopEntry
            {
                Id = "machine_fabricator",
                ItemId = RelicItemIds.FabricatorMachine,
                Category = NightShopCategory.Tools,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 66,
                OwnedSpawnChance = 25,
                MondaySpawnChance = 100,
                Weight = 10,
                IsUnlocked = RelicQuestState.IsFabricatorUnlocked,
            });
            Register(new NightShopEntry
            {
                Id = "machine_hydroponic",
                ItemId = RelicItemIds.HydroponicMachine,
                Category = NightShopCategory.Tools,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 15,
                MondaySpawnChance = 75,
                Weight = 10,
                IsUnlocked = () => RelicSaveData.GetBool(Machines.AncientHydroponicMachine.DroppedSaveKey, false),
            });
            Register(new NightShopEntry
            {
                Id = "astro_herb_seed",
                ItemId = RelicItemIds.AstroHerbSeed,
                Category = NightShopCategory.Tools,
                FixedPrice = 1500,
                DailyStock = 1,
                SpawnChance = 15,
                MondaySpawnChance = 50,
                Weight = 12,
                IsUnlocked = RelicQuestState.HasGiftedAstroSeed,
            });
            Register(new NightShopEntry
            {
                Id = "machine_charger",
                ItemId = RelicItemIds.ChargerMachine,
                Category = NightShopCategory.Tools,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 15,
                MondaySpawnChance = 75,
                Weight = 10,
                IsUnlocked = () => IsUnlockedOrOwned(RelicItemIds.ChargerMachine),
            });
            Register(new NightShopEntry
            {
                Id = "machine_furnace",
                ItemId = RelicItemIds.FurnaceMachine,
                Category = NightShopCategory.Tools,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 15,
                MondaySpawnChance = 75,
                Weight = 10,
                IsUnlocked = () => IsUnlockedOrOwned(RelicItemIds.FurnaceMachine),
            });
            Register(new NightShopEntry
            {
                Id = "tool_relic_guide",
                ItemId = RelicItemIds.RelicGuide,
                Category = NightShopCategory.Tools,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 100,
                Weight = 10,
                IsUnlocked = () => WildeMinerService.IsStarterUnlocked()
                    && PlayerStore.Instance != null
                    && !PlayerOwnsUniqueItem(RelicItemIds.RelicGuide),
            });
            Register(new NightShopEntry
            {
                Id = "tool_scanner",
                ItemId = RelicItemIds.RelicScanner,
                Category = NightShopCategory.Tools,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 100,
                Weight = 10,
            });
            Register(new NightShopEntry
            {
                Id = "tool_buy_sign",
                ItemId = RelicItemIds.RelicBuySign,
                Category = NightShopCategory.Tools,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 100,
                Weight = 10,
            });
            Register(new NightShopEntry
            {
                Id = "tool_relic_sign",
                ItemId = RelicItemIds.RelicSign,
                Category = NightShopCategory.Tools,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 100,
                Weight = 10,
                IsUnlocked = WildeMinerService.IsStarterUnlocked,
            });

            // ---- 2. 芯片（从常规商店迁入） ----
            Register(new NightShopEntry
            {
                Id = "chip_programmable",
                ItemId = RelicItemIds.ProgrammableRelicChip,
                Category = NightShopCategory.Chips,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 25,
                MondaySpawnChance = 100,
                Weight = 10,
                IsUnlocked = () => RelicQuestState.IsFabricatorUnlocked()
                    || (PlayerStore.Instance != null && PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.FabricatorMachine)),
            });
            Register(new NightShopEntry
            {
                Id = "chip_hydroreed_filter",
                ItemId = RelicItemIds.HydroreedFilterChip,
                Category = NightShopCategory.Chips,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 100,
                Weight = 10,
                IsUnlocked = RelicQuestState.IsHydroreedChipUnlocked,
            });

            // ---- 3. 古代核心材料（平日各 1 个，周一各 2 个，品质按概率随机） ----
            Register(new NightShopEntry
            {
                Id = "mat_ice_elec_comp",
                ItemId = RelicItemIds.IceElecComp,
                Category = NightShopCategory.Materials,
                FixedPrice = null,
                DailyStock = 1,
                MondayDailyStock = 2,
                SpawnChance = 100,
                Weight = 10,
                ForceAuthenticRelic = false,
            });
            Register(new NightShopEntry
            {
                Id = "mat_ice_metal_part",
                ItemId = RelicItemIds.IceMetalPart,
                Category = NightShopCategory.Materials,
                FixedPrice = null,
                DailyStock = 1,
                MondayDailyStock = 2,
                SpawnChance = 100,
                Weight = 10,
                ForceAuthenticRelic = false,
            });
            Register(new NightShopEntry
            {
                Id = "mat_ice_alloy_ingot",
                ItemId = RelicItemIds.IceAlloyIngot,
                Category = NightShopCategory.Materials,
                FixedPrice = null,
                DailyStock = 1,
                MondayDailyStock = 2,
                SpawnChance = 100,
                Weight = 10,
                ForceAuthenticRelic = false,
            });
            // ---- 3b. 能源类遗物（解锁后：平日低概率 15%，周一高概率 75%，真品） ----
            Register(new NightShopEntry
            {
                Id = "mat_ice_high_energy_core",
                ItemId = RelicItemIds.IceHighEnergyCore,
                Category = NightShopCategory.Materials,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 15,
                MondaySpawnChance = 75,
                Weight = 10,
                ForceAuthenticRelic = true,
                IsUnlocked = () => IsUnlockedOrOwned(RelicItemIds.IceHighEnergyCore),
            });
            Register(new NightShopEntry
            {
                Id = "mat_earth_eternal_fire",
                ItemId = RelicItemIds.EarthEternalFire,
                Category = NightShopCategory.Materials,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 15,
                MondaySpawnChance = 75,
                Weight = 10,
                ForceAuthenticRelic = true,
                IsUnlocked = () => IsUnlockedOrOwned(RelicItemIds.EarthEternalFire),
            });
            // ---- 3c. 双文明拼接部件（合成成品解锁后才允许贩卖：平日低概率 15%，周一高概率 75%） ----
            Register(new NightShopEntry
            {
                Id = "hetero_coupler_half",
                ItemId = RelicItemIds.IceCouplerHalf,
                Category = NightShopCategory.Tools,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 15,
                MondaySpawnChance = 75,
                Weight = 10,
                IsUnlocked = () => IsUnlockedOrOwned(RelicItemIds.HeteroRechargerMachine),
            });
            Register(new NightShopEntry
            {
                Id = "hetero_dynasty_pedestal",
                ItemId = RelicItemIds.EarthDynastyPedestal,
                Category = NightShopCategory.Tools,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 15,
                MondaySpawnChance = 75,
                Weight = 10,
                IsUnlocked = () => IsUnlockedOrOwned(RelicItemIds.HeteroRechargerMachine),
            });
            Register(new NightShopEntry
            {
                Id = "hetero_tesla_tube",
                ItemId = RelicItemIds.IceOverloadTeslaTube,
                Category = NightShopCategory.Tools,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 15,
                MondaySpawnChance = 75,
                Weight = 10,
                IsUnlocked = () => IsUnlockedOrOwned(RelicItemIds.NirvanaThunderCore),
            });
            Register(new NightShopEntry
            {
                Id = "hetero_phoenix_flame",
                ItemId = RelicItemIds.EarthWeakPhoenixFlame,
                Category = NightShopCategory.Tools,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 15,
                MondaySpawnChance = 75,
                Weight = 10,
                IsUnlocked = () => IsUnlockedOrOwned(RelicItemIds.NirvanaThunderCore),
            });
            // ---- 4. 冶炼耗材（助熔剂平日常备，高级助熔剂仅周一特供） ----
            Register(new NightShopEntry
            {
                Id = "consumable_flux_agent",
                ItemId = "flux_agent",
                Category = NightShopCategory.Consumables,
                FixedPrice = null,
                DailyStock = 1,
                MondayDailyStock = 2,
                SpawnChance = 100,
                Weight = 10,
            });
            Register(new NightShopEntry
            {
                Id = "consumable_advanced_flux_agent",
                ItemId = "advanced_flux_agent",
                Category = NightShopCategory.Consumables,
                FixedPrice = null,
                DailyStock = 1,
                SpawnChance = 0,
                MondaySpawnChance = 100,
                Weight = 10,
            });
        }

        public static void Register(NightShopEntry entry)
        {
            if (entry == null || string.IsNullOrEmpty(entry.Id) || string.IsNullOrEmpty(entry.ItemId))
            {
                return;
            }
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Id == entry.Id)
                {
                    entries[i] = entry;
                    return;
                }
            }
            entries.Add(entry);
        }

        public static void ResetCache()
        {
            cachedDay = -1;
            todayOffers.Clear();
        }

        public static IReadOnlyList<NightShopOffer> EnsureDailyStock()
        {
            EnsureDefaults();
            int day = StoreStation.GetDayCounter();
            if (cachedDay == day && todayOffers.Count > 0)
            {
                return todayOffers;
            }

            if (RelicSaveData.GetInt(StockDayKey, -1) == day
                && RelicSaveData.GetInt(StockVersionKey, 0) == CurrentStockVersion)
            {
                string raw = RelicSaveData.GetString(StockDataKey, string.Empty);
                if (!string.IsNullOrEmpty(raw) && TryDeserialize(raw, todayOffers))
                {
                    cachedDay = day;
                    return todayOffers;
                }
            }

            RollDailyStock(day);
            cachedDay = day;
            PersistStock(day);
            return todayOffers;
        }

        public static List<NightShopOffer> GetOffersByCategory(NightShopCategory category)
        {
            EnsureDailyStock();
            var result = new List<NightShopOffer>();
            for (int i = 0; i < todayOffers.Count; i++)
            {
                if (todayOffers[i].Category == category && !ShouldHideOfferNow(todayOffers[i]))
                {
                    result.Add(todayOffers[i]);
                }
            }
            return result;
        }

        /// <summary>
        /// 实时判断某件唯一性工具/手册（如《旧时代遗物指南》）在当前是否应当隐藏，
        /// 防止当日货单缓存生成后玩家才获得该物品导致重复出售。
        /// </summary>
        public static bool ShouldHideOfferNow(NightShopOffer offer)
        {
            if (offer == null)
            {
                return true;
            }
            if (string.Equals(offer.EntryId, "tool_relic_guide", StringComparison.Ordinal)
                || string.Equals(offer.ItemId, RelicItemIds.RelicGuide, StringComparison.Ordinal))
            {
                return PlayerOwnsUniqueItem(RelicItemIds.RelicGuide);
            }
            return false;
        }

        /// <summary>
        /// 完整检查玩家是否已拥有指定物品：覆盖店内所有容器、文件夹、雇员背包以及外部隐藏储物点。
        /// </summary>
        public static bool PlayerOwnsUniqueItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || PlayerStore.Instance == null)
            {
                return false;
            }
            if (PlayerStore.Instance.IsPlayerOwnThisItem(itemId))
            {
                return true;
            }
            try
            {
                if (EmporiumEntry.Instance?.dossier?.contentWindow != null)
                {
                    foreach (GameItem item in GraphUtils.FindAllChildrenType<GameItem>(EmporiumEntry.Instance.dossier.contentWindow))
                    {
                        if (item != null && item.identifier == itemId && GeneralHelper.IsItemOwned(item))
                        {
                            return true;
                        }
                    }
                }
                if (EmporiumEntry.Instance?.hirelingInv != null)
                {
                    foreach (GameItem item in GraphUtils.FindAllChildrenType<GameItem>(EmporiumEntry.Instance.hirelingInv))
                    {
                        if (item != null && item.identifier == itemId && GeneralHelper.IsItemOwned(item))
                        {
                            return true;
                        }
                    }
                }
                foreach (GameItem parked in HiddenStashHelper.GetParkedItems())
                {
                    if (parked != null && parked.identifier == itemId && GeneralHelper.IsItemOwned(parked))
                    {
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicNightShopCatalog PlayerOwnsUniqueItem failed: " + ex);
            }
            return false;
        }

        public static GameItem SpawnOfferItem(NightShopOffer offer)
        {
            if (offer == null)
            {
                return null;
            }

            if (offer.IsSealedBlock)
            {
                return RelicLootPicker.SpawnSealedBlock(offer.SealedCategory, offer.SealedGrade, offer.Price);
            }

            NightShopEntry entry = FindEntry(offer.EntryId);
            GameItem item = entry?.CustomFactory != null
                ? entry.CustomFactory()
                : DirectoryMaster.Item(offer.ItemId);

            if (item != null)
            {
                if (offer.HasRolledQuality)
                {
                    RelicStateHelper.SetQuality(item, offer.RolledQuality);
                }
                else if (offer.ForceAuthenticRelic)
                {
                    RelicStateHelper.SetQuality(item, RelicQuality.Normal);
                }
            }
            return item;
        }

        public static void MarkPurchased(NightShopOffer offer)
        {
            if (offer == null)
            {
                return;
            }
            if (offer.MaxStock > 0 && offer.RemainingStock > 0)
            {
                offer.RemainingStock--;
            }
            PersistStock(StoreStation.GetDayCounter());
        }

        public static bool IsMondaySpecialDay(int day)
        {
            return (AfterhourWeekday)(day % 7) == AfterhourWeekday.Monday;
        }

        private static void RollDailyStock(int day)
        {
            todayOffers.Clear();
            bool isMonday = IsMondaySpecialDay(day);

            foreach (NightShopEntry entry in entries)
            {
                if (entry == null || !IsEntryUnlocked(entry))
                {
                    continue;
                }
                int effectiveChance = ResolveSpawnChance(entry, isMonday);
                if (effectiveChance < 100 && UnityEngine.Random.Range(0, 100) >= effectiveChance)
                {
                    continue;
                }
                int stock = (isMonday && entry.MondayDailyStock.HasValue)
                    ? entry.MondayDailyStock.Value
                    : entry.DailyStock;
                int price = ResolveEntryPrice(entry);
                RelicQuality rolledQuality = RelicQuality.Normal;
                bool hasRolledQuality = false;
                if (entry.Category == NightShopCategory.Materials)
                {
                    rolledQuality = entry.ForceAuthenticRelic
                        ? RollAuthenticEnergyQuality()
                        : RollMaterialQuality();
                    hasRolledQuality = true;
                    if (RelicCatalog.TryGetRelic(entry.ItemId, out RelicDefinition matDef))
                    {
                        int multPct = RelicBalance.GetQualityMultiplierPercent(rolledQuality);
                        price = Math.Max(1, Mathf.RoundToInt(matDef.BaseValue * multPct / 100f));
                    }
                }
                todayOffers.Add(new NightShopOffer
                {
                    EntryId = entry.Id,
                    ItemId = entry.ItemId,
                    Category = entry.Category,
                    Price = price,
                    RemainingStock = stock,
                    MaxStock = stock,
                    ForceAuthenticRelic = entry.ForceAuthenticRelic,
                    RolledQuality = rolledQuality,
                    HasRolledQuality = hasRolledQuality,
                });
            }

            // 封存块：每日随机刷出 1-3 块，寒星冰块/地脉土块随机，1-3 阶为主，极小概率 4 阶
            int blockCount = UnityEngine.Random.Range(MinSealedBlocksPerDay, MaxSealedBlocksPerDay + 1);
            for (int i = 0; i < blockCount; i++)
            {
                SealedGrade grade = RollWorkshopSealedGrade();
                RelicCategory cat = RelicLootPicker.PickCategory();
                string itemId = cat == RelicCategory.TechIce
                    ? $"relic_ice_block_{(int)grade}"
                    : $"relic_earth_block_{(int)grade}";
                int price = RelicBalance.GetExcavatorPrice(grade);
                todayOffers.Add(new NightShopOffer
                {
                    EntryId = $"sealed_{day}_{i}",
                    ItemId = itemId,
                    Category = NightShopCategory.SealedBlocks,
                    Price = price,
                    RemainingStock = 1,
                    MaxStock = 1,
                    IsSealedBlock = true,
                    SealedCategory = cat,
                    SealedGrade = grade,
                });
            }

            // 周一稀有特供（与博士周一特供一样）：追加高阶封存块与珍稀/极低概率传世真品遗物
            // 价格加减成由 AfterhourEvents 的 "workshop_sell_price" 动态结算
            if (isMonday)
            {
                RollMondaySpecialStock(day);
            }
        }

        private static void RollMondaySpecialStock(int day)
        {
            // 1. 额外 1 块保底高阶封存块（3阶 / 4阶 各 50%）
            SealedGrade bonusGrade = UnityEngine.Random.Range(0, 100) < 50 ? SealedGrade.Grade4 : SealedGrade.Grade3;
            RelicCategory bonusCat = RelicLootPicker.PickCategory();
            string bonusBlockId = bonusCat == RelicCategory.TechIce
                ? $"relic_ice_block_{(int)bonusGrade}"
                : $"relic_earth_block_{(int)bonusGrade}";
            int bonusBlockPrice = RelicBalance.GetExcavatorPrice(bonusGrade);
            todayOffers.Add(new NightShopOffer
            {
                EntryId = $"monday_sealed_{day}",
                ItemId = bonusBlockId,
                Category = NightShopCategory.SealedBlocks,
                Price = bonusBlockPrice,
                RemainingStock = 1,
                MaxStock = 1,
                IsSealedBlock = true,
                SealedCategory = bonusCat,
                SealedGrade = bonusGrade,
            });

            // 2. 消耗性真品遗物 / 极低概率传世真品遗物（不上架普通/收藏类遗物，排除暗标专属孤品）
            var consumablePool = new List<RelicDefinition>();
            var topPool = new List<RelicDefinition>();
            for (int i = 0; i < RelicCatalog.Relics.Count; i++)
            {
                RelicDefinition def = RelicCatalog.Relics[i];
                if (def == null || def.BrokerExclusive)
                {
                    continue;
                }
                if (def.Role == RelicRole.Consumable)
                {
                    consumablePool.Add(def);
                }
                else if (def.Tier == RelicTier.Top)
                {
                    topPool.Add(def);
                }
            }

            Shuffle(consumablePool);
            Shuffle(topPool);

            var pickedIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < MondayRareRelicCount; i++)
            {
                RelicDefinition picked = null;
                if (i == 0 && topPool.Count > 0 && UnityEngine.Random.Range(0, 100) < MondayTopTierChancePercent)
                {
                    picked = topPool[0];
                }
                else
                {
                    for (int h = 0; h < consumablePool.Count; h++)
                    {
                        if (!pickedIds.Contains(consumablePool[h].Id))
                        {
                            picked = consumablePool[h];
                            break;
                        }
                    }
                }
                if (picked == null)
                {
                    continue;
                }
                pickedIds.Add(picked.Id);
                int price = Math.Max(1, (int)Math.Min(int.MaxValue, picked.BaseValue));
                todayOffers.Add(new NightShopOffer
                {
                    EntryId = $"monday_rare_{day}_{i}",
                    ItemId = picked.Id,
                    Category = NightShopCategory.Rare,
                    Price = price,
                    RemainingStock = 1,
                    MaxStock = 1,
                    ForceAuthenticRelic = true,
                });
            }
        }

        private static int ResolveSpawnChance(NightShopEntry entry, bool isMonday)
        {
            if (isMonday && entry.MondaySpawnChance.HasValue)
            {
                return entry.MondaySpawnChance.Value;
            }
            if (entry.OwnedSpawnChance.HasValue
                && PlayerStore.Instance != null
                && PlayerStore.Instance.IsPlayerOwnThisItem(entry.ItemId))
            {
                return entry.OwnedSpawnChance.Value;
            }
            return entry.SpawnChance;
        }

        private static bool IsUnlockedOrOwned(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return false;
            }
            if (RelicCollectionTracker.IsUnlocked(itemId))
            {
                return true;
            }
            return PlayerStore.Instance != null && PlayerStore.Instance.IsPlayerOwnThisItem(itemId);
        }

        private static RelicQuality RollAuthenticEnergyQuality()
        {
            return UnityEngine.Random.Range(0, 100) < 40
                ? RelicQuality.Perfect
                : RelicQuality.Normal;
        }

        private static RelicQuality RollMaterialQuality()
        {
            int roll = UnityEngine.Random.Range(0, 100);
            if (roll < 5) return RelicQuality.Counterfeit;
            if (roll < 35) return RelicQuality.Damaged;
            if (roll < 90) return RelicQuality.Normal;
            return RelicQuality.Perfect;
        }

        private static SealedGrade RollWorkshopSealedGrade()
        {
            int roll = UnityEngine.Random.Range(0, 100);
            if (roll < 45) return SealedGrade.Grade1;
            if (roll < 80) return SealedGrade.Grade2;
            if (roll < 96) return SealedGrade.Grade3;
            return SealedGrade.Grade4;
        }

        private static bool IsEntryUnlocked(NightShopEntry entry)
        {
            if (entry.IsUnlocked == null)
            {
                return true;
            }
            try
            {
                return entry.IsUnlocked();
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error($"RelicNightShopCatalog IsUnlocked failed for {entry.Id}: {ex}");
                return false;
            }
        }

        private static int ResolveEntryPrice(NightShopEntry entry)
        {
            if (entry.FixedPrice.HasValue && entry.FixedPrice.Value > 0)
            {
                return entry.FixedPrice.Value;
            }
            try
            {
                GameItem probe = entry.CustomFactory != null
                    ? entry.CustomFactory()
                    : DirectoryMaster.Item(entry.ItemId);
                if (probe != null && probe.unitValue > 0)
                {
                    return (int)Math.Min(int.MaxValue, probe.unitValue);
                }
            }
            catch
            {
            }
            return 50;
        }

        private static NightShopEntry FindEntry(string entryId)
        {
            if (string.IsNullOrEmpty(entryId))
            {
                return null;
            }
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Id == entryId)
                {
                    return entries[i];
                }
            }
            return null;
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        private static void PersistStock(int day)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < todayOffers.Count; i++)
            {
                NightShopOffer o = todayOffers[i];
                if (i > 0)
                {
                    sb.Append(';');
                }
                // EntryId|ItemId|Cat|Price|Rem|Max|Auth|Sealed|SealedCat|SealedGrade|HasRolledQ|RolledQ
                sb.Append(o.EntryId).Append('|')
                    .Append(o.ItemId).Append('|')
                    .Append((int)o.Category).Append('|')
                    .Append(o.Price).Append('|')
                    .Append(o.RemainingStock).Append('|')
                    .Append(o.MaxStock).Append('|')
                    .Append(o.ForceAuthenticRelic ? '1' : '0').Append('|')
                    .Append(o.IsSealedBlock ? '1' : '0').Append('|')
                    .Append((int)o.SealedCategory).Append('|')
                    .Append((int)o.SealedGrade).Append('|')
                    .Append(o.HasRolledQuality ? '1' : '0').Append('|')
                    .Append((int)o.RolledQuality);
            }
            RelicSaveData.SetInt(StockDayKey, day);
            RelicSaveData.SetInt(StockVersionKey, CurrentStockVersion);
            RelicSaveData.SetString(StockDataKey, sb.ToString());
        }

        private static bool TryDeserialize(string raw, List<NightShopOffer> output)
        {
            output.Clear();
            string[] records = raw.Split(';');
            for (int i = 0; i < records.Length; i++)
            {
                if (string.IsNullOrEmpty(records[i]))
                {
                    continue;
                }
                string[] parts = records[i].Split('|');
                if (parts.Length < 10)
                {
                    output.Clear();
                    return false;
                }
                if (!int.TryParse(parts[2], out int cat)
                    || !int.TryParse(parts[3], out int price)
                    || !int.TryParse(parts[4], out int rem)
                    || !int.TryParse(parts[5], out int max)
                    || !int.TryParse(parts[8], out int sealedCat)
                    || !int.TryParse(parts[9], out int sealedGrade))
                {
                    output.Clear();
                    return false;
                }

                bool hasRolledQ = false;
                RelicQuality rolledQ = RelicQuality.Normal;
                if (parts.Length >= 12 && int.TryParse(parts[11], out int parsedQ))
                {
                    hasRolledQ = parts[10] == "1";
                    rolledQ = (RelicQuality)parsedQ;
                }

                output.Add(new NightShopOffer
                {
                    EntryId = parts[0],
                    ItemId = parts[1],
                    Category = (NightShopCategory)cat,
                    Price = price,
                    RemainingStock = rem,
                    MaxStock = max,
                    ForceAuthenticRelic = parts[6] == "1",
                    IsSealedBlock = parts[7] == "1",
                    SealedCategory = (RelicCategory)sealedCat,
                    SealedGrade = (SealedGrade)sealedGrade,
                    HasRolledQuality = hasRolledQ,
                    RolledQuality = rolledQ,
                });
            }
            return output.Count > 0;
        }
    }
}
