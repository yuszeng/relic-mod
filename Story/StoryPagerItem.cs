using System;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;
using RelicArchive.Supply;
using RelicArchive.Trade;

namespace RelicArchive.Story
{
    /// <summary>
    /// 剧情测试呼叫器：1×1 可交互物品，右键/激活后打开面板，
    /// 可一键将山姆·高、危机警官、研究家、收藏家或顽固贵族加入下一位顾客队列，方便测试各条剧情线。
    /// </summary>
    internal static class StoryPagerItem
    {
        private const string WindowId = "relic_story_pager_window";

        public static GameItem Create()
        {
            GameItem item = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{RelicItemIds.StoryPager}_name"));

            ModContext.ApplySpriteWithFallback(
                item,
                RelicItemIds.StoryPager,
                "Items/items_tool",
                "pager",
                1,
                1);

            item.shortDescription = LocUtil.Get($"item_{RelicItemIds.StoryPager}_desc");
            item.flavorText = LocUtil.Get($"item_{RelicItemIds.StoryPager}_flavor");
            item.unitValue = 1;
            item.EnableTag("IMPORTANT_TAG");

            BindActivate(item);
            item.onLoaded = (Action<GameItem>)Delegate.Combine(item.onLoaded, (Action<GameItem>)BindActivate);
            return item;
        }

        private static void BindActivate(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            item.mayActivateSlotItemFunc = (_, __, ___) => GeneralHelper.IsItemOwned(item);
            item.canActivateSlotItemFunc = (_, __, ___) => GeneralHelper.IsItemOwned(item);
            item.onActivateSlotItemFunc = (_, __, ___) => OpenPagerUI();
        }

        public static void OpenPagerUI()
        {
            if (CustomUIManager.Instance == null)
            {
                return;
            }

            CustomUIManager.Instance.CloseWindow(WindowId);

            CustomUIBuilder builder = CustomUIManager.Instance
                .CreateWindow(WindowId, LocUtil.Get("pager_ui_title"), "overlay")
                .SetSize(340f, 960f)
                .SetDraggable(true);

            SamRouteStatus samStatus = SamRouteState.GetStatus();
            string samText = samStatus == SamRouteStatus.Betrayed
                ? LocUtil.Get("pager_sam_betrayed")
                : (samStatus == SamRouteStatus.Protected ? LocUtil.Get("pager_sam_protected") : LocUtil.Get("pager_sam_none"));

            string status = string.Format(
                LocUtil.Get("pager_ui_status"),
                samText,
                RelicQuestState.GetResearcherStage(),
                RelicQuestState.GetCollectorStage(),
                StubbornNobleQuest.GetStage());

            builder.AddLabel(status);
            builder.AddSeparator();
            builder.AddLabel(LocUtil.Get("pager_ui_hint"));

            AddCallButton(builder, LocUtil.Get("pager_btn_researcher"),
                () => ResearcherStory.CreateResearcherBuyer());
            AddCallButton(builder, LocUtil.Get("pager_btn_sam"),
                () => SamGaoStory.CreateSamClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_officer"),
                () => SamGaoStory.CreateOfficerClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_collector"),
                () => CollectorStory.CreateCollectorBuyer());
            AddCallButton(builder, LocUtil.Get("pager_btn_noble"),
                () => StubbornNobleQuest.CreateClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_consign"),
                () => RelicConsignStory.CreateDebugClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_swap_sylvie"),
                () => SwapDiceStory.CreateSylvieClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_swap_ruby"),
                () => SwapDiceStory.CreateRubyClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_folding_youth"),
                () => FoldingBoxStory.CreateYouthClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_folding_noble"),
                () => FoldingBoxStory.CreateNobleClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_folding_officer"),
                () => FoldingBoxStory.CreateOfficerClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_milu"),
                () => ScapegoatDollStory.CreateHawkClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_curio_buyer"),
                () => ScapegoatDollStory.CreateMysteryBuyerClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_broker_normal"),
                () => RelicStoneBrokerService.CreateDebugBrokerClient(false));
            AddCallButton(builder, LocUtil.Get("pager_btn_broker_vip"),
                () => RelicStoneBrokerService.CreateDebugBrokerClient(true));
            AddCallButton(builder, LocUtil.Get("pager_btn_inspection"),
                () => StoreClientList.CreateInspectionClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_dealer_honest"),
                () => RelicDealerNpc.CreateHonestDealer());
            AddCallButton(builder, LocUtil.Get("pager_btn_dealer_shady"),
                () => RelicDealerNpc.CreateShadyDealer());
            AddCallButton(builder, LocUtil.Get("pager_btn_miner_standard"),
                () => WildeMinerService.CreateDebugMinerCourierClient(0));
            AddCallButton(builder, LocUtil.Get("pager_btn_miner_heavy"),
                () => WildeMinerService.CreateDebugMinerCourierClient(1));
            AddCallButton(builder, LocUtil.Get("pager_btn_miner_abyss"),
                () => WildeMinerService.CreateDebugMinerCourierClient(2));

            builder.AddSeparator();
            builder.AddLabel(LocUtil.Get("pager_ui_event_hint"));
            AddEventButton(builder, LocUtil.Get("pager_btn_event_auction"), RelicMarketEvents.EventAuctionId);
            AddEventButton(builder, LocUtil.Get("pager_btn_event_froststar"), RelicMarketEvents.EventFroststarBoomId);
            AddEventButton(builder, LocUtil.Get("pager_btn_event_leyline"), RelicMarketEvents.EventLeylineExhibitId);
            AddEventButton(builder, LocUtil.Get("pager_btn_event_scandal"), RelicMarketEvents.EventCounterfeitScandalId);

            builder.AddSeparator();
            builder.AddButton(LocUtil.Get("pager_btn_unlock_all_enc", "调试：一键满图鉴"), () =>
            {
                try
                {
                    int count = RelicEncyclopediaService.UnlockAllForDebug();
                    AudioManager.Instance?.Play3("module_insert");
                    StoreUIManager.Instance?.Notify(LocUtil.Format("msg_pager_unlock_all_enc", "已解锁全部图鉴条目（{0} 项）", count));
                }
                catch (Exception ex)
                {
                    ModContext.Log?.Error("StoryPager UnlockAllForDebug failed: " + ex);
                }
                finally
                {
                    CustomUIManager.Instance?.CloseWindow(WindowId);
                }
            });

            builder.BeginRow();
            builder.AddFlexibleSpace();
            builder.AddButton(LocHelper.GetLocalizedOrDefault("MainMenu", "close", "关闭"), () =>
            {
                CustomUIManager.Instance.CloseWindow(WindowId);
            });
            builder.End();

            builder.Center();
            builder.Show();
        }

        private static void AddCallButton(CustomUIBuilder builder, string label, Func<StoreClient> factory)
        {
            builder.AddButton(label, () =>
            {
                try
                {
                    StoreClientManager manager = PlayerStore.Instance?.storeClientManager;
                    if (manager == null)
                    {
                        ModContext.Log?.Warning("StoryPager: PlayerStore.Instance.storeClientManager is null.");
                        return;
                    }
                    StoreClient client = factory?.Invoke();
                    if (client != null)
                    {
                        manager.AddNextClient(client);
                        AudioManager.Instance?.Play3("module_insert");
                    }
                }
                catch (Exception ex)
                {
                    ModContext.Log?.Error("StoryPager call failed: " + ex);
                }
                finally
                {
                    CustomUIManager.Instance?.CloseWindow(WindowId);
                }
            });
        }

        private static void AddEventButton(CustomUIBuilder builder, string label, string eventId)
        {
            builder.AddButton(label, () =>
            {
                RelicMarketEvents.QueueNextDayEvent(eventId);
                AudioManager.Instance?.Play3("module_insert");
                CustomUIManager.Instance?.CloseWindow(WindowId);
            });
        }
    }
}
