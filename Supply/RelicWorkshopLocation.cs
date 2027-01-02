using System;
using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Story;
using UnityEngine;

namespace RelicArchive.Supply
{
    /// <summary>
    /// 新的夜间购物地点「遗物工坊」（玛琪经营）：
    /// 仅限周一至周四夜间开放，周五、周六、周日休息。
    /// 完全复用原版 DrJacksonLocation 的真实前后柜台、购买结算客户端与右下角返回按钮。
    /// </summary>
    internal sealed class RelicWorkshopLocation : AfterhourLocation
    {
        public const string LocationId = "relic_workshop";
        public const string CoverSpriteKey = "relic_workshop_cover";
        public const string BackgroundSpriteKey = "relic_workshop_bg";
        public const string MerchantClientId = "relic_workshop_maki_merchant";

        private const float VanillaStageWorldWidth = 9.6f; // drjackson 960px / 100 PPU
        private const float TabletX = -2.6f;
        private const float TabletY = 1.35f;
        private const float TabletWidth = 0.9f;
        private const float TabletHeight = 1f;

        private GameObject workshopTablet;

        private static readonly List<KeyValuePair<NightShopOffer, GameItem>> spawnedOffers =
            new List<KeyValuePair<NightShopOffer, GameItem>>();

        public override string Id => LocationId;
        public override string Source => ModContext.ModId;
        public override string ImageKey => $"{ModContext.ModId}:{CoverSpriteKey}";
        public override string BackgroundKey => $"{ModContext.ModId}:{BackgroundSpriteKey}";
        public override bool UsesAfterhourBag => true;
        public override bool ShowsStoreCounters => true;

        public override GameObject PanelObject
        {
            get
            {
                return MapUIManager.Instance != null
                    ? MapUIManager.Instance.UIUpgradeMerchantPanel
                    : null;
            }
        }

        public override string GetTitle()
        {
            return LocUtil.Get("workshop_location_title", "遗物工坊");
        }

        public override string GetPanelTitle()
        {
            return LocUtil.Get("workshop_location_panel_title", "遗物工坊 · 玛琪");
        }

        public override bool IsDiscovered()
        {
            return RelicWorkshopStory.IsWorkshopUnlocked();
        }

        public override bool IsAvailable()
        {
            if (!IsOpenWeekday())
            {
                return false;
            }
            return !IsClosedByEvent();
        }

        public static bool IsOpenWeekday()
        {
            AfterhourWeekday weekday = (AfterhourWeekday)(StoreStation.GetDayCounter() % 7);
            return weekday == AfterhourWeekday.Monday
                || weekday == AfterhourWeekday.Tuesday
                || weekday == AfterhourWeekday.Wednesday
                || weekday == AfterhourWeekday.Thursday;
        }

        // 与原版 drjackson2 右侧大黑框（14x21 格）完全 1:1 对齐
        public override Vector2? GetFrontCounterPosition(int w, int h)
        {
            return new Vector2((float)(w / 100) * 78.5f, -(h / 100 * 10));
        }

        public override Vector2? GetBackCounterPosition(int w, int h)
        {
            return new Vector2((float)(w / 2) - (float)(w / 100) * 18f, 0f - (float)(h / 100) * 55f);
        }

        public override string GetLeaveWarning()
        {
            return LocHelper.GetLocalizedMechanic("afterhour_jackson_warning");
        }

        public static void EnsureSharpTextures()
        {
            try
            {
                LoadedMod loadedMod = ModLoader.Mods?.Find(m => m.Manifest != null && m.Manifest.ID == ModContext.ModId);
                if (loadedMod?.Sprites != null &&
                    loadedMod.Sprites.TryGetValue(BackgroundSpriteKey, out Sprite bg) &&
                    bg?.texture != null)
                {
                    Texture2D tex = bg.texture;
                    tex.filterMode = FilterMode.Bilinear;
                    tex.wrapMode = TextureWrapMode.Clamp;

                    // 按原版 9.6 世界宽度（960/100）动态计算 PPU，保留原生 2K 分辨率不缩小且 1:1 对齐
                    float targetPpu = tex.width / VanillaStageWorldWidth;
                    if (Mathf.Abs(bg.pixelsPerUnit - targetPpu) > 0.01f)
                    {
                        Sprite fitted = Sprite.Create(
                            tex,
                            new Rect(0f, 0f, tex.width, tex.height),
                            new Vector2(0.5f, 0.5f),
                            targetPpu);
                        loadedMod.Sprites[BackgroundSpriteKey] = fitted;
                    }
                }

                if (ModContext.TryGetModSprite(CoverSpriteKey, out Sprite cover) && cover?.texture != null)
                {
                    cover.texture.filterMode = FilterMode.Bilinear;
                    cover.texture.wrapMode = TextureWrapMode.Clamp;
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicWorkshopLocation EnsureSharpTextures failed: " + ex);
            }
        }

        public override void Arrive()
        {
            EnsureSharpTextures();
            spawnedOffers.Clear();

            MapUIManager instance = MapUIManager.Instance;
            if (instance == null || PlayerStore.Instance == null || EmporiumEntry.Instance == null)
            {
                return;
            }

            PlayerStore.Instance.playerLocation = PlayerStore.PlayerLocation.INVENTOR;
            EnsureWorkshopTablet(true);
            EmporiumEntry.Instance.frontInvWindow.Show();
            EmporiumEntry.Instance.backInvWindow.Show();
            instance.TransferBackInvToCounter();

            // 与原版 DrJacksonLocation 保持完全一致的 14x21 大黑框售卖网格
            EmporiumEntry.Instance.ExpandFrontCounterGrid();
            EmporiumEntry.Instance.FitExpandedFrontCounterAboveBag();

            StockPageHelper.BeginStockingAhead();
            try
            {
                PlaceWorkshopStock();
            }
            finally
            {
                StockPageHelper.EndStockingAhead();
            }

            // 激活玛琪专属商户客户端并隐藏立绘（背景已画好玛琪），使拖动商品到柜台可正常触发原版购买结算！
            ActivateWorkshopMerchant();

            if (PlayerStore.Instance.currentClientInstance != null)
            {
                StockPageHelper.AdoptPages(PlayerStore.Instance.currentClientInstance.GetClientBlueprint());
            }

            if (StoreUIManager.Instance?.storeCreditDisplay?.creditDisplayText != null)
            {
                StoreUIManager.Instance.storeCreditDisplay.creditDisplayText.gameObject.SetActive(true);
            }
            instance.SetCreditDisplayPositionToDrJackson();
        }

        private void EnsureWorkshopTablet(bool active)
        {
            if (!active)
            {
                if (workshopTablet != null)
                {
                    workshopTablet.SetActive(false);
                }
                return;
            }

            GameObject stageRoot = GameObject.Find("AfterhourStage");
            if (workshopTablet == null)
            {
                workshopTablet = new GameObject("RelicWorkshopTablet");
                if (stageRoot != null)
                {
                    workshopTablet.transform.SetParent(stageRoot.transform, worldPositionStays: false);
                }
                workshopTablet.transform.localPosition = new Vector3(TabletX, TabletY, 0f);
                workshopTablet.AddComponent<BoxCollider2D>().size = new Vector2(TabletWidth, TabletHeight);
                Interactable interactable = workshopTablet.AddComponent<Interactable>();
                interactable.isControlable = false;
                interactable.doNotOutline = true;
                workshopTablet.AddComponent<StoreTablet>();
                workshopTablet.AddComponent<TooltipContainer>();
            }
            else if (stageRoot != null && workshopTablet.transform.parent != stageRoot.transform)
            {
                workshopTablet.transform.SetParent(stageRoot.transform, worldPositionStays: false);
                workshopTablet.transform.localPosition = new Vector3(TabletX, TabletY, 0f);
            }

            workshopTablet.SetActive(true);
        }

        private static void ActivateWorkshopMerchant()
        {
            StoreClient makiMerchant = CreateWorkshopMerchantClient();
            PlayerStore.Instance.currentClientInstance = StoreClientInstance.CreateClientInstance(makiMerchant);
            if (StoreClientMono.Instance != null && StoreClientMono.Instance.image != null && SpriteDict.Instance != null)
            {
                StoreClientMono.Instance.image.sprite = SpriteDict.Instance.ShowClientSprite(makiMerchant.GetSprite());
            }
            StoreUIManager.Instance?.HideClient();
            PlayerStore.Instance.isClientArrived = true;
        }

        public const string PriceModifierKey = "workshop_sell_price";

        public static int GetWorkshopEventPricePercent()
        {
            if (MapUIManager.Instance != null
                && MapUIManager.Instance.Current != null
                && MapUIManager.Instance.Current.Id == LocationId)
            {
                return Mathf.RoundToInt(MapUIManager.Instance.Current.GetModifier(PriceModifierKey));
            }

            float total = 0f;
            List<AfterhourEventDefinition> activeEvents = AfterhourEvents.GetActive(LocationId);
            if (activeEvents != null)
            {
                for (int i = 0; i < activeEvents.Count; i++)
                {
                    if (activeEvents[i] != null)
                    {
                        total += activeEvents[i].GetModifier(PriceModifierKey);
                    }
                }
            }
            return Mathf.RoundToInt(total);
        }

        public static int ApplyEventPrice(int basePrice)
        {
            int percent = GetWorkshopEventPricePercent();
            if (percent == 0)
            {
                return basePrice;
            }
            return Math.Max(1, Mathf.RoundToInt(basePrice * (100f + percent) / 100f));
        }

        private static StoreClient CreateWorkshopMerchantClient()
        {
            StoreClient client = new StoreClient();
            client.identifier = MerchantClientId;
            client.displayName = LocUtil.Get("npc_relic_workshop_maki_name", "玛琪");
            client.spriteName = RelicPortraitRegistry.Resolve(RelicPortraitRegistry.WorkshopMaki, "femaleSci_0");
            client.clientFaction = "FACTION_LOWER_LEVEL";
            client.isBargainAvailable = false;
            client.isOfferWholesale = false;
            client.acceptRetailMarkup = false;
            client.nonShootable = true;
            client.tradeReputationMultiplier = 0.0;
            client.clientIntent = StoreClient.ClientIntent.SELL;
            client.onItemAddedToWeighted = delegate(GameItem item)
            {
                if (!GeneralHelper.IsItemOwned(item))
                {
                    ItemFeature eventPrice = ItemFeatureList.InventorEventPrice(GetWorkshopEventPricePercent());
                    if (eventPrice != null)
                    {
                        item.AddItemFeature(eventPrice);
                    }
                }
            };
            client.CompleteClientCreation(false);
            return client;
        }

        private static void PlaceWorkshopStock()
        {
            IReadOnlyList<NightShopOffer> offers = RelicNightShopCatalog.EnsureDailyStock();
            for (int i = 0; i < offers.Count; i++)
            {
                NightShopOffer offer = offers[i];
                if (offer == null || offer.IsSoldOut || RelicNightShopCatalog.ShouldHideOfferNow(offer))
                {
                    continue;
                }

                int copies = offer.MaxStock < 0 ? 1 : Math.Max(0, offer.RemainingStock);
                for (int c = 0; c < copies; c++)
                {
                    GameItem item = RelicNightShopCatalog.SpawnOfferItem(offer);
                    if (item == null)
                    {
                        continue;
                    }
                    if (offer.Price > 0 && !offer.IsSealedBlock)
                    {
                        item.unitValue = offer.Price;
                    }
                    spawnedOffers.Add(new KeyValuePair<NightShopOffer, GameItem>(offer, item));
                    PlayerStore.Instance.AddDirectSellingItemToTable(item);
                }
            }
        }

        public override void Leave()
        {
            EnsureWorkshopTablet(false);
            RelicWorkshopShopUI.Close();

            // 统计本次离开前哪些工坊商品已被买下（变为 owned），写入每日限购持久化
            for (int i = 0; i < spawnedOffers.Count; i++)
            {
                var pair = spawnedOffers[i];
                if (pair.Value != null && GeneralHelper.IsItemOwned(pair.Value))
                {
                    RelicNightShopCatalog.MarkPurchased(pair.Key);
                }
            }
            spawnedOffers.Clear();

            MapUIManager instance = MapUIManager.Instance;
            if (NegociationUIManager.Instance != null)
            {
                NegociationUIManager.Instance.CloseUI();
            }
            if (DialogUIManager.Instance != null)
            {
                DialogUIManager.Instance.InterruptDialog();
                DialogUIManager.Instance.HideChoiceBubble();
            }

            if (EmporiumEntry.Instance == null || instance == null)
            {
                return;
            }

            List<GameItem> ownedLeft = new List<GameItem>();
            GameGridInventory[] counters =
            {
                EmporiumEntry.Instance.frontInvinvElement,
                EmporiumEntry.Instance.backInvinvElement,
            };

            foreach (GameGridInventory inv in counters)
            {
                if (inv?.childItems == null)
                {
                    continue;
                }
                List<GameItem> snapshot = new List<GameItem>(inv.childItems);
                foreach (GameItem childItem in snapshot)
                {
                    if (childItem != null && GeneralHelper.IsItemOwned(childItem))
                    {
                        childItem.CloseContentWindow(includeChildren: true);
                        inv.Expel(childItem);
                        ownedLeft.Add(childItem);
                    }
                }
            }

            EmporiumEntry.Instance.ResetFrontCounterGrid();
            EmporiumEntry.Instance.ClearFrontInv();
            EmporiumEntry.Instance.ClearBackInv();
            instance.TransferCounterToBackInv();

            foreach (GameItem item in ownedLeft)
            {
                GraphUtils.EmporiumTryAdd(EmporiumEntry.Instance.backInvWindow, item);
            }

            if (EmporiumEntry.Instance.afterhourInventory?.childItems != null)
            {
                List<GameItem> groundItems = new List<GameItem>(EmporiumEntry.Instance.afterhourInventory.childItems);
                foreach (GameItem groundItem in groundItems)
                {
                    if (groundItem != null)
                    {
                        GraphUtils.EmporiumTryAdd(EmporiumEntry.Instance.backInvWindow, groundItem);
                    }
                }
            }

            instance.ResetCreditDisplayPosition();
            instance.DeactivateClientOutsideStore();
        }

        public const string SpecialStockEventId = "relic_workshop_special_stock";
        public const string ClosedEventId = "relic_workshop_closed";

        public static void Register()
        {
            EnsureSharpTextures();
            AfterhourLocation.Register(new RelicWorkshopLocation());
            AfterhourEvents.Register(new AfterhourEventDefinition
            {
                id = SpecialStockEventId,
                source = ModContext.ModId,
                locationId = LocationId,
                title = () => LocUtil.Get("workshop_event_special_stock_title", "周一稀有特供"),
                durationDays = 1,
            }.Every(AfterhourWeekday.Monday)
             .AddEffect(() => LocHelper.GetLocalizedMechanic("mech_afterhour_effect_rare_stock"), null, 0f, AfterhourEffectPolarity.Good)
             .AddEffect(() => LocHelper.GetLocalizedMechanic("mech_afterhour_effect_prices_higher", 25f), "workshop_sell_price", 25f, AfterhourEffectPolarity.Bad));

            AfterhourEvents.Register(new AfterhourEventDefinition
            {
                id = ClosedEventId,
                source = ModContext.ModId,
                locationId = LocationId,
                title = () => LocUtil.Get("workshop_event_closed_title", "未营业"),
                description = () => LocUtil.Get("workshop_event_closed_desc", "遗物工坊似乎周五至周日不营业。"),
                durationDays = 3,
                closesLocation = true,
                toneOverride = AfterhourEventTone.Bad,
            }.Every(AfterhourWeekday.Friday));

            EnsureMondayEventActive();
        }

        private static int GetRemainingClosedDays()
        {
            AfterhourWeekday weekday = (AfterhourWeekday)(StoreStation.GetDayCounter() % 7);
            switch (weekday)
            {
                case AfterhourWeekday.Friday:
                    return 3;
                case AfterhourWeekday.Saturday:
                    return 2;
                case AfterhourWeekday.Sunday:
                    return 1;
                default:
                    return 0;
            }
        }

        public static void EnsureMondayEventActive()
        {
            try
            {
                if (PlayerStore.Instance == null || !RelicWorkshopStory.IsWorkshopUnlocked())
                {
                    return;
                }
                if (RelicNightShopCatalog.IsMondaySpecialDay(StoreStation.GetDayCounter())
                    && !AfterhourEvents.IsActive(SpecialStockEventId))
                {
                    AfterhourEvents.Start(SpecialStockEventId);
                }
                int remainingClosedDays = GetRemainingClosedDays();
                if (remainingClosedDays > 0 && AfterhourEvents.GetDaysLeft(ClosedEventId) < remainingClosedDays)
                {
                    AfterhourEvents.Start(ClosedEventId, remainingClosedDays);
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicWorkshopLocation EnsureMondayEventActive failed: " + ex);
            }
        }

        public static void Unregister()
        {
            spawnedOffers.Clear();
            AfterhourEvents.RemoveSource(ModContext.ModId);
            AfterhourLocation.RemoveSource(ModContext.ModId);
        }
    }
}
