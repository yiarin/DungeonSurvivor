using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSurvivor
{
    /// <summary>
    /// 波次导演：负责倒计时、预警标记生成、按波次与难度倍率分批刷怪（近战/远程/Boss）、树木生成及对象池调用。
    /// </summary>
    public class WaveDirector : MonoBehaviour
    {
        public static WaveDirector Instance { get; private set; }

        public float RemainingTime { get; private set; }
        public float TotalWaveTime { get; private set; }

        private bool waveRunning;
        private readonly List<Coroutine> activeCoroutines = new List<Coroutine>();
        private readonly List<GameObject> activeWarnings = new List<GameObject>();
        private bool countdownSfxPlayed;

        private void Awake()
        {
            Instance = this;
        }

        public void StartWave(RunState run)
        {
            StopWaveAndCleanup();

            var waveCfg = GameDatabase.GetWave(run.CurrentWave);
            var diffCfg = run.SelectedDifficulty;

            TotalWaveTime = waveCfg.DurationSeconds;
            RemainingTime = TotalWaveTime;
            waveRunning = true;
            countdownSfxPlayed = false;

            GameEvents.RaiseWaveProgressChanged(run.CurrentWave, RemainingTime, TotalWaveTime);

            // 生成树木
            for (int i = 0; i < waveCfg.TreeCount; i++)
            {
                Vector3 pos = FindSafeSpawnPoint(4.5f);
                SpawnTree(pos);
            }

            // 计算本波敌人总数（受难度倍率影响）
            int meleeTotal = Mathf.Max(3, Mathf.RoundToInt(waveCfg.MeleeCount * diffCfg.SpawnCountMultiplier));
            int rangedTotal = Mathf.Max(1, Mathf.RoundToInt(waveCfg.RangedCount * diffCfg.SpawnCountMultiplier));
            int bossTotal = waveCfg.BossCount;

            activeCoroutines.Add(StartCoroutine(SpawnBatchRoutine("xiami", meleeTotal, TotalWaveTime * 0.82f, diffCfg)));
            activeCoroutines.Add(StartCoroutine(SpawnBatchRoutine("dapan", rangedTotal, TotalWaveTime * 0.85f, diffCfg)));

            if (bossTotal > 0)
            {
                activeCoroutines.Add(StartCoroutine(SpawnBossDelayed(3.5f, diffCfg)));
            }
        }

        private void Update()
        {
            if (!waveRunning || GameController.Instance == null || GameController.Instance.IsPaused || GameController.Instance.FlowState != GameFlowState.WaveCombat)
                return;

            RemainingTime -= Time.deltaTime;
            if (RemainingTime <= 5.1f && !countdownSfxPlayed)
            {
                countdownSfxPlayed = true;
                AudioManager.Instance?.PlaySfx("TimeDown", 0.7f);
            }

            if (RemainingTime <= 0f)
            {
                RemainingTime = 0f;
                waveRunning = false;
                GameEvents.RaiseWaveProgressChanged(GameController.Instance.Run.CurrentWave, 0f, TotalWaveTime);
                FinishWaveCleanup();
                GameController.Instance.OnWaveSurvived();
                return;
            }

            GameEvents.RaiseWaveProgressChanged(GameController.Instance.Run.CurrentWave, RemainingTime, TotalWaveTime);
        }

        private IEnumerator SpawnBatchRoutine(string enemyId, int count, float spreadDuration, DifficultyConfig diff)
        {
            if (count <= 0) yield break;
            float interval = Mathf.Max(0.45f, spreadDuration / count);

            yield return new WaitForSeconds(Random.Range(0.4f, 1.2f));
            for (int i = 0; i < count; i++)
            {
                if (!waveRunning) yield break;

                // 限制同屏敌人上限避免卡顿
                while (waveRunning && EnemyBehaviour.ActiveEnemies.Count >= 45)
                    yield return new WaitForSeconds(0.5f);

                if (!waveRunning) yield break;
                Vector3 pos = FindSafeSpawnPoint(5.0f);
                activeCoroutines.Add(StartCoroutine(SpawnWithWarning(enemyId, pos, diff)));
                yield return new WaitForSeconds(interval * Random.Range(0.75f, 1.25f));
            }
        }

        private IEnumerator SpawnBossDelayed(float delay, DifficultyConfig diff)
        {
            yield return new WaitForSeconds(delay);
            if (!waveRunning) yield break;
            Vector3 pos = FindSafeSpawnPoint(7.5f);
            activeCoroutines.Add(StartCoroutine(SpawnWithWarning("MouseDog", pos, diff, 1.5f)));
        }

        private IEnumerator SpawnWithWarning(string enemyId, Vector3 pos, DifficultyConfig diff, float warningSeconds = 1.0f)
        {
            var warnObj = ObjectPool.Instance.Get("SpawnWarning", () =>
            {
                var go = new GameObject("SpawnWarning");
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = ArtLibrary.GetSprite("Enemy/CreateSprite", 100f);
                sr.sortingOrder = 4;
                return go;
            }, pos, Quaternion.identity);

            var warnSr = warnObj.GetComponent<SpriteRenderer>();
            warnObj.transform.localScale = enemyId == "MouseDog" ? new Vector3(1.5f, 1.5f, 1f) : new Vector3(0.75f, 0.75f, 1f);
            activeWarnings.Add(warnObj);
            AudioManager.Instance?.PlaySfx("CreateSpriteBegin", 0.35f);

            float t = 0f;
            while (t < warningSeconds)
            {
                if (!waveRunning)
                {
                    activeWarnings.Remove(warnObj);
                    ObjectPool.Instance?.Release(warnObj);
                    yield break;
                }
                t += Time.deltaTime;
                if (warnSr != null)
                {
                    float pulse = 0.55f + 0.45f * Mathf.Sin(t * 18f);
                    warnSr.color = new Color(1f, 0.25f, 0.25f, pulse);
                }
                yield return null;
            }

            activeWarnings.Remove(warnObj);
            ObjectPool.Instance?.Release(warnObj);

            if (!waveRunning) yield break;

            var cfg = GameDatabase.GetEnemy(enemyId);
            var enemyObj = ObjectPool.Instance.Get("Enemy", () =>
            {
                var go = new GameObject("Enemy");
                go.AddComponent<SpriteRenderer>();
                go.AddComponent<EnemyBehaviour>();
                return go;
            }, pos, Quaternion.identity);

            var enemy = enemyObj.GetComponent<EnemyBehaviour>();
            float waveHpScale = 1f + (GameController.Instance.Run.CurrentWave - 1) * 0.22f;
            enemy.Initialize(cfg, diff.EnemyHpMultiplier * waveHpScale, diff.EnemyDamageMultiplier);
            AudioManager.Instance?.PlaySfx("CreateSpriteEnd", 0.3f);
        }

        public void SpawnTree(Vector3 pos)
        {
            var treeObj = ObjectPool.Instance.Get("Tree", () =>
            {
                var go = new GameObject("Tree");
                go.AddComponent<SpriteRenderer>();
                go.AddComponent<TreeBehaviour>();
                return go;
            }, pos, Quaternion.identity);
            treeObj.GetComponent<TreeBehaviour>().Initialize(22f + GameController.Instance.Run.CurrentWave * 6f);
        }

        public void SpawnBullet(bool fromPlayer, Vector3 pos, Vector2 dir, float speed, float dmg, float kb, bool isCrit, float maxRange)
        {
            var obj = ObjectPool.Instance.Get("Projectile", () =>
            {
                var go = new GameObject("Projectile");
                go.AddComponent<SpriteRenderer>();
                go.AddComponent<ProjectileBehaviour>();
                return go;
            }, pos, Quaternion.identity);
            obj.GetComponent<ProjectileBehaviour>().Initialize(fromPlayer, dir, speed, dmg, kb, isCrit, maxRange);
        }

        public void SpawnPickup(PickupKind kind, Vector3 pos, int value)
        {
            var obj = ObjectPool.Instance.Get("Pickup", () =>
            {
                var go = new GameObject("Pickup");
                go.AddComponent<SpriteRenderer>();
                go.AddComponent<PickupBehaviour>();
                return go;
            }, pos, Quaternion.identity);
            obj.GetComponent<PickupBehaviour>().Initialize(kind, value);
        }

        private Vector3 FindSafeSpawnPoint(float minDistFromPlayer)
        {
            Vector3 playerPos = PlayerController.Instance != null ? PlayerController.Instance.transform.position : Vector3.zero;
            for (int attempt = 0; attempt < 25; attempt++)
            {
                Vector3 candidate = ArenaBuilder.Instance != null
                    ? ArenaBuilder.Instance.GetRandomPointInside(1.3f)
                    : new Vector3(Random.Range(-10f, 10f), Random.Range(-6f, 6f), 0f);
                if (Vector2.Distance(candidate, playerPos) >= minDistFromPlayer)
                    return candidate;
            }
            return ArenaBuilder.Instance != null ? ArenaBuilder.Instance.GetRandomPointInside(1.3f) : Vector3.right * 6f;
        }

        private void FinishWaveCleanup()
        {
            StopAllWaveCoroutines();
            ClearWarnings();
            EnemyBehaviour.ClearAllEnemies();
            TreeBehaviour.ClearAllTrees();
            PickupBehaviour.CollectRemainingToStorageAndClear();
        }

        public void StopWaveAndCleanup()
        {
            waveRunning = false;
            StopAllWaveCoroutines();
            ClearWarnings();
            EnemyBehaviour.ClearAllEnemies();
            TreeBehaviour.ClearAllTrees();
            for (int i = PickupBehaviour.ActivePickups.Count - 1; i >= 0; i--)
                PickupBehaviour.ActivePickups[i]?.Recycle();
            PickupBehaviour.ActivePickups.Clear();
        }

        private void StopAllWaveCoroutines()
        {
            foreach (var c in activeCoroutines)
            {
                if (c != null) StopCoroutine(c);
            }
            activeCoroutines.Clear();
        }

        private void ClearWarnings()
        {
            for (int i = activeWarnings.Count - 1; i >= 0; i--)
            {
                if (activeWarnings[i] != null)
                    ObjectPool.Instance?.Release(activeWarnings[i]);
            }
            activeWarnings.Clear();
        }
    }
}
