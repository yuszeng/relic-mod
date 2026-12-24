using System;
using HarmonyLib;
using RelicArchive.Core;

namespace RelicArchive.Supply
{
    /// <summary>
    /// 扩展原版拾荒者与废料客商品池：
    /// 保留原版出现时间、频率与所有原有商品，仅在补货末尾概率追加封存冰块/土块。
    /// </summary>
    internal static class ScavengerStockPatch
    {
        // TODO: 测试验证完成后改回正式概率 35 / 20
        private const int FirstBlockChancePercent = 100;
        private const int SecondBlockChancePercent = 50;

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
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("ScavengerStockPatch Apply failed: " + ex);
            }
        }

        private static void AddScavGeneralStockPostfix()
        {
            AppendSealedBlocksToTable();
        }

        private static void CreateJunkerPostfix(StoreClient __result)
        {
            try
            {
                Dialogue tail = __result?.mainDialogue;
                while (tail != null && tail.nextDialogue != null)
                {
                    tail = tail.nextDialogue;
                }

                if (tail != null)
                {
                    Action prev = tail.endAction;
                    tail.endAction = () =>
                    {
                        AppendSealedBlocksToTable();
                        prev?.Invoke();
                    };
                }
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("CreateJunkerPostfix failed: " + ex);
            }
        }

        private static void AppendSealedBlocksToTable()
        {
            try
            {
                if (PlayerStore.Instance == null)
                {
                    return;
                }

                TryAddSealedBlockToTable(FirstBlockChancePercent);
                TryAddSealedBlockToTable(SecondBlockChancePercent);
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("AppendSealedBlocksToTable failed: " + ex);
            }
        }

        private static void TryAddSealedBlockToTable(int chancePercent)
        {
            if (!RelicLootPicker.RollPercent(chancePercent))
            {
                return;
            }

            var grade = RelicLootPicker.PickGrade(SupplyChannel.Scavenger);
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
