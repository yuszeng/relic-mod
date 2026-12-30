using System;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 异构复能机（3×3，双文明拼接成品，不自带能源）：
    /// - 电源槽：接入电网，仅在能源槽内的「涅槃雷火核」处于枯竭态过夜蓄能时耗电（基础功耗 6，受原版效率模组影响；性能/质量模组不生效）。
    /// - 能源槽：仅接受「涅槃雷火核」。
    /// - 遗物槽：仅接受真品、可充能且当前次数未满的消耗类遗物（放入仿制品或满次物品时给出明确提示并拒绝触发）。
    /// - 点击按钮即时释放回溯脉冲：按目标遗物稀有度回复次数并使核心进入枯竭蓄能态（凡/精 3 天回满；珍稀 4 天 +1；传世 6 天 +1）。
    /// </summary>
    internal static class HeteroRechargerMachine
    {
        public const int Price = 900;

        public static GameItem Create()
        {
            GameSlotInventory batterySlot = new GameSlotInventory();
            GameGridInventory moduleGrid = new GameGridInventory(
                MachineHelper.DEFAULT_MODULE_BAY_CONFIG, MachineHelper.DEFAULT_MODULE_BAY_WIDTH);
            GameSlotInventory coreSlot = new GameSlotInventory();
            GameSlotInventory targetSlot = new GameSlotInventory();
            GameSlotInventory noteSlot = new GameSlotInventory();
            MachineryText statusText = new MachineryText();
            MachineryButton rechargeButton = new MachineryButton(LocUtil.Get("mech_btn_hetero_recharge"));

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.PowerPanel(batterySlot),
                MachineHelper.Panel(LocUtil.Get("mech_label_module"), moduleGrid, "module"),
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
            MachineHelper.SetupModuleBay(moduleGrid, machine, null, new[] { "MODULE_TYPE_UNIVERSAL" });
            machine.EnableTag(MachineHelper.STANDARD_MACHINE_TAG);
            machine.ModifyTag(MachineHelper.MODULE_UPGRADE_STAGE_INT, state => state.Enable().SetInt(0));

            coreSlot.mayInventoryAddItemFunc = (item, _) =>
                item != null && GeneralHelper.IsItemOwned(item) && HeteroRelicSystem.IsNirvanaCore(item);

            // 允许放入消耗类遗物，以便对仿制品或满次物品给出明确拒绝提示
            targetSlot.mayInventoryAddItemFunc = (item, _) =>
                item != null
                && GeneralHelper.IsItemOwned(item)
                && RelicConsumableTargetHelper.IsRechargeableConsumable(item);

            RelicMachineCommon.SetupGuideNote(machine, noteSlot, "mech_note_hetero_name", "mech_note_hetero_body");

            HeteroRechargerEngine engine = new HeteroRechargerEngine(machine, batterySlot, moduleGrid, coreSlot, targetSlot, statusText);
            rechargeButton.SetCallback(engine.TryRechargeNow);
            RelicMachineCommon.BindStatusRefresh(engine.RefreshStatus, batterySlot, moduleGrid, coreSlot, targetSlot);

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
                (Action<GameItem>)(_ => sanitizeAndRefresh()));
            ModHook.OnGameLoadedLate += sanitizeAndRefresh;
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
        private readonly GameGridInventory moduleGrid;
        private readonly GameSlotInventory coreSlot;
        private readonly GameSlotInventory targetSlot;
        private readonly MachineryText statusText;

        public HeteroRechargerEngine(
            GameItem machine,
            GameSlotInventory batterySlot,
            GameGridInventory moduleGrid,
            GameSlotInventory coreSlot,
            GameSlotInventory targetSlot,
            MachineryText statusText)
        {
            this.machine = machine;
            this.batterySlot = batterySlot;
            this.moduleGrid = moduleGrid;
            this.coreSlot = coreSlot;
            this.targetSlot = targetSlot;
            this.statusText = statusText;
        }

        public bool IsRecovering()
        {
            GameItem core = coreSlot?.childItem;
            return HeteroRelicSystem.IsCoreDepleted(core) && RelicMachineCommon.IsPowered(machine, batterySlot);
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
                if (!HeteroRelicSystem.IsCoreDepleted(core))
                {
                    RefreshStatus();
                    return;
                }

                // 仅允许效率模组减耗，性能和质量模组不加速蓄能也不改变回复量
                ModuleHelper.ApplyBasicModuleEffect(moduleGrid, machine, machine);
                if (!RelicMachineCommon.TryDrawCyclePower(machine, batterySlot))
                {
                    RefreshStatus();
                    return;
                }

                MachineHelper.OnMachineActioned(machine, moduleGrid);
                bool completed = HeteroRelicSystem.AdvanceCoreRecovery(core);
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
                if (HeteroRelicSystem.IsCoreDepleted(core))
                {
                    AudioManager.Instance?.Play3("error");
                    StoreUIManager.Instance?.Notify(LocUtil.Format(
                        "msg_hetero_core_depleted",
                        null,
                        HeteroRelicSystem.GetCoreChargeDays(core),
                        HeteroRelicSystem.GetCoreTargetDays(core)));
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

                int nextCharges;
                if (def.Tier == RelicTier.Low || def.Tier == RelicTier.Mid)
                {
                    nextCharges = maxCharges;
                }
                else
                {
                    nextCharges = Math.Min(maxCharges, curCharges + 1);
                }

                int cooldownDays = RelicBalance.GetHeteroCooldownDays(def.Tier);

                target.ModifyTag(RelicItemIds.TagUseCharges, t => t.Enable().SetInt(nextCharges), skipValidate: true);
                target.unitValue = RelicConsumableTargetHelper.ComputeValueForCharges(def, nextCharges, maxCharges);
                target.SyncModifiedState();
                RelicConsumableTargetHelper.SyncDepletedVisual(target);

                HeteroRelicSystem.DepleteCore(core, cooldownDays);

                AudioManager.Instance?.Play3("repair");
                string targetName = LocUtil.Get($"item_{def.Id}_name", def.Id);
                StoreUIManager.Instance?.Notify(LocUtil.Format(
                    "msg_hetero_recharged",
                    null,
                    targetName,
                    nextCharges,
                    maxCharges,
                    cooldownDays));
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
            string powerLine = RelicMachineCommon.IsPowered(machine, batterySlot)
                ? LocUtil.Get("machine_hetero_power_ok")
                : LocUtil.Get("machine_hetero_power_off");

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
                    int cooldown = RelicBalance.GetHeteroCooldownDays(def.Tier);
                    int nextCharges = (def.Tier == RelicTier.Low || def.Tier == RelicTier.Mid)
                        ? maxCharges
                        : Math.Min(maxCharges, curCharges + 1);
                    targetLine = LocUtil.Format("machine_hetero_ready_target", null, targetName, curCharges, maxCharges, nextCharges, maxCharges, cooldown);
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
