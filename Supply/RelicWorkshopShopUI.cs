using System;
using System.Collections.Generic;
using RelicArchive.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RelicArchive.Supply
{
    /// <summary>
    /// 遗物工坊货架面板：基于原版 CustomUIBuilder 渲染分类标签页、库存状态与购买按钮，
    /// 同步刷新布局，避免跨对象 StartCoroutine 触发模组安全扫描器拦截。
    /// </summary>
    internal static class RelicWorkshopShopUI
    {
        private static readonly NightShopCategory[] TabOrder =
        {
            NightShopCategory.Tools,
            NightShopCategory.Chips,
            NightShopCategory.Materials,
            NightShopCategory.Consumables,
            NightShopCategory.SealedBlocks,
            NightShopCategory.Rare,
        };

        private static CustomUIWindow activeWindow;

        public static void Open()
        {
            Close();
            if (CustomUIManager.Instance == null || PlayerStore.Instance == null)
            {
                return;
            }

            RelicNightShopCatalog.EnsureDailyStock();

            CustomUIBuilder builder = CustomUIManager.Instance.CreateWindow(
                "relic_workshop_shop",
                LocUtil.Get("workshop_location_panel_title", "遗物工坊 · 玛琪"),
                "meta");

            builder.SetSize(560f, 460f);

            int cash = (int)PlayerStore.Instance.GetCash();
            builder.AddLabel(LocUtil.Format("workshop_shop_cash", "当前现金：{0}", cash), "workshop_cash_label");
            if (RelicNightShopCatalog.IsMondaySpecialDay(StoreStation.GetDayCounter()))
            {
                builder.AddLabel(
                    LocUtil.Get("workshop_monday_rare_banner", "★ 今日周一特供：刷出消耗性真品遗物与高阶封存块，极低概率出现传世遗物（价格 +25%）"),
                    "workshop_monday_banner");
            }
            builder.AddSeparator(verticalPadding: 4);

            builder.BeginTabs(4f);
            for (int i = 0; i < TabOrder.Length; i++)
            {
                NightShopCategory category = TabOrder[i];
                builder.BeginTab(GetCategoryLabel(category));
                BuildCategoryList(builder, category, cash);
                builder.End();
            }
            builder.EndTabs();

            builder.AddSpace(6f);
            builder.AddButton(LocUtil.Get("workshop_shop_close_btn", "关闭货架"), Close, "btn_close_workshop_shop");

            activeWindow = builder.Show();
            if (activeWindow != null && activeWindow.Rect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(activeWindow.Rect);
            }
        }

        public static void Close()
        {
            if (activeWindow != null)
            {
                try
                {
                    if (activeWindow.IsAlive)
                    {
                        activeWindow.Close();
                    }
                }
                catch
                {
                }
                activeWindow = null;
            }
        }

        private static void BuildCategoryList(CustomUIBuilder builder, NightShopCategory category, int currentCash)
        {
            List<NightShopOffer> offers = RelicNightShopCatalog.GetOffersByCategory(category);
            builder.BeginScroll(280f);
            if (offers.Count == 0)
            {
                builder.AddLabel(LocUtil.Get("workshop_shop_empty", "今天这格货架空着，过两天再来翻翻吧！"));
            }
            else
            {
                for (int i = 0; i < offers.Count; i++)
                {
                    NightShopOffer offer = offers[i];
                    builder.BeginRow(8f, TextAnchor.MiddleLeft);
                    string stockText = offer.MaxStock < 0
                        ? LocUtil.Get("workshop_stock_unlimited", "常备")
                        : (offer.IsSoldOut
                            ? LocUtil.Get("workshop_stock_sold_out", "已售罄")
                            : LocUtil.Format("workshop_stock_left", "余 {0}", offer.RemainingStock));
                    int effectivePrice = RelicWorkshopLocation.ApplyEventPrice(offer.Price);
                    string label = $"{offer.GetDisplayName()}  |  ${effectivePrice}  |  {stockText}";
                    builder.AddLabel(label);
                    if (!offer.IsSoldOut && currentCash >= effectivePrice)
                    {
                        NightShopOffer captured = offer;
                        builder.AddButton(LocUtil.Get("workshop_buy_btn", "购买"), () => TryBuy(captured));
                    }
                    builder.End();
                }
            }
            builder.End();
        }

        private static void TryBuy(NightShopOffer offer)
        {
            try
            {
                if (offer == null || offer.IsSoldOut || PlayerStore.Instance == null || RelicNightShopCatalog.ShouldHideOfferNow(offer))
                {
                    Open();
                    return;
                }

                int effectivePrice = RelicWorkshopLocation.ApplyEventPrice(offer.Price);
                if (PlayerStore.Instance.GetCash() < effectivePrice)
                {
                    ReputationUIManager.Instance?.Notify(LocUtil.Get("workshop_buy_no_cash", "现金不够呢。"));
                    return;
                }

                GameItem item = RelicNightShopCatalog.SpawnOfferItem(offer);
                if (item == null)
                {
                    ModContext.Log?.Error("RelicWorkshopShopUI SpawnOfferItem returned null for: " + offer.ItemId);
                    return;
                }

                PlayerStore.Instance.PayMoney(effectivePrice, playRegisterSound: true);
                GeneralHelper.SetItemOwned(item, true);

                if (EmporiumEntry.Instance != null && EmporiumEntry.Instance.afterhourInventory != null)
                {
                    GraphUtils.EmporiumTryAdd(EmporiumEntry.Instance.afterhourInventory, item);
                }
                else
                {
                    GraphUtils.EmporiumTryAdd(item);
                }

                RelicNightShopCatalog.MarkPurchased(offer);
                ReputationUIManager.Instance?.Notify(
                    LocUtil.Format("workshop_buy_ok", "购得：{0}", offer.GetDisplayName()));
                Open();
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicWorkshopShopUI TryBuy failed: " + ex);
            }
        }

        private static string GetCategoryLabel(NightShopCategory category)
        {
            switch (category)
            {
                case NightShopCategory.Tools: return LocUtil.Get("workshop_cat_tools", "设备与工具");
                case NightShopCategory.Chips: return LocUtil.Get("workshop_cat_chips", "芯片");
                case NightShopCategory.Materials: return LocUtil.Get("workshop_cat_materials", "材料遗物");
                case NightShopCategory.SealedBlocks: return LocUtil.Get("workshop_cat_sealed", "封存块");
                case NightShopCategory.Consumables: return LocUtil.Get("workshop_cat_consumables", "耗材");
                case NightShopCategory.Rare: return LocUtil.Get("workshop_cat_rare", "周一稀有");
                default: return category.ToString();
            }
        }
    }
}
