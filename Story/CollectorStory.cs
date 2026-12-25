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
                client.dismissable = true;
                Dialogue doneTail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("collector_all_done_1", "哼，我又来淘货啦。"),
                    LocUtil.Get("collector_all_done_2", "今天柜台上有什么稀罕的地脉遗迹老货，快拿出来给本小姐掌掌眼。"));
                if (hasAppraiser)
                {
                    doneTail = doneTail.NextDialogue().SetText(name, "对了，本小姐今天可是随身带了鉴定机的，可别想拿仿制品糊弄我。");
                }

                RelicDialogueHelper.EndWithShop(doneTail, client);
                client.AddBasicDialog();
                RelicDialogueHelper.SetCustomTradeDialogues(
                    client,
                    name,
                    new[] { "嗯，这件成色真不错！摆在客厅里肯定很显眼。" },
                    new[] { "今天就先挑到这儿吧，回头再来看看你有没有新收的地脉遗迹藏品。" },
                    "我对那些冷冰冰的铁疙瘩可没兴趣，只收地脉遗迹出土的旧时代藏品。");
                client.CompleteClientCreation(false);
                return client;
            }

            int day = StoreStation.Instance != null ? StoreStation.Instance.dayCounter : 0;
            client.dismissable = false;
            int assignedStage = RelicQuestState.GetCollectorAssignedStage();
            int assignedDay = RelicQuestState.GetCollectorAssignedDay();
            bool isFirstAssignment = assignedStage != stage || day <= assignedDay;

            string targetId = RelicQuestState.GetOrRollCollectorTarget();
            string targetName = LocUtil.Get($"item_{targetId}_name", targetId);

            if (isFirstAssignment)
            {
                if (assignedStage != stage)
                {
                    RelicQuestState.MarkCollectorAssigned(stage, day);
                }

                Dialogue assignTail;
                if (stage == 0)
                {
                    assignTail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get(RelicTextKeys.CollectorStage0Greet, "哼，要不是听说你这间小店居然能淘到像样的遗物，本小姐才懒得下来下层区吹风呢。"),
                        "我对那些冰冷的铁疙瘩没兴趣，只收藏从地脉遗迹出土的旧时代遗物，越有年代感越合我胃口。",
                        LocUtil.Format("collector_stage0_ask", "最近我正好在找一件货真价实的「{0}」，给你时间慢慢收集，下周我再来取。既然来了，先看看你店里还有什么其他地脉遗迹藏品吧。", targetName));
                }
                else if (stage == 1)
                {
                    assignTail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get(RelicTextKeys.CollectorStage1Greet, "哎呀，又见面了，小店主。"),
                        "别露出那种表情啊，我可不是特意来看你的，只是上层区那帮人的藏品实在俗气透顶。",
                        "上次从你这儿带回去的那件摆在客厅里意外地耐看，连我闺蜜都偷偷打听呢。",
                        LocUtil.Format("collector_stage1_ask", "对了，我这几天还想收一件「{0}」，必须是地脉遗迹的正经老货。不急着今天交货，下周我再来取，现在先看看你柜台上别的地脉遗物。", targetName));
                }
                else
                {
                    assignTail = RelicDialogueHelper.ChainLines(
                        client.mainDialogue,
                        name,
                        LocUtil.Get(RelicTextKeys.CollectorStage2Greet, "啧，总往你这小店跑，搞得像是在约会一样……喂，不许偷笑，笨蛋！"),
                        "不过说真的，只有你的地脉遗迹藏品还保留着老时代的韵味，跟上层区那些冷冰冰的仿制品完全不一样。",
                        LocUtil.Format("collector_stage2_ask", "最近还缺一件正经老货「{0}」就能凑齐我那面展柜了，你先替我留意着，下周我再来取。今天先逛逛你店里别的地脉遗物吧？", targetName));
                }
                if (hasAppraiser)
                {
                    assignTail = assignTail.NextDialogue().SetText(name, "对了，本小姐今天可是随身带了鉴定机的，可别想拿仿制品糊弄我。");
                }
                assignTail = assignTail.NextDialogue().SetText(
                    name,
                    LocUtil.Get("collector_assign_browse", "对了，你店里现在还有别的地脉遗迹藏品吗？本小姐也可以顺便收购一点。"));

                RelicDialogueHelper.EndWithShop(assignTail, client);
                client.AddBasicDialog();
                RelicDialogueHelper.SetCustomTradeDialogues(
                    client,
                    name,
                    new[] { "嗯，这件成色真不错！摆在客厅里肯定很显眼。" },
                    new[] { "今天就先挑到这儿吧，回头再来看看你有没有新收的地脉遗迹藏品。" },
                    "我对那些冷冰冰的铁疙瘩可没兴趣，只收地脉遗迹出土的旧时代藏品。");
                client.CompleteClientCreation(false);
                return client;
            }

            Dialogue tail;
            if (stage == 0)
            {
                tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("collector_revisit_0_greet", "又见面了，小店主。"),
                    LocUtil.Format("collector_revisit_0_ask", "上次托你留意的地脉遗迹真品「{0}」，这次收到货了吗？", targetName));
            }
            else if (stage == 1)
            {
                tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("collector_revisit_1_greet", "哼，本小姐按约又来啦。"),
                    LocUtil.Format("collector_revisit_1_ask", "上次要的那件正经老货「{0}」，这周应该替我寻到了吧？", targetName));
            }
            else
            {
                tail = RelicDialogueHelper.ChainLines(
                    client.mainDialogue,
                    name,
                    LocUtil.Get("collector_revisit_2_greet", "喂，小店主，我可是准时来验收啦。"),
                    LocUtil.Format("collector_revisit_2_ask", "我那面展柜就差最后一件「{0}」了，这周拿到了吗？", targetName));
            }
            if (hasAppraiser)
            {
                tail = tail.NextDialogue().SetText(name, "对了，本小姐今天可是随身带了鉴定机的，可别想拿仿制品糊弄我。");
            }

            string submitLabel = LocUtil.Format("collector_choice_submit_have", "你要的那件「{0}」，我帮你留着呢", targetName);
            RelicDialogueHelper.AddBranch(tail, "$", submitLabel, submitLabel, submitNode =>
            {
                GameItem relic = RelicQuestState.FindAuthenticOwnedRelic(targetId);
                if (relic == null)
                {
                    Dialogue missingTail = RelicDialogueHelper.ChainLines(
                        submitNode.NextDialogue(),
                        name,
                        LocUtil.Format(RelicTextKeys.CollectorMissing, "噗，柜台后面空空如也嘛。我要的可是货真价实的「{0}」，仿制品可糊弄不了我的眼睛。", targetName),
                        "算了，我先在店里逛逛，看看有没有别的地脉遗迹真货。");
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
                        "我那面展柜总算凑齐了，以后也会常过来逛逛的，先看看你柜台上还有什么好东西吧。");
                    RelicDialogueHelper.EndWithShop(finishTail, client);
                    return;
                }

                string nextId = RelicQuestState.RollNewCollectorTarget();
                string nextName = LocUtil.Get($"item_{nextId}_name", nextId);
                RelicQuestState.MarkCollectorAssigned(nextStage, day);

                string[] successLines = stage == 0
                    ? new[]
                    {
                        LocUtil.Format("collector_success_0_a", "算你有点本事嘛！成色这么干净的原装「{0}」可不多见。", targetName),
                        LocUtil.Format("collector_success_0_b", "对了，下一件我想找地脉遗迹的正经老货「{0}」，给你时间慢慢收，下周我再来取，先逛逛你的货架。", nextName)
                    }
                    : new[]
                    {
                        LocUtil.Format("collector_success_1_a", "嗯～摸起来质感真好，越来越懂本小姐的喜好了嘛。"),
                        LocUtil.Format("collector_success_1_b", "最后还差一件货真价实的「{0}」，下周我再来取货，先去柜台前慢慢挑别的地脉遗物咯。", nextName)
                    };

                RelicDialogueHelper.EndWithShop(
                    RelicDialogueHelper.ChainLines(submitNode.NextDialogue(), name, successLines),
                    client);
            });

            string notYetText = LocUtil.Get("collector_choice_not_yet", "暂时还没收到，你先在店里逛逛");
            RelicDialogueHelper.AddBranch(tail, null, notYetText, notYetText, browseNode =>
            {
                Dialogue declineTail = RelicDialogueHelper.ChainLines(
                    browseNode.NextDialogue(),
                    name,
                    LocUtil.Format("collector_not_yet_reply", "切，真可惜，我还以为你肯定已经拿到了呢。"),
                    LocUtil.Format("collector_not_yet_reply_2", "行吧，货真价实的「{0}」急不来，我先看看你店里有没有别的地脉遗迹藏品。", targetName));
                RelicDialogueHelper.EndWithShop(declineTail, client);
            });

            client.AddBasicDialog();
            RelicDialogueHelper.SetCustomTradeDialogues(
                client,
                name,
                new[] { "嗯，这件成色真不错！摆在客厅里肯定很显眼。" },
                new[] { "今天就先挑到这儿吧，回头再来看看你有没有新收的地脉遗迹藏品。" },
                "我对那些冷冰冰的铁疙瘩可没兴趣，只收地脉遗迹出土的旧时代藏品。");
            client.CompleteClientCreation(false);
            return client;
        }
    }
}
