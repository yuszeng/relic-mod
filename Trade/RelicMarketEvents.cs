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
                LocUtil.Get("info_relic_auction_1", "嘘，小声点——我刚从上层区拍卖行内线买到一条准信儿。"),
                LocUtil.Format("info_relic_auction_2", "再过 {0} 天，上层区私人收藏界就要办一场年度古董拍卖会。", timer),
                LocUtil.Get("info_relic_auction_3", "到时候不管寒星还是地脉，全品类旧时代遗物都会水涨船高，手里有货的可别提前贱卖了。"),
                LocUtil.Format("info_relic_auction_last", "这波拍卖热潮大概会持续 {0} 天，条子我给你写好了，收着吧。", duration),
                () => CreateAuctionEvent(duration),
                timer);
        }

        private static void SetFroststarBoomInfoDialog(StoreClient storeClient)
        {
            int duration = RNG.GetRandomInt(2, 3);
            int timer = RNG.GetRandomInt(1, 3);
            BuildBrokerDialog(
                storeClient,
                LocUtil.Get("info_relic_froststar_1", "你店里收冰块切出来的旧时代科技件吧？那这条情报你肯定用得上。"),
                LocUtil.Format("info_relic_froststar_2", "我听说 {0} 天后，几家大研究所要联合公布寒星遗迹的新破译成果。", timer),
                LocUtil.Get("info_relic_froststar_3", "消息一出，寒星系科技遗物的收购价肯定大幅飙升，趁早囤点好货准没错。"),
                LocUtil.Format("info_relic_froststar_last", "这阵解密热大概会持续 {0} 天，情报条放柜台上了。", duration),
                () => CreateFroststarBoomEvent(duration),
                timer);
        }

        private static void SetLeylineExhibitInfoDialog(StoreClient storeClient)
        {
            int duration = RNG.GetRandomInt(2, 3);
            int timer = RNG.GetRandomInt(1, 3);
            BuildBrokerDialog(
                storeClient,
                LocUtil.Get("info_relic_leyline_1", "上层区艺术馆那边刚走漏了风声，我第一时间就跑来告诉你了。"),
                LocUtil.Format("info_relic_leyline_2", "过 {0} 天，他们要揭幕一场「地脉遗迹」主题文物特展。", timer),
                LocUtil.Get("info_relic_leyline_3", "那些附庸风雅的上层区收藏家很快就会疯抢地脉系古董，价格少不了大涨一波。"),
                LocUtil.Format("info_relic_leyline_last", "特展热度预计能撑 {0} 天，条子给你留这儿了，别错过行情。", duration),
                () => CreateLeylineExhibitEvent(duration),
                timer);
        }

        private static void SetCounterfeitScandalInfoDialog(StoreClient storeClient)
        {
            int duration = 2;
            int timer = RNG.GetRandomInt(1, 3);
            BuildBrokerDialog(
                storeClient,
                LocUtil.Get("info_relic_scandal_1", "老板，听我一句劝，手里要是有急着出手的遗物，最好抓紧这两天清一清。"),
                LocUtil.Format("info_relic_scandal_2", "黑市刚刚被查出一批高仿旧时代遗物，估摸着 {0} 天后新闻就会彻底爆出来。", timer),
                LocUtil.Get("info_relic_scandal_3", "到时候买家个个草木皆兵，整个旧时代遗物行情都会跟着跌一截。"),
                LocUtil.Format("info_relic_scandal_last", "风波大概会持续 {0} 天，条子给你备好了，趁早做打算吧。", duration),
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

        private static StoreEvent CreateAuctionEvent() => CreateAuctionEvent(2);

        private static StoreEvent CreateAuctionEvent(int duration)
        {
            StoreEvent ev = CreateBaseEvent(
                EventAuctionId,
                "event_relic_auction_news", "上层区古董拍卖会",
                "event_relic_auction_display", "古董拍卖热潮",
                "event_relic_auction_desc", "上层区私人收藏界正在举办年度古董拍卖会，各类旧时代遗物市场行情显著走高。",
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
                "event_relic_froststar_news", "寒星遗迹技术解密热",
                "event_relic_froststar_display", "寒星遗物热销",
                "event_relic_froststar_desc", "多家研究所联合公布寒星遗迹新破译成果，寒星遗迹出土的科技遗物收购价大幅上涨。",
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
                "event_relic_leyline_news", "地脉遗迹文物巡展",
                "event_relic_leyline_display", "地脉藏品走俏",
                "event_relic_leyline_desc", "上层区艺术馆揭幕了地脉遗迹主题特展，带动地脉遗迹出土的历史藏品身价飙升。",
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
                "event_relic_scandal_news", "仿制遗物泛滥风波",
                "event_relic_scandal_display", "遗物行情低迷",
                "event_relic_scandal_desc", "黑市近期查获多起高仿旧时代遗物诈骗案，买家们趋于谨慎，各类遗物市场估价暂时回落。",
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
