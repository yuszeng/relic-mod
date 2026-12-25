using System;

namespace RelicArchive.Items
{
    /// <summary>
    /// 把《旧时代遗物指南》书本物品的背包占格固定为 2×3 格。
    /// 书籍物品由原版 PaperBookRegistry 在 LoadModAssets 阶段自动注册，
    /// 因此在读档早期包装其工厂并在读档晚期兜底修正已存在存档中的实例。
    /// </summary>
    internal static class RelicGuideShapeFix
    {
        private const int Width = 2;
        private const int Height = 3;

        private static ModItemDirectory cachedDirectory;
        private static bool hooked;

        public static void OnDirectoryInit(ModItemDirectory directory)
        {
            cachedDirectory = directory;
        }

        public static void Hook()
        {
            if (hooked)
            {
                return;
            }
            hooked = true;
            ModHook.OnGameLoadedEarly += WrapFactory;
            ModHook.OnGameLoadedLate += FixLoadedItems;
        }

        public static void Unhook()
        {
            if (!hooked)
            {
                return;
            }
            hooked = false;
            ModHook.OnGameLoadedEarly -= WrapFactory;
            ModHook.OnGameLoadedLate -= FixLoadedItems;
        }

        private static void WrapFactory()
        {
            ModItemDirectory directory = cachedDirectory;
            if (directory == null)
            {
                return;
            }
            WrapFactory(directory, RelicItemIds.RelicGuide);
            WrapFactory(directory, RelicItemIds.RelicEncyclopedia);
        }

        private static void WrapFactory(ModItemDirectory directory, string itemId)
        {
            if (!directory.factoryDictionary.TryGetValue(itemId, out Func<GameItem> original))
            {
                return;
            }
            directory.Set(itemId, () =>
            {
                GameItem item = original();
                ApplyShape(item);
                return item;
            });
        }

        private static void ApplyShape(GameItem item)
        {
            if (item == null)
            {
                return;
            }
            if (item.modifiedShape != null
                && item.modifiedShape.width == Width
                && item.modifiedShape.height == Height)
            {
                return;
            }
            item.SetShape(new GridShapeBuilder(Width, Height).SetDataFill(1).Build());
        }

        private static void FixLoadedItems()
        {
            PlayerStore store = PlayerStore.Instance;
            if (store == null)
            {
                return;
            }
            foreach (GameItem item in store.FindAllItem())
            {
                if (item != null && (item.identifier == RelicItemIds.RelicGuide || item.identifier == RelicItemIds.RelicEncyclopedia))
                {
                    ApplyShape(item);
                }
            }
        }
    }
}
