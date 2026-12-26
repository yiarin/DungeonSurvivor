using System.Collections.Generic;
using UnityEngine;

namespace DungeonSurvivor
{
    /// <summary>
    /// 集中式美术与音效资源库：自动从 Resources/GameArt 与 Resources/Audio 加载并缓存，
    /// 当纹理未设置为 Sprite 时也能在运行时自动创建 Sprite，并支持平滑替换为自绘/开源素材。
    /// </summary>
    public static class ArtLibrary
    {
        private static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, AudioClip> audioCache = new Dictionary<string, AudioClip>();
        private static Font cachedUiFont;
        private static Sprite fallbackWhiteSprite;

        public static Font UIFont
        {
            get
            {
                if (cachedUiFont == null)
                {
                    cachedUiFont = Font.CreateDynamicFontFromOSFont(
                        new[] { "Microsoft YaHei", "SimHei", "PingFang SC", "Noto Sans CJK SC", "Arial" }, 24);
                    if (cachedUiFont == null)
                        cachedUiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                return cachedUiFont;
            }
        }

        public static Sprite WhiteSprite
        {
            get
            {
                if (fallbackWhiteSprite == null)
                {
                    var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                    var pixels = new Color[16];
                    for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
                    tex.SetPixels(pixels);
                    tex.Apply();
                    fallbackWhiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                }
                return fallbackWhiteSprite;
            }
        }

        /// <summary>
        /// 按相对 GameArt 路径加载 Sprite（不含扩展名），支持直接读取 Texture2D 转 Sprite。
        /// </summary>
        public static Sprite GetSprite(string relativePath, float pixelsPerUnit = 100f)
        {
            if (string.IsNullOrEmpty(relativePath)) return WhiteSprite;
            string cacheKey = $"{relativePath}@{pixelsPerUnit:0.#}";
            if (spriteCache.TryGetValue(cacheKey, out var cached) && cached != null)
                return cached;

            string fullPath = "GameArt/" + relativePath;
            Sprite sp = Resources.Load<Sprite>(fullPath);
            if (sp == null)
            {
                Texture2D tex = Resources.Load<Texture2D>(fullPath);
                if (tex != null)
                {
                    tex.filterMode = FilterMode.Point;
                    sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
                }
            }

            if (sp == null)
                sp = WhiteSprite;

            spriteCache[cacheKey] = sp;
            return sp;
        }

        public static AudioClip GetAudio(string clipName)
        {
            if (string.IsNullOrEmpty(clipName)) return null;
            if (audioCache.TryGetValue(clipName, out var cached))
                return cached;

            AudioClip clip = Resources.Load<AudioClip>("Audio/" + clipName);
            audioCache[clipName] = clip;
            return clip;
        }

        public static Color GetTierColor(int tier)
        {
            switch (tier)
            {
                case 1: return new Color(0.75f, 0.78f, 0.82f); // 普通灰白
                case 2: return new Color(0.32f, 0.72f, 1.00f); // 精良蓝
                case 3: return new Color(0.74f, 0.40f, 1.00f); // 史诗紫
                case 4: return new Color(1.00f, 0.35f, 0.35f); // 传说红
                default: return new Color(1.00f, 0.78f, 0.24f); // 神话金
            }
        }

        public static string GetTierName(int tier)
        {
            switch (tier)
            {
                case 1: return "普通 I";
                case 2: return "精良 II";
                case 3: return "史诗 III";
                case 4: return "传说 IV";
                default: return "神话 V";
            }
        }
    }
}
