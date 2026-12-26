using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSurvivor
{
    /// <summary>
    /// 战斗世界坐标飘字管理器（伤害数字、暴击、闪避、回血、获得宝箱）。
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
            e.WorldPos = worldPos + new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0f, 0.2f), 0f);
            e.Elapsed = 0f;
            e.Duration = isCrit ? 0.85f : 0.65f;
            e.Label.text = isCrit ? $"{text}!" : text;
            e.Label.color = color;
            e.Label.fontSize = isCrit ? 28 : 22;
            e.Rect.gameObject.SetActive(true);
            activeEntries.Add(e);
        }

        private Entry CreateEntry()
        {
            var txt = UIStyleFactory.CreateText("FloatTxt", container, "", 22, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            txt.raycastTarget = false;
            var outline = txt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return new Entry { Rect = txt.rectTransform, Label = txt };
        }

        private void Update()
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

                e.WorldPos += Vector3.up * (1.25f * dt);
                Vector3 screenPos = cam.WorldToScreenPoint(e.WorldPos);
                e.Rect.position = screenPos;

                Color c = e.Label.color;
                c.a = 1f - Mathf.Clamp01(e.Elapsed / e.Duration);
                e.Label.color = c;
            }
        }
    }
}
