using System;
using System.Collections.Generic;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Items;

namespace RelicArchive.Trade
{
    /// <summary>
    /// 遗物市场事件：注册到原版 StoreEventManager.normalEventBlueprints，
    /// 触发报纸新闻并在持续期间影响全部或指定文明遗物的市场估价。
    /// </summary>
    internal static class RelicMarketEvents
    {
        public const string EventAuctionId = "relic_event_auction";
        public const string EventFroststarBoomId = "relic_event_froststar_boom";
        public const string EventLeylineExhibitId = "relic_event_leyline_exhibit";
        public const string EventCounterfeitScandalId = "relic_event_counterfeit_scandal";

        private static readonly string[] EventIds =
        {
            EventAuctionId,
            EventFroststarBoomId,
            EventLeylineExhibitId,
            EventCounterfeitScandalId,
        };

        public static void InstallPatches(Harmony harmony)
        {
            if (harmony == null)
            {
                return;
            }
            try
            {
                var method = AccessTools.Method(typeof(NegociationData), nameof(NegociationData.IsNegociationDataAffectItem), new[] { typeof(GameItem) });
                if (method != null)
                {
                    harmony.Patch(method, postfix: new HarmonyMethod(typeof(RelicMarketEvents), nameof(IsNegociationDataAffectItemPostfix)));
                }

                var featureMethod = AccessTools.Method(typeof(ItemFeature), nameof(ItemFeature.CreateAndAddFeatureFromEvent), new[] { typeof(GameItem), typeof(StoreEvent) });
                if (featureMethod != null)
                {
                    harmony.Patch(featureMethod, postfix: new HarmonyMethod(typeof(RelicMarketEvents), nameof(CreateAndAddFeatureFromEventPostfix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicMarketEvents InstallPatches failed: " + ex);
            }
        }

        private static bool IsRelicEventTag(string type)
        {
            return type == RelicItemIds.TagRelic
                || type == RelicItemIds.TagIceCategory
                || type == RelicItemIds.TagEarthCategory;
        }

        private static void IsNegociationDataAffectItemPostfix(NegociationData __instance, GameItem gameItem, ref bool __result)
        {
            if (__result || __instance == null || gameItem == null)
            {
                return;
            }
            if (IsRelicEventTag(__instance.itemType))
            {
                __result = gameItem.IsTag(__instance.itemType);
            }
        }

        private static void CreateAndAddFeatureFromEventPostfix(GameItem gameItem, StoreEvent storeEvent)
        {
            if (gameItem == null || storeEvent?.negociationDatas == null)
            {
                return;
            }
            foreach (NegociationData data in storeEvent.negociationDatas)
            {
                if (data == null || !IsRelicEventTag(data.itemType))
                {
                    continue;
                }
                if (gameItem.IsTag(data.itemType) && !gameItem.IsAlreadyContainFeatureWithId(data.identifier))
                {
                    ItemFeature feature = ItemFeature.CreateFeatureFromNegociationData(data);
                    if (feature != null)
                    {
                        gameItem.AddItemFeature(feature);
                    }
                }
            }
        }

        public static void Register()
        {
            if (StoreEventManager.normalEventBlueprints != null)
            {
                AddBlueprintIfMissing(CreateAuctionEvent, 10, EventAuctionId);
                AddBlueprintIfMissing(CreateFroststarBoomEvent, 8, EventFroststarBoomId);
                AddBlueprintIfMissing(CreateLeylineExhibitEvent, 8, EventLeylineExhibitId);
                AddBlueprintIfMissing(CreateCounterfeitScandalEvent, 6, EventCounterfeitScandalId);
            }

            RegisterInformationBrokerEntries();
        }

        public static void Unregister()
        {
            if (StoreEventManager.normalEventBlueprints != null)
            {
                StoreEventManager.normalEventBlueprints.RemoveAll(bp =>
                    bp != null && Array.IndexOf(EventIds, bp.identifier) >= 0);
            }

            UnregisterInformationBrokerEntries();
        }

        private static void RegisterInformationBrokerEntries()
        {
            if (StoreClientListInformation.informationList == null ||
                StoreClientListInformation.informationListProba == null ||
                StoreClientListInformation.informationEventIds == null)
            {
                return;
            }

            AddInformationBrokerEntry(EventAuctionId, 90, SetRelicAuctionInfoDialog);
            AddInformationBrokerEntry(EventFroststarBoomId, 80, SetFroststarBoomInfoDialog);
            AddInformationBrokerEntry(EventLeylineExhibitId, 80, SetLeylineExhibitInfoDialog);
            AddInformationBrokerEntry(EventCounterfeitScandalId, 70, SetCounterfeitScandalInfoDialog);
        }

        private static void UnregisterInformationBrokerEntries()
        {
            if (StoreClientListInformation.informationList == null ||
                StoreClientListInformation.informationListProba == null ||
                StoreClientListInformation.informationEventIds == null)
            {
                return;
            }

            int count = Math.Min(
                StoreClientListInformation.informationEventIds.Count,
                Math.Min(StoreClientListInformation.informationList.Count, StoreClientListInformation.informationListProba.Count));

            for (int i = count - 1; i >= 0; i--)
            {
                string id = StoreClientListInformation.informationEventIds[i];
                if (Array.IndexOf(EventIds, id) >= 0)
                {
                    StoreClientListInformation.informationEventIds.RemoveAt(i);
                    StoreClientListInformation.informationList.RemoveAt(i);
                    StoreClientListInformation.informationListProba.RemoveAt(i);
                }
            }
        }

        private static void AddInformationBrokerEntry(string eventId, int weight, Action<StoreClient> dialogSetter)
        {
            if (StoreClientListInformation.informationEventIds.Contains(eventId))
            {
                return;
            }

            StoreClientListInformation.informationList.Add(dialogSetter);
            StoreClientListInformation.informationListProba.Add(weight);
            StoreClientListInformation.informationEventIds.Add(eventId);
        }

        private static void SetRelicAuctionInfoDialog(StoreClient storeClient)
        {
            int duration = RNG.GetRandomInt(2, 3);
            int timer = RNG.GetRandomInt(1, 3);
            BuildBrokerDialog(
                storeClient,
                LocUtil.Get("info_relic_auction_1"),
                LocUtil.Format("info_relic_auction_2", null, timer),
                LocUtil.Get("info_relic_auction_3"),
                LocUtil.Format("info_relic_auction_last", null, duration),
                () => CreateAuctionEvent(duration),
                timer);
        }

        private static void SetFroststarBoomInfoDialog(StoreClient storeClient)
        {
            int duration = RNG.GetRandomInt(2, 3);
            int timer = RNG.GetRandomInt(1, 3);
            BuildBrokerDialog(
                storeClient,
                LocUtil.Get("info_relic_froststar_1"),
                LocUtil.Format("info_relic_froststar_2", null, timer),
                LocUtil.Get("info_relic_froststar_3"),
                LocUtil.Format("info_relic_froststar_last", null, duration),
                () => CreateFroststarBoomEvent(duration),
                timer);
        }

        private static void SetLeylineExhibitInfoDialog(StoreClient storeClient)
        {
            int duration = RNG.GetRandomInt(2, 3);
            int timer = RNG.GetRandomInt(1, 3);
            BuildBrokerDialog(
                storeClient,
                LocUtil.Get("info_relic_leyline_1"),
                LocUtil.Format("info_relic_leyline_2", null, timer),
                LocUtil.Get("info_relic_leyline_3"),
                LocUtil.Format("info_relic_leyline_last", null, duration),
                () => CreateLeylineExhibitEvent(duration),
                timer);
        }

        private static void SetCounterfeitScandalInfoDialog(StoreClient storeClient)
        {
            int duration = 2;
            int timer = RNG.GetRandomInt(1, 3);
            BuildBrokerDialog(
                storeClient,
                LocUtil.Get("info_relic_scandal_1"),
                LocUtil.Format("info_relic_scandal_2", null, timer),
                LocUtil.Get("info_relic_scandal_3"),
                LocUtil.Format("info_relic_scandal_last", null, duration),
                () => CreateCounterfeitScandalEvent(duration),
                timer);
        }

        private static void BuildBrokerDialog(
            StoreClient storeClient,
            string line1,
            string line2,
            string line3,
            string lastLine,
            Func<StoreEvent> eventFactory,
            int timer)
        {
            storeClient.acceptDealDialogue
                .SetText(storeClient.displayName, line1)
                .NextDialogue()
                .SetText(storeClient.displayName, line2)
                .NextDialogue()
                .SetText(storeClient.displayName, line3)
                .SetNextDialogue(storeClient.acceptDealDialogueLastLine);

            storeClient.acceptDealDialogueLastLine
                .SetText(storeClient.displayName, lastLine)
                .SetEndAction(delegate
                {
                    StoreEventManager manager = StoreStation.Instance?.storeEventManager;
                    if (manager == null)
                    {
                        return;
                    }

                    StoreEvent ev = eventFactory();
                    manager.QueueFuturEvent(ev.CreateAndAddSlip(timer), timer, IsKnown: true);
                });
        }

        private static void AddBlueprintIfMissing(Func<StoreEvent> factory, int weight, string id)
        {
            foreach (StoreEventBlueprint existing in StoreEventManager.normalEventBlueprints)
            {
                if (existing != null && existing.identifier == id)
                {
                    return;
                }
            }

            StoreEventManager.normalEventBlueprints.Add(new StoreEventBlueprint(factory, weight, id));
        }

        private static StoreEvent CreateBaseEvent(
            string id,
            string newsKey,
            string displayKey,
            string descKey,
            int duration,
            int cooldown,
            int importance)
        {
            var ev = new StoreEvent();
            ev.identifier = id;
            ev.newsName = LocUtil.Get(newsKey);
            ev.displayName = LocUtil.Get(displayKey);
            ev.newsDescription = LocUtil.Get(descKey);
            ev.duration = duration;
            ev.cooldown = cooldown;
            ev.importance = importance;
            ev.eventType = StoreEvent.EventType.NORMALE;
            ev.eventArea = StoreEvent.EventArea.ALL;
            if (ev.negociationDatas == null)
            {
                ev.negociationDatas = new List<NegociationData>();
            }
            return ev;
        }

        private static StoreEvent CreateAuctionEvent() => CreateAuctionEvent(2);

        private static StoreEvent CreateAuctionEvent(int duration)
        {
            StoreEvent ev = CreateBaseEvent(
                EventAuctionId,
                "event_relic_auction_news",
                "event_relic_auction_display",
                "event_relic_auction_desc",
                duration: duration,
                cooldown: 6,
                importance: 4);
            ev.negociationDatas.Add(new NegociationData(RelicItemIds.TagRelic, 30, ev.newsName, ev.displayName));
            return ev;
        }

        private static StoreEvent CreateFroststarBoomEvent() => CreateFroststarBoomEvent(2);

        private static StoreEvent CreateFroststarBoomEvent(int duration)
        {
            StoreEvent ev = CreateBaseEvent(
                EventFroststarBoomId,
                "event_relic_froststar_news",
                "event_relic_froststar_display",
                "event_relic_froststar_desc",
                duration: duration,
                cooldown: 6,
                importance: 4);
            ev.negociationDatas.Add(new NegociationData(RelicItemIds.TagIceCategory, 40, ev.newsName, ev.displayName));
            return ev;
        }

        private static StoreEvent CreateLeylineExhibitEvent() => CreateLeylineExhibitEvent(2);

        private static StoreEvent CreateLeylineExhibitEvent(int duration)
        {
            StoreEvent ev = CreateBaseEvent(
                EventLeylineExhibitId,
                "event_relic_leyline_news",
                "event_relic_leyline_display",
                "event_relic_leyline_desc",
                duration: duration,
                cooldown: 6,
                importance: 4);
            ev.negociationDatas.Add(new NegociationData(RelicItemIds.TagEarthCategory, 40, ev.newsName, ev.displayName));
            return ev;
        }

        private static StoreEvent CreateCounterfeitScandalEvent() => CreateCounterfeitScandalEvent(2);

        private static StoreEvent CreateCounterfeitScandalEvent(int duration)
        {
            StoreEvent ev = CreateBaseEvent(
                EventCounterfeitScandalId,
                "event_relic_scandal_news",
                "event_relic_scandal_display",
                "event_relic_scandal_desc",
                duration: duration,
                cooldown: 8,
                importance: 5);
            ev.negociationDatas.Add(new NegociationData(RelicItemIds.TagRelic, -25, ev.newsName, ev.displayName));
            return ev;
        }

        public static void QueueNextDayEvent(string eventId)
        {
            try
            {
                StoreEventManager manager = StoreStation.Instance?.storeEventManager;
                if (manager == null)
                {
                    return;
                }

                StoreEvent ev;
                switch (eventId)
                {
                    case EventAuctionId:
                        ev = CreateAuctionEvent();
                        break;
                    case EventFroststarBoomId:
                        ev = CreateFroststarBoomEvent();
                        break;
                    case EventLeylineExhibitId:
                        ev = CreateLeylineExhibitEvent();
                        break;
                    case EventCounterfeitScandalId:
                        ev = CreateCounterfeitScandalEvent();
                        break;
                    default:
                        return;
                }

                manager.QueueFuturEvent(ev, 1, IsKnown: true);
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicMarketEvents QueueNextDayEvent failed: " + ex);
            }
        }

        public static void TryQueueCounterfeitScandal()
        {
            try
            {
                StoreEventManager manager = StoreStation.Instance?.storeEventManager;
                if (manager == null)
                {
                    return;
                }
                if (manager.IsEventActiveInDay(EventCounterfeitScandalId, 0) ||
                    manager.IsEventActiveInDay(EventCounterfeitScandalId, 1))
                {
                    return;
                }
                manager.QueueFuturEvent(CreateCounterfeitScandalEvent(), 1, IsKnown: true);
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicMarketEvents TryQueueCounterfeitScandal failed: " + ex);
            }
        }
    }
}
