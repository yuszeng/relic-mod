using System;
using RelicArchive.Core;
using UnityEngine;

namespace RelicArchive.Story
{
    /// <summary>
    /// 自定义 NPC 立绘注册与分辨率适配：
    /// 原版 StoreClient.spriteName 只查询 SpriteDict.Instance.spriteDictionary，
    /// 因此在游戏就绪或生成客人前将 Textures/Items/relic_npc_*.png 缩放到原版客人高度并注册入字典。
    /// </summary>
    internal static class RelicPortraitRegistry
    {
        public const string Collector = "relic_npc_collector";
        public const string ResearcherGlasses = "relic_npc_researcher_a";
        public const string ResearcherRelaxed = "relic_npc_researcher_b";
        public const string SamGao = "relic_npc_sam";
        public const string RolandMale = "relic_npc_roland_m";
        public const string RolandGirl = "relic_npc_roland_girl";
        public const string RolandScav = "relic_npc_roland_scav";
        public const string RolandCourtesan = "relic_npc_roland_courtesan";
        public const string RolandCourtesanEcstasy = "relic_npc_roland_courtesan_ecstasy";
        public const string RolandTycoon = "relic_npc_roland_tycoon";

        private static readonly string[] AllKeys =
        {
            Collector,
            ResearcherGlasses,
            ResearcherRelaxed,
            SamGao,
            RolandMale,
            RolandGirl,
            RolandScav,
            RolandCourtesan,
            RolandCourtesanEcstasy,
            RolandTycoon,
        };

        public static void EnsureRegistered()
        {
            if (SpriteDict.Instance?.spriteDictionary == null || CustomUIManager.Instance == null)
            {
                return;
            }

            string modId = ModContext.ModId;
            if (string.IsNullOrEmpty(modId))
            {
                return;
            }

            foreach (string key in AllKeys)
            {
                if (SpriteDict.Instance.spriteDictionary.ContainsKey(key))
                {
                    continue;
                }

                Sprite raw = CustomUIManager.Instance.GetModSprite(modId, key, true);
                if (raw == null)
                {
                    continue;
                }

                SpriteDict.Instance.spriteDictionary[key] = FitClientSprite(raw);
            }
        }

        public static string Resolve(string key, string fallback)
        {
            EnsureRegistered();
            if (SpriteDict.Instance?.spriteDictionary != null &&
                SpriteDict.Instance.spriteDictionary.ContainsKey(key))
            {
                return key;
            }
            return fallback;
        }

        public static void SwitchLiveClientSprite(StoreClient client, string key, string fallback = null)
        {
            if (client == null)
            {
                return;
            }

            string target = Resolve(key, fallback ?? client.spriteName);
            client.spriteName = target;
            if (StoreClientMono.Instance != null &&
                StoreClientMono.Instance.image != null &&
                SpriteDict.Instance != null)
            {
                StoreClientMono.Instance.image.sprite = SpriteDict.Instance.ShowClientSprite(client.GetSprite());
            }
        }

        private static Sprite FitClientSprite(Sprite source)
        {
            try
            {
                Sprite sample = SampleVanillaClient();
                int dstH = sample != null ? Mathf.RoundToInt(sample.rect.height) : 96;
                float ppu = sample != null ? sample.pixelsPerUnit : 1f;
                Vector2 pivot = sample != null ? sample.pivot / sample.rect.size : new Vector2(0.5f, 0f);
                if (dstH < 32)
                {
                    dstH = 96;
                }

                Color[] pixels = ReadSpritePixels(source, out int srcW, out int srcH);
                if (pixels == null || srcH <= 0)
                {
                    return source;
                }

                int charH = Math.Max(1, Mathf.RoundToInt(dstH * 0.74f));
                int dstW = Math.Max(1, srcW * charH / srcH);
                Texture2D scaled = new Texture2D(dstW, dstH, TextureFormat.RGBA32, false);
                scaled.filterMode = FilterMode.Point;
                Color[] clear = new Color[dstW * dstH];
                scaled.SetPixels(clear);

                for (int y = 0; y < charH; y++)
                {
                    int sy = y * srcH / charH;
                    for (int x = 0; x < dstW; x++)
                    {
                        int sx = x * srcW / dstW;
                        scaled.SetPixel(x, y, pixels[sy * srcW + sx]);
                    }
                }

                scaled.Apply();
                return Sprite.Create(scaled, new Rect(0, 0, dstW, dstH), pivot, ppu);
            }
            catch (Exception ex)
            {
                ModContext.Log?.Error("RelicPortraitRegistry FitClientSprite failed: " + ex);
                return source;
            }
        }

        private static Sprite SampleVanillaClient()
        {
            if (SpriteDict.Instance?.spriteDictionary == null)
            {
                return null;
            }
            foreach (Sprite sprite in SpriteDict.Instance.spriteDictionary.Values)
            {
                if (sprite != null && sprite.rect.height >= 48f)
                {
                    return sprite;
                }
            }
            return null;
        }

        private static Color[] ReadSpritePixels(Sprite source, out int width, out int height)
        {
            Rect rect = source.textureRect;
            width = Mathf.RoundToInt(rect.width);
            height = Mathf.RoundToInt(rect.height);
            try
            {
                return source.texture.GetPixels(Mathf.RoundToInt(rect.x), Mathf.RoundToInt(rect.y), width, height);
            }
            catch
            {
                RenderTexture tmp = RenderTexture.GetTemporary(source.texture.width, source.texture.height, 0, RenderTextureFormat.Default, RenderTextureReadWrite.Linear);
                Graphics.Blit(source.texture, tmp);
                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = tmp;
                Texture2D readable = new Texture2D(width, height, TextureFormat.RGBA32, false);
                readable.ReadPixels(new Rect(rect.x, source.texture.height - rect.y - height, width, height), 0, 0);
                readable.Apply();
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(tmp);
                Color[] pixels = readable.GetPixels();
                UnityEngine.Object.Destroy(readable);
                return pixels;
            }
        }
    }
}
