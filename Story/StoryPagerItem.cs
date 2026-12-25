using System;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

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
                .CreateWindow(WindowId, LocUtil.Get("pager_ui_title", "剧情 NPC 呼叫器"), "overlay")
                .SetSize(340f, 380f)
                .SetDraggable(true);

            SamRouteStatus samStatus = SamRouteState.GetStatus();
            string samText = samStatus == SamRouteStatus.Betrayed
                ? "出卖"
                : (samStatus == SamRouteStatus.Protected ? "保护" : "未选");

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
    }
}
