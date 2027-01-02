using System;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 异构复能机（3×3，双文明拼接成品，不自带能源，无模组槽）：
    /// - 电源槽：接入电网，仅在能源槽内的「涅槃雷火核」能量未满（&lt;3）过夜蓄能时耗电（固定 50 kJ/晚，回 +1 点；满载待机不耗电）。
    /// - 能源槽：仅接受「涅槃雷火核」（固定无品质，3 点能量池）。
    /// - 遗物槽：仅接受真品、可充能且当前次数未满的消耗类遗物（放入仿制品或满次物品时给出明确提示并拒绝触发）。
    /// - 点击按钮即时释放回溯脉冲：直接回满至当前品质上限并扣除能量点数（凡品 1 / 精良 2 / 珍稀与聚灵晶露 3 / 传世 3）。
    /// </summary>
    internal static class HeteroRechargerMachine
    {
        public const int Price = 900;

        public static GameItem Create()
        {
            GameSlotInventory batterySlot = new GameSlotInventory();
            GameSlotInventory coreSlot = new GameSlotInventory();
            GameSlotInventory targetSlot = new GameSlotInventory();
            GameSlotInventory noteSlot = new GameSlotInventory();
            MachineryText statusText = new MachineryText();
            MachineryButton rechargeButton = new MachineryButton(LocUtil.Get("mech_btn_hetero_recharge"));

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.PowerPanel(batterySlot),
                MachineHelper.Panel(LocUtil.Get("mech_label_hetero_core"), coreSlot, "core"),
                MachineHelper.Panel(LocUtil.Get("mech_label_hetero_target"), targetSlot, "target"),
                MachineHelper.Panel(LocUtil.Get("mech_label_status"), statusText, "status"),
                MachineHelper.Panel(LocUtil.Get("mech_label_control"), rechargeButton, "control"),
                MachineHelper.NotePanel(noteSlot));

            GameItem machine = RelicMachineCommon.CreateShell(
                RelicItemIds.HeteroRechargerMachine,
                "Items/items_furniture",
                "dna_manipulator",
                3,
                3,
                Price,
                window);

            MachineryHelper.InitMachinery(machine, RelicBalance.HeteroNightPowerDraw);
            MachineHelper.SetupBatterySlot(batterySlot, machine);
            machine.EnableTag("TURBO_BOOST_ELIGIBLE_TAG");

            coreSlot.mayInventoryAddItemFunc = (item, _) =>
                item != null && GeneralHelper.IsItemOwned(item) && HeteroRelicSystem.IsNirvanaCore(item);

            // 允许放入消耗类遗物，以便对仿制品或满次物品给出明确拒绝提示
            targetSlot.mayInventoryAddItemFunc = (item, _) =>
                item != null
                && GeneralHelper.IsItemOwned(item)
                && RelicConsumableTargetHelper.IsRechargeableConsumable(item);

            RelicMachineCommon.SetupGuideNote(machine, noteSlot, "mech_note_hetero_name", "mech_note_hetero_body");

            HeteroRechargerEngine engine = new HeteroRechargerEngine(machine, batterySlot, coreSlot, targetSlot, statusText);
            rechargeButton.SetCallback(engine.TryRechargeNow);
            RelicMachineCommon.BindStatusRefresh(engine.RefreshStatus, batterySlot, coreSlot, targetSlot);

            Action sanitizeAndRefresh = () =>
            {
                RelicMachineCommon.SanitizeStrayGuideNotes(coreSlot, targetSlot);
                if (coreSlot.childItem != null && HeteroRelicSystem.IsNirvanaCore(coreSlot.childItem))
                {
                    HeteroRelicSystem.SyncCoreStateAndSprite(coreSlot.childItem);
                }
                engine.RefreshStatus();
            };
            machine.onLoaded = (Action<GameItem>)Delegate.Combine(
                machine.onLoaded,
                (Action<GameItem>)(m =>
                {
                    m?.EnableTag("TURBO_BOOST_ELIGIBLE_TAG", skipValidate: true);
                    sanitizeAndRefresh();
                }));
            RelicMachineCommon.BindOnGameLoadedLate(machine, sanitizeAndRefresh);
            window.AddInventoryStateChangeAction(engine.RefreshStatus);
            machine.onCycleEndSlotItemFunc = (_, __, ___) => engine.RunCycle();

            engine.RefreshStatus();
            RelicMachineAnimator.SetActiveChecker(machine, () => engine.IsRecovering());
            return machine;
        }
    }

    internal sealed class HeteroRechargerEngine
    {
        private readonly GameItem machine;
        private readonly GameSlotInventory batterySlot;
        private readonly GameSlotInventory coreSlot;
        private readonly GameSlotInventory targetSlot;
        private readonly MachineryText statusText;

        public HeteroRechargerEngine(
            GameItem machine,
            GameSlotInventory batterySlot,
            GameSlotInventory coreSlot,
            GameSlotInventory targetSlot,
            MachineryText statusText)
        {
            this.machine = machine;
            this.batterySlot = batterySlot;
            this.coreSlot = coreSlot;
            this.targetSlot = targetSlot;
            this.statusText = statusText;
        }

        public bool IsRecovering()
        {
            GameItem core = coreSlot?.childItem;
            return core != null
                && HeteroRelicSystem.IsNirvanaCore(core)
                && !HeteroRelicSystem.IsCoreFull(core)
                && RelicMachineCommon.IsPowered(machine, batterySlot);
        }

        public void RunCycle()
        {
            try
            {
                if (machine == null)
                {
                    return;
                }
                GameItem core = coreSlot?.childItem;
                if (core == null || !HeteroRelicSystem.IsNirvanaCore(core) || HeteroRelicSystem.IsCoreFull(core))
                {
                    RefreshStatus();
                    return;
                }

                if (!RelicMachineCommon.TryDrawCyclePower(machine, batterySlot))
                {
                    RefreshStatus();
                    return;
                }

                bool completed = HeteroRelicSystem.AdvanceCoreEnergy(core);
                if (completed)
                {
                    AudioManager.Instance?.Play3("repair");
                    StoreUIManager.Instance?.Notify(LocUtil.Get("msg_nirvana_core_recovered"));
                }
                RefreshStatus();
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("HeteroRechargerEngine RunCycle failed: " + ex);
            }
        }

        public void TryRechargeNow()
        {
            try
            {
                GameItem core = coreSlot?.childItem;
                if (!HeteroRelicSystem.IsNirvanaCore(core))
                {
                    AudioManager.Instance?.Play3("error");
                    StoreUIManager.Instance?.Notify(LocUtil.Get("msg_hetero_no_core"));
                    RefreshStatus();
                    return;
                }

                GameItem target = targetSlot?.childItem;
                if (target == null || !RelicConsumableTargetHelper.IsRechargeableConsumable(target))
                {
                    AudioManager.Instance?.Play3("error");
                    StoreUIManager.Instance?.Notify(LocUtil.Get("msg_hetero_no_target"));
                    RefreshStatus();
                    return;
                }

                if (!RelicStateHelper.IsAuthentic(target))
                {
                    AudioManager.Instance?.Play3("error");
                    StoreUIManager.Instance?.Notify(LocUtil.Get("msg_hetero_reject_counterfeit"));
                    RefreshStatus();
                    return;
                }

                if (!RelicCatalog.TryGetRelic(target.identifier, out RelicDefinition def))
                {
                    AudioManager.Instance?.Play3("error");
                    RefreshStatus();
                    return;
                }

                RelicQuality quality = RelicStateHelper.GetQuality(target);
                int maxCharges = RelicConsumableTargetHelper.GetMaxChargesForQuality(target, quality);
                int curCharges = RelicConsumableTargetHelper.GetRemainingCharges(target, maxCharges);
                if (curCharges >= maxCharges)
                {
                    AudioManager.Instance?.Play3("error");
                    StoreUIManager.Instance?.Notify(LocUtil.Get("msg_hetero_reject_full"));
                    RefreshStatus();
                    return;
                }

                int cost = RelicBalance.GetHeteroEnergyCost(def);
                int curEnergy = HeteroRelicSystem.GetCoreEnergy(core);
                int maxEnergy = RelicBalance.HeteroCoreMaxEnergy;
                if (curEnergy <= 0)
                {
                    AudioManager.Instance?.Play3("error");
                    StoreUIManager.Instance?.Notify(LocUtil.Format("msg_hetero_core_depleted", null, curEnergy, maxEnergy));
                    RefreshStatus();
                    return;
                }
                if (curEnergy < cost)
                {
                    AudioManager.Instance?.Play3("error");
                    StoreUIManager.Instance?.Notify(LocUtil.Format("msg_hetero_insufficient_energy", null, cost, curEnergy, maxEnergy));
                    RefreshStatus();
                    return;
                }

                int nextCharges = maxCharges;

                target.ModifyTag(RelicItemIds.TagUseCharges, t => t.Enable().SetInt(nextCharges), skipValidate: true);
                target.unitValue = RelicConsumableTargetHelper.ComputeValueForCharges(def, nextCharges, maxCharges);
                target.SyncModifiedState();
                RelicConsumableTargetHelper.SyncDepletedVisual(target);

                HeteroRelicSystem.ConsumeCoreEnergy(core, cost);

                AudioManager.Instance?.Play3("repair");
                string targetName = LocUtil.Get($"item_{def.Id}_name", def.Id);
                StoreUIManager.Instance?.Notify(LocUtil.Format(
                    "msg_hetero_recharged",
                    null,
                    targetName,
                    nextCharges,
                    maxCharges,
                    cost,
                    HeteroRelicSystem.GetCoreEnergy(core),
                    maxEnergy));
                RefreshStatus();
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("HeteroRechargerEngine TryRechargeNow failed: " + ex);
            }
        }

        public void RefreshStatus()
        {
            if (statusText == null || machine == null)
            {
                return;
            }

            GameItem core = coreSlot?.childItem;
            string coreLine = HeteroRelicSystem.GetCoreStatusLine(core);
            bool hasCore = HeteroRelicSystem.IsNirvanaCore(core);
            bool isFull = hasCore && HeteroRelicSystem.IsCoreFull(core);
            bool powered = RelicMachineCommon.IsPowered(machine, batterySlot);
            string powerLine;
            if (isFull)
            {
                powerLine = LocUtil.Get("machine_hetero_power_idle");
            }
            else if (powered)
            {
                powerLine = LocUtil.Format("machine_hetero_power_ok", null, RelicBalance.HeteroNightPowerDraw);
            }
            else
            {
                powerLine = LocUtil.Get("machine_hetero_power_off");
            }

            GameItem target = targetSlot?.childItem;
            string targetLine;
            if (target == null)
            {
                targetLine = LocUtil.Get("machine_hetero_no_target");
            }
            else if (!RelicConsumableTargetHelper.IsRechargeableConsumable(target))
            {
                targetLine = LocUtil.Get("machine_hetero_invalid_target");
            }
            else if (!RelicStateHelper.IsAuthentic(target))
            {
                targetLine = LocUtil.Get("machine_hetero_counterfeit_target");
            }
            else if (RelicCatalog.TryGetRelic(target.identifier, out RelicDefinition def))
            {
                int maxCharges = RelicConsumableTargetHelper.GetMaxChargesForQuality(target, RelicStateHelper.GetQuality(target));
                int curCharges = RelicConsumableTargetHelper.GetRemainingCharges(target, maxCharges);
                string targetName = LocUtil.Get($"item_{def.Id}_name", def.Id);
                if (curCharges >= maxCharges)
                {
                    targetLine = LocUtil.Format("machine_hetero_full_target", null, targetName, curCharges, maxCharges);
                }
                else
                {
                    int cost = RelicBalance.GetHeteroEnergyCost(def);
                    int curEnergy = HeteroRelicSystem.GetCoreEnergy(core);
                    if (hasCore && curEnergy < cost)
                    {
                        targetLine = LocUtil.Format(
                            "machine_hetero_insufficient_target",
                            null,
                            targetName,
                            curCharges,
                            maxCharges,
                            maxCharges,
                            cost,
                            curEnergy,
                            RelicBalance.HeteroCoreMaxEnergy);
                    }
                    else
                    {
                        targetLine = LocUtil.Format("machine_hetero_ready_target", null, targetName, curCharges, maxCharges, maxCharges, cost);
                    }
                }
            }
            else
            {
                targetLine = LocUtil.Get("machine_hetero_no_target");
            }

            statusText.SetText(coreLine + "\n" + targetLine + "\n" + powerLine);
        }
    }
}
