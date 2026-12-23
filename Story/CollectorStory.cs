using System;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;
using RelicArchive.Trade;

namespace RelicArchive.Story
{
    /// <summary>
    /// 上层区收藏家（伊芙琳）剧情与三阶段土块真品委托。
    /// </summary>
    internal static class CollectorStory
    {
        public static StoreClient CreateCollectorBuyer()
        {
            string name = LocUtil.Get(RelicTextKeys.NpcCollectorName, "伊芙琳");
            int stage = RelicQuestState.GetCollectorStage();
            string targetId = RelicQuestState.GetOrRollCollectorTarget();
            string targetName = LocUtil.Get($"item_{targetId}_name", targetId);
            string stageLabel = stage == 0
                ? LocUtil.Get("collector_stage_label_0", "初级收藏")
                : (stage == 1 ? LocUtil.Get("collector_stage_label_1", "稀有收藏") : LocUtil.Get("collector_stage_label_2", "顶级收藏"));

            StoreClient client = RelicBuyerFactory.CreateRelicBuyerShell(
                RelicBuyerFactory.CollectorBuyerId,
                name,
                "FACTION_UPPER_LEVEL",
                isUpper: true,
                budget: RelicBalance.CollectorBudget,
                hasAppraiser: true,
                item => RelicStateHelper.IsRelic(item) && item.IsTag(RelicItemIds.TagEarthCategory),
                acceptRetailMarkup: false,
                spriteOverride: RelicPortraitRegistry.Resolve(
                    RelicPortraitRegistry.Collector,
                    SpriteDict.GetRandomUpperFemaleSpriteName()));

            if (stage == 0)
            {
                client.mainDialogue
                    .SetText(name, LocUtil.Get(RelicTextKeys.CollectorStage0Greet, "哼，要不是听说你这间下层区小店居然能淘到像样的古董真品，本小姐才懒得踩着高跟鞋下来吹风呢。"))
                    .NextDialogue()
                    .SetText(name, LocUtil.Format(RelicTextKeys.CollectorStage0Task, "先说好，我对那些冰冷的铁疙瘩没兴趣——本小姐只收藏从土块里挖出来的旧时代艺术与生活遗物，越有年代感越合我胃口。\n【{0}委托】帮我寻一件真品「{1}」过来。别让我等太久，我可没多少耐心哦？", stageLabel, targetName));
            }
            else if (stage == 1)
            {
                client.mainDialogue
                    .SetText(name, LocUtil.Get(RelicTextKeys.CollectorStage1Greet, "哎呀，又见面了，小店主。可别露出那种自以为是的眼神啊——我才不是特意来看你的，只是上层区那帮土老帽的藏品实在俗气透顶。"))
                    .NextDialogue()
                    .SetText(name, LocUtil.Format(RelicTextKeys.CollectorStage1Task, "上次从你这儿带回去的土块遗物摆在客厅里意外地耐看，连我闺蜜都偷偷打听是从哪儿淘来的呢。\n【{0}委托】这次本小姐点名想要真品「{1}」，你应该不会让本小姐失望吧？", stageLabel, targetName));
            }
            else
            {
                client.mainDialogue
                    .SetText(name, LocUtil.Get(RelicTextKeys.CollectorStage2Greet, "啧，每周六都准时往你这小破店跑，搞得像是在约会一样……喂，不许偷笑，笨蛋！"))
                    .NextDialogue()
                    .SetText(name, LocUtil.Format(RelicTextKeys.CollectorStage2Task, "不过说真的，只有你这儿的泥土遗物还保留着一点老时代的体温，跟上层区那些冷冰冰的复制品完全不一样。\n【{0}委托】把真品「{1}」送到我面前吧——要是办妥了，晚上请本小姐喝一杯也不是不行？", stageLabel, targetName));
            }

            string submitLabel = LocUtil.Format(RelicTextKeys.CollectorChoiceSubmit, "交付委托「{0}」（真品）", targetName);
            RelicDialogueHelper.AddBranch(client.mainDialogue, "$", submitLabel, submitLabel, submitNode =>
            {
                GameItem relic = RelicQuestState.FindAuthenticOwnedRelic(targetId);
                if (relic == null)
                {
                    RelicDialogueHelper.EndWithShop(
                        submitNode.NextDialogue().SetText(name, LocUtil.Format(RelicTextKeys.CollectorMissing, "噗，柜台后面空空如也嘛。真品「{0}」还没弄到手？仿制品可糊弄不了我的眼睛哦。算了，我先在店里逛逛，看看有没有别的土块真货。", targetName)),
                        client);
                    return;
                }

                long reward = RelicQuestState.ComputeCommissionReward(relic);
                relic.Destroy();
                RelicDialogueHelper.GrantCash((int)Math.Min(int.MaxValue, reward));

                if (stage < 2)
                {
                    RelicQuestState.SetCollectorStage(stage + 1);
                }
                string nextId = RelicQuestState.RollNewCollectorTarget();
                string nextName = LocUtil.Get($"item_{nextId}_name", nextId);

                string successKey = stage == 0 ? "collector_success_0" : (stage == 1 ? "collector_success_1" : "collector_success_2");
                string successFallback = stage == 0
                    ? "算你有点本事嘛！成色这么干净的真品可不多见。下周六我想看看「{0}」，现在让我逛逛你的货架还藏了什么宝贝。"
                    : (stage == 1
                        ? "嗯～摸起来质感真好，越来越懂本小姐的喜好了嘛。下周六换「{0}」，我先去柜台前慢慢挑货咯。"
                        : "果然没看错你呢……拿在手里都舍不得放下了。下周六我还想要「{0}」，先顺便把你柜台上的好货都扫一遍。");

                RelicDialogueHelper.EndWithShop(
                    submitNode.NextDialogue().SetText(name, LocUtil.Format(successKey, successFallback, nextName)),
                    client);
            });

            RelicDialogueHelper.AddBranch(
                client.mainDialogue,
                "postit",
                LocUtil.Get("collector_choice_refresh_btn", "刷新委托目标"),
                LocUtil.Get(RelicTextKeys.CollectorChoiceRefresh, "换一个委托目标"),
                refreshNode =>
                {
                    string nextId = RelicQuestState.RollNewCollectorTarget();
                    string nextName = LocUtil.Get($"item_{nextId}_name", nextId);
                    RelicDialogueHelper.EndWithShop(
                        refreshNode.NextDialogue().SetText(name, LocUtil.Format(RelicTextKeys.CollectorRefreshReply, "真拿你没办法，那就顺着你的意思换成「{0}」（真品）好了。别想偷懒，我先看看你店里的土块遗物。", nextName)),
                        client);
                });

            if (SamRouteState.GetStatus() == SamRouteStatus.Betrayed)
            {
                const int notePrice = 100;
                string noteLabel = LocUtil.Format("collector_choice_note", "购买普通制作技术笔记（{0}）", notePrice);
                RelicDialogueHelper.AddBranch(client.mainDialogue, "postit", noteLabel, noteLabel, noteNode =>
                {
                    if (!RelicDialogueHelper.HasCash(notePrice))
                    {
                        RelicDialogueHelper.EndWithShop(
                            noteNode.NextDialogue().SetText(name, LocUtil.Format("collector_note_no_cash", "你手头现金不足 {0}。我先看看店里的货。", notePrice)),
                            client);
                        return;
                    }
                    RelicDialogueHelper.SpendCash(notePrice);
                    RelicQuestState.GiveNoteToPlayer(
                        LocUtil.Get("note_normal_fab_title", "普通遗物制作技术笔记"),
                        LocUtil.Get("note_normal_fab_body", "记录了低/中/高档遗物仿制芯片的通用装配规范。顶级芯片已被封锁。"));
                    RelicDialogueHelper.EndWithShop(
                        noteNode.NextDialogue().SetText(name, LocUtil.Get("collector_note_success", "笔记已经放你柜台上了，顺便看看你店里还有什么好货。")),
                        client);
                });
            }

            string browseText = LocUtil.Get(RelicTextKeys.CollectorChoiceBrowse, "先看看店里的货吧");
            RelicDialogueHelper.AddBranch(client.mainDialogue, null, browseText, browseText, browseNode =>
            {
                RelicDialogueHelper.EndWithShop(browseNode, client);
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }
    }
}
