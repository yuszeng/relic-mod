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
            GameGridInventory inputGrid = new GameGridInventory(6, 4);
            GameGridInventory outputGrid = new GameGridInventory(4, 3);
            GameSlotInventory noteSlot = new GameSlotInventory();
            MachineryText statusText = new MachineryText(null, 6, TMPro.HorizontalAlignmentOptions.Left, false).SetFillWidth(false);
            MachineryButton reforgeButton = new MachineryButton(LocUtil.Get("mech_btn_infuse", "地脉重铸"));

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.Panel(LocUtil.Get("mech_label_infuser_core", "重铸台核心"), coreSlot, "core"),
                MachineHelper.Panel(LocUtil.Get("mech_label_infuser_dew", "聚灵晶露"), dewSlot, "dew"),
                MachineHelper.Panel(LocUtil.Get("mech_label_reforger_input", "重铸原料"), inputGrid, "input"),
                MachineHelper.Panel(LocUtil.Get("mech_label_output", "输出"), outputGrid, "output"),
                MachineHelper.Panel(LocUtil.Get("mech_label_status", "状态"), statusText, "status"),
                MachineHelper.Panel(LocUtil.Get("mech_label_control", "操作"), reforgeButton, "control"),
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
            ModHook.OnGameLoadedLate += sanitizeAndRefresh;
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
            return item != null
                && GeneralHelper.IsItemOwned(item)
                && !item.IsTag("CONTAINER_TAG")
                && !item.IsGameItemType("MACHINE")
                && RelicStateHelper.IsRelic(item)
                && RelicStateHelper.IsAuthentic(item)
                && RelicCatalog.TryGetRelic(item.identifier, out _);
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
                && GetFirstThreeValidInputs().Count >= 3;
        }

        private List<GameItem> GetFirstThreeValidInputs()
        {
            var result = new List<GameItem>(3);
            List<GameItem> items = inputGrid?.childItems;
            if (items == null)
            {
                return result;
            }
            for (int i = 0; i < items.Count && result.Count < 3; i++)
            {
                if (LeylineInfuserMachine.IsValidInputRelic(items[i]))
                {
                    result.Add(items[i]);
                }
            }
            return result;
        }

        private static int GetItemScore(GameItem item, RelicDefinition def)
        {
            if (item == null || def == null)
            {
                return 1;
            }
            if (item.IsTag(RelicItemIds.TagUseCharges))
            {
                int maxCharges = RelicConsumableTargetHelper.GetMaxChargesForQuality(item, RelicStateHelper.GetQuality(item));
                int remaining = RelicConsumableTargetHelper.GetRemainingCharges(item, maxCharges);
                if (remaining < maxCharges)
                {
                    return 1;
                }
            }
            switch (def.Tier)
            {
                case RelicTier.Low: return 1;
                case RelicTier.Mid: return 2;
                case RelicTier.High: return 3;
                case RelicTier.Top: return 4;
                default: return 1;
            }
        }

        private static RelicQuality RollOutputQuality(RelicTier tier, bool perfectCore, bool forcePerfectHigh)
        {
            if (tier == RelicTier.Top)
            {
                return RelicQuality.Normal;
            }
            if (forcePerfectHigh)
            {
                return RelicQuality.Perfect;
            }
            if (perfectCore)
            {
                return UnityEngine.Random.Range(0, 100) < 45 ? RelicQuality.Perfect : RelicQuality.Normal;
            }

            RelicDropTable.GetQualityProbabilities(false, out int damagedPct, out int normalPct, out _);
            int roll = UnityEngine.Random.Range(0, 100);
            if (roll < damagedPct)
            {
                return RelicQuality.Damaged;
            }
            if (roll < damagedPct + normalPct)
            {
                return RelicQuality.Normal;
            }
            return RelicQuality.Perfect;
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
                if (def == null || def.Tier != targetTier)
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
                if (def != null && def.Tier == targetTier)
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
                List<GameItem> inputs = GetFirstThreeValidInputs();

                if (!LeylineInfuserMachine.IsValidCore(core)
                    || !LeylineInfuserMachine.IsValidDew(dew)
                    || inputs.Count < 3)
                {
                    AudioManager.Instance?.Play3("error");
                    RefreshStatus();
                    return;
                }

                int totalScore = 0;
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
                    totalScore += GetItemScore(inp, def);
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

                RelicTier outputTier;
                bool forcePerfectHigh = false;
                bool preferUncollectedTop = false;
                int initialAgingNights = 0;

                if (totalScore <= 4)
                {
                    outputTier = RelicTier.Mid;
                }
                else if (totalScore <= 7)
                {
                    outputTier = RelicTier.High;
                }
                else if (totalScore == 8)
                {
                    if (UnityEngine.Random.Range(0, 100) < 60)
                    {
                        outputTier = RelicTier.High;
                        forcePerfectHigh = true;
                    }
                    else
                    {
                        outputTier = RelicTier.Top;
                    }
                }
                else if (totalScore == 9)
                {
                    outputTier = RelicTier.Top;
                }
                else
                {
                    outputTier = RelicTier.Top;
                    preferUncollectedTop = true;
                    if (totalScore >= 12)
                    {
                        initialAgingNights = RelicStateHelper.MaxAgingNights;
                    }
                }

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

                RelicQuality outQuality = RollOutputQuality(outputTier, perfectCore, forcePerfectHigh);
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
                    StoreUIManager.Instance?.Notify(LocUtil.Format(
                        "msg_leyline_infuser_recharged_saved",
                        "地脉重铸成功！炼成「{0}」（完美核心共鸣，本次未消耗聚灵晶露）。",
                        outName));
                }
                else
                {
                    StoreUIManager.Instance?.Notify(LocUtil.Format(
                        "msg_leyline_infuser_recharged",
                        "地脉重铸成功！消耗 3 件遗物与 1 次晶露，炼成「{0}」！",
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
            List<GameItem> inputs = GetFirstThreeValidInputs();

            string header = LocUtil.Get(
                "machine_leyline_infuser_header",
                "免电 3 合 1 积分重铸（消耗前 3 件真品遗物与 1 次晶露）");

            if (!hasCore)
            {
                statusText.SetText(header + "\n" + LocUtil.Get("machine_leyline_infuser_nocore", "待机: 请放入真品「重铸台核心」"));
                return;
            }

            if (!hasDew)
            {
                statusText.SetText(header + "\n" + LocUtil.Get("machine_leyline_infuser_nodew", "待机: 请放入真品「古代聚灵晶露」"));
                return;
            }

            if (inputs.Count < 3)
            {
                statusText.SetText(header + "\n" + LocUtil.Format(
                    "machine_leyline_infuser_notarget",
                    "待机: 请至少放入 3 件真品遗物（当前 {0}/3）",
                    inputs.Count));
                return;
            }

            int score = 0;
            for (int i = 0; i < 3; i++)
            {
                if (RelicCatalog.TryGetRelic(inputs[i].identifier, out RelicDefinition def))
                {
                    score += GetItemScore(inputs[i], def);
                }
            }
            int dewCharges = RelicConsumableTargetHelper.GetRemainingCharges(dew);
            string coreNote = RelicStateHelper.GetQuality(core) == RelicQuality.Perfect
                ? LocUtil.Get("machine_leyline_infuser_perfect_core", "（完美核心加成中）")
                : string.Empty;

            statusText.SetText(header + "\n" + LocUtil.Format(
                "machine_leyline_infuser_ready",
                "就绪: 预计积分 {0} | 晶露剩余 {1} 次 {2}",
                score,
                dewCharges,
                coreNote));
        }
    }
}
