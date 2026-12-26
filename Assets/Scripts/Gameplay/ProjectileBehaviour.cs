using UnityEngine;

namespace DungeonSurvivor
{
    /// <summary>
    /// 通用弹道（支持玩家子弹与敌人子弹），由 ObjectPool 复用管理。
    /// </summary>
    public class ProjectileBehaviour : MonoBehaviour
    {
        private Vector2 direction;
        private float speed;
        private float damage;
        private float knockback;
        private bool isCrit;
        private bool fromPlayer;
        private float lifeTimer;
        private float hitRadius;
        private SpriteRenderer sr;

        public void Initialize(bool isPlayerBullet, Vector2 dir, float moveSpeed, float dmg, float kb, bool crit, float maxRange)
        {
            fromPlayer = isPlayerBullet;
            direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
            speed = moveSpeed;
            damage = dmg;
            knockback = kb;
            isCrit = crit;
            lifeTimer = Mathf.Clamp(maxRange / Mathf.Max(1f, moveSpeed), 0.35f, 4.5f);
            hitRadius = isPlayerBullet ? 0.45f : 0.42f;

            if (sr == null) sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();

            if (fromPlayer)
            {
                sr.sprite = ArtLibrary.GetSprite("Weapon/Ranged/Bullet/Bullet_1", 100f);
                sr.color = isCrit ? new Color(1f, 0.85f, 0.25f) : Color.white;
                transform.localScale = isCrit ? new Vector3(0.75f, 0.75f, 1f) : new Vector3(0.55f, 0.55f, 1f);
            }
            else
            {
                sr.sprite = ArtLibrary.GetSprite("Enemy/Ranged/Enemy_Bullet1", 100f);
                sr.color = new Color(1f, 0.32f, 0.32f);
                transform.localScale = new Vector3(0.65f, 0.65f, 1f);
            }
            sr.sortingOrder = 15;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void Update()
        {
            if (GameController.Instance == null || GameController.Instance.FlowState != GameFlowState.WaveCombat)
            {
                Recycle();
                return;
            }
            if (GameController.Instance.IsPaused) return;

            float dt = Time.deltaTime;
            transform.position += (Vector3)(direction * (speed * dt));
            lifeTimer -= dt;

            if (lifeTimer <= 0f || OutOfArena())
            {
                Recycle();
                return;
            }

            if (fromPlayer)
                CheckPlayerBulletHit();
            else
                CheckEnemyBulletHit();
        }

        private bool OutOfArena()
        {
            if (ArenaBuilder.Instance == null) return false;
            Vector3 p = transform.position;
            return Mathf.Abs(p.x) > ArenaBuilder.Instance.HalfWidth + 0.5f ||
                   Mathf.Abs(p.y) > ArenaBuilder.Instance.HalfHeight + 0.5f;
        }

        private void CheckPlayerBulletHit()
        {
            Vector3 pos = transform.position;

            // 命中敌人
            var enemies = EnemyBehaviour.ActiveEnemies;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e == null || e.IsDead) continue;
                float r = hitRadius + e.HitRadius;
                if ((e.transform.position - pos).sqrMagnitude <= r * r)
                {
                    e.TakeDamage(damage, direction * knockback, isCrit);
                    PlayerController.Instance?.TryTriggerLifeSteal();
                    Recycle();
                    return;
                }
            }

            // 命中树木
            var trees = TreeBehaviour.ActiveTrees;
            for (int i = trees.Count - 1; i >= 0; i--)
            {
                var t = trees[i];
                if (t == null || t.IsDead) continue;
                float r = hitRadius + t.HitRadius;
                if ((t.transform.position - pos).sqrMagnitude <= r * r)
                {
                    t.TakeDamage(damage);
                    Recycle();
                    return;
                }
            }
        }

        private void CheckEnemyBulletHit()
        {
            var player = PlayerController.Instance;
            if (player == null || player.IsDead) return;
            float r = hitRadius + player.HitRadius;
            if ((player.transform.position - transform.position).sqrMagnitude <= r * r)
            {
                player.TakeDamage(damage);
                Recycle();
            }
        }

        private void Recycle()
        {
            if (ObjectPool.Instance != null)
                ObjectPool.Instance.Release(gameObject);
            else
                Destroy(gameObject);
        }
    }
}
