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
                .SetName(LocUtil.Get($"item_{RelicItemIds.StoryPager}_name", "剧情测试呼叫器"));

            ModContext.ApplySpriteWithFallback(
                item,
                RelicItemIds.StoryPager,
                "Items/items_tool",
                "pager",
                1,
                1);

            item.shortDescription = LocUtil.Get(
                $"item_{RelicItemIds.StoryPager}_desc",
                "测试用特制呼叫器。右键或激活后可立即呼叫指定剧情 NPC 前来光顾（将排在下一位）。");
            item.flavorText = LocUtil.Get(
                $"item_{RelicItemIds.StoryPager}_flavor",
                "“频道已全部打通，想见谁按一下就行。”");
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
                .CreateWindow(WindowId, LocUtil.Get("pager_ui_title", "剧情与事件调试器"), "overlay")
                .SetSize(340f, 820f)
                .SetDraggable(true);

            SamRouteStatus samStatus = SamRouteState.GetStatus();
            string samText = samStatus == SamRouteStatus.Betrayed
                ? LocUtil.Get("pager_sam_betrayed", "出卖")
                : (samStatus == SamRouteStatus.Protected ? LocUtil.Get("pager_sam_protected", "保护") : LocUtil.Get("pager_sam_none", "未选"));

            string status = string.Format(
                LocUtil.Get("pager_ui_status", "山姆:{0} | 研究家:{1} | 收藏家:{2} | 贵族:{3}"),
                samText,
                RelicQuestState.GetResearcherStage(),
                RelicQuestState.GetCollectorStage(),
                StubbornNobleQuest.GetStage());

            builder.AddLabel(status);
            builder.AddSeparator();
            builder.AddLabel(LocUtil.Get("pager_ui_hint", "点击后会将对应 NPC 插入下一位顾客队列："));

            AddCallButton(builder, LocUtil.Get("pager_btn_researcher", "呼叫：旧时代研究家"),
                () => ResearcherStory.CreateResearcherBuyer());
            AddCallButton(builder, LocUtil.Get("pager_btn_sam", "呼叫：山姆·高"),
                () => SamGaoStory.CreateSamClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_officer", "呼叫：危机警官（盘查）"),
                () => SamGaoStory.CreateOfficerClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_collector", "呼叫：上层区收藏家"),
                () => CollectorStory.CreateCollectorBuyer());
            AddCallButton(builder, LocUtil.Get("pager_btn_noble", "呼叫：顽固贵族 / 罗兰"),
                () => StubbornNobleQuest.CreateClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_consign", "呼叫：代切委托人"),
                () => RelicConsignStory.CreateDebugClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_swap_sylvie", "呼叫：希尔薇（互换支线）"),
                () => SwapDiceStory.CreateSylvieClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_swap_ruby", "呼叫：露比（互换支线）"),
                () => SwapDiceStory.CreateRubyClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_folding_youth", "呼叫：折叠匣少女"),
                () => FoldingBoxStory.CreateYouthClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_folding_noble", "呼叫：折叠匣大小姐"),
                () => FoldingBoxStory.CreateNobleClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_folding_officer", "呼叫：折叠匣巡逻警官"),
                () => FoldingBoxStory.CreateOfficerClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_milu", "呼叫：米露（泥偶线）"),
                () => ScapegoatDollStory.CreateHawkClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_curio_buyer", "呼叫：神秘买家（泥偶线）"),
                () => ScapegoatDollStory.CreateMysteryBuyerClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_broker_normal", "呼叫：原石掮客（常规毛料）"),
                () => RelicStoneBrokerService.CreateDebugBrokerClient(false));
            AddCallButton(builder, LocUtil.Get("pager_btn_broker_vip", "呼叫：原石掮客（高阶暗标料）"),
                () => RelicStoneBrokerService.CreateDebugBrokerClient(true));
            AddCallButton(builder, LocUtil.Get("pager_btn_inspection", "呼叫：盘查警官（违禁品搜查）"),
                () => StoreClientList.CreateInspectionClient());
            AddCallButton(builder, LocUtil.Get("pager_btn_dealer_honest", "呼叫：遗物贩子"),
                () => RelicDealerNpc.CreateHonestDealer());
            AddCallButton(builder, LocUtil.Get("pager_btn_dealer_shady", "呼叫：黑市遗物贩子"),
                () => RelicDealerNpc.CreateShadyDealer());

            builder.AddSeparator();
            builder.AddLabel(LocUtil.Get("pager_ui_event_hint", "第二天触发市场事件："));
            AddEventButton(builder, LocUtil.Get("pager_btn_event_auction", "次日事件：上层区古董拍卖会"), RelicMarketEvents.EventAuctionId);
            AddEventButton(builder, LocUtil.Get("pager_btn_event_froststar", "次日事件：寒星遗迹技术解密热"), RelicMarketEvents.EventFroststarBoomId);
            AddEventButton(builder, LocUtil.Get("pager_btn_event_leyline", "次日事件：地脉遗迹文物巡展"), RelicMarketEvents.EventLeylineExhibitId);
            AddEventButton(builder, LocUtil.Get("pager_btn_event_scandal", "次日事件：仿制遗物泛滥风波"), RelicMarketEvents.EventCounterfeitScandalId);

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
