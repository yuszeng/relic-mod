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
        public const string CollectorNormal = "relic_npc_collector_normal";
        public const string CollectorTsundere = "relic_npc_collector_tsundere";
        public const string ResearcherGlasses = "relic_npc_researcher_a";
        public const string ResearcherRelaxed = "relic_npc_researcher_b";
        public const string SamGao = "relic_npc_sam";
        public const string RolandMale = "relic_npc_roland_m";
        public const string RolandGirl = "relic_npc_roland_girl";
        public const string RolandGirlV2 = "relic_npc_roland_girl_v2";
        public const string RolandScav = "relic_npc_roland_scav";
        public const string RolandScavV2 = "relic_npc_roland_scav_v2";
        public const string RolandCourtesan = "relic_npc_roland_courtesan";
        public const string RolandCourtesanV2 = "relic_npc_roland_courtesan_v2";
        public const string RolandCourtesanEcstasy = "relic_npc_roland_courtesan_ecstasy";
        public const string RolandTycoon = "relic_npc_roland_tycoon";
        public const string RolandTycoonV2 = "relic_npc_roland_tycoon_v2";
        public const string SylvieNormal = "relic_npc_sylvie";
        public const string SylvieRubySoul = "relic_npc_sylvie_ruby";
        public const string RubyNormal = "relic_npc_ruby";
        public const string RubySylvieSoul = "relic_npc_ruby_sylvie";
        public const string MiluUnlucky = "relic_npc_milu_unlucky";
        public const string MiluLucky = "relic_npc_milu_lucky";
        public const string FoldingGirl = "relic_npc_folding_girl";
        public const string FoldingGirlRich = "relic_npc_folding_girl_rich";
        public const string FoldingNoble = "relic_npc_folding_noble";
        public const string WorkshopMaki = "relic_npc_maki";

        private static readonly string[] AllKeys =
        {
            Collector,
            CollectorNormal,
            CollectorTsundere,
            ResearcherGlasses,
            ResearcherRelaxed,
            SamGao,
            RolandMale,
            RolandGirl,
            RolandGirlV2,
            RolandScav,
            RolandScavV2,
            RolandCourtesan,
            RolandCourtesanV2,
            RolandCourtesanEcstasy,
            RolandTycoon,
            RolandTycoonV2,
            SylvieNormal,
            SylvieRubySoul,
            RubyNormal,
            RubySylvieSoul,
            MiluUnlucky,
            MiluLucky,
            FoldingGirl,
            FoldingGirlRich,
            FoldingNoble,
            WorkshopMaki,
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
                if (sample == null || sample.rect.height <= 0f || sample.pixelsPerUnit <= 0f)
                {
                    return source;
                }

                float targetWorldH = sample.rect.height / sample.pixelsPerUnit;
                float ppu = source.rect.height / targetWorldH;
                Vector2 pivot = sample.pivot / sample.rect.size;
                if (source.texture != null)
                {
                    source.texture.filterMode = FilterMode.Bilinear;
                }
                return Sprite.Create(source.texture, source.rect, pivot, ppu);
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
            string sampleKey = SpriteDict.GetRandomLowerLevelSpriteName();
            if (!string.IsNullOrEmpty(sampleKey) &&
                SpriteDict.Instance.spriteDictionary.TryGetValue(sampleKey, out Sprite clientSprite) &&
                clientSprite != null)
            {
                return clientSprite;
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
