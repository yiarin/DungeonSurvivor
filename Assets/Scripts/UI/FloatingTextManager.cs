using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSurvivor
{
    /// <summary>
    /// 战斗世界坐标飘字管理器（伤害数字、暴击、闪避、回血、获得宝箱）。
    /// 在 LateUpdate 中跟随相机完成世界坐标到 Canvas 局部坐标的映射，避免首帧瞬移与移动抖动。
    /// </summary>
    public class FloatingTextManager : MonoBehaviour
    {
        private class Entry
        {
            public RectTransform Rect;
            public Text Label;
            public Vector3 WorldPos;
            public float Elapsed;
            public float Duration;
        }

        private RectTransform container;
        private readonly List<Entry> activeEntries = new List<Entry>();
        private readonly Queue<Entry> pool = new Queue<Entry>();

        public void Initialize(RectTransform parent)
        {
            container = UIStyleFactory.CreateRect("FloatingTextLayer", parent);
            container.anchorMin = Vector2.zero;
            container.anchorMax = Vector2.one;
            container.offsetMin = Vector2.zero;
            container.offsetMax = Vector2.zero;
            GameEvents.OnFloatingTextRequested += SpawnText;
        }

        private void OnDestroy()
        {
            GameEvents.OnFloatingTextRequested -= SpawnText;
        }

        private void SpawnText(Vector3 worldPos, string text, Color color, bool isCrit)
        {
            if (container == null) return;
            Entry e = pool.Count > 0 ? pool.Dequeue() : CreateEntry();
            e.WorldPos = worldPos + new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(0f, 0.18f), 0f);
            e.Elapsed = 0f;
            e.Duration = isCrit ? 0.85f : 0.65f;
            e.Label.text = isCrit ? $"{text}!" : text;
            e.Label.color = color;
            e.Label.fontSize = isCrit ? 28 : 22;

            // 激活前先立即同步初始屏幕位置，避免对象池复用时首帧闪现在旧坐标
            UpdateEntryScreenPosition(e, Camera.main);
            e.Rect.gameObject.SetActive(true);
            activeEntries.Add(e);
        }

        private Entry CreateEntry()
        {
            var txt = UIStyleFactory.CreateText("FloatTxt", container, "", 22, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            var rt = txt.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(220f, 48f);

            var outline = txt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return new Entry { Rect = rt, Label = txt };
        }

        private void LateUpdate()
        {
            if (GameController.Instance != null && GameController.Instance.IsPaused)
                return;
            var cam = Camera.main;
            if (cam == null) return;
            float dt = Time.deltaTime;

            for (int i = activeEntries.Count - 1; i >= 0; i--)
            {
                var e = activeEntries[i];
                e.Elapsed += dt;
                if (e.Elapsed >= e.Duration)
                {
                    e.Rect.gameObject.SetActive(false);
                    activeEntries.RemoveAt(i);
                    pool.Enqueue(e);
                    continue;
                }

                e.WorldPos += Vector3.up * (1.15f * dt);
                UpdateEntryScreenPosition(e, cam);

                Color c = e.Label.color;
                c.a = 1f - Mathf.Clamp01(e.Elapsed / e.Duration);
                e.Label.color = c;
            }
        }

        private void UpdateEntryScreenPosition(Entry e, Camera cam)
        {
            if (cam == null || container == null) return;
            Vector3 screenPos = cam.WorldToScreenPoint(e.WorldPos);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(container, screenPos, null, out Vector2 localPt))
            {
                e.Rect.anchoredPosition = localPt;
            }
        }
    }
}
