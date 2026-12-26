using System.Collections.Generic;
using UnityEngine;

namespace DungeonSurvivor
{
    /// <summary>
    /// 动态战场构建器：根据 MapSize 生成地板、四周边界、随机地面装饰，并提供安全边界裁剪。
    /// </summary>
    public class ArenaBuilder : MonoBehaviour
    {
        public static ArenaBuilder Instance { get; private set; }

        public float HalfWidth { get; private set; } = 15f;
        public float HalfHeight { get; private set; } = 10f;

        private Transform arenaRoot;

        private void Awake()
        {
            Instance = this;
        }

        public void BuildArena(float mapSizeStat)
        {
            if (arenaRoot != null)
                Destroy(arenaRoot.gameObject);

            arenaRoot = new GameObject("ArenaRoot").transform;
            arenaRoot.SetParent(transform, false);

            float scaleFactor = Mathf.Clamp(mapSizeStat / 100f, 0.8f, 2.0f);
            HalfWidth = 14.5f * scaleFactor;
            HalfHeight = 9.5f * scaleFactor;

            // 1. 地板背景：大部分使用简洁低对比度深色地牢石砖，少量（约 12%）随机混入细微裂纹石砖，避免地面杂乱抢眼
            var floorTile = ArtLibrary.GetSprite("Stage/Background/BackGround_Content", 16f);
            var crackTile = ArtLibrary.GetSprite("Stage/Sprite-0001", 16f);
            float tileSize = 1.6f;
            int cols = Mathf.CeilToInt((HalfWidth * 2f + 1.6f) / tileSize);
            int rows = Mathf.CeilToInt((HalfHeight * 2f + 1.6f) / tileSize);
            float startX = -cols * tileSize * 0.5f + tileSize * 0.5f;
            float startY = -rows * tileSize * 0.5f + tileSize * 0.5f;

            var floorContainer = new GameObject("ArenaFloorTiles").transform;
            floorContainer.SetParent(arenaRoot, false);
            Vector3 floorTileScale = Vector3.one;
            if (floorTile != null)
            {
                Vector2 sz = floorTile.bounds.size;
                if (sz.x > 0.01f && sz.y > 0.01f)
                    floorTileScale = new Vector3(tileSize / sz.x, tileSize / sz.y, 1f);
            }

            for (int x = 0; x < cols; x++)
            {
                for (int y = 0; y < rows; y++)
                {
                    var t = new GameObject($"Tile_{x}_{y}");
                    t.transform.SetParent(floorContainer, false);
                    t.transform.position = new Vector3(startX + x * tileSize, startY + y * tileSize, 0f);
                    t.transform.localScale = floorTileScale;
                    var sr = t.AddComponent<SpriteRenderer>();
                    bool useCrack = crackTile != null && crackTile != ArtLibrary.WhiteSprite && Random.value < 0.12f;
                    sr.sprite = useCrack ? crackTile : floorTile;
                    // 极轻微明暗变化，保持暗色低对比度，突出前景角色、敌人与弹幕
                    float shade = ((x + y) % 2 == 0) ? 0.96f : 0.91f;
                    sr.color = new Color(shade, shade, shade, 1f);
                    sr.sortingOrder = -20;
                }
            }

            // 2. 四周地牢石墙边界：按砖块分段拼接
            CreateBorderBar("Border_Top", new Vector3(0f, HalfHeight + 0.6f, 0f), new Vector2(HalfWidth * 2f + 2.4f, 1.2f), true);
            CreateBorderBar("Border_Bottom", new Vector3(0f, -HalfHeight - 0.6f, 0f), new Vector2(HalfWidth * 2f + 2.4f, 1.2f), true);
            CreateBorderBar("Border_Left", new Vector3(-HalfWidth - 0.6f, 0f, 0f), new Vector2(1.2f, HalfHeight * 2f + 2.4f), false);
            CreateBorderBar("Border_Right", new Vector3(HalfWidth + 0.6f, 0f, 0f), new Vector2(1.2f, HalfHeight * 2f + 2.4f), false);
        }

        private void CreateBorderBar(string objName, Vector3 pos, Vector2 size, bool horizontal)
        {
            var container = new GameObject(objName).transform;
            container.SetParent(arenaRoot, false);
            var wallSprite = ArtLibrary.GetSprite(horizontal ? "Stage/Background/Boundary1" : "Stage/Background/Boundary2", 16f);
            Vector2 spSize = wallSprite != null ? (Vector2)wallSprite.bounds.size : Vector2.one;
            float segLen = 1.2f;
            int count = Mathf.Max(1, Mathf.CeilToInt((horizontal ? size.x : size.y) / segLen));
            float actualStep = (horizontal ? size.x : size.y) / count;

            for (int i = 0; i < count; i++)
            {
                var seg = new GameObject($"Wall_{i}");
                seg.transform.SetParent(container, false);
                float offset = -((count - 1) * 0.5f - i) * actualStep;
                seg.transform.position = horizontal
                    ? new Vector3(pos.x + offset, pos.y, 0f)
                    : new Vector3(pos.x, pos.y + offset, 0f);
                var sr = seg.AddComponent<SpriteRenderer>();
                sr.sprite = wallSprite;
                sr.color = Color.white;
                sr.sortingOrder = -5;
                if (spSize.x > 0.01f && spSize.y > 0.01f)
                {
                    float w = horizontal ? actualStep : size.x;
                    float h = horizontal ? size.y : actualStep;
                    seg.transform.localScale = new Vector3(w / spSize.x, h / spSize.y, 1f);
                }
            }
        }

        public Vector3 ClampInsideArena(Vector3 pos, float padding = 0.6f)
        {
            pos.x = Mathf.Clamp(pos.x, -HalfWidth + padding, HalfWidth - padding);
            pos.y = Mathf.Clamp(pos.y, -HalfHeight + padding, HalfHeight - padding);
            pos.z = 0f;
            return pos;
        }

        public Vector3 GetRandomPointInside(float padding = 1.4f)
        {
            return new Vector3(
                Random.Range(-HalfWidth + padding, HalfWidth - padding),
                Random.Range(-HalfHeight + padding, HalfHeight - padding),
                0f);
        }
    }
}
