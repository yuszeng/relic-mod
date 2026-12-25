using System;
using System.Collections.Generic;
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
        private const string EventAuctionId = "relic_event_auction";
        private const string EventFroststarBoomId = "relic_event_froststar_boom";
        private const string EventLeylineExhibitId = "relic_event_leyline_exhibit";
        private const string EventCounterfeitScandalId = "relic_event_counterfeit_scandal";

        private static readonly string[] EventIds =
        {
            EventAuctionId,
            EventFroststarBoomId,
            EventLeylineExhibitId,
            EventCounterfeitScandalId,
        };

        public static void Register()
        {
            if (StoreEventManager.normalEventBlueprints == null)
            {
                return;
            }

            AddBlueprintIfMissing(CreateAuctionEvent, 10, EventAuctionId);
            AddBlueprintIfMissing(CreateFroststarBoomEvent, 8, EventFroststarBoomId);
            AddBlueprintIfMissing(CreateLeylineExhibitEvent, 8, EventLeylineExhibitId);
            AddBlueprintIfMissing(CreateCounterfeitScandalEvent, 6, EventCounterfeitScandalId);
        }

        public static void Unregister()
        {
            if (StoreEventManager.normalEventBlueprints == null)
            {
                return;
            }

            StoreEventManager.normalEventBlueprints.RemoveAll(bp =>
                bp != null && Array.IndexOf(EventIds, bp.identifier) >= 0);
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
            string newsFallback,
            string displayKey,
            string displayFallback,
            string descKey,
            string descFallback,
            int duration,
            int cooldown,
            int importance)
        {
            var ev = new StoreEvent();
            ev.identifier = id;
            ev.newsName = LocUtil.Get(newsKey, newsFallback);
            ev.displayName = LocUtil.Get(displayKey, displayFallback);
            ev.newsDescription = LocUtil.Get(descKey, descFallback);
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

        private static StoreEvent CreateAuctionEvent()
        {
            StoreEvent ev = CreateBaseEvent(
                EventAuctionId,
                "event_relic_auction_news", "上层区古董拍卖会",
                "event_relic_auction_display", "古董拍卖热潮",
                "event_relic_auction_desc", "上层区私人收藏界正在举办年度古董拍卖会，各类旧时代遗物市场行情显著走高。",
                duration: 2,
                cooldown: 6,
                importance: 4);
            ev.negociationDatas.Add(new NegociationData(RelicItemIds.TagRelic, 30, ev.newsName, ev.displayName));
            return ev;
        }

        private static StoreEvent CreateFroststarBoomEvent()
        {
            StoreEvent ev = CreateBaseEvent(
                EventFroststarBoomId,
                "event_relic_froststar_news", "寒星遗迹技术解密热",
                "event_relic_froststar_display", "寒星遗物热销",
                "event_relic_froststar_desc", "多家研究所联合公布寒星遗迹新破译成果，寒星遗迹出土的科技遗物收购价大幅上涨。",
                duration: 2,
                cooldown: 6,
                importance: 4);
            ev.negociationDatas.Add(new NegociationData(RelicItemIds.TagIceCategory, 40, ev.newsName, ev.displayName));
            return ev;
        }

        private static StoreEvent CreateLeylineExhibitEvent()
        {
            StoreEvent ev = CreateBaseEvent(
                EventLeylineExhibitId,
                "event_relic_leyline_news", "地脉遗迹文物巡展",
                "event_relic_leyline_display", "地脉藏品走俏",
                "event_relic_leyline_desc", "上层区艺术馆揭幕了地脉遗迹主题特展，带动地脉遗迹出土的历史藏品身价飙升。",
                duration: 2,
                cooldown: 6,
                importance: 4);
            ev.negociationDatas.Add(new NegociationData(RelicItemIds.TagEarthCategory, 40, ev.newsName, ev.displayName));
            return ev;
        }

        private static StoreEvent CreateCounterfeitScandalEvent()
        {
            StoreEvent ev = CreateBaseEvent(
                EventCounterfeitScandalId,
                "event_relic_scandal_news", "仿制遗物泛滥风波",
                "event_relic_scandal_display", "遗物行情低迷",
                "event_relic_scandal_desc", "黑市近期查获多起高仿旧时代遗物诈骗案，买家们趋于谨慎，各类遗物市场估价暂时回落。",
                duration: 2,
                cooldown: 8,
                importance: 5);
            ev.negociationDatas.Add(new NegociationData(RelicItemIds.TagRelic, -25, ev.newsName, ev.displayName));
            return ev;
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
