using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonSurvivor
{
    /// <summary>
    /// 玩家控制器：WASD/方向键移动、相机跟随、完整属性生效（护甲/闪避/生命再生/生命窃取/移速）及多武器槽环绕管理。
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        public int MaxHealth { get; private set; } = 15;
        public int CurrentHealth { get; private set; } = 15;
        public float HitRadius { get; private set; } = 0.52f;
        public bool IsDead { get; private set; }

        private SpriteRenderer sr;
        private Transform weaponRing;
        private readonly List<WeaponSlotBehaviour> activeWeaponSlots = new List<WeaponSlotBehaviour>();

        private float invincibleTimer;
        private float regenTimer;
        private float walkAnimPhase;
        private Camera mainCam;

        private void Awake()
        {
            Instance = this;
            sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;

            weaponRing = new GameObject("WeaponRing").transform;
            weaponRing.SetParent(transform, false);

            var shadowObj = new GameObject("ContactShadow");
            shadowObj.transform.SetParent(transform, false);
            shadowObj.transform.localPosition = new Vector3(0f, -0.42f, 0f);
            shadowObj.transform.localScale = new Vector3(0.58f, 0.50f, 1f);
            var shadowSr = shadowObj.AddComponent<SpriteRenderer>();
            shadowSr.sprite = ArtLibrary.GetSprite("Stage/Shadow", 16f);
            shadowSr.sortingOrder = 2;

            mainCam = Camera.main;
        }

        public void PrepareForWave(RunState run)
        {
            IsDead = false;
            invincibleTimer = 0f;
            regenTimer = 0f;
            transform.position = Vector3.zero;
            transform.rotation = Quaternion.identity;

            // 更新角色外观
            sr.sprite = ArtLibrary.GetSprite(run.SelectedRole.SpritePath, 100f);
            sr.color = Color.white;
            Vector2 spSize = sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.one;
            float maxDim = Mathf.Max(0.1f, Mathf.Max(spSize.x, spSize.y));
            float scale = 1.25f / maxDim;
            transform.localScale = new Vector3(scale, scale, 1f);

            // 每波开始回满血
            MaxHealth = Mathf.Max(5, Mathf.RoundToInt(run.ComputedStats.Get(MainStatType.MaxHealth)));
            CurrentHealth = MaxHealth;
            GameEvents.RaisePlayerHealthChanged(CurrentHealth, MaxHealth);

            RebuildWeapons(run);

            if (mainCam == null) mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.orthographic = true;
                mainCam.orthographicSize = 7.5f;
                mainCam.transform.position = new Vector3(0f, 0f, -10f);
            }
        }

        public void RebuildWeapons(RunState run)
        {
            foreach (var slot in activeWeaponSlots)
            {
                if (slot != null) Destroy(slot.gameObject);
            }
            activeWeaponSlots.Clear();

            int count = run.EquippedWeapons.Count;
            if (count == 0) return;

            float radius = 1.25f / Mathf.Max(0.2f, transform.localScale.x);
            for (int i = 0; i < count; i++)
            {
                float angle = (Mathf.PI * 2f / count) * i;
                Vector3 offset = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);

                var wObj = new GameObject($"WeaponSlot_{i}_{run.EquippedWeapons[i].WeaponId}");
                wObj.transform.SetParent(weaponRing, false);
                var behaviour = wObj.AddComponent<WeaponSlotBehaviour>();
                behaviour.Initialize(run.EquippedWeapons[i], offset);
                activeWeaponSlots.Add(behaviour);
            }
        }

        private void Update()
        {
            if (IsDead || GameController.Instance == null || GameController.Instance.IsPaused || GameController.Instance.FlowState != GameFlowState.WaveCombat)
                return;

            float dt = Time.deltaTime;
            var stats = GameController.Instance.Run.ComputedStats;

            // 1. 移动输入（优先新版 InputSystem，同时支持方向键）
            Vector2 move = ReadMoveInput();
            if (move.sqrMagnitude > 0.001f)
            {
                move.Normalize();
                if (move.x < -0.05f) sr.flipX = true;
                else if (move.x > 0.05f) sr.flipX = false;

                float baseSpeed = 5.4f;
                float speedMult = 1f + stats.Get(MainStatType.MoveSpeed) / 100f;
                transform.position += (Vector3)(move * (baseSpeed * Mathf.Max(0.4f, speedMult) * dt));

                walkAnimPhase += dt * 13f;
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(walkAnimPhase) * 6f);
            }
            else
            {
                transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.identity, dt * 12f);
            }

            if (ArenaBuilder.Instance != null)
                transform.position = ArenaBuilder.Instance.ClampInsideArena(transform.position, 0.55f);

            // 2. 无敌帧闪烁
            if (invincibleTimer > 0f)
            {
                invincibleTimer -= dt;
                sr.color = invincibleTimer > 0f ? new Color(1f, 0.45f, 0.45f, 0.78f) : Color.white;
            }

            // 3. 生命再生（每 (5 / (1 + recovery * 0.25)) 秒回复 1 点生命）
            float recovery = stats.Get(MainStatType.Recovery);
            if (recovery > 0f && CurrentHealth < MaxHealth)
            {
                float interval = Mathf.Max(0.45f, 4.5f / (1f + recovery * 0.35f));
                regenTimer += dt;
                if (regenTimer >= interval)
                {
                    regenTimer = 0f;
                    Heal(1, showText: true);
                }
            }
        }

        private void LateUpdate()
        {
            if (GameController.Instance == null || GameController.Instance.IsPaused || GameController.Instance.FlowState != GameFlowState.WaveCombat)
                return;

            if (mainCam == null) mainCam = Camera.main;
            if (mainCam == null) return;

            Vector3 target = new Vector3(transform.position.x, transform.position.y, -10f);
            if (ArenaBuilder.Instance != null)
            {
                float camHalfH = mainCam.orthographicSize;
                float camHalfW = camHalfH * mainCam.aspect;
                float clampX = Mathf.Max(0f, ArenaBuilder.Instance.HalfWidth - camHalfW + 1.5f);
                float clampY = Mathf.Max(0f, ArenaBuilder.Instance.HalfHeight - camHalfH + 1.5f);
                target.x = Mathf.Clamp(target.x, -clampX, clampX);
                target.y = Mathf.Clamp(target.y, -clampY, clampY);
            }
            mainCam.transform.position = Vector3.Lerp(mainCam.transform.position, target, Time.deltaTime * 7.5f);
        }

        private Vector2 ReadMoveInput()
        {
            Vector2 move = Vector2.zero;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
            }
            return move;
        }

        public void TakeDamage(float rawDamage)
        {
            if (IsDead || invincibleTimer > 0f) return;

            var stats = GameController.Instance.Run.ComputedStats;

            // 闪避判定
            float dodge = Mathf.Clamp(stats.Get(MainStatType.Dodge), 0f, 60f);
            if (Random.value * 100f < dodge)
            {
                invincibleTimer = 0.35f;
                GameEvents.RaiseFloatingText(transform.position + Vector3.up * 0.8f, "闪避!", new Color(0.55f, 0.9f, 1f), false);
                return;
            }

            // 护甲减伤
            float armor = stats.Get(MainStatType.Armor);
            float factor = armor >= 0f ? (15f / (15f + armor)) : (1f + Mathf.Abs(armor) * 0.06f);
            int finalDamage = Mathf.Max(1, Mathf.RoundToInt(rawDamage * factor));

            CurrentHealth = Mathf.Max(0, CurrentHealth - finalDamage);
            invincibleTimer = 0.65f;

            GameEvents.RaisePlayerHealthChanged(CurrentHealth, MaxHealth);
            GameEvents.RaiseFloatingText(transform.position + Vector3.up * 0.8f, $"-{finalDamage}", new Color(1f, 0.25f, 0.25f), true);

            if (CurrentHealth <= 0)
            {
                IsDead = true;
                AudioManager.Instance?.PlaySfx("PlayerDead");
                GameController.Instance?.OnPlayerDefeated();
            }
            else
            {
                AudioManager.Instance?.PlaySfx("PlayerGetHurt");
            }
        }

        public void Heal(int amount, bool showText = true)
        {
            if (IsDead || amount <= 0) return;
            int before = CurrentHealth;
            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
            int healed = CurrentHealth - before;
            if (healed > 0)
            {
                GameEvents.RaisePlayerHealthChanged(CurrentHealth, MaxHealth);
                if (showText)
                    GameEvents.RaiseFloatingText(transform.position + Vector3.up * 0.8f, $"+{healed}", new Color(0.32f, 1f, 0.45f), false);
                AudioManager.Instance?.PlaySfx("RecoveryHealth", 0.55f);
            }
        }

        public void TryTriggerLifeSteal()
        {
            if (IsDead || CurrentHealth >= MaxHealth || GameController.Instance == null) return;
            float lifeSteal = GameController.Instance.Run.ComputedStats.Get(MainStatType.LifeSteal);
            if (lifeSteal <= 0f) return;
            if (Random.value * 100f < lifeSteal)
            {
                Heal(1, showText: true);
            }
        }
    }
}
