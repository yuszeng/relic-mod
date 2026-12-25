using System;
using System.Collections.Generic;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;

namespace RelicArchive.Story
{
    /// <summary>
    /// 柜台「开窗赌石 / 代切掉包」剧情线：
    /// - 委托人通过封存块裂缝辨认出目标遗物与原本品质，拜托店主用切开机代切，约定 2 天后取货。
    /// - 取货时：玩家可老实交付真品（收手工费）、用伪装过标签的低品质真品/仿品掉包（收手工费，后续概率触发索赔/扣声望）、或坦白切坏按 80% 赔偿。
    /// </summary>
    internal static class RelicConsignStory
    {
        public const string OfferClientId = "relic_consign_offer";
        public const string ReturnClientId = "relic_consign_return";
        public const string FollowupClientId = "relic_consign_followup";

        private const string StatusKey = "consign_status"; // 0=空闲, 1=待交付, 2=欺骗后待回访
        private const string TargetIdKey = "consign_target_id";
        private const string ExpectedQualityKey = "consign_expected_quality";
        private const string DueDayKey = "consign_due_day";
        private const string CheatDueDayKey = "consign_cheat_due_day";
        private const string CooldownDayKey = "consign_cooldown_day";
        private const string VisitDayKey = "consign_visit_day";
        private const string IsUpperKey = "consign_is_upper";
        private const string SpriteNameKey = "consign_sprite_name";

        public static void RegisterClientFactories()
        {
            if (StoreClientListDict.storeClientDict == null)
            {
                return;
            }
            StoreClientListDict.storeClientDict[OfferClientId] = CreateOfferClient;
            StoreClientListDict.storeClientDict[ReturnClientId] = CreateReturnClient;
            StoreClientListDict.storeClientDict[FollowupClientId] = CreateFollowupClient;
        }

        public static void TrySpawnVisitor(StoreClientManager manager, int day)
        {
            if (manager == null || RelicSaveData.GetInt(VisitDayKey, -1) == day)
            {
                return;
            }

            int status = RelicSaveData.GetInt(StatusKey, 0);
            if (status == 1)
            {
                int dueDay = RelicSaveData.GetInt(DueDayKey, day + 2);
                if (day >= dueDay)
                {
                    RelicSaveData.SetInt(VisitDayKey, day);
                    manager.TryAddClient(CreateReturnClient(), noDuplicate: true);
                }
                return;
            }

            if (status == 2)
            {
                int cheatDueDay = RelicSaveData.GetInt(CheatDueDayKey, day + 2);
                if (day >= cheatDueDay)
                {
                    if (UnityEngine.Random.Range(0, 100) < 50)
                    {
                        RelicSaveData.SetInt(VisitDayKey, day);
                        manager.TryAddClient(CreateFollowupClient(), noDuplicate: true);
                    }
                    else
                    {
                        RelicSaveData.SetInt(StatusKey, 0);
                        RelicSaveData.SetInt(CooldownDayKey, day + 2);
                    }
                }
                return;
            }

            int cooldownDay = RelicSaveData.GetInt(CooldownDayKey, 3);
            if (day < cooldownDay)
            {
                return;
            }

            if (PlayerStore.Instance == null || !PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.CutterMachine))
            {
                return;
            }

            if (UnityEngine.Random.Range(0, 100) < 35)
            {
                RelicSaveData.SetInt(VisitDayKey, day);
                manager.TryAddClient(CreateOfferClient(), noDuplicate: true);
            }
        }

        public static StoreClient CreateOfferClient()
        {
            string name = LocUtil.Get("npc_relic_consign_name", "开窗赌石客");
            bool isUpper = UnityEngine.Random.Range(0, 100) < 50;
            string spriteName = isUpper
                ? SpriteDict.GetRandomUpperSpriteName()
                : SpriteDict.GetRandomLowerLevelSpriteName();
            RelicSaveData.SetBool(IsUpperKey, isUpper);
            RelicSaveData.SetString(SpriteNameKey, spriteName);
            StoreClient client = CreateShell(OfferClientId, name, isUpper, spriteName);

            RelicDefinition targetDef = RollConsignTarget();
            RelicQuality expectedQuality = UnityEngine.Random.Range(0, 100) < 35
                ? RelicQuality.Perfect
                : RelicQuality.Normal;

            string targetName = LocUtil.Get($"item_{targetDef.Id}_name", targetDef.Id);
            string qualityLabel = RelicStateHelper.GetQualityDisplay(expectedQuality);
            int expectedValue = ComputeExpectedValue(targetDef, expectedQuality);
            int fee = Math.Max(80, (int)Math.Round(expectedValue * 0.30, MidpointRounding.AwayFromZero));
            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Get("consign_offer_1", "老板，听说你店里有台「遗物切开机」，能把封存块完整剖开？"),
                LocUtil.Format("consign_offer_2", "我手里这块封存块已经裂开一道缝了，找人照过——里面封着的是一件「{0}」，成色还是「{1}」的！", targetName, qualityLabel),
                LocUtil.Format("consign_offer_3", "我自己硬砸肯定会切坏，不如拜托你代切？过两天我来取货，成了给你 {0} 信用点手工费；万一切坏了，你按原件价值的 80% 赔我就行。", fee));

            string acceptText = LocUtil.Format("consign_choice_accept", "接下代切委托（两天后取货，手工费 {0}）", fee);
            RelicDialogueHelper.AddBranch(tail, "$", acceptText, acceptText, acceptNode =>
            {
                string blockId = targetDef.Category == RelicCategory.TechIce
                    ? RelicItemIds.IceBlock3
                    : RelicItemIds.EarthBlock3;
                GameItem block = ItemSpawner.Spawn(blockId);
                if (block != null)
                {
                    block.ModifyTag("TAG_CONSIGN_TARGET_ID", t => t.Enable().SetString(targetDef.Id), skipValidate: true);
                    block.ModifyTag("TAG_CONSIGN_TARGET_QUALITY", t => t.Enable().SetInt((int)expectedQuality), skipValidate: true);
                    block.unitValue = 0;
                    GraphUtils.EmporiumTryAdd(block);
                }

                RelicSaveData.SetInt(StatusKey, 1);
                RelicSaveData.SetString(TargetIdKey, targetDef.Id);
                RelicSaveData.SetInt(ExpectedQualityKey, (int)expectedQuality);
                RelicSaveData.SetInt(DueDayKey, day + 2);

                RelicDialogueHelper.EndWithLeave(
                    acceptNode.NextDialogue().SetText(
                        name,
                        LocUtil.Get("consign_accept_reply", "痛快！封存块已经放你仓库了，两天后我准时过来验货取件。")));
            });

            string declineText = LocUtil.Get("consign_choice_decline", "风险太大，暂不接单");
            RelicDialogueHelper.AddBranch(tail, null, declineText, declineText, declineNode =>
            {
                RelicSaveData.SetInt(CooldownDayKey, day + 2);
                RelicDialogueHelper.EndWithLeave(
                    declineNode.NextDialogue().SetText(
                        name,
                        LocUtil.Get("consign_decline_reply", "行吧，那我再另找别家试试。")));
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        public static StoreClient CreateReturnClient()
        {
            string name = LocUtil.Get("npc_relic_consign_name", "开窗赌石客");
            bool isUpper = RelicSaveData.GetBool(IsUpperKey, false);
            string spriteName = RelicSaveData.GetString(SpriteNameKey, string.Empty);
            StoreClient client = CreateShell(ReturnClientId, name, isUpper, spriteName);

            string targetId = RelicSaveData.GetString(TargetIdKey, string.Empty);
            RelicQuality expectedQuality = RelicSaveData.GetInt(ExpectedQualityKey, (int)RelicQuality.Normal) == (int)RelicQuality.Perfect
                ? RelicQuality.Perfect
                : RelicQuality.Normal;

            if (!RelicCatalog.TryGetRelic(targetId, out RelicDefinition targetDef))
            {
                RelicSaveData.SetInt(StatusKey, 0);
                RelicDialogueHelper.EndWithLeave(
                    client.mainDialogue.SetText(name, "算了，那笔代切的事先作罢吧。"));
                client.AddBasicDialog();
                client.CompleteClientCreation(false);
                return client;
            }

            string targetName = LocUtil.Get($"item_{targetDef.Id}_name", targetDef.Id);
            string qualityLabel = RelicStateHelper.GetQualityDisplay(expectedQuality);
            int expectedValue = ComputeExpectedValue(targetDef, expectedQuality);
            int fee = Math.Max(80, (int)Math.Round(expectedValue * 0.30, MidpointRounding.AwayFromZero));
            int compensation = Math.Max(100, (int)Math.Round(expectedValue * 0.80, MidpointRounding.AwayFromZero));
            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Format("consign_return_1", "老板，约定取货的日子到了！我那件「{0}」（{1}）切得怎么样了？", targetName, qualityLabel));

            GameItem honestItem = FindHonestMatch(targetId, expectedQuality);
            GameItem cheatItem = FindCheatMatch(targetId, expectedQuality);

            if (honestItem != null)
            {
                string honestBtn = LocUtil.Format("consign_choice_honest", "老实交付真品「{0}」（收手工费 {1}）", targetName, fee);
                RelicDialogueHelper.AddBranch(tail, "$", honestBtn, honestBtn, node =>
                {
                    honestItem.Destroy();
                    RelicDialogueHelper.GrantCash(fee);
                    RelicSaveData.SetInt(StatusKey, 0);
                    RelicSaveData.SetInt(CooldownDayKey, day + 3);
                    RelicDialogueHelper.EndWithLeave(
                        node.NextDialogue().SetText(
                            name,
                            LocUtil.Format("consign_honest_reply", "成色一点没损！真不愧是专业作坊，这 {0} 信用点手工费请收好，以后有好料还找你！", fee)));
                });
            }

            if (cheatItem != null)
            {
                string cheatBtn = LocUtil.Format("consign_choice_cheat", "用贴好标签的伪装「{0}」掉包交付（收手工费 {1}）", targetName, fee);
                RelicDialogueHelper.AddBranch(tail, "$", cheatBtn, cheatBtn, node =>
                {
                    cheatItem.Destroy();
                    RelicDialogueHelper.GrantCash(fee);
                    RelicSaveData.SetInt(StatusKey, 2);
                    RelicSaveData.SetInt(CheatDueDayKey, day + 1);
                    RelicDialogueHelper.EndWithLeave(
                        node.NextDialogue().SetText(
                            name,
                            LocUtil.Format("consign_cheat_reply", "看着确实是「{0}」的品相，谢啦老板！{1} 信用点手工费放柜台上了，我先拿去出手。", qualityLabel, fee)));
                });
            }

            string brokenBtn = LocUtil.Format("consign_choice_broken", "坦白切坏了，按 80% 赔偿（-{0} 信用点）", compensation);
            RelicDialogueHelper.AddBranch(tail, null, brokenBtn, brokenBtn, node =>
            {
                if (!RelicDialogueHelper.HasCash(compensation))
                {
                    RelicSaveData.SetInt(DueDayKey, day + 1);
                    RelicDialogueHelper.EndWithLeave(
                        node.NextDialogue().SetText(
                            name,
                            LocUtil.Format("consign_broken_no_cash", "切坏了还不赔偿？你手头现金不够 {0} 信用点，明天我再来找你结账！", compensation)));
                    return;
                }

                RelicDialogueHelper.SpendCash(compensation);
                RelicSaveData.SetInt(StatusKey, 0);
                RelicSaveData.SetInt(CooldownDayKey, day + 3);
                RelicDialogueHelper.EndWithLeave(
                    node.NextDialogue().SetText(
                        name,
                        LocUtil.Format("consign_broken_reply", "唉，算我倒霉……这 {0} 信用点赔偿我收下了，下次可得小心点。", compensation)));
            });

            string delayBtn = LocUtil.Get("consign_choice_delay", "还没切好，再宽限两天");
            RelicDialogueHelper.AddBranch(tail, "postit", delayBtn, delayBtn, node =>
            {
                RelicSaveData.SetInt(DueDayKey, day + 2);
                RelicDialogueHelper.EndWithLeave(
                    node.NextDialogue().SetText(
                        name,
                        LocUtil.Get("consign_delay_reply", "行，那我两天后再来一趟，别给我拖太久啊。")));
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        public static StoreClient CreateFollowupClient()
        {
            string name = LocUtil.Get("npc_relic_consign_name", "开窗赌石客");
            bool isUpper = RelicSaveData.GetBool(IsUpperKey, false);
            string spriteName = RelicSaveData.GetString(SpriteNameKey, string.Empty);
            StoreClient client = CreateShell(FollowupClientId, name, isUpper, spriteName);

            string targetId = RelicSaveData.GetString(TargetIdKey, string.Empty);
            RelicQuality expectedQuality = RelicSaveData.GetInt(ExpectedQualityKey, (int)RelicQuality.Normal) == (int)RelicQuality.Perfect
                ? RelicQuality.Perfect
                : RelicQuality.Normal;
            int expectedValue = RelicCatalog.TryGetRelic(targetId, out RelicDefinition def)
                ? ComputeExpectedValue(def, expectedQuality)
                : 300;
            string targetName = LocUtil.Get($"item_{targetId}_name", targetId);
            int penalty = Math.Max(150, expectedValue);
            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;

            Dialogue tail = RelicDialogueHelper.ChainLines(
                client.mainDialogue,
                name,
                LocUtil.Format("consign_followup_1", "老板！你上次交给我那件「{0}」根本不对劲！", targetName),
                LocUtil.Format("consign_followup_2", "我拿去给带鉴定机的行家一照，居然是拿假标签或仿制品糊弄我的！今天你必须赔我 {0} 信用点！", penalty));

            string payBtn = LocUtil.Format("consign_choice_pay_penalty", "赔钱息事宁人（-{0} 信用点）", penalty);
            RelicDialogueHelper.AddBranch(tail, "$", payBtn, payBtn, node =>
            {
                int actualPay = Math.Min(PlayerStore.Instance != null ? PlayerStore.Instance.GetCash() : 0, penalty);
                if (actualPay > 0)
                {
                    RelicDialogueHelper.SpendCash(actualPay);
                }
                RelicSaveData.SetInt(StatusKey, 0);
                RelicSaveData.SetInt(CooldownDayKey, day + 4);
                RelicDialogueHelper.EndWithLeave(
                    node.NextDialogue().SetText(
                        name,
                        LocUtil.Get("consign_pay_penalty_reply", "算你识相！这笔账两清了，以后好自为之。")));
            });

            string refuseBtn = LocUtil.Get("consign_choice_refuse_penalty", "拒不承认，赶他出门（降低声望）");
            RelicDialogueHelper.AddBranch(tail, null, refuseBtn, refuseBtn, node =>
            {
                string factionId = isUpper ? StoreReputation.FACTION_UPPER_LEVEL : StoreReputation.FACTION_LOWER_LEVEL;
                StoreReputation.ModReputation(factionId, -15, notify: true);
                RelicSaveData.SetInt(StatusKey, 0);
                RelicSaveData.SetInt(CooldownDayKey, day + 5);
                RelicDialogueHelper.EndWithLeave(
                    node.NextDialogue().SetText(
                        name,
                        LocUtil.Get("consign_refuse_penalty_reply", "好啊，黑店老板！你等着，我这就去街面上把你的丑事全抖出来！")));
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }

        private static StoreClient CreateShell(string id, string name, bool isUpper, string spriteName)
        {
            StoreClient client = new StoreClient();
            client.identifier = id;
            client.displayName = name;
            client.spriteName = !string.IsNullOrEmpty(spriteName)
                ? spriteName
                : (isUpper ? SpriteDict.GetRandomUpperSpriteName() : SpriteDict.GetRandomLowerLevelSpriteName());
            client.clientFaction = isUpper ? StoreReputation.FACTION_UPPER_LEVEL : StoreReputation.FACTION_LOWER_LEVEL;
            if (isUpper)
            {
                StoreClientFactionSetup.InitUpperLevelCitizen(client);
            }
            else
            {
                StoreClientFactionSetup.InitLowerLevelCitizen(client);
            }
            return client;
        }

        private static RelicDefinition RollConsignTarget()
        {
            var pool = new List<RelicDefinition>();
            foreach (RelicDefinition def in RelicCatalog.Relics)
            {
                if (def.Tier == RelicTier.High)
                {
                    pool.Add(def);
                }
            }
            return pool.Count > 0
                ? pool[UnityEngine.Random.Range(0, pool.Count)]
                : RelicCatalog.Relics[0];
        }

        private static int ComputeExpectedValue(RelicDefinition def, RelicQuality quality)
        {
            int mult = RelicBalance.GetQualityMultiplierPercent(quality);
            return Math.Max(50, (int)Math.Round(def.BaseValue * (mult / 100.0), MidpointRounding.AwayFromZero));
        }

        private static GameItem FindHonestMatch(string targetId, RelicQuality expectedQuality)
        {
            return FindMatchingRelic(item =>
                item.identifier == targetId &&
                RelicStateHelper.IsAuthentic(item) &&
                RelicStateHelper.GetQuality(item) >= expectedQuality);
        }

        private static GameItem FindCheatMatch(string targetId, RelicQuality expectedQuality)
        {
            return FindMatchingRelic(item =>
                item.identifier == targetId &&
                RelicStateHelper.GetDisplayedQuality(item) >= expectedQuality &&
                (!RelicStateHelper.IsAuthentic(item) || RelicStateHelper.GetQuality(item) < expectedQuality));
        }

        private static GameItem FindMatchingRelic(Func<GameItem, bool> predicate)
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
                EmporiumEntry.Instance.showcaseElement,
            };

            foreach (var inv in inventories)
            {
                if (inv?.childItems == null)
                {
                    continue;
                }
                foreach (GameItem item in inv.childItems)
                {
                    if (item == null)
                    {
                        continue;
                    }
                    if (predicate(item))
                    {
                        return item;
                    }
                }
            }
            return null;
        }
    }
}
