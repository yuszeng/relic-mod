using System;
using System.Collections.Generic;
using System.Linq;
using RelicArchive.Core;
using RelicArchive.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace RelicArchive.Items
{
    /// <summary>
    /// 遗物制作集成芯片：参考原版 ProgrammableChipHelper 实现。
    /// 拖到任意已有遗物制作芯片上可扫描收录配方，点击芯片可打开列表切换激活配方或一键扫描全部已有芯片。
    /// </summary>
    internal static class RelicProgrammableChipHelper
    {
        public const long Price = 400L;

        private const char MemorySeparator = ';';
        private const char CopiedTagsSeparator = '\n';
        private const string WindowId = "relic_programmable_chip";
        private const float WindowWidth = 640f;
        private const float WindowHeight = 375f;
        private const float ListMinHeight = 190f;

        private static readonly HashSet<string> NeverCopiedTags = new HashSet<string>
        {
            "IS_OWNED_TAG",
            "LOCKED_TAG",
        };

        private static HashSet<string> ownTags;
        private static GameItem openChip;
        private static bool silentClose;
        private static RectTransform listContent;

        public static event Action<GameItem> OnChipRecipeChanged;

        private static HashSet<string> OwnTags
        {
            get
            {
                if (ownTags != null)
                {
                    return ownTags;
                }

                HashSet<string> set = new HashSet<string>
                {
                    RelicItemIds.TagRelicChip,
                    RelicItemIds.TagProgrammableRelicChip,
                    RelicItemIds.TagProgrammableChipMemory,
                    RelicItemIds.TagProgrammableChipActive,
                    RelicItemIds.TagProgrammableChipCopiedTags,
                };

                GameItem probe = DirectoryMaster.Create<GameItem>(RelicItemIds.ProgrammableRelicChip);
                if (probe != null)
                {
                    try
                    {
                        set.UnionWith(probe.state.dict.Keys);
                    }
                    finally
                    {
                        probe.Destroy();
                    }
                }

                ownTags = set;
                return ownTags;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ownTags = null;
            openChip = null;
            listContent = null;
            silentClose = false;
            OnChipRecipeChanged = null;
        }

        public static bool IsProgrammableChip(GameItem item)
        {
            return item != null && item.IsTag(RelicItemIds.TagProgrammableRelicChip);
        }

        public static GameItem Create()
        {
            GameItem chip = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get("item_relic_programmable_chip_name", "可编程遗物制作芯片"));

            ModContext.ApplySpriteWithFallback(
                chip,
                RelicItemIds.ProgrammableRelicChip,
                "Items/items_tool",
                "programmable_printer_chip",
                3,
                1);

            chip.shortDescription = LocUtil.Get(
                "item_relic_programmable_chip_desc",
                "带有存储器的空白遗物制作芯片。拖到其他遗物制作芯片上可扫描收录配方，点击此芯片可选择或切换当前激活的遗物配方。");
            chip.unitValue = Price;

            chip.EnableTag(RelicItemIds.TagRelicChip);
            chip.EnableTag(RelicItemIds.TagProgrammableRelicChip);
            chip.EnableTag("IMPORTANT_TAG");
            chip.ModifyTag(RelicItemIds.TagProgrammableChipMemory, s => s.Enable().SetString(""), skipValidate: true);
            chip.ModifyTag(RelicItemIds.TagProgrammableChipActive, s => s.Enable().SetString(""), skipValidate: true);
            chip.ModifyTag(RelicItemIds.TagProgrammableChipCopiedTags, s => s.Enable().SetString(""), skipValidate: true);

            AudioHelper.InitSmallModule(chip);

            chip.mayActivateSlotItemFunc = (self, _, __) => GeneralHelper.IsItemOwned(self);
            chip.canActivateSlotItemFunc = (self, _, __) => GeneralHelper.IsItemOwned(self);
            chip.onActivateSlotItemFunc = (self, _, __) => OpenWindow(self);

            chip.maySelectSlotItemFunc = (_, __, ___) => true;
            chip.canSelectSlotItemFunc = (self, _, __) => GeneralHelper.IsItemOwned(self);

            chip.mayThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(
                chip.mayThisTargetItemFunc,
                (Func<GameItem, GameItem, bool>)((self, target) => IsScanTarget(self, target)));
            chip.canThisTargetItemFunc = (Func<GameItem, GameItem, bool>)Delegate.Combine(
                chip.canThisTargetItemFunc,
                (Func<GameItem, GameItem, bool>)((self, target) => CanScan(self, target)));
            chip.onThisTargetItemFunc = (Action<GameItem, GameItem>)Delegate.Combine(
                chip.onThisTargetItemFunc,
                (Action<GameItem, GameItem>)((self, target) =>
                {
                    if (Scan(self, target))
                    {
                        AudioManager.Instance?.Play3("scanner_activate");
                        if (openChip == self)
                        {
                            Rebuild(self);
                        }
                    }
                }));

            chip.onLoaded = (Action<GameItem>)Delegate.Combine(
                chip.onLoaded,
                (Action<GameItem>)DropUnknownActiveRecipe);

            chip.SyncModifiedState();
            return chip;
        }

        public static List<string> GetMemory(GameItem chip)
        {
            string raw = chip?.ReadTagString(RelicItemIds.TagProgrammableChipMemory);
            if (!string.IsNullOrEmpty(raw))
            {
                return raw.Split(MemorySeparator)
                    .Where(id => id.Length > 0)
                    .Distinct()
                    .ToList();
            }
            return new List<string>();
        }

        private static void SetMemory(GameItem chip, List<string> memory)
        {
            string joined = string.Join(MemorySeparator.ToString(), memory);
            chip.ModifyTag(RelicItemIds.TagProgrammableChipMemory, s => s.Enable().SetString(joined));
        }

        public static string GetActiveId(GameItem chip)
        {
            if (chip == null)
            {
                return "";
            }
            return chip.ReadTagString(RelicItemIds.TagProgrammableChipActive) ?? "";
        }

        public static bool IsBusy(GameItem chip)
        {
            if (chip == null)
            {
                return false;
            }
            if (GeneralHelper.IsItemLocked(chip))
            {
                return true;
            }
            GameItem parentMachine = GraphUtils.FindParentType<GameItem>(chip);
            if (parentMachine != null && parentMachine.IsTag("PROGRESS_TYPE_MACHINE_TAG"))
            {
                return MachineProgressHelper.GetMachineState(parentMachine).Equals(MachineProgressHelper.STATE_WORKING);
            }
            return false;
        }

        /// <summary>
        /// 玩家是否已持有对应单片芯片，或已在任意集成芯片中收录该配方。
        /// </summary>
        public static bool HasOwnedOrMemorizedChip(string chipId)
        {
            if (string.IsNullOrEmpty(chipId))
            {
                return false;
            }
            if (PlayerStore.Instance != null && PlayerStore.Instance.IsPlayerOwnThisItem(chipId))
            {
                return true;
            }
            if (EmporiumEntry.Instance == null)
            {
                return false;
            }
            foreach (GameItem owned in EmporiumEntry.Instance.GetAllOwnedItems())
            {
                if (IsProgrammableChip(owned) && GetMemory(owned).Contains(chipId))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsSingleRelicChip(GameItem item)
        {
            return item != null
                && item.IsTag(RelicItemIds.TagRelicChip)
                && !IsProgrammableChip(item)
                && item.IsTag(RelicItemIds.TagChipTargetRelic);
        }

        private static bool IsScanTarget(GameItem chip, GameItem target)
        {
            if (!IsProgrammableChip(chip) || target == null || target == chip)
            {
                return false;
            }
            if (!IsSingleRelicChip(target) && !IsProgrammableChip(target))
            {
                return false;
            }
            return GeneralHelper.IsItemOwned(chip) && GeneralHelper.IsItemEffectivelyOwned(target);
        }

        private static List<string> GetMissingRecipes(GameItem chip, GameItem other)
        {
            List<string> memory = GetMemory(chip);
            return GetMemory(other).Where(id => !memory.Contains(id)).ToList();
        }

        public static bool CanScan(GameItem chip, GameItem target)
        {
            if (!IsScanTarget(chip, target))
            {
                return false;
            }
            if (IsProgrammableChip(target))
            {
                return GetMissingRecipes(chip, target).Count > 0;
            }
            string id = target.identifier;
            if (string.IsNullOrEmpty(id) || id.IndexOf(MemorySeparator) >= 0)
            {
                return false;
            }
            if (!DirectoryMaster.Has<GameItem>(id))
            {
                return false;
            }
            return !GetMemory(chip).Contains(id);
        }

        public static bool Scan(GameItem chip, GameItem target)
        {
            if (!CanScan(chip, target))
            {
                return false;
            }
            if (IsProgrammableChip(target))
            {
                return CopyMemory(chip, target) > 0;
            }
            string id = target.identifier;
            List<string> memory = GetMemory(chip);
            memory.Add(id);
            SetMemory(chip, memory);
            if (GetActiveId(chip).Length == 0 && !IsBusy(chip))
            {
                ApplyRecipe(chip, id);
            }
            return true;
        }

        private static int CopyMemory(GameItem chip, GameItem other)
        {
            List<string> missing = GetMissingRecipes(chip, other);
            if (missing.Count == 0)
            {
                return 0;
            }
            List<string> memory = GetMemory(chip);
            memory.AddRange(missing);
            SetMemory(chip, memory);
            if (GetActiveId(chip).Length == 0 && !IsBusy(chip))
            {
                string otherActive = GetActiveId(other);
                if (otherActive.Length == 0 || !ApplyRecipe(chip, otherActive))
                {
                    foreach (string id in missing)
                    {
                        if (ApplyRecipe(chip, id))
                        {
                            break;
                        }
                    }
                }
            }
            return missing.Count;
        }

        public static int ScanAllOwned(GameItem chip)
        {
            if (!IsProgrammableChip(chip) || EmporiumEntry.Instance == null)
            {
                return 0;
            }
            int added = 0;
            foreach (GameItem item in EmporiumEntry.Instance.GetAllOwnedItems())
            {
                if (item == null || item == chip)
                {
                    continue;
                }
                if (IsProgrammableChip(item))
                {
                    added += CanScan(chip, item) ? CopyMemory(chip, item) : 0;
                }
                else if (Scan(chip, item))
                {
                    added++;
                }
            }
            return added;
        }

        public static bool Activate(GameItem chip, string chipId)
        {
            if (!IsProgrammableChip(chip) || IsBusy(chip))
            {
                return false;
            }
            if (!GetMemory(chip).Contains(chipId))
            {
                return false;
            }
            return ApplyRecipe(chip, chipId);
        }

        public static bool Delete(GameItem chip, string chipId)
        {
            if (!IsProgrammableChip(chip))
            {
                return false;
            }
            List<string> memory = GetMemory(chip);
            if (!memory.Contains(chipId))
            {
                return false;
            }
            if (GetActiveId(chip) == chipId)
            {
                if (IsBusy(chip))
                {
                    return false;
                }
                ClearRecipe(chip);
            }
            memory.Remove(chipId);
            SetMemory(chip, memory);
            return true;
        }

        private static bool ApplyRecipe(GameItem chip, string chipId)
        {
            if (string.IsNullOrEmpty(chipId) || !DirectoryMaster.Has<GameItem>(chipId))
            {
                return false;
            }
            GameItem template = DirectoryMaster.Create<GameItem>(chipId);
            if (template == null)
            {
                return false;
            }
            try
            {
                if (!IsSingleRelicChip(template))
                {
                    return false;
                }

                ClearRecipeInternal(chip, notify: false);
                HashSet<string> reserved = OwnTags;
                List<string> copied = new List<string>();
                foreach (KeyValuePair<string, TagState> kv in template.state.dict)
                {
                    if (kv.Value != null
                        && kv.Value.IsEnabled()
                        && !reserved.Contains(kv.Key)
                        && !NeverCopiedTags.Contains(kv.Key)
                        && kv.Key.IndexOf(CopiedTagsSeparator) < 0)
                    {
                        TagState cloned = kv.Value.Clone();
                        chip.ModifyTag(kv.Key, s => s.Enable().Set(cloned), skipValidate: true);
                        copied.Add(kv.Key);
                    }
                }

                string copiedStr = string.Join(CopiedTagsSeparator.ToString(), copied);
                chip.ModifyTag(RelicItemIds.TagProgrammableChipCopiedTags, s => s.Enable().SetString(copiedStr), skipValidate: true);
                chip.ModifyTag(RelicItemIds.TagProgrammableChipActive, s => s.Enable().SetString(chipId), skipValidate: true);
                chip.SyncModifiedState();
                OnChipRecipeChanged?.Invoke(chip);
                return true;
            }
            finally
            {
                template.Destroy();
            }
        }

        private static void ClearRecipe(GameItem chip)
        {
            ClearRecipeInternal(chip, notify: true);
        }

        private static void ClearRecipeInternal(GameItem chip, bool notify)
        {
            string rawCopied = chip.ReadTagString(RelicItemIds.TagProgrammableChipCopiedTags) ?? "";
            foreach (string key in rawCopied.Split(CopiedTagsSeparator))
            {
                if (key.Length > 0)
                {
                    chip.ModifyTag(key, s => s.Destroy(), skipValidate: true);
                }
            }
            chip.ModifyTag(RelicItemIds.TagProgrammableChipCopiedTags, s => s.Enable().SetString(""), skipValidate: true);
            chip.ModifyTag(RelicItemIds.TagProgrammableChipActive, s => s.Enable().SetString(""), skipValidate: true);
            chip.SyncModifiedState();
            if (notify)
            {
                OnChipRecipeChanged?.Invoke(chip);
            }
        }

        private static void DropUnknownActiveRecipe(GameItem chip)
        {
            string activeId = GetActiveId(chip);
            if (activeId.Length > 0 && !DirectoryMaster.Has<GameItem>(activeId))
            {
                ClearRecipe(chip);
            }
        }

        public static string GetRecipeName(string chipId)
        {
            if (string.IsNullOrEmpty(chipId))
            {
                return "";
            }

            foreach (RelicDefinition def in RelicCatalog.Relics)
            {
                if (def.ChipId == chipId)
                {
                    string relicName = LocUtil.Get($"item_{def.Id}_name", def.Id);
                    string cat = def.Category == RelicCategory.TechIce
                        ? LocUtil.Get("cat_tech_ice", "寒星遗迹")
                        : LocUtil.Get("cat_hist_earth", "地脉遗迹");
                    string tier = GetTierLabel(def.Tier);
                    return $"{relicName} ({cat} · {tier})";
                }
            }

            if (DirectoryMaster.Has<GameItem>(chipId))
            {
                GameItem probe = DirectoryMaster.Create<GameItem>(chipId);
                if (probe != null)
                {
                    try
                    {
                        return probe.GetDisplayName();
                    }
                    finally
                    {
                        probe.Destroy();
                    }
                }
            }

            return LocUtil.Format("ui_relic_prog_chip_unknown", "未知配方 ({0})", chipId);
        }

        private static string GetTierLabel(RelicTier tier)
        {
            switch (tier)
            {
                case RelicTier.Low: return LocUtil.Get("tier_low", "普通");
                case RelicTier.Mid: return LocUtil.Get("tier_mid", "精良");
                case RelicTier.High: return LocUtil.Get("tier_high", "珍稀");
                case RelicTier.Top: return LocUtil.Get("tier_top", "传世");
                default: return tier.ToString();
            }
        }

        public static void CreateTooltip(RichTextBuilder builder, GameItem item)
        {
            if (!IsProgrammableChip(item))
            {
                return;
            }

            string activeId = GetActiveId(item);
            if (activeId.Length > 0)
            {
                builder.AddLine(
                    LocUtil.Format("tt_relic_prog_chip_active", "当前配方: {0}", GetRecipeName(activeId)),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightGreen);
            }
            else
            {
                builder.AddLine(
                    LocUtil.Get("tt_relic_prog_chip_blank", "当前无激活配方"),
                    ignoreEmpty: true,
                    RenderHandler.ColorPalette.LightOrange);
            }

            builder.AddLine(
                LocUtil.Format("tt_relic_prog_chip_memory", "已收录配方: {0}", GetMemory(item).Count),
                ignoreEmpty: true,
                RenderHandler.ColorPalette.LightCyan);
        }

        public static void OpenWindow(GameItem chip)
        {
            OpenWindow(chip, playSound: true);
        }

        private static void Rebuild(GameItem chip)
        {
            OpenWindow(chip, playSound: false);
        }

        private static void OpenWindow(GameItem chip, bool playSound)
        {
            if (CustomUIManager.Instance == null)
            {
                ModContext.Log?.Error("[RelicProgrammableChip] No CustomUIManager, cannot open window.");
                return;
            }

            CustomUIWindow existing = CustomUIManager.Instance.GetWindow(WindowId);
            bool wasAlive = existing?.IsAlive ?? false;
            if (playSound && wasAlive && openChip == chip)
            {
                existing.Close();
                return;
            }

            Vector2? prevPos = wasAlive ? new Vector2?(existing.Rect.anchoredPosition) : null;
            Vector2? prevScroll = (wasAlive && openChip == chip && listContent != null)
                ? new Vector2?(listContent.anchoredPosition)
                : null;

            silentClose = wasAlive;
            CustomUIBuilder builder;
            try
            {
                builder = CustomUIManager.Instance.CreateWindow(WindowId, chip.GetDisplayName(), "paper");
            }
            finally
            {
                silentClose = false;
            }

            builder.SetSize(WindowWidth, WindowHeight)
                .SetDraggable(draggable: true)
                .SetCloseOnEscape()
                .OnClose(OnWindowClosed);

            openChip = chip;
            List<string> memory = GetMemory(chip);
            string activeId = GetActiveId(chip);
            bool busy = IsBusy(chip);

            builder.AddLabel("<b>" + LocUtil.Format("ui_relic_prog_chip_memory_title", "已收录遗物配方: {0}", memory.Count) + "</b>");
            builder.BeginScrollFlexible(ListMinHeight);
            listContent = builder.CurrentContainer;
            foreach (string chipId in memory)
            {
                AddRow(builder, chip, chipId, chipId == activeId, busy);
            }
            builder.End();

            builder.BeginRow(6f, TextAnchor.MiddleLeft);
            builder.AddButton(LocUtil.Get("ui_relic_prog_chip_btn_scan_all", "扫描全部已有遗物芯片"), () => OnScanAllClicked(chip));
            builder.End();

            if (prevPos.HasValue)
            {
                builder.SetPosition(prevPos.Value);
            }
            else
            {
                builder.Center();
            }

            builder.Show();

            if (prevScroll.HasValue && listContent != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(listContent);
                listContent.anchoredPosition = prevScroll.Value;
                ScrollRect scrollRect = listContent.GetComponentInParent<ScrollRect>();
                if (scrollRect != null)
                {
                    scrollRect.velocity = Vector2.zero;
                }
            }
            if (playSound)
            {
                EmporiumAudioPlayer.Instance?.PlayMatched();
            }
        }

        private static void AddRow(CustomUIBuilder builder, GameItem chip, string chipId, bool isActive, bool busy)
        {
            bool exists = DirectoryMaster.Has<GameItem>(chipId);
            string recipeName = GetRecipeName(chipId);
            builder.BeginRow(6f, TextAnchor.MiddleLeft);
            builder.AddLabel(isActive ? ("<b>" + recipeName + "</b>") : recipeName);
            builder.AddFlexibleSpace();
            if (isActive)
            {
                builder.AddLabel("<b>" + LocUtil.Get("ui_relic_prog_chip_active", "已激活") + "</b>");
            }
            else
            {
                builder.AddButton(LocHelper.GetLocalizedMechanic("handler_btn_activate"), () => OnActivateClicked(chip, chipId));
                builder.Last?.SetInteractable(!busy && exists);
            }

            builder.AddButton(LocUtil.Get("ui_relic_prog_chip_btn_delete", "删除"), () => OnDeleteClicked(chip, chipId));
            builder.Last?.SetInteractable(!(isActive && busy));
            builder.End();
        }

        private static bool IsUsable(GameItem chip)
        {
            return IsProgrammableChip(chip) && GeneralHelper.IsItemOwned(chip);
        }

        private static void PlayClick()
        {
            AudioManager.Instance?.Play("interface_click");
        }

        private static void OnActivateClicked(GameItem chip, string chipId)
        {
            if (!IsUsable(chip))
            {
                return;
            }
            if (Activate(chip, chipId))
            {
                AudioManager.Instance?.Play3("module_insert");
            }
            else
            {
                PlayClick();
            }
            Rebuild(chip);
        }

        private static void OnDeleteClicked(GameItem chip, string chipId)
        {
            if (!IsUsable(chip))
            {
                return;
            }
            if (Delete(chip, chipId))
            {
                AudioManager.Instance?.Play3("module_remove");
            }
            else
            {
                PlayClick();
            }
            Rebuild(chip);
        }

        private static void OnScanAllClicked(GameItem chip)
        {
            if (!IsUsable(chip))
            {
                return;
            }
            if (ScanAllOwned(chip) > 0)
            {
                AudioManager.Instance?.Play3("scanner_activate");
            }
            else
            {
                PlayClick();
            }
            Rebuild(chip);
        }

        private static void OnWindowClosed()
        {
            openChip = null;
            listContent = null;
            if (!silentClose)
            {
                EmporiumAudioPlayer.Instance?.PlayUnMatched();
            }
        }
    }
}
