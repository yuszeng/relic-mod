using System;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Machines
{
    /// <summary>
    /// 古代地脉注能仪（伊芙琳追加解锁）：
    /// - 规格 3×3，售价 1100，无需电网、无模组槽。
    /// - 核心槽：放入真品「注能台核心」（不消耗）。
    /// - 晶露槽：放入真品「古代聚灵晶露」（每次注能消耗 1 次次数）。
    /// - 待注能槽：单格仅接受已拥有、真品、未满耐久的 5 种功能消耗品遗物：
    ///   古代地脉罗盘 / 古代幻光魔膏 / 古代低温催化剂 / 古代陈化晶砂 / 古代地脉火药。
    /// - 点击「注入灵力」按钮立刻消耗 1 次聚灵晶露，为待注能遗物增加耐久（+1 次，火药 +20 次，同步恢复 unitValue）。
    /// </summary>
    internal static class LeylineInfuserMachine
    {
        public const int Price = 1100;

        public static GameItem Create()
        {
            GameSlotInventory coreSlot = new GameSlotInventory();
            GameSlotInventory dewSlot = new GameSlotInventory();
            GameSlotInventory targetSlot = new GameSlotInventory();
            GameSlotInventory noteSlot = new GameSlotInventory();
            MachineryText statusText = new MachineryText(null, 6, TMPro.HorizontalAlignmentOptions.Left, false).SetFillWidth(false);
            MachineryButton infuseButton = new MachineryButton(LocUtil.Get("mech_btn_infuse", "注入灵力"));

            PixelWindow window = MachineHelper.CreateMachineryWindow(true,
                MachineHelper.Panel(LocUtil.Get("mech_label_infuser_core", "注能台核心"), coreSlot, "core"),
                MachineHelper.Panel(LocUtil.Get("mech_label_infuser_dew", "聚灵晶露"), dewSlot, "dew"),
                MachineHelper.Panel(LocUtil.Get("mech_label_infuser_target", "待注能遗物"), targetSlot, "target"),
                MachineHelper.Panel(LocUtil.Get("mech_label_status", "状态"), statusText, "status"),
                MachineHelper.Panel(LocUtil.Get("mech_label_control", "操作"), infuseButton, "control"),
                MachineHelper.NotePanel(noteSlot));

            GameItem machine = RelicMachineCommon.CreateShell(
                RelicItemIds.LeylineInfuserMachine,
                "Items/items_furniture",
                "dna_manipulator",
                3,
                3,
                Price,
                window);

            coreSlot.mayInventoryAddItemFunc = (item, _) =>
                IsValidCore(item);

            dewSlot.mayInventoryAddItemFunc = (item, _) =>
                IsValidDew(item);

            targetSlot.mayInventoryAddItemFunc = (item, _) =>
                RelicConsumableTargetHelper.CanRechargeBySpiritDew(item);

            RelicMachineCommon.SetupGuideNote(machine, noteSlot, "mech_note_leyline_infuser_name", "mech_note_leyline_infuser_body");

            LeylineInfuserEngine engine = new LeylineInfuserEngine(machine, coreSlot, dewSlot, targetSlot, statusText);
            infuseButton.SetCallback(engine.TryInfuseNow);
            RelicMachineCommon.BindStatusRefresh(engine.RefreshStatus, coreSlot, dewSlot, targetSlot);
            Action sanitizeAndRefresh = () =>
            {
                RelicMachineCommon.SanitizeStrayGuideNotes(coreSlot, dewSlot, targetSlot);
                if (dewSlot.childItem != null
                    && RelicConsumableTargetHelper.CanRechargeBySpiritDew(dewSlot.childItem)
                    && targetSlot.childItem == null)
                {
                    GameItem migrated = dewSlot.childItem;
                    dewSlot.Expel(migrated);
                    if (GraphUtils.TryAcceptAll(targetSlot, migrated) <= 0)
                    {
                        GraphUtils.EmporiumTryAdd(migrated);
                    }
                }
                engine.RefreshStatus();
            };
            machine.onLoaded = (Action<GameItem>)Delegate.Combine(
                machine.onLoaded,
                (Action<GameItem>)(_ => sanitizeAndRefresh()));
            ModHook.OnGameLoadedLate += sanitizeAndRefresh;
            window.AddInventoryStateChangeAction(engine.RefreshStatus);

            engine.RefreshStatus();
            RelicMachineAnimator.SetActiveChecker(machine, () => engine.CanAnimate());
            return machine;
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
    }

    internal sealed class LeylineInfuserEngine
    {
        private readonly GameItem machine;
        private readonly GameSlotInventory coreSlot;
        private readonly GameSlotInventory dewSlot;
        private readonly GameSlotInventory targetSlot;
        private readonly MachineryText statusText;

        public LeylineInfuserEngine(
            GameItem machine,
            GameSlotInventory coreSlot,
            GameSlotInventory dewSlot,
            GameSlotInventory targetSlot,
            MachineryText statusText)
        {
            this.machine = machine;
            this.coreSlot = coreSlot;
            this.dewSlot = dewSlot;
            this.targetSlot = targetSlot;
            this.statusText = statusText;
        }

        public bool CanAnimate()
        {
            return LeylineInfuserMachine.IsValidCore(coreSlot?.childItem)
                && LeylineInfuserMachine.IsValidDew(dewSlot?.childItem)
                && RelicConsumableTargetHelper.CanRechargeBySpiritDew(targetSlot?.childItem);
        }

        public void TryInfuseNow()
        {
            try
            {
                if (machine == null)
                {
                    return;
                }

                GameItem core = coreSlot?.childItem;
                GameItem dew = dewSlot?.childItem;
                GameItem target = targetSlot?.childItem;

                if (!LeylineInfuserMachine.IsValidCore(core))
                {
                    AudioManager.Instance?.Play3("error");
                    RefreshStatus();
                    return;
                }
                if (!LeylineInfuserMachine.IsValidDew(dew))
                {
                    AudioManager.Instance?.Play3("error");
                    RefreshStatus();
                    return;
                }
                if (!RelicConsumableTargetHelper.CanRechargeBySpiritDew(target))
                {
                    AudioManager.Instance?.Play3("error");
                    RefreshStatus();
                    return;
                }

                int restored = RelicConsumableTargetHelper.RechargeConsumableRelic(target);
                if (restored <= 0)
                {
                    AudioManager.Instance?.Play3("error");
                    RefreshStatus();
                    return;
                }

                RelicConsumableTargetHelper.ConsumeCharge(dew);
                AudioManager.Instance?.Play3("repair");
                StoreUIManager.Instance?.Notify(LocUtil.Format(
                    "msg_leyline_infuser_recharged",
                    "古代地脉注能仪消耗 1 次聚灵晶露，为「{0}」立刻恢复了 +{1} 次耐久！",
                    target.name,
                    restored));
                RefreshStatus();
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("LeylineInfuserEngine TryInfuseNow failed: " + ex);
            }
        }

        public void RefreshStatus()
        {
            if (statusText == null || machine == null)
            {
                return;
            }

            bool hasCore = LeylineInfuserMachine.IsValidCore(coreSlot?.childItem);
            GameItem dew = dewSlot?.childItem;
            bool hasDew = LeylineInfuserMachine.IsValidDew(dew);
            GameItem target = targetSlot?.childItem;

            string header = LocUtil.Get(
                "machine_leyline_infuser_header",
                "免电即时注能: 消耗 1 次聚灵晶露 (+1 次耐久 / 火药 +20)");

            if (!hasCore)
            {
                statusText.SetText(header + "\n" + LocUtil.Get("machine_leyline_infuser_nocore", "待机: 请放入真品「注能台核心」"));
                return;
            }

            if (!hasDew)
            {
                statusText.SetText(header + "\n" + LocUtil.Get("machine_leyline_infuser_nodew", "待机: 请放入真品「古代聚灵晶露」"));
                return;
            }

            if (target == null)
            {
                statusText.SetText(header + "\n" + LocUtil.Get("machine_leyline_infuser_notarget", "待机: 请放入未满耐久的可补能真品遗物"));
                return;
            }

            if (!RelicConsumableTargetHelper.CanRechargeBySpiritDew(target))
            {
                statusText.SetText(header + "\n" + LocUtil.Get("machine_leyline_infuser_full", "已满耐久: 请取出该遗物"));
                return;
            }

            int dewCharges = RelicConsumableTargetHelper.GetRemainingCharges(dew);
            statusText.SetText(header + "\n" + LocUtil.Format(
                "machine_leyline_infuser_ready",
                "就绪: 点击「注入灵力」立刻充能（晶露剩余 {0} 次）",
                dewCharges));
        }
    }
}
