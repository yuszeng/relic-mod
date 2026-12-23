using System;
using RelicArchive.Core;
using RelicArchive.Domain;
using RelicArchive.Items;
using RelicArchive.Trade;

namespace RelicArchive.Story
{
    /// <summary>
    /// 上层区收藏家（伊芙琳）剧情与三阶段土块真品委托。
    /// 完成全部 3 阶段委托后转为常驻土块遗物买家并拥有固定台词。
    /// </summary>
    internal static class CollectorStory
    {
        public static StoreClient CreateCollectorBuyer()
        {
            string name = LocUtil.Get(RelicTextKeys.NpcCollectorName, "伊芙琳");
            int stage = RelicQuestState.GetCollectorStage();

            bool hasAppraiser = UnityEngine.Random.Range(0, 100) < 75;
            StoreClient client = RelicBuyerFactory.CreateRelicBuyerShell(
                RelicBuyerFactory.CollectorBuyerId,
                name,
                "FACTION_UPPER_LEVEL",
                isUpper: true,
                budget: RelicBalance.CollectorBudget,
                hasAppraiser: hasAppraiser,
                item => RelicStateHelper.IsRelic(item) && item.IsTag(RelicItemIds.TagEarthCategory),
                acceptRetailMarkup: false,
                spriteOverride: RelicPortraitRegistry.Resolve(
                    RelicPortraitRegistry.Collector,
                    SpriteDict.GetRandomUpperFemaleSpriteName()));

            // 全部三阶段委托已完成：固定台词，不再索要委托，也不再弹出选项
            if (stage >= 3)
            {
                Dialogue doneTail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("collector_all_done_1", "哼，我又来淘货啦。"),
                    LocUtil.Get("collector_all_done_2", "今天柜台上有什么稀罕的土块真品，快拿出来给本小姐掌掌眼。"));
                if (hasAppraiser)
                {
                    doneTail = doneTail.NextDialogue().SetText(name, "对了，本小姐今天可是随身带了鉴定机的，可别想拿仿制品糊弄我。");
                }

                RelicDialogueHelper.EndWithShop(doneTail, client);
                client.AddBasicDialog();
                client.CompleteClientCreation(false);
                return client;
            }

            string targetId = RelicQuestState.GetOrRollCollectorTarget();
            string targetName = LocUtil.Get($"item_{targetId}_name", targetId);

            Dialogue tail;
            if (stage == 0)
            {
                tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get(RelicTextKeys.CollectorStage0Greet, "哼，要不是听说你这间下层区小店居然能淘到像样的古董真品，本小姐才懒得踩着高跟鞋下来吹风呢。"),
                    "我对那些冰冷的铁疙瘩没兴趣——本小姐只收藏从土块里挖出来的旧时代艺术与生活遗物，越有年代感越合我胃口。",
                    LocUtil.Format("collector_stage0_ask", "这次我想找一件真品「{0}」，你帮我留意一下，别让我等太久哦？", targetName));
            }
            else if (stage == 1)
            {
                tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get(RelicTextKeys.CollectorStage1Greet, "哎呀，又见面了，小店主。可别露出那种自以为是的眼神啊——我才不是特意来看你的，只是上层区那帮土老帽的藏品实在俗气透顶。"),
                    "上次从你这儿带回去的土块遗物摆在客厅里意外地耐看，连我闺蜜都偷偷打听是从哪儿淘来的呢。",
                    LocUtil.Format("collector_stage1_ask", "这次本小姐点名想要真品「{0}」，你应该不会让本小姐失望吧？", targetName));
            }
            else
            {
                tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get(RelicTextKeys.CollectorStage2Greet, "啧，每周六都准时往你这小破店跑，搞得像是在约会一样……喂，不许偷笑，笨蛋！"),
                    "不过说真的，只有你这儿的泥土遗物还保留着一点老时代的体温，跟上层区那些冷冰冰的复制品完全不一样。",
                    LocUtil.Format("collector_stage2_ask", "最后一件我想收真品「{0}」——要是办妥了，晚上请本小姐喝一杯也不是不行？", targetName));
            }
            if (hasAppraiser)
            {
                tail = tail.NextDialogue().SetText(name, "对了，本小姐今天可是随身带了鉴定机的，可别想拿仿制品糊弄我。");
            }

            string submitLabel = LocUtil.Format("collector_choice_submit_have", "我找到了你要的真品「{0}」", targetName);
            RelicDialogueHelper.AddBranch(tail, "$", submitLabel, submitLabel, submitNode =>
            {
                GameItem relic = RelicQuestState.FindAuthenticOwnedRelic(targetId);
                if (relic == null)
                {
                    Dialogue missingTail = RelicDialogueHelper.ChainLines(
                        submitNode.NextDialogue(),
                        name,
                        LocUtil.Format(RelicTextKeys.CollectorMissing, "噗，柜台后面空空如也嘛。我要的是真品「{0}」哦，仿制品可糊弄不了我的眼睛。", targetName),
                        "算了，我先在店里逛逛，看看有没有别的土块真货。");
                    RelicDialogueHelper.EndWithShop(missingTail, client);
                    return;
                }

                long reward = RelicQuestState.ComputeCommissionReward(relic);
                relic.Destroy();
                RelicDialogueHelper.GrantCash((int)Math.Min(int.MaxValue, reward));

                int nextStage = stage + 1;
                RelicQuestState.SetCollectorStage(nextStage);

                if (nextStage >= 3)
                {
                    Dialogue finishTail = RelicDialogueHelper.ChainLines(
                        submitNode.NextDialogue(),
                        name,
                        "果然没看错你呢……这件「" + targetName + "」拿在手里都舍不得放下了！",
                        "本小姐的三项收藏委托你都完美办妥了。以后每周六我都会常驻过来扫货，先顺便看看你柜台上的好东西吧。");
                    RelicDialogueHelper.EndWithShop(finishTail, client);
                    return;
                }

                string nextId = RelicQuestState.RollNewCollectorTarget();
                string nextName = LocUtil.Get($"item_{nextId}_name", nextId);

                string[] successLines = stage == 0
                    ? new[]
                    {
                        LocUtil.Format("collector_success_0_a", "算你有点本事嘛！成色这么干净的真品「{0}」可不多见。", targetName),
                        LocUtil.Format("collector_success_0_b", "下周六我想看看真品「{0}」，现在先让我逛逛你的货架。", nextName)
                    }
                    : new[]
                    {
                        LocUtil.Format("collector_success_1_a", "嗯～摸起来质感真好，越来越懂本小姐的喜好了嘛。"),
                        LocUtil.Format("collector_success_1_b", "下周六我想收真品「{0}」，我先去柜台前慢慢挑货咯。", nextName)
                    };

                RelicDialogueHelper.EndWithShop(
                    RelicDialogueHelper.ChainLines(submitNode.NextDialogue(), name, successLines),
                    client);
            });

            string notYetText = LocUtil.Get("collector_choice_not_yet", "暂时没有（先看看店里的货）");
            RelicDialogueHelper.AddBranch(tail, null, notYetText, notYetText, browseNode =>
            {
                RelicDialogueHelper.EndWithShop(
                    browseNode.NextDialogue().SetText(name, LocUtil.Format("collector_not_yet_reply", "好吧，那你继续帮我留意真品「{0}」，我先看看你店里有没有别的土块遗物。", targetName)),
                    client);
            });

            client.AddBasicDialog();
            client.CompleteClientCreation(false);
            return client;
        }
    }
}
