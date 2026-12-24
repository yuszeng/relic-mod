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
            var inventories = new[]
            {
                EmporiumEntry.Instance.backInvinvElement,
                EmporiumEntry.Instance.frontInvinvElement,
                EmporiumEntry.Instance.backInvinvElementCounter,
            };
            foreach (var inv in inventories)
            {
                if (inv?.childItems == null)
                {
                    continue;
                }
                foreach (GameItem item in inv.childItems)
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
            Action<Dialogue> onChosen)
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
            parent.AddChoice(icon, choiceLabel, string.Empty, replyNode, () => onChosen?.Invoke(replyNode));
        }

        public static void EndWithShop(Dialogue node, StoreClient client, Action beforeIntroduce = null)
        {
            node.SetEndAction(delegate
            {
                beforeIntroduce?.Invoke();
                client.OnIntroduced();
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
                GraphUtils.EmporiumTryAdd(item);
            }
        }
    }
}
