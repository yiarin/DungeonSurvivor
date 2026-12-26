using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DungeonSurvivor
{
    /// <summary>
    /// 统一 UGUI 构建工厂与文本格式化辅助类。
    /// </summary>
    public static class UIStyleFactory
    {
        public static readonly Color BgDark = new Color(0.09f, 0.10f, 0.13f, 0.94f);
        public static readonly Color CardBg = new Color(0.16f, 0.18f, 0.23f, 0.96f);
        public static readonly Color CardBgHover = new Color(0.22f, 0.25f, 0.32f, 0.98f);
        public static readonly Color AccentGold = new Color(0.96f, 0.76f, 0.26f, 1f);
        public static readonly Color AccentGreen = new Color(0.24f, 0.72f, 0.42f, 1f);
        public static readonly Color AccentRed = new Color(0.84f, 0.28f, 0.28f, 1f);
        public static readonly Color AccentBlue = new Color(0.26f, 0.56f, 0.90f, 1f);

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        public static RectTransform CreateFullStretchPanel(string name, Transform parent, Color bgColor)
        {
            var rt = CreateRect(name, parent);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = ArtLibrary.WhiteSprite;
            img.color = bgColor;
            return rt;
        }

        public static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite != null ? sprite : ArtLibrary.WhiteSprite;
            img.color = color;
            img.preserveAspect = sprite != null && sprite != ArtLibrary.WhiteSprite;
            return img;
        }

        public static Text CreateText(string name, Transform parent, string content, int fontSize = 22,
            TextAnchor align = TextAnchor.MiddleCenter, Color? color = null, FontStyle style = FontStyle.Normal)
        {
            var rt = CreateRect(name, parent);
            var txt = rt.gameObject.AddComponent<Text>();
            txt.font = ArtLibrary.UIFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color ?? Color.white;
            txt.fontStyle = style;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.supportRichText = true;
            return txt;
        }

        public static Button CreateButton(string name, Transform parent, string label, Color bgColor,
            UnityAction onClick, int fontSize = 22, Vector2? size = null)
        {
            var rt = CreateRect(name, parent);
            if (size.HasValue) rt.sizeDelta = size.Value;

            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = ArtLibrary.WhiteSprite;
            img.color = bgColor;

            var btn = rt.gameObject.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(onClick);

            var txt = CreateText("Label", rt, label, fontSize, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = new Vector2(8, 4);
            txt.rectTransform.offsetMax = new Vector2(-8, -4);
            txt.raycastTarget = false;

            return btn;
        }

        public static Slider CreateSlider(string name, Transform parent, float value, UnityAction<float> onChanged)
        {
            var rt = CreateRect(name, parent);
            rt.sizeDelta = new Vector2(300, 28);

            var bg = CreateImage("Background", rt, ArtLibrary.WhiteSprite, new Color(0.2f, 0.22f, 0.28f, 1f));
            bg.rectTransform.anchorMin = new Vector2(0f, 0.25f);
            bg.rectTransform.anchorMax = new Vector2(1f, 0.75f);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            var fillArea = CreateRect("Fill Area", rt);
            fillArea.anchorMin = new Vector2(0f, 0.25f);
            fillArea.anchorMax = new Vector2(1f, 0.75f);
            fillArea.offsetMin = Vector2.zero;
            fillArea.offsetMax = Vector2.zero;

            var fill = CreateImage("Fill", fillArea, ArtLibrary.WhiteSprite, AccentGold);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;

            var handleArea = CreateRect("Handle Slide Area", rt);
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = Vector2.zero;
            handleArea.offsetMax = Vector2.zero;

            var handle = CreateImage("Handle", handleArea, ArtLibrary.WhiteSprite, Color.white);
            handle.rectTransform.sizeDelta = new Vector2(20, 28);

            var slider = rt.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = value;
            if (onChanged != null) slider.onValueChanged.AddListener(onChanged);

            return slider;
        }

        public static string BuildItemModifiersRichText(ItemConfig item)
        {
            var sb = new StringBuilder();
            foreach (var kv in item.MainModifiers)
            {
                string color = kv.Value >= 0 ? "#66FF88" : "#FF6666";
                sb.AppendLine($"<color={color}>{StatBlock.FormatModifier(kv.Key, kv.Value)}</color>");
            }
            foreach (var kv in item.SecondaryModifiers)
            {
                string color = kv.Value >= 0 ? "#66FF88" : "#FF6666";
                sb.AppendLine($"<color={color}>{StatBlock.FormatModifier(kv.Key, kv.Value)}</color>");
            }
            return sb.ToString().TrimEnd();
        }

        public static string BuildWeaponStatsRichText(RunState run, WeaponConfig cfg, int level)
        {
            var temp = new WeaponInstance { WeaponId = cfg.Id, Level = level };
            run.ComputeWeaponFinalStats(temp, out float dmg, out float cd, out float range, out float kb, out float crit);
            string typeStr = cfg.Category == WeaponCategory.Melee ? "近战" : "远程";
            return $"类型：{typeStr}  |  品质：<color=#{ColorUtility.ToHtmlStringRGB(ArtLibrary.GetTierColor(level))}>{ArtLibrary.GetTierName(level)}</color>\n" +
                   $"伤害：{dmg:0.#}  |  冷却：{cd:0.00}s\n" +
                   $"射程：{range:0.0}  |  暴击：{crit:0.#}%  |  击退：{kb:0.#}";
        }

        public static string BuildFullStatsRichText(StatBlock stats)
        {
            var sb = new StringBuilder();
            foreach (MainStatType t in System.Enum.GetValues(typeof(MainStatType)))
            {
                float v = stats.Get(t);
                string hex = v > 0.01f ? "#7CFF96" : (v < -0.01f ? "#FF7070" : "#CCCCCC");
                string unit = StatBlock.IsPercentStat(t) ? "%" : "";
                sb.AppendLine($"{StatBlock.GetDisplayName(t)}：<color={hex}>{Mathf.RoundToInt(v)}{unit}</color>");
            }
            sb.AppendLine("----------------");
            foreach (SecondaryStatType s in System.Enum.GetValues(typeof(SecondaryStatType)))
            {
                sb.AppendLine($"{StatBlock.GetDisplayName(s)}：<color=#FFD866>{Mathf.RoundToInt(stats.Get(s))}</color>");
            }
            return sb.ToString().TrimEnd();
        }
    }
}
