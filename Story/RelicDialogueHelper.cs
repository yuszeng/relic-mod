using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RelicArchive.Core;

namespace RelicArchive.Story
{
    /// <summary>
    /// 剧情与 NPC 对话通用工具：集中处理物品检索消耗、分支挂载、店铺开张/离店等复用逻辑。
    /// </summary>
    internal static class RelicDialogueHelper
    {
        private static readonly ConditionalWeakTable<Dialogue, object> WrongItemDialogues =
            new ConditionalWeakTable<Dialogue, object>();

        private static readonly object Marker = new object();
        private static int itemPlacementDialogueDepth;
        private static bool startingApproach;

        public static void InstallPatches(Harmony harmony)
        {
            if (harmony == null)
            {
                return;
            }

            MethodInfo startDialogue = AccessTools.Method(
                typeof(DialogUIManager),
                nameof(DialogUIManager.StartDialogue),
                new[] { typeof(Dialogue), typeof(bool) });
            if (startDialogue != null)
            {
                harmony.Patch(
                    startDialogue,
                    prefix: new HarmonyMethod(typeof(RelicDialogueHelper), nameof(StartDialoguePrefix)));
            }

            MethodInfo startApproach = AccessTools.Method(typeof(StoreClientMono), nameof(StoreClientMono.StartApprochingStore));
            if (startApproach != null)
            {
                harmony.Patch(
                    startApproach,
                    prefix: new HarmonyMethod(typeof(RelicDialogueHelper), nameof(StartApproachPrefix)),
                    finalizer: new HarmonyMethod(typeof(RelicDialogueHelper), nameof(StartApproachFinalizer)));
            }

            MethodInfo onArrived = AccessTools.Method(typeof(StoreClientMono), nameof(StoreClientMono.OnArrived));
            if (onArrived != null)
            {
                harmony.Patch(
                    onArrived,
                    prefix: new HarmonyMethod(typeof(RelicDialogueHelper), nameof(OnClientArrivedPrefix)));
            }

            MethodInfo startMainDialogue = AccessTools.Method(typeof(StoreClient), nameof(StoreClient.StartMainDialogue));
            if (startMainDialogue != null)
            {
                harmony.Patch(
                    startMainDialogue,
                    prefix: new HarmonyMethod(typeof(RelicDialogueHelper), nameof(StartMainDialoguePrefix)));
            }

            HarmonyMethod enterPlacement = new HarmonyMethod(typeof(RelicDialogueHelper), nameof(EnterItemPlacementDialogue));
            HarmonyMethod exitPlacement = new HarmonyMethod(typeof(RelicDialogueHelper), nameof(ExitItemPlacementDialogue));

            PatchPlacementScope(
                harmony,
                AccessTools.Method(typeof(PlayerStore), nameof(PlayerStore.PlacedItemForSelling), new[] { typeof(GameItem) }),
                enterPlacement,
                exitPlacement);
            PatchPlacementScope(
                harmony,
                AccessTools.Method(typeof(StoreClient), nameof(StoreClient.ClientExposeFeature), new[] { typeof(GameItem) }),
                enterPlacement,
                exitPlacement);
            PatchPlacementScope(
                harmony,
                AccessTools.Method(typeof(StoreClient), "TrySayRemoveFilterLine", new[] { typeof(GameItem) }),
                enterPlacement,
                exitPlacement);
        }

        private static void PatchPlacementScope(Harmony harmony, MethodInfo target, HarmonyMethod prefix, HarmonyMethod finalizer)
        {
            if (target != null)
            {
                harmony.Patch(target, prefix: prefix, finalizer: finalizer);
            }
        }

        private static void EnterItemPlacementDialogue()
        {
            itemPlacementDialogueDepth++;
        }

        private static void ExitItemPlacementDialogue()
        {
            if (itemPlacementDialogueDepth > 0)
            {
                itemPlacementDialogueDepth--;
            }
        }

        private static void StartApproachPrefix()
        {
            startingApproach = true;
        }

        private static void StartApproachFinalizer()
        {
            startingApproach = false;
        }

        /// <summary>
        /// 防止 StoreClientMono.StartApprochingStore 在重置 DOTweenPath 期间因 walkingIn 已置 true
        /// 同步误触 OnArrived，导致客人还没走到柜台就提前进入主对话。
        /// </summary>
        private static bool OnClientArrivedPrefix()
        {
            if (startingApproach)
            {
                ModContext.Log?.Log("Blocked spurious OnArrived during StartApprochingStore.");
                return false;
            }

            return true;
        }

        /// <summary>
        /// 防止 OnNextClientArrived 的 0.25s 延迟协程在前一位客人已离店或被替换后仍弹出旧主对话；
        /// 若在移动中或未到店时触发，记录完整诊断现场以便排查。
        /// </summary>
        private static bool StartMainDialoguePrefix(StoreClient __instance)
        {
            if (__instance == null || PlayerStore.Instance == null)
            {
                return true;
            }

            try
            {
                StoreClient current = PlayerStore.Instance.currentClientInstance?.GetClientBlueprint();
                if (!ReferenceEquals(__instance, current))
                {
                    ModContext.Log?.Log($"Blocked stale StartMainDialogue for '{__instance.identifier}' (current='{current?.identifier ?? "null"}').");
                    return false;
                }

                bool isOutside = MapUIManager.Instance != null && MapUIManager.Instance.isOutside;
                bool moving = StoreClientMono.Instance != null && StoreClientMono.Instance.IsMoving();
                if (!isOutside && (!PlayerStore.Instance.isClientArrived || moving))
                {
                    ModContext.Log?.Log($"[Diag] StartMainDialogue fired early for '{__instance.identifier}': isClientArrived={PlayerStore.Instance.isClientArrived}, isMoving={moving}");
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicDialogueHelper StartMainDialoguePrefix failed: " + ex);
            }

            return true;
        }

        /// <summary>
        /// 当前是否正处于不可被临时交易/对质提示打断的剧情对话中。
        /// 仅在屏幕上存在未结束的 currentDialog 时才需要保护；对话已播完清空（currentDialog == null）时不再拦截。
        /// </summary>
        public static bool IsStoryDialogueProtected()
        {
            return IsStoryDialogueProtected(DialogUIManager.Instance, PlayerStore.Instance?.currentClientInstance?.GetClientBlueprint());
        }

        private static bool IsStoryDialogueProtected(DialogUIManager manager, StoreClient bp)
        {
            Dialogue current = manager?.currentDialog;
            if (current == null)
            {
                return false;
            }

            if (bp != null && !bp.dismissable)
            {
                return true;
            }

            return HasPendingStoryChain(current);
        }

        /// <summary>
        /// 防止在顾客尚未进入可交易/可遣散状态，或当前剧情对话链仍有分支与回调未完成时，
        /// 柜台摆上物品触发的临时提示对话（摆错物品、摆对物品、识破瑕疵、拒收违禁品/已买物品/带滤芯水瓶等）
        /// 将主线对话直接冲掉，导致对话消失、无法遣散且队列有重要人物时无法关门软锁。
        /// </summary>
        private static bool StartDialoguePrefix(DialogUIManager __instance, Dialogue dialogue, bool forcedStart)
        {
            if (forcedStart || dialogue == null || __instance == null)
            {
                return true;
            }

            try
            {
                StoreClient bp = PlayerStore.Instance?.currentClientInstance?.GetClientBlueprint();
                bool isTradePrompt = itemPlacementDialogueDepth > 0
                    || WrongItemDialogues.TryGetValue(dialogue, out _)
                    || (bp != null && (ReferenceEquals(dialogue, bp.placedWrongItemWhenSellingToDialogue)
                        || ReferenceEquals(dialogue, bp.placeRightItemWhenSellingToDialogue)));
                if (!isTradePrompt)
                {
                    return true;
                }

                if (IsStoryDialogueProtected(__instance, bp))
                {
                    return false;
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicDialogueHelper StartDialoguePrefix failed: " + ex);
            }

            return true;
        }

        private static bool HasPendingStoryChain(Dialogue dialogue)
        {
            int guard = 0;
            for (Dialogue node = dialogue; node != null && guard < 64; node = node.nextDialogue, guard++)
            {
                if (node.choices != null && node.choices.Count > 0)
                {
                    return true;
                }
                if (node != dialogue && node.startAction != null)
                {
                    return true;
                }
                if (node.endAction != null && !node.isEndActionExecuted)
                {
                    return true;
                }
            }
            return false;
        }
        public static GameItem FindEmporiumItem(Func<GameItem, bool> predicate)
        {
            if (EmporiumEntry.Instance == null || predicate == null)
            {
                return null;
            }
            var allItems = EmporiumEntry.Instance.GetAllOwnedItems();
            if (allItems != null)
            {
                foreach (GameItem item in allItems)
                {
                    if (item != null && predicate(item))
                    {
                        return item;
                    }
                }
            }
            return null;
        }

        public static bool HasCash(int amount)
        {
            return PlayerStore.Instance != null && PlayerStore.Instance.GetCash() >= amount;
        }

        public static void SpendCash(int amount)
        {
            PlayerStore.Instance?.PayMoney(amount, playRegisterSound: true);
        }

        public static void GrantCash(int amount)
        {
            PlayerStore.Instance?.PayMoney(-amount, playRegisterSound: true);
        }

        public static Dialogue CreatePlayerNode(string text)
        {
            return new Dialogue().SetText("PLAYER", text);
        }

        public static Dialogue ChainLines(Dialogue start, string speaker, params string[] lines)
        {
            if (start == null || lines == null || lines.Length == 0)
            {
                return start;
            }
            Dialogue current = start;
            for (int i = 0; i < lines.Length; i++)
            {
                if (i == 0)
                {
                    current.SetText(speaker, lines[i]);
                }
                else
                {
                    current = current.NextDialogue().SetText(speaker, lines[i]);
                }
            }
            return current;
        }

        public static void AddBranch(
            Dialogue parent,
            string iconItemId,
            string choiceLabel,
            string playerSpeech,
            Action<Dialogue> onChosen,
            Func<bool> choiceEnabled = null)
        {
            if (parent == null)
            {
                return;
            }
            Dialogue replyNode = CreatePlayerNode(playerSpeech);
            GameItem icon = !string.IsNullOrEmpty(iconItemId) ? DirectoryMaster.Item(iconItemId) : null;
            if (icon == null)
            {
                icon = DirectoryMaster.Item("postit");
            }
            parent.AddChoice(icon, choiceLabel, string.Empty, replyNode, () => onChosen?.Invoke(replyNode), choiceEnabled);
        }

        public static void EndWithShop(Dialogue node, StoreClient client, Action beforeIntroduce = null)
        {
            node.SetEndAction(delegate
            {
                beforeIntroduce?.Invoke();
                if (client != null)
                {
                    client.dismissable = true;
                    client.OnIntroduced();
                }
            });
        }

        public static void EndWithLeave(Dialogue node)
        {
            node.SetEndAction(delegate
            {
                DialogUIManager.Instance?.CurrentClientLeave();
            });
        }

        public static void SetCustomTradeDialogues(
            StoreClient client,
            string speaker,
            string[] acceptDealLines,
            string[] allDoneLines,
            string wrongItemLine = null)
        {
            if (client == null)
            {
                return;
            }

            if (acceptDealLines != null && acceptDealLines.Length > 0)
            {
                client.acceptDealDialogue = ChainLines(new Dialogue(), speaker, acceptDealLines);
            }

            if (allDoneLines != null && allDoneLines.Length > 0)
            {
                Dialogue doneStart = new Dialogue();
                Dialogue doneTail = ChainLines(doneStart, speaker, allDoneLines);
                doneTail.SetEndAction(delegate
                {
                    PlayerStore.Instance?.DismissCurrentClient(callNextWhenPossible: false);
                });
                client.allDoneDialogue = doneStart;
            }

            if (!string.IsNullOrEmpty(wrongItemLine))
            {
                Dialogue wrongDlg = new Dialogue().SetText(speaker, wrongItemLine);
                WrongItemDialogues.Add(wrongDlg, Marker);
                client.placedWrongItemWhenSellingToDialogue = wrongDlg;
            }
        }

        public static void GiveDirectItemOrEmporium(string itemId)
        {
            if (PlayerStore.Instance == null)
            {
                return;
            }
            GameItem item = DirectoryMaster.Item(itemId);
            if (item != null)
            {
                GeneralHelper.SetItemOwned(item, true);
                GraphUtils.EmporiumTryAdd(item);
            }
        }

        /// <summary>
        /// 仿照原版 NPC 赠礼逻辑：优先放到前柜台桌面上（owned=true），柜台满时再回退到店铺库存。
        /// </summary>
        public static void GiveItemOnTableOrEmporium(string itemId)
        {
            if (PlayerStore.Instance == null || string.IsNullOrEmpty(itemId))
            {
                return;
            }
            GameItem item = DirectoryMaster.Item(itemId);
            if (item == null)
            {
                return;
            }
            GiveItemOnTableOrEmporium(item, itemId);
        }

        public static void GiveItemOnTableOrEmporium(GameItem item, string fallbackItemId = null)
        {
            if (PlayerStore.Instance == null || item == null)
            {
                return;
            }
            bool isOutside = MapUIManager.Instance != null && MapUIManager.Instance.isOutside;
            if (!isOutside &&
                EmporiumEntry.Instance != null &&
                EmporiumEntry.Instance.frontInvinvElement != null &&
                EmporiumEntry.Instance.frontInvinvElement.CanTakeAnything())
            {
                if (PlayerStore.Instance.TryAddDirectSellingItemToTable(item, isOwend: true))
                {
                    return;
                }
                if (!string.IsNullOrEmpty(fallbackItemId))
                {
                    item = DirectoryMaster.Item(fallbackItemId);
                }
                else
                {
                    return;
                }
            }
            if (item != null)
            {
                GeneralHelper.SetItemOwned(item, true);
                GraphUtils.EmporiumTryAdd(item);
            }
        }
    }
}
