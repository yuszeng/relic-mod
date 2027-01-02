using System;
using System.Collections.Generic;
using RelicArchive.Core;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 模组机器共用外壳、槽位规则与状态辅助工具，供 4 台机器复用。
    /// </summary>
    internal static class RelicMachineCommon
    {
        public const string TagRelicMachine = "RELIC_MACHINE_TAG";
        private const string UniversalModuleType = "MODULE_TYPE_UNIVERSAL";
        public const int BaseProcessingSpeed = 12;

        public static GameItem CreateShell(
            string itemId,
            string fallbackAtlas,
            string fallbackSprite,
            int gridW,
            int gridH,
            int price,
            PixelWindow window)
        {
            GameItem machine = ItemDirectory.CreateEmptyItem()
                .SetName(LocUtil.Get($"item_{itemId}_name", itemId));

            ModContext.ApplySpriteWithFallback(machine, itemId, fallbackAtlas, fallbackSprite, gridW, gridH);
            machine.SetShape(new GridShapeBuilder(gridW, gridH).SetDataFill(gridW, gridH, 1));

            machine.shortDescription = LocUtil.Get($"item_{itemId}_desc", string.Empty);
            machine.flavorText = LocUtil.Get($"item_{itemId}_flavor", string.Empty);
            machine.unitValue = price;
            machine.SetGameItemType(TypeHelper.MACHINE);

            if (window != null)
            {
                machine.SetContentWindow(window);
            }

            machine.EnableTag("CONTAINER_TAG");
            machine.EnableTag("manufacture");
            machine.EnableTag(TagRelicMachine);
            RelicMachineAnimator.Register(machine);
            return machine;
        }

        public static void InitProcessing(GameItem machine, GameSlotInventory batterySlot, GameGridInventory moduleGrid, int powerDraw)
        {
            MachineryHelper.InitMachinery(machine, powerDraw);
            MachineHelper.SetupBatterySlot(batterySlot, machine);
            MachineHelper.SetupModuleBay(moduleGrid, machine, null, new[] { UniversalModuleType });

            MachineProgressHelper.InitProgressTypeMachine(machine, BaseProcessingSpeed);
            machine.ModifyTag(MachineHelper.MACHINE_PERFORMANCE_RATIO_INT, state => state.Enable().SetInt(1));
            machine.ModifyTag(MachineHelper.MACHIME_QUALITY_RATIO_INT, state => state.Enable().SetInt(2));
            machine.EnableTag(MachineHelper.STANDARD_MACHINE_TAG);
            machine.EnableTag("TURBO_BOOST_ELIGIBLE_TAG");
            machine.ModifyTag(MachineHelper.MODULE_UPGRADE_STAGE_INT, state => state.Enable().SetInt(0));
        }

        public static void SetupGuideNote(GameItem machine, GameSlotInventory noteSlot, string titleKey, string bodyKey)
        {
            MachineHelper.SetupManualSlot(noteSlot);
            noteSlot.mayInventoryAddItemFunc = (item, _) =>
                item != null && (item.identifier == "postit" || item.IsTag("GUIDE_PAPER_TAG"));

            void SyncNote()
            {
                string title = LocUtil.Get(titleKey, string.Empty);
                string rawBody = NormalizeGuideNoteText(LocUtil.Get(bodyKey, string.Empty));
                SplitGuideNoteText(rawBody, out string shortDesc, out string flavor);
                if (string.IsNullOrEmpty(flavor))
                {
                    // 仅对已拆分为 *_body / *_flavor 的说明读取独立键，避免其他机器触发缺失键日志。
                    string flavorKey = GetGuideNoteFlavorKey(bodyKey);
                    if (!string.IsNullOrEmpty(flavorKey))
                    {
                        flavor = NormalizeGuideNoteText(LocUtil.Get(flavorKey, string.Empty));
                    }
                }

                GameItem existing = noteSlot.childItem;
                if (existing == null)
                {
                    GameItem note = DirectoryMaster.Item("postit");
                    if (note != null)
                    {
                        note.name = title;
                        note.shortDescription = shortDesc;
                        note.flavorText = flavor;
                        note.SetGameItemType("DOCUMENT");
                        note.EnableTag("IMPORTANT_TAG");
                        note.EnableTag("MACHINE_MANUAL_TAG");
                        note.unitValue = 0;
                        GraphUtils.TryAcceptAllOrDestroy(noteSlot, note, "machine note");
                    }
                    return;
                }

                if (existing.identifier == "postit" && existing.name == title && existing.IsTag("MACHINE_MANUAL_TAG"))
                {
                    existing.shortDescription = shortDesc;
                    existing.flavorText = flavor;
                }
            }

            SyncNote();

            bool synced = false;
            machine.onOneSecondItemFunc += (item, _, __) =>
            {
                if (synced)
                {
                    return;
                }
                synced = true;
                SyncNote();
            };
        }

        private static string NormalizeGuideNoteText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            return text
                .Replace("\\\\n", "\n")
                .Replace("\\n", "\n")
                .Replace("<i>", string.Empty)
                .Replace("</i>", string.Empty);
        }

        private static string GetGuideNoteFlavorKey(string bodyKey)
        {
            if (bodyKey == "mech_note_cutter_body")
            {
                return "mech_note_cutter_flavor";
            }
            if (bodyKey == "mech_note_fabricator_body")
            {
                return "mech_note_fabricator_flavor";
            }
            return string.Empty;
        }

        private static void SplitGuideNoteText(string rawBody, out string shortDesc, out string flavor)
        {
            if (string.IsNullOrEmpty(rawBody))
            {
                shortDesc = string.Empty;
                flavor = string.Empty;
                return;
            }

            // 优先使用当前语言的分隔标记，兼容仍把模组影响写在同一段正文里的旧翻译。
            string localizedMarker = LocUtil.Get("mech_note_module_impact_header");
            int idx = IndexOfGuideNoteMarker(rawBody, localizedMarker);
            if (idx < 0)
            {
                idx = IndexOfGuideNoteMarker(rawBody, "[模组影响]:");
            }
            if (idx < 0)
            {
                idx = IndexOfGuideNoteMarker(rawBody, "[Module Impact]:");
            }

            if (idx >= 0)
            {
                shortDesc = rawBody.Substring(0, idx).Trim();
                flavor = rawBody.Substring(idx).Trim();
                return;
            }

            shortDesc = rawBody.Trim();
            flavor = string.Empty;
        }

        private static int IndexOfGuideNoteMarker(string rawBody, string marker)
        {
            if (string.IsNullOrEmpty(rawBody) || string.IsNullOrEmpty(marker))
            {
                return -1;
            }

            return rawBody.IndexOf(marker, StringComparison.Ordinal);
        }

        public static void RefuseTurboBoosters(GameGridInventory grid)
        {
            Func<GameItem, GameInventory, bool> prev = grid.mayInventoryAddItemFunc;
            grid.mayInventoryAddItemFunc = (item, inv) =>
                item != null
                && !item.IsTag("TURBO_BOOSTER_TAG")
                && (prev == null || prev(item, inv));
        }

        public static void BindStatusRefresh(Action refresh, params GameInventory[] inventories)
        {
            if (refresh == null || inventories == null)
            {
                return;
            }
            foreach (GameInventory inv in inventories)
            {
                if (inv == null)
                {
                    continue;
                }
                inv.onSlotAddItemEndFunc += (_, __, ___) => refresh();
                inv.onSlotRemoveItemEndFunc += (_, __, ___) => refresh();
                inv.onSlotChangeAmountItemFunc += (_, __, ___) => refresh();
            }
        }

        public static bool IsPowered(GameItem machine, GameSlotInventory batterySlot)
        {
            return MachineHelper.CanPower(machine, batterySlot);
        }

        public static bool TryDrawCyclePower(GameItem machine, GameSlotInventory batterySlot)
        {
            return MachineHelper.TryDrawCyclePower(machine, batterySlot);
        }

        public static void PlaceInOutputOrInventory(GameInventory outputInv, GameItem item)
        {
            if (item == null)
            {
                return;
            }
            if (outputInv != null)
            {
                Func<GameItem, GameInventory, bool> prevRule = outputInv.mayInventoryAddItemFunc;
                outputInv.mayInventoryAddItemFunc = null;
                try
                {
                    GraphUtils.TryAcceptAll(outputInv, item);
                }
                finally
                {
                    outputInv.mayInventoryAddItemFunc = prevRule;
                }
            }
            if (item.parentInventory == null)
            {
                GraphUtils.EmporiumTryAdd(item);
            }
        }

        public static void SanitizeStrayGuideNotes(params GameInventory[] nonNoteInventories)
        {
            if (nonNoteInventories == null)
            {
                return;
            }

            foreach (GameInventory inv in nonNoteInventories)
            {
                if (inv is GameSlotInventory slot)
                {
                    GameItem item = slot.childItem;
                    if (IsGuideNoteItem(item))
                    {
                        slot.Expel(item);
                        item.Destroy();
                    }
                }
                else if (inv is GameGridInventory grid && grid.childItems != null)
                {
                    for (int i = grid.childItems.Count - 1; i >= 0; i--)
                    {
                        GameItem item = grid.childItems[i];
                        if (IsGuideNoteItem(item))
                        {
                            grid.Expel(item);
                            item.Destroy();
                        }
                    }
                }
            }
        }

        private static bool IsGuideNoteItem(GameItem item)
        {
            return item != null && (item.identifier == "postit" || item.IsTag("MACHINE_MANUAL_TAG"));
        }

        private static readonly List<Action> RegisteredLoadCallbacks = new List<Action>();

        public static bool IsMachineAlive(GameItem machine)
        {
            if (machine == null)
            {
                return false;
            }
            if (machine is GameItemElement element)
            {
                return !element.IsDestroyed();
            }
            return true;
        }

        public static void BindOnGameLoadedLate(GameItem machine, Action handler)
        {
            if (machine == null || handler == null)
            {
                return;
            }
            Action wrapper = null;
            wrapper = () =>
            {
                if (!IsMachineAlive(machine))
                {
                    ModHook.OnGameLoadedLate -= wrapper;
                    RegisteredLoadCallbacks.Remove(wrapper);
                    return;
                }
                handler();
            };
            RegisteredLoadCallbacks.Add(wrapper);
            ModHook.OnGameLoadedLate += wrapper;
        }

        public static void ClearLoadCallbacks()
        {
            for (int i = 0; i < RegisteredLoadCallbacks.Count; i++)
            {
                ModHook.OnGameLoadedLate -= RegisteredLoadCallbacks[i];
            }
            RegisteredLoadCallbacks.Clear();
            AgingUpgrade.ClearSubscribers();
            CutterUpgrade.ClearSubscribers();
            AlloyUpgradeTrack.ClearAllSubscribers();
            Items.RelicProgrammableChipHelper.ClearRecipeSubscribers();
        }
    }
}
