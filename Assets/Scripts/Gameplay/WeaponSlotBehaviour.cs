using UnityEngine;

namespace DungeonSurvivor
{
    /// <summary>
    /// 环绕玩家的单把武器行为：支持自动索敌（敌人/树木）、近战突刺挥击与远程自动射击。
    /// </summary>
    public class WeaponSlotBehaviour : MonoBehaviour
    {
        private WeaponInstance weaponInstance;
        private Vector3 orbitOffset;
        private SpriteRenderer sr;
        private float cooldownTimer;
        private float strikeAnimTimer;
        private Vector2 strikeDir;
        private float strikeRange;
        private float recoilOffset;
        private float flipCooldown;

        public void Initialize(WeaponInstance instance, Vector3 localOffset)
        {
            weaponInstance = instance;
            orbitOffset = localOffset;
            cooldownTimer = Random.Range(0f, 0.25f);
            strikeAnimTimer = 0f;
            recoilOffset = 0f;

            if (sr == null) sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();

            sr.sprite = ArtLibrary.GetSprite(instance.Config.SpritePath, 100f);
            sr.color = Color.white;
            sr.sortingOrder = 14;

            Vector2 spSize = sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.one;
            float maxDim = Mathf.Max(0.1f, Mathf.Max(spSize.x, spSize.y));
            float targetSize = instance.Config.Category == WeaponCategory.Melee ? 0.78f : 0.92f;
            float scale = targetSize / maxDim;
            transform.localScale = new Vector3(scale, scale, 1f);
            transform.localPosition = orbitOffset;
        }

        private void Update()
        {
            if (weaponInstance == null || GameController.Instance == null || GameController.Instance.IsPaused || GameController.Instance.FlowState != GameFlowState.WaveCombat)
                return;

            var run = GameController.Instance.Run;
            run.ComputeWeaponFinalStats(weaponInstance, out float damage, out float cooldown, out float range, out float knockback, out float critRate);

            float dt = Time.deltaTime;
            cooldownTimer -= dt;

            // 近战挥拳前冲动画
            if (strikeAnimTimer > 0f)
            {
                strikeAnimTimer -= dt;
                float t = 1f - Mathf.Clamp01(strikeAnimTimer / 0.16f);
                float thrust = Mathf.Sin(t * Mathf.PI) * Mathf.Min(strikeRange * 0.55f, 1.8f);
                transform.localPosition = orbitOffset + (Vector3)(strikeDir * thrust);
            }
            else
            {
                recoilOffset = Mathf.Lerp(recoilOffset, 0f, dt * 16f);
                transform.localPosition = orbitOffset - transform.right * recoilOffset;
            }

            // 寻找射程内最近目标（优先敌人，其次树木）
            Vector3 myWorldPos = transform.position;
            Vector3 targetPos;
            bool hasTarget = TryFindNearestTarget(myWorldPos, range, out targetPos, out EnemyBehaviour targetEnemy, out TreeBehaviour targetTree);

            if (!hasTarget)
            {
                transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.identity, dt * 8f);
                sr.flipY = false;
                return;
            }

            Vector2 aimDir = ((Vector2)(targetPos - myWorldPos)).normalized;
            float angle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.Euler(0f, 0f, angle), dt * 22f);
            if (flipCooldown > 0f) flipCooldown -= dt;
            if (flipCooldown <= 0f)
            {
                if (aimDir.x < -0.15f && !sr.flipY) { sr.flipY = true; flipCooldown = 0.10f; }
                else if (aimDir.x > 0.15f && sr.flipY) { sr.flipY = false; flipCooldown = 0.10f; }
            }

            if (cooldownTimer <= 0f)
            {
                cooldownTimer = cooldown;
                bool isCrit = Random.value * 100f < critRate;
                float finalDamage = isCrit ? damage * weaponInstance.Config.CritMultiplier : damage;

                if (weaponInstance.Config.Category == WeaponCategory.Melee)
                {
                    PerformMeleeStrike(aimDir, finalDamage, knockback, range, isCrit);
                }
                else
                {
                    PerformRangedShot(aimDir, finalDamage, knockback, range, isCrit);
                }
            }
        }

        private void PerformMeleeStrike(Vector2 dir, float damage, float knockback, float range, bool isCrit)
        {
            strikeDir = dir;
            strikeRange = range;
            strikeAnimTimer = 0.16f;
            AudioManager.Instance?.PlaySfx("FistAttack2", 0.75f);

            Vector3 hitCenter = transform.position + (Vector3)(dir * Mathf.Min(range * 0.6f, 1.85f));
            float hitRadius = Mathf.Clamp(range * 0.48f, 1.15f, 2.5f);
            bool hitAny = false;

            var enemies = EnemyBehaviour.ActiveEnemies;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e == null || e.IsDead) continue;
                float r = hitRadius + e.HitRadius;
                if ((e.transform.position - hitCenter).sqrMagnitude <= r * r)
                {
                    e.TakeDamage(damage, dir * knockback, isCrit);
                    PlayerController.Instance?.TryTriggerLifeSteal();
                    hitAny = true;
                }
            }

            var trees = TreeBehaviour.ActiveTrees;
            for (int i = trees.Count - 1; i >= 0; i--)
            {
                var t = trees[i];
                if (t == null || t.IsDead) continue;
                float r = hitRadius + t.HitRadius;
                if ((t.transform.position - hitCenter).sqrMagnitude <= r * r)
                {
                    t.TakeDamage(damage);
                    hitAny = true;
                }
            }

            if (hitAny)
                AudioManager.Instance?.PlaySfx("FistAttackEdEnemy", 0.7f);
        }

        private void PerformRangedShot(Vector2 dir, float damage, float knockback, float range, bool isCrit)
        {
            recoilOffset = 0.22f;
            Vector3 muzzle = transform.position + (Vector3)(dir * 0.45f);
            WaveDirector.Instance?.SpawnBullet(true, muzzle, dir, 17f, damage, knockback, isCrit, range + 2.5f);

            string sfx = weaponInstance.WeaponId == "SubmachineGun" ? "PistolAttack2" : "PistolAttack";
            AudioManager.Instance?.PlaySfx(sfx, 0.55f);
        }

        private bool TryFindNearestTarget(Vector3 origin, float range, out Vector3 targetPos, out EnemyBehaviour bestEnemy, out TreeBehaviour bestTree)
        {
            bestEnemy = null;
            bestTree = null;
            targetPos = Vector3.zero;
            float bestDistSq = range * range;

            var enemies = EnemyBehaviour.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e == null || e.IsDead) continue;
                float dSq = (e.transform.position - origin).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestEnemy = e;
                }
            }

            if (bestEnemy != null)
            {
                targetPos = bestEnemy.transform.position;
                return true;
            }

            var trees = TreeBehaviour.ActiveTrees;
            for (int i = 0; i < trees.Count; i++)
            {
                var t = trees[i];
                if (t == null || t.IsDead) continue;
                float dSq = (t.transform.position - origin).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestTree = t;
                }
            }

            if (bestTree != null)
            {
                targetPos = bestTree.transform.position;
                return true;
            }

            return false;
        }
    }
}
