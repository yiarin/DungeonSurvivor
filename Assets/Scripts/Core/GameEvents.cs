using System;
using UnityEngine;

namespace DungeonSurvivor
{
    /// <summary>
    /// 轻量强类型全局事件中心，负责战斗、经济、波次与 UI 之间的解耦通信。
    /// </summary>
    public static class GameEvents
    {
        public static event Action OnStatsChanged;
        public static event Action OnInventoryChanged;
        public static event Action OnCurrencyChanged;
        public static event Action<int, int> OnPlayerHealthChanged; // current, max
        public static event Action<int, int, int> OnPlayerExpChanged; // level, exp, expToNext
        public static event Action<int, float, float> OnWaveProgressChanged; // wave, remaining, total
        public static event Action<string, float, float> OnBossHealthChanged; // name, current, max
        public static event Action OnBossCleared;
        public static event Action<Vector3, string, Color, bool> OnFloatingTextRequested; // worldPos, text, color, isCrit
        public static event Action OnGameStateChanged;

        public static void RaiseStatsChanged() => OnStatsChanged?.Invoke();
        public static void RaiseInventoryChanged() => OnInventoryChanged?.Invoke();
        public static void RaiseCurrencyChanged() => OnCurrencyChanged?.Invoke();
        public static void RaisePlayerHealthChanged(int cur, int max) => OnPlayerHealthChanged?.Invoke(cur, max);
        public static void RaisePlayerExpChanged(int level, int exp, int expToNext) => OnPlayerExpChanged?.Invoke(level, exp, expToNext);
        public static void RaiseWaveProgressChanged(int wave, float remaining, float total) => OnWaveProgressChanged?.Invoke(wave, remaining, total);
        public static void RaiseBossHealthChanged(string name, float cur, float max) => OnBossHealthChanged?.Invoke(name, cur, max);
        public static void RaiseBossCleared() => OnBossCleared?.Invoke();
        public static void RaiseFloatingText(Vector3 pos, string text, Color color, bool isCrit = false) => OnFloatingTextRequested?.Invoke(pos, text, color, isCrit);
        public static void RaiseGameStateChanged() => OnGameStateChanged?.Invoke();

        public static void ClearAll()
        {
            OnStatsChanged = null;
            OnInventoryChanged = null;
            OnCurrencyChanged = null;
            OnPlayerHealthChanged = null;
            OnPlayerExpChanged = null;
            OnWaveProgressChanged = null;
            OnBossHealthChanged = null;
            OnBossCleared = null;
            OnFloatingTextRequested = null;
            OnGameStateChanged = null;
        }
    }
}
