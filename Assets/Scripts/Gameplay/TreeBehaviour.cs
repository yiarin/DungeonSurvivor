using System.Collections.Generic;
using UnityEngine;

namespace DungeonSurvivor
{
    /// <summary>
    /// 战场可破坏树木：被武器攻击击碎后掉落回血果、金币，有概率掉落战利品箱。
    /// </summary>
    public class TreeBehaviour : MonoBehaviour
    {
        public static readonly List<TreeBehaviour> ActiveTrees = new List<TreeBehaviour>();

        public float HitRadius { get; private set; } = 0.65f;
        public bool IsDead { get; private set; }

        private float hp;
        private SpriteRenderer sr;
        private float flashTimer;

        public void Initialize(float maxHp = 25f)
        {
            hp = maxHp;
            IsDead = false;
            flashTimer = 0f;

            if (sr == null) sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();

            sr.sprite = ArtLibrary.GetSprite("Enemy/tree/Tree", 100f);
            sr.color = Color.white;
            sr.sortingOrder = 6;

            Vector2 spSize = sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.one;
            float maxDim = Mathf.Max(0.1f, Mathf.Max(spSize.x, spSize.y));
            float scale = 1.55f / maxDim;
            transform.localScale = new Vector3(scale, scale, 1f);

            var existingSh = transform.Find("ContactShadow");
            if (existingSh == null)
            {
                var sh = new GameObject("ContactShadow");
                sh.transform.SetParent(transform, false);
                var shSr = sh.AddComponent<SpriteRenderer>();
                shSr.sprite = ArtLibrary.GetSprite("Stage/Shadow", 16f);
                shSr.sortingOrder = 2;
                existingSh = sh.transform;
            }
            float invScale = scale > 0.01f ? 1f / scale : 1f;
            existingSh.localPosition = new Vector3(0f, -0.58f * invScale, 0f);
            existingSh.localScale = new Vector3(0.85f * invScale, 0.72f * invScale, 1f);

            if (!ActiveTrees.Contains(this))
                ActiveTrees.Add(this);
        }

        private void OnDisable()
        {
            ActiveTrees.Remove(this);
        }

        private void Update()
        {
            if (GameController.Instance != null && GameController.Instance.IsPaused)
                return;
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                sr.color = flashTimer > 0f ? new Color(1f, 0.7f, 0.7f) : Color.white;
            }
        }

        public void TakeDamage(float dmg)
        {
            if (IsDead) return;
            hp -= dmg;
            flashTimer = 0.1f;
            GameEvents.RaiseFloatingText(transform.position + Vector3.up * 0.7f, Mathf.RoundToInt(dmg).ToString(), new Color(0.85f, 0.95f, 0.75f));

            if (hp <= 0f)
            {
                IsDead = true;
                ActiveTrees.Remove(this);
                var director = WaveDirector.Instance;
                if (director != null)
                {
                    director.SpawnPickup(PickupKind.Medicine, transform.position, 5);
                    director.SpawnPickup(PickupKind.Coin, transform.position + Vector3.right * 0.4f, 3);
                    if (Random.value < 0.25f)
                        director.SpawnPickup(PickupKind.GreenCrate, transform.position + Vector3.left * 0.4f, 1);
                }
                Recycle();
            }
        }

        public void Recycle()
        {
            ActiveTrees.Remove(this);
            if (ObjectPool.Instance != null)
                ObjectPool.Instance.Release(gameObject);
            else
                Destroy(gameObject);
        }

        public static void ClearAllTrees()
        {
            for (int i = ActiveTrees.Count - 1; i >= 0; i--)
            {
                if (ActiveTrees[i] != null)
                    ActiveTrees[i].Recycle();
            }
            ActiveTrees.Clear();
        }
    }
}
