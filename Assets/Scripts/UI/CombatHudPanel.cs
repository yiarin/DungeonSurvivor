using UnityEngine;
using UnityEngine.UI;

namespace DungeonSurvivor
{
    /// <summary>
    /// 战斗主界面 HUD：血条、经验条、金币与储蓄袋、波次与倒计时、Boss 血条、低血量警示与暂停按钮。
    /// </summary>
    public class CombatHudPanel : MonoBehaviour
    {
        private GameObject rootObj;
        private Image hpFill;
        private Text hpText;
        private Image expFill;
        private Text levelText;
        private Text coinText;
        private Text storageCoinText;
        private Text waveText;
        private Text timerText;
        private Text pendingBadgeText;

        private GameObject bossBarRoot;
        private Image bossBarFill;
        private Text bossBarText;
        private Image lowHealthOverlay;

        public void Initialize(RectTransform canvasRoot)
        {
            var panel = UIStyleFactory.CreateRect("CombatHudPanel", canvasRoot);
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            rootObj = panel.gameObject;

            // 低血量红色边框警示
            lowHealthOverlay = UIStyleFactory.CreateImage("LowHealthOverlay", panel, ArtLibrary.GetSprite("UI/GamePanel/Low Health Effect"), new Color(1f, 0.2f, 0.2f, 0f));
            lowHealthOverlay.preserveAspect = false;
            lowHealthOverlay.raycastTarget = false;
            lowHealthOverlay.rectTransform.anchorMin = Vector2.zero;
            lowHealthOverlay.rectTransform.anchorMax = Vector2.one;
            lowHealthOverlay.rectTransform.offsetMin = Vector2.zero;
            lowHealthOverlay.rectTransform.offsetMax = Vector2.zero;

            // 左上角状态块
            var topLeft = UIStyleFactory.CreateImage("TopLeftBox", panel, ArtLibrary.WhiteSprite, new Color(0.08f, 0.09f, 0.12f, 0.72f));
            topLeft.rectTransform.anchorMin = new Vector2(0f, 1f);
            topLeft.rectTransform.anchorMax = new Vector2(0f, 1f);
            topLeft.rectTransform.pivot = new Vector2(0f, 1f);
            topLeft.rectTransform.anchoredPosition = new Vector2(20, -20);
            topLeft.rectTransform.sizeDelta = new Vector2(360, 158);

            // 血条
            var hpBg = UIStyleFactory.CreateImage("HpBg", topLeft.rectTransform, ArtLibrary.WhiteSprite, new Color(0.22f, 0.1f, 0.1f, 0.95f));
            hpBg.rectTransform.anchorMin = new Vector2(0.05f, 0.74f);
            hpBg.rectTransform.anchorMax = new Vector2(0.95f, 0.92f);
            hpBg.rectTransform.offsetMin = Vector2.zero;
            hpBg.rectTransform.offsetMax = Vector2.zero;

            hpFill = UIStyleFactory.CreateImage("HpFill", hpBg.rectTransform, ArtLibrary.WhiteSprite, new Color(0.86f, 0.22f, 0.24f, 1f));
            hpFill.type = Image.Type.Filled;
            hpFill.fillMethod = Image.FillMethod.Horizontal;
            hpFill.rectTransform.anchorMin = Vector2.zero;
            hpFill.rectTransform.anchorMax = Vector2.one;
            hpFill.rectTransform.offsetMin = Vector2.zero;
            hpFill.rectTransform.offsetMax = Vector2.zero;

            hpText = UIStyleFactory.CreateText("HpText", hpBg.rectTransform, "15 / 15", 20, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            hpText.rectTransform.anchorMin = Vector2.zero;
            hpText.rectTransform.anchorMax = Vector2.one;
            hpText.rectTransform.offsetMin = Vector2.zero;
            hpText.rectTransform.offsetMax = Vector2.zero;

            // 经验条
            var expBg = UIStyleFactory.CreateImage("ExpBg", topLeft.rectTransform, ArtLibrary.WhiteSprite, new Color(0.12f, 0.18f, 0.24f, 0.95f));
            expBg.rectTransform.anchorMin = new Vector2(0.05f, 0.50f);
            expBg.rectTransform.anchorMax = new Vector2(0.95f, 0.67f);
            expBg.rectTransform.offsetMin = Vector2.zero;
            expBg.rectTransform.offsetMax = Vector2.zero;

            expFill = UIStyleFactory.CreateImage("ExpFill", expBg.rectTransform, ArtLibrary.WhiteSprite, new Color(0.28f, 0.76f, 0.42f, 1f));
            expFill.type = Image.Type.Filled;
            expFill.fillMethod = Image.FillMethod.Horizontal;
            expFill.rectTransform.anchorMin = Vector2.zero;
            expFill.rectTransform.anchorMax = Vector2.one;
            expFill.rectTransform.offsetMin = Vector2.zero;
            expFill.rectTransform.offsetMax = Vector2.zero;

            levelText = UIStyleFactory.CreateText("LvText", expBg.rectTransform, "Lv.1 (0/12)", 18, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            levelText.rectTransform.anchorMin = Vector2.zero;
            levelText.rectTransform.anchorMax = Vector2.one;
            levelText.rectTransform.offsetMin = Vector2.zero;
            levelText.rectTransform.offsetMax = Vector2.zero;

            // 金币与储蓄袋
            var coinIcon = UIStyleFactory.CreateImage("CoinIcon", topLeft.rectTransform, ArtLibrary.GetSprite("UI/GamePanel/Coin"), Color.white);
            coinIcon.rectTransform.anchorMin = new Vector2(0.05f, 0.12f);
            coinIcon.rectTransform.anchorMax = new Vector2(0.16f, 0.40f);
            coinIcon.rectTransform.offsetMin = Vector2.zero;
            coinIcon.rectTransform.offsetMax = Vector2.zero;

            coinText = UIStyleFactory.CreateText("CoinText", topLeft.rectTransform, "0", 24, TextAnchor.MiddleLeft, UIStyleFactory.AccentGold, FontStyle.Bold);
            coinText.rectTransform.anchorMin = new Vector2(0.18f, 0.12f);
            coinText.rectTransform.anchorMax = new Vector2(0.50f, 0.40f);
            coinText.rectTransform.offsetMin = Vector2.zero;
            coinText.rectTransform.offsetMax = Vector2.zero;

            var bagIcon = UIStyleFactory.CreateImage("BagIcon", topLeft.rectTransform, ArtLibrary.GetSprite("UI/GamePanel/StorageCoin"), Color.white);
            bagIcon.rectTransform.anchorMin = new Vector2(0.52f, 0.12f);
            bagIcon.rectTransform.anchorMax = new Vector2(0.63f, 0.40f);
            bagIcon.rectTransform.offsetMin = Vector2.zero;
            bagIcon.rectTransform.offsetMax = Vector2.zero;

            storageCoinText = UIStyleFactory.CreateText("StorageText", topLeft.rectTransform, "储蓄 0", 20, TextAnchor.MiddleLeft, new Color(0.85f, 0.9f, 1f));
            storageCoinText.rectTransform.anchorMin = new Vector2(0.65f, 0.12f);
            storageCoinText.rectTransform.anchorMax = new Vector2(0.96f, 0.40f);
            storageCoinText.rectTransform.offsetMin = Vector2.zero;
            storageCoinText.rectTransform.offsetMax = Vector2.zero;

            // 顶部中央波次倒计时
            var topCenter = UIStyleFactory.CreateRect("TopCenter", panel);
            topCenter.anchorMin = new Vector2(0.5f, 1f);
            topCenter.anchorMax = new Vector2(0.5f, 1f);
            topCenter.pivot = new Vector2(0.5f, 1f);
            topCenter.anchoredPosition = new Vector2(0, -16);
            topCenter.sizeDelta = new Vector2(360, 110);

            waveText = UIStyleFactory.CreateText("WaveText", topCenter, "第 1 / 4 波", 28, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            waveText.rectTransform.anchorMin = new Vector2(0f, 0.56f);
            waveText.rectTransform.anchorMax = new Vector2(1f, 1f);
            waveText.rectTransform.offsetMin = Vector2.zero;
            waveText.rectTransform.offsetMax = Vector2.zero;

            timerText = UIStyleFactory.CreateText("TimerText", topCenter, "40", 48, TextAnchor.MiddleCenter, UIStyleFactory.AccentGold, FontStyle.Bold);
            timerText.rectTransform.anchorMin = new Vector2(0f, 0f);
            timerText.rectTransform.anchorMax = new Vector2(1f, 0.58f);
            timerText.rectTransform.offsetMin = Vector2.zero;
            timerText.rectTransform.offsetMax = Vector2.zero;

            // Boss 血条
            var bossBg = UIStyleFactory.CreateImage("BossBar", panel, ArtLibrary.WhiteSprite, new Color(0.15f, 0.05f, 0.05f, 0.92f));
            bossBg.rectTransform.anchorMin = new Vector2(0.25f, 0.85f);
            bossBg.rectTransform.anchorMax = new Vector2(0.75f, 0.89f);
            bossBg.rectTransform.offsetMin = Vector2.zero;
            bossBg.rectTransform.offsetMax = Vector2.zero;
            bossBarRoot = bossBg.gameObject;

            bossBarFill = UIStyleFactory.CreateImage("BossFill", bossBg.rectTransform, ArtLibrary.WhiteSprite, new Color(0.92f, 0.16f, 0.22f, 1f));
            bossBarFill.type = Image.Type.Filled;
            bossBarFill.fillMethod = Image.FillMethod.Horizontal;
            bossBarFill.rectTransform.anchorMin = Vector2.zero;
            bossBarFill.rectTransform.anchorMax = Vector2.one;
            bossBarFill.rectTransform.offsetMin = Vector2.zero;
            bossBarFill.rectTransform.offsetMax = Vector2.zero;

            bossBarText = UIStyleFactory.CreateText("BossName", bossBg.rectTransform, "Boss", 22, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            bossBarText.rectTransform.anchorMin = Vector2.zero;
            bossBarText.rectTransform.anchorMax = Vector2.one;
            bossBarText.rectTransform.offsetMin = Vector2.zero;
            bossBarText.rectTransform.offsetMax = Vector2.zero;
            bossBarRoot.SetActive(false);

            // 右上角暂停与待领奖励提示
            var pauseBtn = UIStyleFactory.CreateButton("PauseBtn", panel, "暂停 / 设置 (Esc)", new Color(0.22f, 0.25f, 0.32f, 0.9f), () => GameController.Instance.TogglePause(), 20, new Vector2(210, 48));
            var pRt = pauseBtn.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(1f, 1f);
            pRt.anchorMax = new Vector2(1f, 1f);
            pRt.pivot = new Vector2(1f, 1f);
            pRt.anchoredPosition = new Vector2(-20, -20);

            pendingBadgeText = UIStyleFactory.CreateText("PendingBadge", panel, "", 20, TextAnchor.UpperRight, new Color(0.55f, 1f, 0.65f), FontStyle.Bold);
            pendingBadgeText.rectTransform.anchorMin = new Vector2(1f, 1f);
            pendingBadgeText.rectTransform.anchorMax = new Vector2(1f, 1f);
            pendingBadgeText.rectTransform.pivot = new Vector2(1f, 1f);
            pendingBadgeText.rectTransform.anchoredPosition = new Vector2(-22, -78);
            pendingBadgeText.rectTransform.sizeDelta = new Vector2(300, 70);

            GameEvents.OnPlayerHealthChanged += HandleHealthChanged;
            GameEvents.OnPlayerExpChanged += HandleExpChanged;
            GameEvents.OnCurrencyChanged += HandleCurrencyChanged;
            GameEvents.OnWaveProgressChanged += HandleWaveChanged;
            GameEvents.OnBossHealthChanged += HandleBossChanged;
            GameEvents.OnBossCleared += HandleBossCleared;
        }

        private void OnDestroy()
        {
            GameEvents.OnPlayerHealthChanged -= HandleHealthChanged;
            GameEvents.OnPlayerExpChanged -= HandleExpChanged;
            GameEvents.OnCurrencyChanged -= HandleCurrencyChanged;
            GameEvents.OnWaveProgressChanged -= HandleWaveChanged;
            GameEvents.OnBossHealthChanged -= HandleBossChanged;
            GameEvents.OnBossCleared -= HandleBossCleared;
        }

        public void SetVisible(bool visible)
        {
            rootObj.SetActive(visible);
            if (visible)
            {
                HandleCurrencyChanged();
                var p = PlayerController.Instance;
                if (p != null) HandleHealthChanged(p.CurrentHealth, p.MaxHealth);
                var run = GameController.Instance.Run;
                HandleExpChanged(run.Level, run.Exp, run.ExpToNext);
            }
        }

        private void HandleHealthChanged(int cur, int max)
        {
            float ratio = max > 0 ? (float)cur / max : 0f;
            hpFill.fillAmount = Mathf.Clamp01(ratio);
            hpText.text = $"{cur} / {max}";
            float lowAlpha = ratio < 0.32f ? Mathf.Lerp(0.45f, 0.1f, ratio / 0.32f) : 0f;
            lowHealthOverlay.color = new Color(1f, 0.18f, 0.18f, lowAlpha);
        }

        private void HandleExpChanged(int level, int exp, int toNext)
        {
            expFill.fillAmount = toNext > 0 ? Mathf.Clamp01((float)exp / toNext) : 0f;
            levelText.text = $"Lv.{level}  ({exp}/{toNext})";
            RefreshPendingBadges();
        }

        private void HandleCurrencyChanged()
        {
            if (GameController.Instance == null) return;
            var run = GameController.Instance.Run;
            coinText.text = run.Coins.ToString();
            storageCoinText.text = $"储蓄 {run.StoredCoins}";
            RefreshPendingBadges();
        }

        private void RefreshPendingBadges()
        {
            if (GameController.Instance == null) return;
            var run = GameController.Instance.Run;
            string msg = "";
            if (run.PendingLevelUps > 0) msg += $"待领升级 x{run.PendingLevelUps}\n";
            if (run.PendingCrates.Count > 0) msg += $"待开宝箱 x{run.PendingCrates.Count}";
            pendingBadgeText.text = msg;
        }

        private void HandleWaveChanged(int wave, float remaining, float total)
        {
            waveText.text = $"第 {wave} / {GameDatabase.Waves.Count} 波";
            timerText.text = Mathf.CeilToInt(remaining).ToString();
            timerText.color = remaining <= 5.5f ? UIStyleFactory.AccentRed : UIStyleFactory.AccentGold;
        }

        private void HandleBossChanged(string bossName, float cur, float max)
        {
            bossBarRoot.SetActive(true);
            bossBarFill.fillAmount = max > 0f ? Mathf.Clamp01(cur / max) : 0f;
            bossBarText.text = $"{bossName}  {Mathf.CeilToInt(cur)} / {Mathf.CeilToInt(max)}";
        }

        private void HandleBossCleared()
        {
            bossBarRoot.SetActive(false);
        }
    }
}
