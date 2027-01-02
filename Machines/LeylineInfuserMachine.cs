using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 古代地脉重铸仪（原注能仪，底层 ID 保持不变以兼容旧存档）：
    /// - 规格 3×3，售价 1100，免电网、无模组槽、即时按钮触发。
    /// - 核心槽：常驻真品「重铸台核心」（不消耗；完美品质提升产出品质并有 35% 概率不消耗晶露）。
    /// - 晶露槽：真品「古代聚灵晶露」（每次重铸消耗 1 次）。
    /// - 原料仓（6×4）：放入至少 3 件已拥有真品常规遗物（每次固定取前 3 件消耗）。
    /// - 输出槽（4×3，只读）：存放重铸产出的新遗物，若满则掉回店铺仓库。
    /// </summary>
    internal static class LeylineInfuserMachine
    {
        public const int Price = 1100;
        private static readonly ConditionalWeakTable<GameItem, GameSlotInventory> CoreSlots =
            new ConditionalWeakTable<GameItem, GameSlotInventory>();

        public static GameItem Create()
        {
            GameSlotInventory coreSlot = new GameSlotInventory();
            GameSlotInventory dewSlot = new GameSlotInventory();
            GameGridInventory inputGrid = new GameGridInventory(8, 5);
            GameGridInventory outputGrid = new GameGridInventory(6, 4);
            GameSlotInventory noteSlot = new GameSlotInventory();
            MachineryText statusText = new MachineryText();
            MachineryButton reforgeButton = new MachineryButton(LocUtil.Get("mech_btn_infuse"));

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.Panel(LocUtil.Get("mech_label_infuser_core"), coreSlot, "core"),
                MachineHelper.Panel(LocUtil.Get("mech_label_infuser_dew"), dewSlot, "dew"),
                MachineHelper.Panel(LocUtil.Get("mech_label_reforger_input"), inputGrid, "input"),
                MachineHelper.Panel(LocUtil.Get("mech_label_output"), outputGrid, "output"),
                MachineHelper.Panel(LocUtil.Get("mech_label_status"), statusText, "status"),
                MachineHelper.Panel(LocUtil.Get("mech_label_control"), reforgeButton, "control"),
                MachineHelper.NotePanel(noteSlot));

            GameItem machine = RelicMachineCommon.CreateShell(
                RelicItemIds.LeylineInfuserMachine,
                "Items/items_furniture",
                "dna_manipulator",
                3,
                3,
                Price,
                window);

            CoreSlots.Add(machine, coreSlot);

            coreSlot.mayInventoryAddItemFunc = (item, _) => IsValidCore(item);
            dewSlot.mayInventoryAddItemFunc = (item, _) => IsValidDew(item);

            ContainerHelper.AllowOnlyOwnedItemsExcludeContainers(inputGrid);
            Func<GameItem, GameInventory, bool> prevInputRule = inputGrid.mayInventoryAddItemFunc;
            inputGrid.mayInventoryAddItemFunc = (item, inv) =>
                IsValidInputRelic(item) && (prevInputRule == null || prevInputRule(item, inv));
            RelicMachineCommon.RefuseTurboBoosters(inputGrid);

            outputGrid.mayInventoryAddItemFunc = (_, __) => false;

            RelicMachineCommon.SetupGuideNote(machine, noteSlot, "mech_note_leyline_infuser_name", "mech_note_leyline_infuser_body");

            LeylineInfuserEngine engine = new LeylineInfuserEngine(machine, coreSlot, dewSlot, inputGrid, outputGrid, statusText);
            reforgeButton.SetCallback(engine.TryReforgeNow);
            RelicMachineCommon.BindStatusRefresh(engine.RefreshStatus, coreSlot, dewSlot, inputGrid, outputGrid);
            Action sanitizeAndRefresh = () =>
            {
                RelicMachineCommon.SanitizeStrayGuideNotes(coreSlot, dewSlot, inputGrid, outputGrid);
                engine.RefreshStatus();
            };
            machine.onLoaded = (Action<GameItem>)Delegate.Combine(
                machine.onLoaded,
                (Action<GameItem>)(_ => sanitizeAndRefresh()));
            RelicMachineCommon.BindOnGameLoadedLate(machine, sanitizeAndRefresh);
            window.AddInventoryStateChangeAction(engine.RefreshStatus);

            engine.RefreshStatus();
            RelicMachineAnimator.SetActiveChecker(machine, () => engine.CanReforge());
            return machine;
        }

        public static bool PreinstallCore(GameItem machine, RelicQuality quality = RelicQuality.Normal)
        {
            if (machine == null || !CoreSlots.TryGetValue(machine, out GameSlotInventory coreSlot) || coreSlot == null)
            {
                return false;
            }
            if (coreSlot.childItem != null)
            {
                return true;
            }
            GameItem core = ItemSpawner.Spawn(RelicItemIds.EarthInfusionConduit);
            if (core == null)
            {
                return false;
            }
            GeneralHelper.SetItemOwned(core, true);
            if (RelicCatalog.TryGetRelic(RelicItemIds.EarthInfusionConduit, out RelicDefinition def))
            {
                RelicQuality safeQuality = quality == RelicQuality.Counterfeit ? RelicQuality.Normal : quality;
                RelicStateHelper.ApplyState(core, def, safeQuality, 0);
            }
            if (GraphUtils.TryAcceptAll(coreSlot, core) <= 0)
            {
                GraphUtils.EmporiumTryAdd(core);
                return false;
            }
            return true;
        }

        public static bool IsValidCore(GameItem item)
        {
            return item != null
                && GeneralHelper.IsItemOwned(item)
                && item.identifier == RelicItemIds.EarthInfusionConduit
                && RelicStateHelper.IsAuthentic(item);
        }

        public static bool IsValidDew(GameItem item)
        {
            return item != null
                && GeneralHelper.IsItemOwned(item)
                && item.identifier == RelicItemIds.EarthSpiritDew
                && RelicStateHelper.IsAuthentic(item)
                && RelicConsumableTargetHelper.GetRemainingCharges(item) > 0;
        }

        public static bool IsValidInputRelic(GameItem item)
        {
            if (item == null
                || !GeneralHelper.IsItemOwned(item)
                || item.IsTag("CONTAINER_TAG")
                || item.IsGameItemType("MACHINE")
                || !RelicStateHelper.IsRelic(item)
                || !RelicStateHelper.IsAuthentic(item)
                || !RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition inputDef)
                || inputDef.BrokerExclusive)
            {
                return false;
            }
            if (item.IsTag(RelicItemIds.TagUseCharges))
            {
                int maxCharges = RelicConsumableTargetHelper.GetMaxChargesForQuality(item, RelicStateHelper.GetQuality(item));
                if (RelicConsumableTargetHelper.GetRemainingCharges(item, maxCharges) < maxCharges)
                {
                    return false;
                }
            }
            return true;
        }
    }

    internal sealed class LeylineInfuserEngine
    {
        private readonly GameItem machine;
        private readonly GameSlotInventory coreSlot;
        private readonly GameSlotInventory dewSlot;
        private readonly GameGridInventory inputGrid;
        private readonly GameGridInventory outputGrid;
        private readonly MachineryText statusText;

        public LeylineInfuserEngine(
            GameItem machine,
            GameSlotInventory coreSlot,
            GameSlotInventory dewSlot,
            GameGridInventory inputGrid,
            GameGridInventory outputGrid,
            MachineryText statusText)
        {
            this.machine = machine;
            this.coreSlot = coreSlot;
            this.dewSlot = dewSlot;
            this.inputGrid = inputGrid;
            this.outputGrid = outputGrid;
            this.statusText = statusText;
        }

        public bool CanReforge()
        {
            return LeylineInfuserMachine.IsValidCore(coreSlot?.childItem)
                && LeylineInfuserMachine.IsValidDew(dewSlot?.childItem)
                && HasThreeSameTierInputs();
        }

        private bool HasThreeSameTierInputs()
        {
            List<GameItem> items = inputGrid?.childItems;
            if (items == null || items.Count < 3)
            {
                return false;
            }

            int low = 0;
            int mid = 0;
            int high = 0;
            int top = 0;
            for (int i = 0; i < items.Count; i++)
            {
                GameItem item = items[i];
                if (!LeylineInfuserMachine.IsValidInputRelic(item)
                    || !RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition def))
                {
                    continue;
                }
                switch (def.Tier)
                {
                    case RelicTier.Low:
                        if (++low >= 3) return true;
                        break;
                    case RelicTier.Mid:
                        if (++mid >= 3) return true;
                        break;
                    case RelicTier.High:
                        if (++high >= 3) return true;
                        break;
                    case RelicTier.Top:
                        if (++top >= 3) return true;
                        break;
                }
            }
            return false;
        }

        private List<GameItem> FindThreeSameTierInputs(out RelicTier matchedTier)
        {
            matchedTier = RelicTier.Low;
            List<GameItem> items = inputGrid?.childItems;
            if (items == null)
            {
                return new List<GameItem>();
            }

            var buckets = new Dictionary<RelicTier, List<GameItem>>();
            for (int i = 0; i < items.Count; i++)
            {
                GameItem item = items[i];
                if (!LeylineInfuserMachine.IsValidInputRelic(item)
                    || !RelicCatalog.TryGetRelic(item.identifier, out RelicDefinition def))
                {
                    continue;
                }
                if (!buckets.TryGetValue(def.Tier, out List<GameItem> list))
                {
                    list = new List<GameItem>(3);
                    buckets[def.Tier] = list;
                }
                if (list.Count < 3)
                {
                    list.Add(item);
                    if (list.Count == 3)
                    {
                        matchedTier = def.Tier;
                        return list;
                    }
                }
            }

            return new List<GameItem>();
        }

        private static RelicTier GetOutputTierForInput(RelicTier inputTier)
        {
            switch (inputTier)
            {
                case RelicTier.Low: return RelicTier.Mid;
                case RelicTier.Mid: return RelicTier.High;
                case RelicTier.High: return RelicTier.Top;
                case RelicTier.Top: return RelicTier.Top;
                default: return RelicTier.Mid;
            }
        }

        private static string GetTierDisplayName(RelicTier tier)
        {
            switch (tier)
            {
                case RelicTier.Low: return LocUtil.Get("tier_low");
                case RelicTier.Mid: return LocUtil.Get("tier_mid");
                case RelicTier.High: return LocUtil.Get("tier_high");
                case RelicTier.Top: return LocUtil.Get("tier_top");
                default: return LocUtil.Get("tier_low");
            }
        }

        private static RelicQuality RollOutputQuality(RelicTier outputTier, List<GameItem> inputs)
        {
            if (outputTier == RelicTier.Top || inputs == null || inputs.Count < 3)
            {
                return RelicQuality.Normal;
            }

            int[] ranks = new int[3];
            for (int i = 0; i < 3; i++)
            {
                RelicQuality q = RelicStateHelper.GetQuality(inputs[i]);
                ranks[i] = q == RelicQuality.Perfect ? 2 : (q == RelicQuality.Normal ? 1 : 0);
            }
            Array.Sort(ranks);
            int median = ranks[1];
            return median == 2 ? RelicQuality.Perfect : (median == 1 ? RelicQuality.Normal : RelicQuality.Damaged);
        }

        private static RelicDefinition PickOutputDefinition(
            RelicTier targetTier,
            RelicCategory? lockedCategory,
            HashSet<string> excludedIds,
            bool preferUncollectedTop)
        {
            var primary = new List<RelicDefinition>();
            var fallbackNoExclude = new List<RelicDefinition>();
            var fallbackAnyCat = new List<RelicDefinition>();

            foreach (RelicDefinition def in RelicCatalog.Relics)
            {
                if (def == null || def.BrokerExclusive || def.Tier != targetTier)
                {
                    continue;
                }
                bool matchCat = !lockedCategory.HasValue || def.Category == lockedCategory.Value;
                bool notExcluded = !excludedIds.Contains(def.Id);

                if (matchCat && notExcluded)
                {
                    primary.Add(def);
                }
                if (matchCat)
                {
                    fallbackNoExclude.Add(def);
                }
                if (notExcluded)
                {
                    fallbackAnyCat.Add(def);
                }
            }

            if (preferUncollectedTop)
            {
                var uncollectedPrimary = primary.FindAll(d => !RelicCollectionTracker.IsUnlocked(d.Id));
                if (uncollectedPrimary.Count > 0)
                {
                    return uncollectedPrimary[UnityEngine.Random.Range(0, uncollectedPrimary.Count)];
                }
                var uncollectedAny = fallbackAnyCat.FindAll(d => !RelicCollectionTracker.IsUnlocked(d.Id));
                if (uncollectedAny.Count > 0)
                {
                    return uncollectedAny[UnityEngine.Random.Range(0, uncollectedAny.Count)];
                }
            }

            if (primary.Count > 0)
            {
                return primary[UnityEngine.Random.Range(0, primary.Count)];
            }
            if (fallbackAnyCat.Count > 0)
            {
                return fallbackAnyCat[UnityEngine.Random.Range(0, fallbackAnyCat.Count)];
            }
            if (fallbackNoExclude.Count > 0)
            {
                return fallbackNoExclude[UnityEngine.Random.Range(0, fallbackNoExclude.Count)];
            }

            var lastResort = new List<RelicDefinition>();
            foreach (RelicDefinition def in RelicCatalog.Relics)
            {
                if (def != null && !def.BrokerExclusive && def.Tier == targetTier)
                {
                    lastResort.Add(def);
                }
            }
            return lastResort.Count > 0 ? lastResort[UnityEngine.Random.Range(0, lastResort.Count)] : null;
        }

        public void TryReforgeNow()
        {
            try
            {
                if (machine == null)
                {
                    return;
                }

                GameItem core = coreSlot?.childItem;
                GameItem dew = dewSlot?.childItem;
                List<GameItem> inputs = FindThreeSameTierInputs(out RelicTier matchedTier);

                if (!LeylineInfuserMachine.IsValidCore(core)
                    || !LeylineInfuserMachine.IsValidDew(dew)
                    || inputs.Count < 3)
                {
                    AudioManager.Instance?.Play3("error");
                    RefreshStatus();
                    return;
                }

                int iceCount = 0;
                int earthCount = 0;
                var excludedIds = new HashSet<string>();

                for (int i = 0; i < 3; i++)
                {
                    GameItem inp = inputs[i];
                    if (!RelicCatalog.TryGetRelic(inp.identifier, out RelicDefinition def))
                    {
                        continue;
                    }
                    excludedIds.Add(def.Id);
                    if (def.Category == RelicCategory.TechIce)
                    {
                        iceCount++;
                    }
                    else if (def.Category == RelicCategory.HistoryEarth)
                    {
                        earthCount++;
                    }
                }

                RelicCategory? lockedCategory = null;
                if (iceCount >= 2)
                {
                    lockedCategory = RelicCategory.TechIce;
                }
                else if (earthCount >= 2)
                {
                    lockedCategory = RelicCategory.HistoryEarth;
                }

                RelicTier outputTier = GetOutputTierForInput(matchedTier);
                bool preferUncollectedTop = matchedTier == RelicTier.Top;
                int initialAgingNights = matchedTier == RelicTier.Top ? RelicStateHelper.DefaultAgingNights : 0;

                bool perfectCore = RelicStateHelper.GetQuality(core) == RelicQuality.Perfect;
                RelicDefinition picked = PickOutputDefinition(outputTier, lockedCategory, excludedIds, preferUncollectedTop);
                if (picked == null)
                {
                    AudioManager.Instance?.Play3("error");
                    RefreshStatus();
                    return;
                }

                // 消耗前 3 件原料
                for (int i = 0; i < 3; i++)
                {
                    GameItem inp = inputs[i];
                    inputGrid?.Expel(inp);
                    inp.Destroy();
                }

                // 完美核心有 35% 概率不消耗聚灵晶露
                bool savedDew = perfectCore && UnityEngine.Random.Range(0, 100) < 35;
                if (!savedDew)
                {
                    RelicConsumableTargetHelper.ConsumeCharge(dew);
                }

                RelicQuality outQuality = RollOutputQuality(outputTier, inputs);
                GameItem spawned = ItemSpawner.Spawn(picked.Id);
                if (spawned != null)
                {
                    GeneralHelper.SetItemOwned(spawned, true);
                    if (spawned.IsTag(RelicItemIds.TagUseCharges))
                    {
                        int maxCharges = RelicConsumableTargetHelper.GetMaxChargesForQuality(spawned, outQuality);
                        RelicConsumableTargetHelper.InitCharges(spawned, maxCharges);
                        initialAgingNights = 0;
                    }
                    RelicStateHelper.ApplyState(spawned, picked, outQuality, initialAgingNights);
                    RelicCollectionTracker.MarkUnlocked(picked.Id);
                    RelicMachineCommon.PlaceInOutputOrInventory(outputGrid, spawned);
                }

                AudioManager.Instance?.Play3("repair");
                string outName = LocUtil.Get($"item_{picked.Id}_name", picked.Id);
                if (savedDew)
                {
                    StoreUIManager.Instance?.Notify(LocUtil.Format("msg_leyline_infuser_recharged_saved", null,
                        outName));
                }
                else
                {
                    StoreUIManager.Instance?.Notify(LocUtil.Format("msg_leyline_infuser_recharged", null,
                        outName));
                }
                RefreshStatus();
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("LeylineInfuserEngine TryReforgeNow failed: " + ex);
            }
        }

        public void RefreshStatus()
        {
            if (statusText == null || machine == null)
            {
                return;
            }

            GameItem core = coreSlot?.childItem;
            bool hasCore = LeylineInfuserMachine.IsValidCore(core);
            GameItem dew = dewSlot?.childItem;
            bool hasDew = LeylineInfuserMachine.IsValidDew(dew);
            List<GameItem> inputs = FindThreeSameTierInputs(out RelicTier matchedTier);

            if (!hasCore)
            {
                statusText.SetText(LocUtil.Get("machine_leyline_infuser_nocore"));
                return;
            }

            if (!hasDew)
            {
                statusText.SetText(LocUtil.Get("machine_leyline_infuser_nodew"));
                return;
            }

            if (inputs.Count < 3)
            {
                statusText.SetText(LocUtil.Get("machine_leyline_infuser_notarget"));
                return;
            }

            RelicTier outputTier = GetOutputTierForInput(matchedTier);
            int dewCharges = RelicConsumableTargetHelper.GetRemainingCharges(dew);
            string coreNote = RelicStateHelper.GetQuality(core) == RelicQuality.Perfect
                ? LocUtil.Get("machine_leyline_infuser_perfect_core")
                : string.Empty;

            statusText.SetText(LocUtil.Format("machine_leyline_infuser_ready", null,
                GetTierDisplayName(matchedTier),
                GetTierDisplayName(outputTier),
                dewCharges,
                coreNote));
        }
    }
}
