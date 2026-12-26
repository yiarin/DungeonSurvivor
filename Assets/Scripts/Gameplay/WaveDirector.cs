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

        public const int MaxConcurrentEnemies = 45;

        public float RemainingTime { get; private set; }
        public float TotalWaveTime { get; private set; }

        private bool waveRunning;
        private readonly List<Coroutine> activeCoroutines = new List<Coroutine>();
        private readonly List<GameObject> activeWarnings = new List<GameObject>();
        private int pendingSpawnCount;
        private bool countdownSfxPlayed;

        public int ActiveAndPendingEnemyCount => EnemyBehaviour.ActiveEnemies.Count + pendingSpawnCount;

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
            int meleeTotal = Mathf.Max(5, Mathf.RoundToInt(waveCfg.MeleeCount * diffCfg.SpawnCountMultiplier));
            int rangedTotal = Mathf.Max(2, Mathf.RoundToInt(waveCfg.RangedCount * diffCfg.SpawnCountMultiplier));
            int bossTotal = waveCfg.BossCount;

            // 延长生成时间至接近波次结束（预留约 2.0s 给预警与收尾），避免后期长时间无怪可打
            float spawnWindow = Mathf.Max(6f, TotalWaveTime - 2.0f);
            activeCoroutines.Add(StartCoroutine(SpawnBatchRoutine("xiami", meleeTotal, spawnWindow, diffCfg, minGroup: 2, maxGroup: 4)));
            activeCoroutines.Add(StartCoroutine(SpawnBatchRoutine("dapan", rangedTotal, spawnWindow, diffCfg, minGroup: 1, maxGroup: 2)));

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

        private IEnumerator SpawnBatchRoutine(string enemyId, int totalCount, float spreadDuration, DifficultyConfig diff, int minGroup, int maxGroup)
        {
            if (totalCount <= 0) yield break;

            yield return new WaitForSeconds(Random.Range(0.25f, 0.7f));
            int spawned = 0;

            while (waveRunning && spawned < totalCount)
            {
                float elapsed = TotalWaveTime - RemainingTime;
                float progress = TotalWaveTime > 0.1f ? Mathf.Clamp01(elapsed / TotalWaveTime) : 0f;
                float timeLeftForSpawns = Mathf.Max(0.5f, spreadDuration - elapsed);

                // 波次中段与后段（40%~55%、72%~88%）触发小规模集中进攻节奏
                bool isSurge = (progress >= 0.40f && progress <= 0.55f) || (progress >= 0.72f && progress <= 0.88f);
                int desiredGroup = Random.Range(minGroup, maxGroup + 1) + (isSurge ? 1 : 0);
                int remainingToSpawn = totalCount - spawned;

                // 将等待生成的预警对象纳入 45 同屏上限控制，避免集中生成超限
                while (waveRunning && ActiveAndPendingEnemyCount >= MaxConcurrentEnemies)
                    yield return new WaitForSeconds(0.15f);

                if (!waveRunning) yield break;

                int availableSlots = Mathf.Max(1, MaxConcurrentEnemies - ActiveAndPendingEnemyCount);
                int batchSize = Mathf.Min(desiredGroup, remainingToSpawn, availableSlots);

                // 小批量成群生成在同一安全区域附近
                Vector3 clusterCenter = FindSafeSpawnPoint(5.2f);
                for (int k = 0; k < batchSize; k++)
                {
                    Vector3 offset = k == 0 ? Vector3.zero : (Vector3)(Random.insideUnitCircle * 1.45f);
                    Vector3 pos = ArenaBuilder.Instance != null
                        ? ArenaBuilder.Instance.ClampInsideArena(clusterCenter + offset, 1.0f)
                        : clusterCenter + offset;

                    pendingSpawnCount++;
                    activeCoroutines.Add(StartCoroutine(SpawnWithWarning(enemyId, pos, diff)));
                    spawned++;
                }

                if (spawned >= totalCount) break;

                // 动态计算下一批间隔；若场上怪物极少（<3只）则提前结束等待，避免出现无怪可打的空窗期
                float avgGroup = (minGroup + maxGroup) * 0.5f;
                float remainingBatches = Mathf.Max(1f, (totalCount - spawned) / avgGroup);
                float baseInterval = timeLeftForSpawns / remainingBatches;
                float surgeScale = isSurge ? 0.72f : 1.0f;
                float wait = Mathf.Clamp(baseInterval * surgeScale * Random.Range(0.75f, 1.15f), 0.12f, 1.85f);

                float waited = 0f;
                while (waveRunning && waited < wait)
                {
                    if (waited >= 0.25f && ActiveAndPendingEnemyCount < 3)
                        break;
                    waited += Time.deltaTime;
                    yield return null;
                }
            }
        }

        private IEnumerator SpawnBossDelayed(float delay, DifficultyConfig diff)
        {
            yield return new WaitForSeconds(delay);
            if (!waveRunning) yield break;
            Vector3 pos = FindSafeSpawnPoint(7.5f);
            pendingSpawnCount++;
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
                    pendingSpawnCount = Mathf.Max(0, pendingSpawnCount - 1);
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

            pendingSpawnCount = Mathf.Max(0, pendingSpawnCount - 1);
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

            if (cfg.Kind == EnemyKind.Boss)
            {
                AudioManager.Instance?.PlayBgm(AudioManager.BgmBoss);
            }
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
            pendingSpawnCount = 0;
            for (int i = activeWarnings.Count - 1; i >= 0; i--)
            {
                if (activeWarnings[i] != null)
                    ObjectPool.Instance?.Release(activeWarnings[i]);
            }
            activeWarnings.Clear();
        }
    }
}
