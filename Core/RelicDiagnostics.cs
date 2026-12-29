using System;
using System.Collections.Generic;
using System.Text;
using RelicArchive.Items;
using RelicArchive.Story;
using RelicArchive.Supply;
using UnityEngine;

namespace RelicArchive.Core
{
    /// <summary>
    /// 零权限诊断信息收集与剪贴板导出（绑定在《旧时代遗物指南》最后一页按钮）：
    /// - 不触发 network / files / process 等任何 ModScanner 高危权限；
    /// - 仅在内存中缓存最近的相关错误/异常日志，并通过 GUIUtility.systemCopyBuffer 复制。
    /// </summary>
    internal static class RelicDiagnostics
    {
        private const int MaxLogEntries = 20;
        private const string GuideBookSuffix = ":guide_relic";
        private const string CopyActionId = "copy_diagnostics";

        private static readonly List<string> RecentErrors = new List<string>();
        private static bool installed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            RecentErrors.Clear();
            installed = false;
        }

        public static void Install()
        {
            if (installed)
            {
                return;
            }
            installed = true;
            Application.logMessageReceived += OnLogMessageReceived;
            ModHook.OnPaperOpened += OnPaperOpened;
        }

        public static void Uninstall()
        {
            if (!installed)
            {
                return;
            }
            installed = false;
            Application.logMessageReceived -= OnLogMessageReceived;
            ModHook.OnPaperOpened -= OnPaperOpened;
        }

        private static void OnLogMessageReceived(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)
            {
                return;
            }
            if (string.IsNullOrEmpty(condition))
            {
                return;
            }

            if (!IsRelevantError(condition, stackTrace))
            {
                return;
            }

            string firstLine = condition.Replace("\r", " ").Replace("\n", " ");
            if (firstLine.Length > 260)
            {
                firstLine = firstLine.Substring(0, 260) + "...";
            }

            string entry = $"[{type}] {firstLine}";
            lock (RecentErrors)
            {
                if (RecentErrors.Count >= MaxLogEntries)
                {
                    RecentErrors.RemoveAt(0);
                }
                RecentErrors.Add(entry);
            }
        }

        private static bool IsRelevantError(string condition, string stackTrace)
        {
            string combined = string.IsNullOrEmpty(stackTrace) ? condition : (condition + "\n" + stackTrace);
            return combined.IndexOf("RelicArchive", StringComparison.OrdinalIgnoreCase) >= 0
                || combined.IndexOf("relic_archive", StringComparison.OrdinalIgnoreCase) >= 0
                || combined.IndexOf("旧时代遗物", StringComparison.Ordinal) >= 0
                || combined.IndexOf("ItemConditionList", StringComparison.Ordinal) >= 0
                || combined.IndexOf("ModLoader", StringComparison.Ordinal) >= 0
                || combined.IndexOf("invalid operation handle", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void OnPaperOpened(string fullId, PaperUI ui)
        {
            if (ui == null || string.IsNullOrEmpty(fullId))
            {
                return;
            }
            if (string.Equals(fullId, "guide_relic", StringComparison.OrdinalIgnoreCase)
                || fullId.EndsWith(GuideBookSuffix, StringComparison.OrdinalIgnoreCase))
            {
                ui.OnAction(CopyActionId, CopyToClipboard);
            }
        }

        public static void CopyToClipboard()
        {
            try
            {
                string report = BuildReport();
                GUIUtility.systemCopyBuffer = report;
                StoreUIManager.Instance?.Notify(LocUtil.Get(
                    "msg_diagnostics_copied",
                    "诊断信息已复制到剪贴板，可直接粘贴反馈！"));
                ModContext.Log?.Log("Diagnostics report copied to clipboard.");
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicDiagnostics.CopyToClipboard failed: " + ex);
            }
        }

        public static string BuildReport()
        {
            StringBuilder sb = new StringBuilder();
            string modVer = ModContext.Manifest != null ? ModContext.Manifest.ModVersion : "unknown";
            sb.AppendLine("=== RelicArchive Diagnostics ===");
            sb.AppendLine($"Mod: {ModContext.ModId} v{modVer}");
            sb.AppendLine($"Game: v{Application.version} | Lang: {Application.systemLanguage}");

            if (StoreStation.Instance != null)
            {
                sb.AppendLine($"Day: {StoreStation.Instance.dayCounter}");
            }

            if (PlayerStore.Instance != null)
            {
                sb.AppendLine(
                    "MachinesOwned: "
                    + $"cutter={PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.CutterMachine)}, "
                    + $"refurbish={PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.RefurbishMachine)}, "
                    + $"aging={PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.AgingMachine)}, "
                    + $"fabricator={PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.FabricatorMachine)}, "
                    + $"packer={PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.BatteryPackerMachine)}, "
                    + $"infuser={PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.LeylineInfuserMachine)}");
            }

            sb.AppendLine(
                "Flags: "
                + $"restoration={RelicQuestState.IsRestorationUnlocked()}, "
                + $"packer={RelicQuestState.IsBatteryPackerUnlocked()}, "
                + $"infuser={RelicQuestState.IsLeylineInfuserUnlocked()}, "
                + $"swapStage={SwapDiceStory.GetStage()}, "
                + $"stoneBroker={RelicStoneBrokerService.HasUnlock()}/{RelicStoneBrokerService.HasVipUpgrade()}, "
                + $"brokerVisits={RelicSaveData.GetInt("stone_broker_visit_count", 0)}, "
                + $"brokerPending={RelicSaveData.GetBool("stone_broker_pending", false)}");

            if (ModLoader.Mods != null)
            {
                sb.AppendLine("EnabledMods:");
                for (int i = 0; i < ModLoader.Mods.Count; i++)
                {
                    LoadedMod mod = ModLoader.Mods[i];
                    if (mod == null || !mod.IsEnabled || mod.Manifest == null)
                    {
                        continue;
                    }
                    sb.AppendLine($"- {mod.Manifest.ID} v{mod.Manifest.ModVersion} ({mod.Source})");
                }
            }

            sb.AppendLine("RecentErrors:");
            lock (RecentErrors)
            {
                if (RecentErrors.Count == 0)
                {
                    sb.AppendLine("- (none captured)");
                }
                else
                {
                    for (int i = 0; i < RecentErrors.Count; i++)
                    {
                        sb.AppendLine("- " + RecentErrors[i]);
                    }
                }
            }

            return sb.ToString();
        }
    }
}
