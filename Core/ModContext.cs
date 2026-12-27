using UnityEngine;

namespace RelicArchive.Core
{
    /// <summary>
    /// 全局模组上下文：保存 Manifest、Log，以及资源加载与占位贴图辅助方法。
    /// </summary>
    public static class ModContext
    {
        public static ModManifest Manifest { get; private set; }
        public static ModLog Log { get; private set; }
        public static string ModId => Manifest?.ID ?? "relic_archive";

        public static void Initialize(ModManifest manifest, ModLog log)
        {
            Manifest = manifest;
            Log = log;
        }

        /// <summary>
        /// 优先加载模组 Textures/Items/{spriteKey}.png；若贴图尚未制作，
        /// 则回退到原版图集占位贴图并显式锁定网格大小，确保后续补图时零代码改动。
        /// </summary>
        public static GameItem ApplySpriteWithFallback(
            GameItem item,
            string modSpriteKey,
            string fallbackAtlas,
            string fallbackSprite,
            int gridWidth,
            int gridHeight)
        {
            LoadedMod loadedMod = ModLoader.Mods.Find(m => m.Manifest != null && m.Manifest.ID == ModId);
            if (loadedMod != null && loadedMod.Sprites != null && loadedMod.Sprites.ContainsKey(modSpriteKey))
            {
                item.SetSpriteAndShapeFromMod(ModId, modSpriteKey);
                if (gridWidth > 0 && gridHeight > 0)
                {
                    item.SetShape(new GridShapeBuilder(gridWidth, gridHeight).SetDataFill(gridWidth, gridHeight, 1));
                }
                return item;
            }

            item.useSpriteFromMod = false;
            item.SetSpriteAndShape(fallbackAtlas, fallbackSprite);
            if (gridWidth > 0 && gridHeight > 0)
            {
                item.SetShape(new GridShapeBuilder(gridWidth, gridHeight).SetDataFill(gridWidth, gridHeight, 1));
            }
            return item;
        }

        public static bool TryGetModSprite(string modSpriteKey, out Sprite sprite)
        {
            sprite = null;
            if (string.IsNullOrEmpty(modSpriteKey) || ModLoader.Mods == null)
            {
                return false;
            }

            LoadedMod loadedMod = ModLoader.Mods.Find(m => m.Manifest != null && m.Manifest.ID == ModId);
            if (loadedMod != null && loadedMod.Sprites != null && loadedMod.Sprites.TryGetValue(modSpriteKey, out Sprite found) && found != null)
            {
                sprite = found;
                return true;
            }

            return false;
        }
    }
}
