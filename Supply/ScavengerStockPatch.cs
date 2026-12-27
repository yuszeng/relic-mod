using System;
using HarmonyLib;
using RelicArchive.Core;
using RelicArchive.Items;

namespace RelicArchive.Supply
{
    /// <summary>
    /// 扩展原版拾荒者、废料客、废料拾荒者与矿工商品池：
    /// 保留原版出现时间、频率与所有原有商品，仅在补货末尾概率追加封存冰块/土块。
    /// </summary>
    internal static class ScavengerStockPatch
    {
        private const int ScavChancePercent = 35;
        private const int RuinedScavChancePercent = 30;
        private const int MinerChancePercent = 45;

        public static void Apply(Harmony harmony)
        {
            try
            {
                var scavMethod = AccessTools.Method(typeof(StoreClientList), nameof(StoreClientList.AddScavGeneralStock));
                if (scavMethod != null)
                {
                    harmony.Patch(scavMethod, postfix: new HarmonyMethod(typeof(ScavengerStockPatch), nameof(AddScavGeneralStockPostfix)));
                }

                var junkerMethod = AccessTools.Method(typeof(StoreClientList), nameof(StoreClientList.CreateJunker));
                if (junkerMethod != null)
                {
                    harmony.Patch(junkerMethod, postfix: new HarmonyMethod(typeof(ScavengerStockPatch), nameof(CreateJunkerPostfix)));
                }

                var junkerSellMethod = AccessTools.Method(typeof(StoreClientList), nameof(StoreClientList.CreateJunkerSellOnly));
                if (junkerSellMethod != null)
                {
                    harmony.Patch(junkerSellMethod, postfix: new HarmonyMethod(typeof(ScavengerStockPatch), nameof(CreateJunkerPostfix)));
                }

                var rmScavMethod = AccessTools.Method(typeof(StoreClientList), nameof(StoreClientList.CreateRuinedMachineScav));
                if (rmScavMethod != null)
                {
                    harmony.Patch(rmScavMethod, postfix: new HarmonyMethod(typeof(ScavengerStockPatch), nameof(CreateRuinedMachineScavPostfix)));
                }

                var minerMethod = AccessTools.Method(typeof(StoreClientList), nameof(StoreClientList.CreateMiner));
                if (minerMethod != null)
                {
                    harmony.Patch(minerMethod, postfix: new HarmonyMethod(typeof(ScavengerStockPatch), nameof(CreateMinerPostfix)));
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("ScavengerStockPatch Apply failed: " + ex);
            }
        }

        private static void AddScavGeneralStockPostfix()
        {
            AppendSealedBlockToTable(ScavChancePercent, SupplyChannel.Scavenger);
        }

        private static void CreateJunkerPostfix(StoreClient __result)
        {
            WrapClientDialogueEndAction(__result, ScavChancePercent, SupplyChannel.Scavenger, "CreateJunkerPostfix");
        }

        private static void CreateRuinedMachineScavPostfix(StoreClient __result)
        {
            WrapClientDialogueEndAction(__result, RuinedScavChancePercent, SupplyChannel.Scavenger, "CreateRuinedMachineScavPostfix");
        }

        private static void CreateMinerPostfix(StoreClient __result)
        {
            WrapClientDialogueEndAction(__result, MinerChancePercent, SupplyChannel.Excavator, "CreateMinerPostfix");
        }

        private static void WrapClientDialogueEndAction(StoreClient client, int chance, SupplyChannel channel, string logTag)
        {
            try
            {
                Dialogue tail = client?.mainDialogue;
                while (tail != null && tail.nextDialogue != null)
                {
                    tail = tail.nextDialogue;
                }

                if (tail != null)
                {
                    Action prev = tail.endAction;
                    tail.endAction = () =>
                    {
                        AppendSealedBlockToTable(chance, channel);
                        prev?.Invoke();
                    };
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error(logTag + " failed: " + ex);
            }
        }

        private static void AppendSealedBlockToTable(int chance, SupplyChannel channel)
        {
            try
            {
                if (PlayerStore.Instance == null || !PlayerStore.Instance.IsPlayerOwnThisItem(RelicItemIds.CutterMachine))
                {
                    return;
                }

                int rolls = GetDailyBlockRolls();
                for (int i = 0; i < rolls; i++)
                {
                    TryAddSealedBlockToTable(chance, channel);
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("AppendSealedBlockToTable failed: " + ex);
            }
        }

        private static int GetDailyBlockRolls()
        {
            int day = StoreStation.GetDayCounter();
            int rolls = 1;
            if (day >= 15)
            {
                rolls++;
            }
            if (day >= 40)
            {
                rolls++;
            }
            if (day >= 75)
            {
                rolls++;
            }
            return rolls;
        }

        private static void TryAddSealedBlockToTable(int chancePercent, SupplyChannel channel)
        {
            if (!RelicLootPicker.RollPercent(chancePercent))
            {
                return;
            }

            var grade = RelicLootPicker.PickGrade(channel);
            var category = RelicLootPicker.PickCategory();
            int price = RelicBalance.GetScavengerPrice(grade);
            GameItem item = RelicLootPicker.SpawnSealedBlock(category, grade, price);
            if (item != null)
            {
                PlayerStore.Instance.AddDirectSellingItemToTable(item);
            }
        }
    }
}
