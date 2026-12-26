using System.Collections.Generic;
using UnityEngine;

namespace DungeonSurvivor
{
    public enum PickupKind
    {
        Coin,
        Medicine,
        GreenCrate,
        RedCrate
    }

    /// <summary>
    /// 战利品掉落物（金币、回血果、绿/红宝箱），支持靠近磁铁吸附和波次结束储蓄袋回收。
    /// </summary>
    public class PickupBehaviour : MonoBehaviour
    {
        public static readonly List<PickupBehaviour> ActivePickups = new List<PickupBehaviour>();

        public PickupKind Kind { get; private set; }
        public int Value { get; private set; }

        private SpriteRenderer sr;
        private bool isAttracted;
        private float bobPhase;

        public void Initialize(PickupKind kind, int value)
        {
            Kind = kind;
            Value = value;
            isAttracted = false;
            bobPhase = Random.Range(0f, 6.28f);

            if (sr == null) sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();

            float targetWorldSize = 0.55f;
            switch (kind)
            {
                case PickupKind.Coin:
                    string coinArt = value >= 3 ? "Item/Coin/Coin3" : (value == 2 ? "Item/Coin/Coin2" : "Item/Coin/Coin1");
                    sr.sprite = ArtLibrary.GetSprite(coinArt, 16f);
                    targetWorldSize = value >= 3 ? 0.62f : 0.48f;
                    sr.color = Color.white;
                    break;
                case PickupKind.Medicine:
                    sr.sprite = ArtLibrary.GetSprite("Item/Medicine/Medicine", 16f);
                    targetWorldSize = 0.64f;
                    sr.color = Color.white;
                    break;
                case PickupKind.GreenCrate:
                    sr.sprite = ArtLibrary.GetSprite("Item/Box/BoxGreen", 16f);
                    targetWorldSize = 0.85f;
                    sr.color = Color.white;
                    break;
                case PickupKind.RedCrate:
                    sr.sprite = ArtLibrary.GetSprite("Item/Box/BoxRed", 16f);
                    targetWorldSize = 0.92f;
                    sr.color = Color.white;
                    break;
            }
            Vector2 spSize = sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.one;
            float maxDim = Mathf.Max(0.1f, Mathf.Max(spSize.x, spSize.y));
            float s = targetWorldSize / maxDim;
            transform.localScale = new Vector3(s, s, 1f);
            sr.sortingOrder = 5;

            if (!ActivePickups.Contains(this))
                ActivePickups.Add(this);
        }

        private void OnDisable()
        {
            ActivePickups.Remove(this);
        }

        private void Update()
        {
            if (GameController.Instance == null || GameController.Instance.IsPaused || GameController.Instance.FlowState != GameFlowState.WaveCombat)
                return;

            var player = PlayerController.Instance;
            if (player == null || player.IsDead) return;

            float pickRadius = 2.8f + Mathf.Max(0f, GameController.Instance.Run.ComputedStats.Get(MainStatType.Range) * 0.03f);
            Vector3 toPlayer = player.transform.position - transform.position;
            float distSq = toPlayer.sqrMagnitude;

            if (distSq <= pickRadius * pickRadius)
                isAttracted = true;

            if (isAttracted)
            {
                float speed = 11.5f;
                transform.position += toPlayer.normalized * (speed * Time.deltaTime);
            }
            else
            {
                bobPhase += Time.deltaTime * 3.5f;
                transform.position += new Vector3(0f, Mathf.Sin(bobPhase) * 0.0025f, 0f);
            }

            if (distSq <= 0.55f * 0.55f)
            {
                Collect();
            }
        }

        private void Collect()
        {
            var run = GameController.Instance.Run;
            switch (Kind)
            {
                case PickupKind.Coin:
                    run.AddCoinAndExp(Value);
                    AudioManager.Instance?.PlaySfx("GetCoin", 0.75f);
                    break;
                case PickupKind.Medicine:
                    PlayerController.Instance?.Heal(Value);
                    AudioManager.Instance?.PlaySfx("GetMedicine");
                    break;
                case PickupKind.GreenCrate:
                    run.PendingCrates.Enqueue(1);
                    GameEvents.RaiseFloatingText(transform.position + Vector3.up * 0.6f, "获得战利品箱!", new Color(0.4f, 1f, 0.55f), true);
                    AudioManager.Instance?.PlaySfx("UpLevel");
                    break;
                case PickupKind.RedCrate:
                    run.PendingCrates.Enqueue(2);
                    GameEvents.RaiseFloatingText(transform.position + Vector3.up * 0.6f, "获得传说宝箱!", new Color(1f, 0.42f, 0.35f), true);
                    AudioManager.Instance?.PlaySfx("UpLevel");
                    break;
            }
            Recycle();
        }

        public void Recycle()
        {
            ActivePickups.Remove(this);
            if (ObjectPool.Instance != null)
                ObjectPool.Instance.Release(gameObject);
            else
                Destroy(gameObject);
        }

        public static void CollectRemainingToStorageAndClear()
        {
            int uncollectedCoins = 0;
            for (int i = ActivePickups.Count - 1; i >= 0; i--)
            {
                var p = ActivePickups[i];
                if (p == null) continue;
                if (p.Kind == PickupKind.Coin)
                    uncollectedCoins += p.Value;
                else if (p.Kind == PickupKind.GreenCrate)
                    GameController.Instance?.Run.PendingCrates.Enqueue(1);
                else if (p.Kind == PickupKind.RedCrate)
                    GameController.Instance?.Run.PendingCrates.Enqueue(2);
                p.Recycle();
            }
            if (uncollectedCoins > 0)
                GameController.Instance?.Run.AddStoredCoins(uncollectedCoins);
        }
    }
}
