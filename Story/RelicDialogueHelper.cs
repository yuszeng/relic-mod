using System;

namespace RelicArchive.Story
{
    /// <summary>
    /// 剧情与 NPC 对话通用工具：集中处理物品检索消耗、分支挂载、店铺开张/离店等复用逻辑。
    /// </summary>
    internal static class RelicDialogueHelper
    {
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
                client.placedWrongItemWhenSellingToDialogue = new Dialogue().SetText(speaker, wrongItemLine);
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
