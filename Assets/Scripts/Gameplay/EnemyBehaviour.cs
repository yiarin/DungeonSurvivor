using System.Collections.Generic;
using UnityEngine;

namespace DungeonSurvivor
{
    /// <summary>
    /// 敌人行为控制器：支持近战小怪（巡逻/追踪/突刺）、远程怪（保持距离射击）、Boss 鼠狗（冲锋+环形弹幕+顶部血条）。
    /// </summary>
    public class EnemyBehaviour : MonoBehaviour
    {
        public static readonly List<EnemyBehaviour> ActiveEnemies = new List<EnemyBehaviour>();

        public EnemyConfig Config { get; private set; }
        public float MaxHealth { get; private set; }
        public float CurrentHealth { get; private set; }
        public float AttackDamage { get; private set; }
        public float HitRadius { get; private set; } = 0.55f;
        public bool IsDead { get; private set; }

        private SpriteRenderer sr;
        private Transform shadowTf;
        private Transform hpBarBg;
        private Transform hpBarFill;

        private Vector2 knockbackVel;
        private float flashTimer;
        private float attackTimer;
        private float dashTimer;
        private Vector2 dashDir;
        private Vector2 patrolTarget;
        private float patrolTimer;
        private float animPhase;
        private float flipCooldown;
        private int bossPatternIndex;

        public void Initialize(EnemyConfig cfg, float hpMult, float dmgMult)
        {
            Config = cfg;
            MaxHealth = Mathf.Max(5f, cfg.MaxHealth * hpMult);
            CurrentHealth = MaxHealth;
            AttackDamage = Mathf.Max(1f, cfg.AttackPower * dmgMult);
            IsDead = false;
            knockbackVel = Vector2.zero;
            flashTimer = 0f;
            attackTimer = Random.Range(0.3f, cfg.AttackCooldown);
            dashTimer = 0f;
            bossPatternIndex = 0;
            animPhase = Random.Range(0f, 6.28f);

            if (sr == null) sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();

            sr.sprite = ArtLibrary.GetSprite(cfg.SpritePath, 100f);
            sr.color = Color.white;
            sr.sortingOrder = cfg.Kind == EnemyKind.Boss ? 12 : 8;

            // 归一化贴图尺寸，避免不同分辨率贴图大小失衡
            float targetWorldSize = cfg.VisualScale * 1.15f;
            Vector2 spSize = sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.one;
            float maxDim = Mathf.Max(0.1f, Mathf.Max(spSize.x, spSize.y));
            float scale = targetWorldSize / maxDim;
            transform.localScale = new Vector3(scale, scale, 1f);
            HitRadius = targetWorldSize * 0.44f;

            EnsureHpBar(scale);
            UpdateHpBar();

            if (!ActiveEnemies.Contains(this))
                ActiveEnemies.Add(this);

            if (cfg.Kind == EnemyKind.Boss)
                GameEvents.RaiseBossHealthChanged(cfg.DisplayName, CurrentHealth, MaxHealth);
        }

        private void EnsureHpBar(float parentScale)
        {
            if (hpBarBg == null)
            {
                var bg = new GameObject("HpBg");
                bg.transform.SetParent(transform, false);
                var bgSr = bg.AddComponent<SpriteRenderer>();
                bgSr.sprite = ArtLibrary.WhiteSprite;
                bgSr.color = new Color(0.1f, 0.1f, 0.1f, 0.8f);
                bgSr.sortingOrder = 18;
                hpBarBg = bg.transform;

                var fill = new GameObject("HpFill");
                fill.transform.SetParent(bg.transform, false);
                var fillSr = fill.AddComponent<SpriteRenderer>();
                fillSr.sprite = ArtLibrary.WhiteSprite;
                fillSr.color = new Color(0.92f, 0.22f, 0.22f, 1f);
                fillSr.sortingOrder = 19;
                hpBarFill = fill.transform;
            }

            float invScale = parentScale > 0.01f ? 1f / parentScale : 1f;
            hpBarBg.localPosition = new Vector3(0f, (HitRadius + 0.35f) * invScale, 0f);
            hpBarBg.localScale = new Vector3(1.05f * invScale, 0.12f * invScale, 1f);

            if (shadowTf == null)
            {
                var sh = new GameObject("ContactShadow");
                sh.transform.SetParent(transform, false);
                var shSr = sh.AddComponent<SpriteRenderer>();
                shSr.sprite = ArtLibrary.GetSprite("Stage/Shadow", 16f);
                shSr.sortingOrder = 2;
                shadowTf = sh.transform;
            }
            shadowTf.localPosition = new Vector3(0f, -HitRadius * 0.92f * invScale, 0f);
            shadowTf.localScale = new Vector3(HitRadius * 1.35f * invScale, HitRadius * 1.15f * invScale, 1f);
        }

        private void UpdateHpBar()
        {
            if (hpBarBg == null || hpBarFill == null) return;
            bool show = Config.Kind != EnemyKind.Boss && CurrentHealth < MaxHealth && !IsDead;
            hpBarBg.gameObject.SetActive(show);
            if (!show) return;
            float ratio = Mathf.Clamp01(CurrentHealth / MaxHealth);
            hpBarFill.localScale = new Vector3(ratio, 0.72f, 1f);
            hpBarFill.localPosition = new Vector3(-(1f - ratio) * 0.5f, 0f, 0f);
        }

        private void OnDisable()
        {
            ActiveEnemies.Remove(this);
        }

        private void Update()
        {
            if (IsDead || GameController.Instance == null || GameController.Instance.IsPaused || GameController.Instance.FlowState != GameFlowState.WaveCombat)
                return;

            float dt = Time.deltaTime;

            // 受击闪白
            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                sr.color = flashTimer > 0f ? new Color(1f, 0.45f, 0.45f) : Color.white;
            }

            // 击退衰减
            if (knockbackVel.sqrMagnitude > 0.01f)
            {
                transform.position += (Vector3)(knockbackVel * dt);
                knockbackVel = Vector2.Lerp(knockbackVel, Vector2.zero, dt * 10f);
            }

            var player = PlayerController.Instance;
            if (player == null || player.IsDead) return;

            Vector3 toPlayer = player.transform.position - transform.position;
            float dist = toPlayer.magnitude;
            Vector2 dirToPlayer = dist > 0.001f ? (Vector2)(toPlayer / dist) : Vector2.right;

            if (flipCooldown > 0f) flipCooldown -= dt;
            if (flipCooldown <= 0f)
            {
                if (dirToPlayer.x < -0.18f && !sr.flipX) { sr.flipX = true; flipCooldown = 0.12f; }
                else if (dirToPlayer.x > 0.18f && sr.flipX) { sr.flipX = false; flipCooldown = 0.12f; }
            }

            attackTimer -= dt;

            // 行为机
            if (dashTimer > 0f)
            {
                dashTimer -= dt;
                transform.position += (Vector3)(dashDir * (Config.DashOrBulletSpeed * dt));
            }
            else
            {
                switch (Config.Kind)
                {
                    case EnemyKind.Melee:
                        UpdateMeleeAI(dt, dist, dirToPlayer);
                        break;
                    case EnemyKind.Ranged:
                        UpdateRangedAI(dt, dist, dirToPlayer);
                        break;
                    case EnemyKind.Boss:
                        UpdateBossAI(dt, dist, dirToPlayer);
                        break;
                }
            }

            // 轻微走路上下跳动
            animPhase += dt * 9f;
            float bob = Mathf.Sin(animPhase) * 0.03f;
            transform.rotation = Quaternion.Euler(0f, 0f, bob * 80f);

            if (ArenaBuilder.Instance != null)
                transform.position = ArenaBuilder.Instance.ClampInsideArena(transform.position, 0.5f);

            // 与玩家接触伤害
            float contactDist = HitRadius + player.HitRadius;
            if ((player.transform.position - transform.position).sqrMagnitude <= contactDist * contactDist)
            {
                player.TakeDamage(AttackDamage);
            }
        }

        private void UpdateMeleeAI(float dt, float dist, Vector2 dir)
        {
            if (dist <= Config.DetectRange)
            {
                if (dist <= Config.AttackRange * 1.8f && attackTimer <= 0f)
                {
                    // 突刺攻击
                    dashDir = dir;
                    dashTimer = 0.25f;
                    attackTimer = Config.AttackCooldown;
                }
                else
                {
                    transform.position += (Vector3)(dir * (Config.ChaseSpeed * dt));
                }
            }
            else
            {
                PatrolMove(dt);
            }
        }

        private void UpdateRangedAI(float dt, float dist, Vector2 dir)
        {
            float preferredDist = Config.AttackRange * 0.72f;
            if (dist > Config.AttackRange)
            {
                transform.position += (Vector3)(dir * (Config.ChaseSpeed * dt));
            }
            else if (dist < preferredDist * 0.55f)
            {
                transform.position -= (Vector3)(dir * (Config.PatrolSpeed * 0.8f * dt));
            }

            if (dist <= Config.AttackRange && attackTimer <= 0f)
            {
                attackTimer = Config.AttackCooldown;
                WaveDirector.Instance?.SpawnBullet(false, transform.position, dir, Config.DashOrBulletSpeed, AttackDamage, 0f, false, Config.AttackRange + 4f);
            }
        }

        private void UpdateBossAI(float dt, float dist, Vector2 dir)
        {
            transform.position += (Vector3)(dir * (Config.ChaseSpeed * dt));

            if (attackTimer <= 0f)
            {
                bossPatternIndex = (bossPatternIndex + 1) % 2;
                if (bossPatternIndex == 0)
                {
                    // 高速扑击冲锋
                    dashDir = dir;
                    dashTimer = 0.45f;
                    attackTimer = Config.AttackCooldown;
                    AudioManager.Instance?.PlaySfx("MouseDogAttack");
                }
                else
                {
                    // 8 方向环形弹幕
                    int bullets = 8;
                    float baseAngle = Mathf.Atan2(dir.y, dir.x);
                    for (int i = 0; i < bullets; i++)
                    {
                        float a = baseAngle + (Mathf.PI * 2f / bullets) * i;
                        Vector2 bDir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        WaveDirector.Instance?.SpawnBullet(false, transform.position, bDir, 7.5f, AttackDamage, 0f, false, 16f);
                    }
                    attackTimer = Config.AttackCooldown + 0.4f;
                    AudioManager.Instance?.PlaySfx("MouseDogAttack");
                }
            }
        }

        private void PatrolMove(float dt)
        {
            patrolTimer -= dt;
            if (patrolTimer <= 0f)
            {
                patrolTimer = Random.Range(1.5f, 3.0f);
                patrolTarget = ArenaBuilder.Instance != null ? (Vector2)ArenaBuilder.Instance.GetRandomPointInside(1.5f) : Vector2.zero;
            }
            Vector2 d = patrolTarget - (Vector2)transform.position;
            if (d.sqrMagnitude > 0.25f)
                transform.position += (Vector3)(d.normalized * (Config.PatrolSpeed * dt));
        }

        public void TakeDamage(float dmg, Vector2 knockbackImpulse, bool isCrit)
        {
            if (IsDead) return;
            CurrentHealth -= dmg;
            flashTimer = 0.1f;

            float kbResist = Config.Kind == EnemyKind.Boss ? 0.1f : 0.7f;
            knockbackVel += knockbackImpulse * kbResist;

            if (GameController.Instance != null)
                GameController.Instance.Run.TotalDamageDealt += dmg;

            Color txtColor = isCrit ? new Color(1f, 0.85f, 0.2f) : Color.white;
            GameEvents.RaiseFloatingText(transform.position + Vector3.up * (HitRadius + 0.2f), Mathf.RoundToInt(dmg).ToString(), txtColor, isCrit);

            if (Config.Kind == EnemyKind.Boss)
                GameEvents.RaiseBossHealthChanged(Config.DisplayName, Mathf.Max(0f, CurrentHealth), MaxHealth);

            UpdateHpBar();

            if (CurrentHealth <= 0f)
            {
                Die();
            }
        }

        private void Die()
        {
            IsDead = true;
            ActiveEnemies.Remove(this);

            if (GameController.Instance != null)
            {
                GameController.Instance.Run.KillsThisRun++;
                SpawnLoot();
            }

            if (Config.Kind == EnemyKind.Boss)
            {
                GameEvents.RaiseBossCleared();
            }

            Recycle();
        }

        private void SpawnLoot()
        {
            var director = WaveDirector.Instance;
            if (director == null) return;

            var balance = GameDatabase.Balance;
            bool shouldDropCoins = Config.Kind == EnemyKind.Boss || Random.value < balance.NormalEnemyCoinDropChance;
            if (shouldDropCoins)
            {
                int coins = Random.Range(Config.CoinDropMin, Config.CoinDropMax + 1);
                int dropPieces = Config.Kind == EnemyKind.Boss ? 10 : Mathf.Min(coins, 3);
                int valuePerPiece = Mathf.Max(1, Mathf.RoundToInt((float)coins / dropPieces));

                for (int i = 0; i < dropPieces; i++)
                {
                    Vector3 offset = (Vector3)(Random.insideUnitCircle * 0.65f);
                    director.SpawnPickup(PickupKind.Coin, transform.position + offset, valuePerPiece);
                }
            }

            float luck = GameController.Instance.Run.ComputedStats.Get(MainStatType.Luck);
            if (Config.Kind == EnemyKind.Boss)
            {
                director.SpawnPickup(PickupKind.RedCrate, transform.position, 2);
            }
            else
            {
                float medChance = Mathf.Clamp(0.06f + luck * 0.002f, 0.05f, 0.22f);
                if (Random.value < medChance)
                    director.SpawnPickup(PickupKind.Medicine, transform.position + Vector3.right * 0.35f, 4);

                float rawCrateChance = Mathf.Clamp(balance.NormalEnemyBaseCrateChance + luck * balance.NormalEnemyCrateLuckPerPoint, 0.02f, balance.NormalEnemyMaxCrateChance);
                float crateChance = rawCrateChance * balance.NormalEnemyCrateChanceScale;
                if (Random.value < crateChance)
                    director.SpawnPickup(PickupKind.GreenCrate, transform.position + Vector3.left * 0.35f, 1);
            }
        }

        public void Recycle()
        {
            ActiveEnemies.Remove(this);
            if (ObjectPool.Instance != null)
                ObjectPool.Instance.Release(gameObject);
            else
                Destroy(gameObject);
        }

        public static void ClearAllEnemies()
        {
            for (int i = ActiveEnemies.Count - 1; i >= 0; i--)
            {
                if (ActiveEnemies[i] != null)
                    ActiveEnemies[i].Recycle();
            }
            ActiveEnemies.Clear();
            GameEvents.RaiseBossCleared();
        }
    }
}
