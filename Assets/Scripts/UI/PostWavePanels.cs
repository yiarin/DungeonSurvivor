using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSurvivor
{
    /// <summary>
    /// 波次后与系统弹窗界面：升级奖励四选一、宝箱领取/回收、完整波次商店（购买/锁定/刷新/武器合成/出售/实时属性栏）、结算界面、暂停与音量设置。
    /// </summary>
    public class PostWavePanels : MonoBehaviour
    {
        // 升级界面
        private GameObject upgradePanel;
        private Text upgradeHeader;
        private Transform upgradeCardRoot;
        private Text upgradeStatsText;
        private Button upgradeRefreshBtn;

        // 宝箱界面
        private GameObject cratePanel;
        private Text crateTitle;
        private Image crateItemIcon;
        private Text crateItemName;
        private Text crateItemDesc;
        private Button crateKeepBtn;
        private Button crateRecycleBtn;

        // 商店界面
        private GameObject shopPanel;
        private Text shopHeader;
        private Text shopCoinText;
        private Button shopRefreshBtn;
        private Button shopNextWaveBtn;
        private Transform shopOffersRoot;
        private Transform shopWeaponSlotsRoot;
        private Transform shopItemListRoot;
        private Text shopWeaponActionInfo;
        private Button shopCombineBtn;
        private Button shopSellBtn;
        private Text shopStatsText;
        private int selectedWeaponSlotIndex = -1;

        // 结算界面
        private GameObject overPanel;
        private Text overTitle;
        private Text overSummary;
        private Text overUnlockBanner;
        private Text overBuildSummary;

        // 暂停与游戏设置弹窗
        private GameObject pauseModal;
        private Text pauseTitleText;
        private Slider masterSlider;
        private Slider bgmSlider;
        private Slider sfxSlider;
        private Button displayModeBtn;
        private Text displayModeBtnText;
        private Button resumeBtn;
        private Button backToMenuBtn;

        public void Initialize(RectTransform canvasRoot)
        {
            BuildUpgradePanel(canvasRoot);
            BuildCratePanel(canvasRoot);
            BuildShopPanel(canvasRoot);
            BuildGameOverPanel(canvasRoot);
            BuildPauseModal(canvasRoot);
        }

        public void RefreshForState(GameFlowState state, bool isPaused)
        {
            upgradePanel.SetActive(state == GameFlowState.LevelUpReward);
            cratePanel.SetActive(state == GameFlowState.CrateReward);
            shopPanel.SetActive(state == GameFlowState.Shop);
            overPanel.SetActive(state == GameFlowState.GameOver);

            if (state == GameFlowState.LevelUpReward) RefreshUpgradePanel();
            else if (state == GameFlowState.CrateReward) RefreshCratePanel();
            else if (state == GameFlowState.Shop) RefreshShopPanel();
            else if (state == GameFlowState.GameOver) RefreshGameOverPanel();

            if (isPaused)
            {
                pauseModal.SetActive(true);
                pauseModal.transform.SetAsLastSibling();
                SyncSettingsModal(showBackToMenu: state != GameFlowState.MainMenu);
            }
            else if (state != GameFlowState.MainMenu)
            {
                pauseModal.SetActive(false);
            }
            else if (pauseModal.activeSelf)
            {
                pauseModal.transform.SetAsLastSibling();
                SyncSettingsModal(showBackToMenu: false);
            }
        }

        public void OpenSettingsOnly()
        {
            pauseModal.SetActive(true);
            pauseModal.transform.SetAsLastSibling();
            SyncSettingsModal(showBackToMenu: false);
        }

        #region 升级四选一
        private void BuildUpgradePanel(RectTransform root)
        {
            var panel = UIStyleFactory.CreateFullStretchPanel("UpgradePanel", root, UIStyleFactory.BgDark);
            upgradePanel = panel.gameObject;

            upgradeHeader = UIStyleFactory.CreateText("Header", panel, "升级奖励！选择一项属性提升", 38, TextAnchor.MiddleLeft, UIStyleFactory.AccentGold, FontStyle.Bold);
            upgradeHeader.rectTransform.anchorMin = new Vector2(0.05f, 0.87f);
            upgradeHeader.rectTransform.anchorMax = new Vector2(0.65f, 0.96f);
            upgradeHeader.rectTransform.offsetMin = Vector2.zero;
            upgradeHeader.rectTransform.offsetMax = Vector2.zero;

            upgradeRefreshBtn = UIStyleFactory.CreateButton("UpgradeRefresh", panel, "刷新", UIStyleFactory.AccentBlue, () =>
            {
                if (GameController.Instance.Run.TryRefreshUpgrades())
                {
                    AudioManager.Instance?.PlaySfx("ButtonOnclick");
                    RefreshUpgradePanel();
                }
            }, 22, new Vector2(220, 54));
            var rRt = upgradeRefreshBtn.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.70f, 0.91f);
            rRt.anchorMax = new Vector2(0.70f, 0.91f);

            var cards = UIStyleFactory.CreateRect("UpgradeCards", panel);
            cards.anchorMin = new Vector2(0.04f, 0.16f);
            cards.anchorMax = new Vector2(0.73f, 0.82f);
            cards.offsetMin = Vector2.zero;
            cards.offsetMax = Vector2.zero;
            var hlg = cards.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 18;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            upgradeCardRoot = cards;

            var statBox = UIStyleFactory.CreateImage("StatBox", panel, ArtLibrary.WhiteSprite, UIStyleFactory.CardBg);
            statBox.rectTransform.anchorMin = new Vector2(0.75f, 0.08f);
            statBox.rectTransform.anchorMax = new Vector2(0.97f, 0.88f);
            statBox.rectTransform.offsetMin = Vector2.zero;
            statBox.rectTransform.offsetMax = Vector2.zero;

            upgradeStatsText = UIStyleFactory.CreateText("Stats", statBox.rectTransform, "", 20, TextAnchor.UpperLeft, Color.white);
            upgradeStatsText.rectTransform.anchorMin = new Vector2(0.06f, 0.04f);
            upgradeStatsText.rectTransform.anchorMax = new Vector2(0.94f, 0.96f);
            upgradeStatsText.rectTransform.offsetMin = Vector2.zero;
            upgradeStatsText.rectTransform.offsetMax = Vector2.zero;
        }

        private void RefreshUpgradePanel()
        {
            foreach (Transform c in upgradeCardRoot) Destroy(c.gameObject);
            var run = GameController.Instance.Run;
            upgradeHeader.text = $"升级奖励（剩余 {run.PendingLevelUps} 次）  ·  当前金币：{run.Coins}";

            int cost = run.GetUpgradeRefreshCost();
            upgradeRefreshBtn.GetComponentInChildren<Text>().text = $"刷新 (-{cost} 金币)";
            upgradeRefreshBtn.interactable = run.Coins >= cost;

            for (int i = 0; i < run.CurrentUpgradeOffers.Length; i++)
            {
                int idx = i;
                var offer = run.CurrentUpgradeOffers[i];
                if (offer == null) continue;

                var card = UIStyleFactory.CreateButton($"Up_{i}", upgradeCardRoot, "", UIStyleFactory.CardBg, () => GameController.Instance.PickUpgrade(idx));

                var tierBar = UIStyleFactory.CreateImage("Tier", card.transform, ArtLibrary.WhiteSprite, ArtLibrary.GetTierColor(offer.Tier));
                tierBar.rectTransform.anchorMin = new Vector2(0f, 0.95f);
                tierBar.rectTransform.anchorMax = new Vector2(1f, 1f);
                tierBar.rectTransform.offsetMin = Vector2.zero;
                tierBar.rectTransform.offsetMax = Vector2.zero;
                tierBar.raycastTarget = false;

                var icon = UIStyleFactory.CreateImage("Icon", card.transform, ArtLibrary.GetSprite(offer.Config.IconPath), Color.white);
                icon.rectTransform.anchorMin = new Vector2(0.5f, 0.68f);
                icon.rectTransform.anchorMax = new Vector2(0.5f, 0.68f);
                icon.rectTransform.sizeDelta = new Vector2(120, 120);
                icon.raycastTarget = false;

                var title = UIStyleFactory.CreateText("Name", card.transform, $"{offer.Config.DisplayName}\n<size=19>{ArtLibrary.GetTierName(offer.Tier)}</size>", 26, TextAnchor.MiddleCenter, ArtLibrary.GetTierColor(offer.Tier), FontStyle.Bold);
                title.rectTransform.anchorMin = new Vector2(0.05f, 0.40f);
                title.rectTransform.anchorMax = new Vector2(0.95f, 0.56f);
                title.rectTransform.offsetMin = Vector2.zero;
                title.rectTransform.offsetMax = Vector2.zero;
                title.raycastTarget = false;

                var mod = UIStyleFactory.CreateText("Mod", card.transform, $"<color=#7CFF96>{StatBlock.FormatModifier(offer.Config.TargetStat, offer.Value)}</color>", 24, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
                mod.rectTransform.anchorMin = new Vector2(0.05f, 0.20f);
                mod.rectTransform.anchorMax = new Vector2(0.95f, 0.36f);
                mod.rectTransform.offsetMin = Vector2.zero;
                mod.rectTransform.offsetMax = Vector2.zero;
                mod.raycastTarget = false;

                var pickHint = UIStyleFactory.CreateText("Pick", card.transform, "点击领取", 20, TextAnchor.MiddleCenter, UIStyleFactory.AccentGold);
                pickHint.rectTransform.anchorMin = new Vector2(0.05f, 0.05f);
                pickHint.rectTransform.anchorMax = new Vector2(0.95f, 0.14f);
                pickHint.rectTransform.offsetMin = Vector2.zero;
                pickHint.rectTransform.offsetMax = Vector2.zero;
                pickHint.raycastTarget = false;
            }

            upgradeStatsText.text = "<color=#FFD866><b>当前角色属性</b></color>\n\n" + UIStyleFactory.BuildFullStatsRichText(run.ComputedStats);
        }
        #endregion

        #region 宝箱奖励
        private void BuildCratePanel(RectTransform root)
        {
            var panel = UIStyleFactory.CreateFullStretchPanel("CratePanel", root, UIStyleFactory.BgDark);
            cratePanel = panel.gameObject;

            var card = UIStyleFactory.CreateImage("CrateCard", panel, ArtLibrary.WhiteSprite, UIStyleFactory.CardBg);
            card.rectTransform.anchorMin = new Vector2(0.28f, 0.18f);
            card.rectTransform.anchorMax = new Vector2(0.72f, 0.84f);
            card.rectTransform.offsetMin = Vector2.zero;
            card.rectTransform.offsetMax = Vector2.zero;

            crateTitle = UIStyleFactory.CreateText("Title", card.rectTransform, "开启战利品宝箱！", 36, TextAnchor.MiddleCenter, UIStyleFactory.AccentGold, FontStyle.Bold);
            crateTitle.rectTransform.anchorMin = new Vector2(0.05f, 0.84f);
            crateTitle.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);
            crateTitle.rectTransform.offsetMin = Vector2.zero;
            crateTitle.rectTransform.offsetMax = Vector2.zero;

            crateItemIcon = UIStyleFactory.CreateImage("Icon", card.rectTransform, null, Color.white);
            crateItemIcon.rectTransform.anchorMin = new Vector2(0.5f, 0.65f);
            crateItemIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.65f);
            crateItemIcon.rectTransform.sizeDelta = new Vector2(150, 150);

            crateItemName = UIStyleFactory.CreateText("Name", card.rectTransform, "", 30, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            crateItemName.rectTransform.anchorMin = new Vector2(0.05f, 0.44f);
            crateItemName.rectTransform.anchorMax = new Vector2(0.95f, 0.54f);
            crateItemName.rectTransform.offsetMin = Vector2.zero;
            crateItemName.rectTransform.offsetMax = Vector2.zero;

            crateItemDesc = UIStyleFactory.CreateText("Desc", card.rectTransform, "", 22, TextAnchor.UpperCenter, Color.white);
            crateItemDesc.rectTransform.anchorMin = new Vector2(0.08f, 0.22f);
            crateItemDesc.rectTransform.anchorMax = new Vector2(0.92f, 0.43f);
            crateItemDesc.rectTransform.offsetMin = Vector2.zero;
            crateItemDesc.rectTransform.offsetMax = Vector2.zero;

            crateKeepBtn = UIStyleFactory.CreateButton("KeepBtn", card.rectTransform, "收下道具", UIStyleFactory.AccentGreen, () => GameController.Instance.ClaimCurrentCrate(true), 24, new Vector2(240, 60));
            var kRt = crateKeepBtn.GetComponent<RectTransform>();
            kRt.anchorMin = new Vector2(0.30f, 0.11f);
            kRt.anchorMax = new Vector2(0.30f, 0.11f);

            crateRecycleBtn = UIStyleFactory.CreateButton("RecycleBtn", card.rectTransform, "回收换金币", UIStyleFactory.AccentRed, () => GameController.Instance.ClaimCurrentCrate(false), 24, new Vector2(240, 60));
            var recRt = crateRecycleBtn.GetComponent<RectTransform>();
            recRt.anchorMin = new Vector2(0.70f, 0.11f);
            recRt.anchorMax = new Vector2(0.70f, 0.11f);
        }

        private void RefreshCratePanel()
        {
            var item = GameController.Instance.CurrentCrateItem;
            if (item == null) return;
            bool isRed = GameController.Instance.CurrentCrateType >= 2;
            crateTitle.text = isRed ? "开启传说红宝箱！" : "开启战利品宝箱！";
            crateItemIcon.sprite = ArtLibrary.GetSprite(item.IconPath);
            crateItemName.text = $"{item.DisplayName}  ({ArtLibrary.GetTierName(item.Tier)})";
            crateItemName.color = ArtLibrary.GetTierColor(item.Tier);
            crateItemDesc.text = UIStyleFactory.BuildItemModifiersRichText(item);
            int refund = Mathf.Max(8, Mathf.RoundToInt(GameController.Instance.Run.GetItemShopPrice(item) * 0.6f));
            crateRecycleBtn.GetComponentInChildren<Text>().text = $"回收 (+{refund} 金币)";
        }
        #endregion

        #region 完整波次商店
        private void BuildShopPanel(RectTransform root)
        {
            var panel = UIStyleFactory.CreateFullStretchPanel("ShopPanel", root, UIStyleFactory.BgDark);
            shopPanel = panel.gameObject;

            // 顶部栏
            shopHeader = UIStyleFactory.CreateText("Header", panel, "波次商店", 36, TextAnchor.MiddleLeft, UIStyleFactory.AccentGold, FontStyle.Bold);
            shopHeader.rectTransform.anchorMin = new Vector2(0.03f, 0.90f);
            shopHeader.rectTransform.anchorMax = new Vector2(0.34f, 0.98f);
            shopHeader.rectTransform.offsetMin = Vector2.zero;
            shopHeader.rectTransform.offsetMax = Vector2.zero;

            shopCoinText = UIStyleFactory.CreateText("Coins", panel, "金币：0", 30, TextAnchor.MiddleCenter, UIStyleFactory.AccentGold, FontStyle.Bold);
            shopCoinText.rectTransform.anchorMin = new Vector2(0.35f, 0.90f);
            shopCoinText.rectTransform.anchorMax = new Vector2(0.55f, 0.98f);
            shopCoinText.rectTransform.offsetMin = Vector2.zero;
            shopCoinText.rectTransform.offsetMax = Vector2.zero;

            shopRefreshBtn = UIStyleFactory.CreateButton("RefreshShop", panel, "刷新商店", UIStyleFactory.AccentBlue, () =>
            {
                if (GameController.Instance.Run.TryRefreshShop())
                {
                    AudioManager.Instance?.PlaySfx("ButtonOnclick");
                    RefreshShopPanel();
                }
            }, 22, new Vector2(220, 52));
            var refRt = shopRefreshBtn.GetComponent<RectTransform>();
            refRt.anchorMin = new Vector2(0.64f, 0.94f);
            refRt.anchorMax = new Vector2(0.64f, 0.94f);

            shopNextWaveBtn = UIStyleFactory.CreateButton("NextWaveBtn", panel, "出发下一波 →", UIStyleFactory.AccentGreen, () => GameController.Instance.FinishShopAndStartNextWave(), 24, new Vector2(240, 56));
            var nwRt = shopNextWaveBtn.GetComponent<RectTransform>();
            nwRt.anchorMin = new Vector2(0.86f, 0.94f);
            nwRt.anchorMax = new Vector2(0.86f, 0.94f);

            // 中左上：4 格商品区
            var offers = UIStyleFactory.CreateRect("ShopOffers", panel);
            offers.anchorMin = new Vector2(0.03f, 0.44f);
            offers.anchorMax = new Vector2(0.73f, 0.88f);
            offers.offsetMin = Vector2.zero;
            offers.offsetMax = Vector2.zero;
            var hlg = offers.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            shopOffersRoot = offers;

            // 左下：已装备武器栏 + 合成/出售条
            var wBox = UIStyleFactory.CreateImage("WeaponBagBox", panel, ArtLibrary.WhiteSprite, UIStyleFactory.CardBg);
            wBox.rectTransform.anchorMin = new Vector2(0.03f, 0.19f);
            wBox.rectTransform.anchorMax = new Vector2(0.73f, 0.42f);
            wBox.rectTransform.offsetMin = Vector2.zero;
            wBox.rectTransform.offsetMax = Vector2.zero;

            var wSlots = UIStyleFactory.CreateRect("WeaponSlots", wBox.rectTransform);
            wSlots.anchorMin = new Vector2(0.02f, 0.34f);
            wSlots.anchorMax = new Vector2(0.98f, 0.94f);
            wSlots.offsetMin = Vector2.zero;
            wSlots.offsetMax = Vector2.zero;
            var wHlg = wSlots.gameObject.AddComponent<HorizontalLayoutGroup>();
            wHlg.spacing = 10;
            wHlg.childControlWidth = true;
            wHlg.childControlHeight = true;
            wHlg.childForceExpandWidth = false;
            wHlg.childForceExpandHeight = true;
            shopWeaponSlotsRoot = wSlots;

            shopWeaponActionInfo = UIStyleFactory.CreateText("WeaponActionInfo", wBox.rectTransform, "点击任意已装备武器可进行【同名同级合成】或【出售】", 19, TextAnchor.MiddleLeft, new Color(0.85f, 0.9f, 0.96f));
            shopWeaponActionInfo.rectTransform.anchorMin = new Vector2(0.02f, 0.04f);
            shopWeaponActionInfo.rectTransform.anchorMax = new Vector2(0.60f, 0.30f);
            shopWeaponActionInfo.rectTransform.offsetMin = Vector2.zero;
            shopWeaponActionInfo.rectTransform.offsetMax = Vector2.zero;

            shopCombineBtn = UIStyleFactory.CreateButton("CombineBtn", wBox.rectTransform, "合成升级", UIStyleFactory.AccentGold, () =>
            {
                if (GameController.Instance.Run.CombineWeaponAt(selectedWeaponSlotIndex))
                {
                    AudioManager.Instance?.PlaySfx("UpLevel");
                    selectedWeaponSlotIndex = -1;
                    RefreshShopPanel();
                }
            }, 20, new Vector2(180, 40));
            var cbRt = shopCombineBtn.GetComponent<RectTransform>();
            cbRt.anchorMin = new Vector2(0.72f, 0.17f);
            cbRt.anchorMax = new Vector2(0.72f, 0.17f);

            shopSellBtn = UIStyleFactory.CreateButton("SellBtn", wBox.rectTransform, "出售", UIStyleFactory.AccentRed, () =>
            {
                if (GameController.Instance.Run.SellWeaponAt(selectedWeaponSlotIndex))
                {
                    AudioManager.Instance?.PlaySfx("GetCoin");
                    selectedWeaponSlotIndex = -1;
                    RefreshShopPanel();
                }
            }, 20, new Vector2(180, 40));
            var sbRt = shopSellBtn.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(0.90f, 0.17f);
            sbRt.anchorMax = new Vector2(0.90f, 0.17f);

            // 最左下：已拥有道具一览
            var iBox = UIStyleFactory.CreateImage("ItemBagBox", panel, ArtLibrary.WhiteSprite, UIStyleFactory.CardBg);
            iBox.rectTransform.anchorMin = new Vector2(0.03f, 0.03f);
            iBox.rectTransform.anchorMax = new Vector2(0.73f, 0.17f);
            iBox.rectTransform.offsetMin = Vector2.zero;
            iBox.rectTransform.offsetMax = Vector2.zero;

            var iSlots = UIStyleFactory.CreateRect("ItemSlots", iBox.rectTransform);
            iSlots.anchorMin = new Vector2(0.02f, 0.10f);
            iSlots.anchorMax = new Vector2(0.98f, 0.90f);
            iSlots.offsetMin = Vector2.zero;
            iSlots.offsetMax = Vector2.zero;
            var iHlg = iSlots.gameObject.AddComponent<HorizontalLayoutGroup>();
            iHlg.spacing = 8;
            iHlg.childControlWidth = false;
            iHlg.childControlHeight = true;
            iHlg.childForceExpandWidth = false;
            iHlg.childForceExpandHeight = true;
            shopItemListRoot = iSlots;

            // 右侧：实时完整属性栏
            var statBox = UIStyleFactory.CreateImage("ShopStatBox", panel, ArtLibrary.WhiteSprite, UIStyleFactory.CardBg);
            statBox.rectTransform.anchorMin = new Vector2(0.75f, 0.03f);
            statBox.rectTransform.anchorMax = new Vector2(0.97f, 0.88f);
            statBox.rectTransform.offsetMin = Vector2.zero;
            statBox.rectTransform.offsetMax = Vector2.zero;

            shopStatsText = UIStyleFactory.CreateText("Stats", statBox.rectTransform, "", 20, TextAnchor.UpperLeft, Color.white);
            shopStatsText.rectTransform.anchorMin = new Vector2(0.06f, 0.03f);
            shopStatsText.rectTransform.anchorMax = new Vector2(0.94f, 0.97f);
            shopStatsText.rectTransform.offsetMin = Vector2.zero;
            shopStatsText.rectTransform.offsetMax = Vector2.zero;
        }

        private void RefreshShopPanel()
        {
            var run = GameController.Instance.Run;
            shopHeader.text = $"波次商店 · 第 {run.CurrentWave} 波结束（武器 {run.EquippedWeapons.Count}/{run.MaxWeaponSlots}）";
            shopCoinText.text = $"金币：{run.Coins}   (储蓄袋：{run.StoredCoins})";

            int refreshCost = run.GetShopRefreshCost();
            bool hasRefreshable = run.HasRefreshableShopOffer();
            shopRefreshBtn.GetComponentInChildren<Text>().text = hasRefreshable ? $"刷新 (-{refreshCost} 金币)" : "全部已锁定";
            shopRefreshBtn.interactable = hasRefreshable && run.Coins >= refreshCost;
            shopNextWaveBtn.GetComponentInChildren<Text>().text = $"进入第 {run.CurrentWave + 1} 波 →";

            // 1. 商品卡片
            foreach (Transform c in shopOffersRoot) Destroy(c.gameObject);
            for (int i = 0; i < run.ShopOffers.Length; i++)
            {
                int idx = i;
                var offer = run.ShopOffers[i];
                var cardImg = UIStyleFactory.CreateImage($"Offer_{i}", shopOffersRoot, ArtLibrary.WhiteSprite, UIStyleFactory.CardBg);
                if (offer == null || offer.IsPurchased)
                {
                    var sold = UIStyleFactory.CreateText("Sold", cardImg.rectTransform, "已售罄", 26, TextAnchor.MiddleCenter, Color.gray, FontStyle.Bold);
                    sold.rectTransform.anchorMin = Vector2.zero;
                    sold.rectTransform.anchorMax = Vector2.one;
                    sold.rectTransform.offsetMin = Vector2.zero;
                    sold.rectTransform.offsetMax = Vector2.zero;
                    continue;
                }

                var tierBar = UIStyleFactory.CreateImage("Tier", cardImg.rectTransform, ArtLibrary.WhiteSprite, ArtLibrary.GetTierColor(offer.Level));
                tierBar.rectTransform.anchorMin = new Vector2(0f, 0.96f);
                tierBar.rectTransform.anchorMax = new Vector2(1f, 1f);
                tierBar.rectTransform.offsetMin = Vector2.zero;
                tierBar.rectTransform.offsetMax = Vector2.zero;

                Sprite iconSp;
                string titleStr;
                string bodyStr;
                if (offer.IsWeapon)
                {
                    var w = GameDatabase.GetWeapon(offer.ConfigId);
                    iconSp = ArtLibrary.GetSprite(w.IconPath);
                    titleStr = $"{w.DisplayName} Lv.{offer.Level}";
                    bodyStr = UIStyleFactory.BuildWeaponStatsRichText(run, w, offer.Level);
                }
                else
                {
                    var it = GameDatabase.GetItem(offer.ConfigId);
                    iconSp = ArtLibrary.GetSprite(it.IconPath);
                    titleStr = $"{it.DisplayName} ({ArtLibrary.GetTierName(it.Tier)})";
                    bodyStr = UIStyleFactory.BuildItemModifiersRichText(it);
                }

                var icon = UIStyleFactory.CreateImage("Icon", cardImg.rectTransform, iconSp, Color.white);
                icon.rectTransform.anchorMin = new Vector2(0.5f, 0.78f);
                icon.rectTransform.anchorMax = new Vector2(0.5f, 0.78f);
                icon.rectTransform.sizeDelta = new Vector2(92, 92);

                var title = UIStyleFactory.CreateText("Title", cardImg.rectTransform, titleStr, 22, TextAnchor.MiddleCenter, ArtLibrary.GetTierColor(offer.Level), FontStyle.Bold);
                title.rectTransform.anchorMin = new Vector2(0.04f, 0.56f);
                title.rectTransform.anchorMax = new Vector2(0.96f, 0.66f);
                title.rectTransform.offsetMin = Vector2.zero;
                title.rectTransform.offsetMax = Vector2.zero;

                var body = UIStyleFactory.CreateText("Body", cardImg.rectTransform, bodyStr, 18, TextAnchor.UpperCenter, Color.white);
                body.rectTransform.anchorMin = new Vector2(0.05f, 0.23f);
                body.rectTransform.anchorMax = new Vector2(0.95f, 0.55f);
                body.rectTransform.offsetMin = Vector2.zero;
                body.rectTransform.offsetMax = Vector2.zero;

                bool canBuy = run.Coins >= offer.Price;
                var buyBtn = UIStyleFactory.CreateButton("Buy", cardImg.rectTransform, $"购买 ({offer.Price} 金币)", canBuy ? UIStyleFactory.AccentGreen : Color.gray, () => TryBuyOffer(idx), 20);
                buyBtn.interactable = canBuy;
                var bRt = buyBtn.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0.08f, 0.11f);
                bRt.anchorMax = new Vector2(0.92f, 0.21f);
                bRt.offsetMin = Vector2.zero;
                bRt.offsetMax = Vector2.zero;

                var lockBtn = UIStyleFactory.CreateButton("Lock", cardImg.rectTransform, offer.IsLocked ? "★ 已锁定（点击解锁）" : "锁定", offer.IsLocked ? UIStyleFactory.AccentGold : new Color(0.28f, 0.30f, 0.38f), () =>
                {
                    offer.IsLocked = !offer.IsLocked;
                    AudioManager.Instance?.PlaySfx("ButtonInto", 0.5f);
                    RefreshShopPanel();
                }, 17);
                var lRt = lockBtn.GetComponent<RectTransform>();
                lRt.anchorMin = new Vector2(0.08f, 0.02f);
                lRt.anchorMax = new Vector2(0.92f, 0.10f);
                lRt.offsetMin = Vector2.zero;
                lRt.offsetMax = Vector2.zero;
            }

            // 2. 已装备武器栏
            foreach (Transform c in shopWeaponSlotsRoot) Destroy(c.gameObject);
            if (selectedWeaponSlotIndex >= run.EquippedWeapons.Count) selectedWeaponSlotIndex = -1;

            for (int i = 0; i < run.EquippedWeapons.Count; i++)
            {
                int idx = i;
                var w = run.EquippedWeapons[i];
                bool sel = idx == selectedWeaponSlotIndex;
                var bg = sel ? new Color(0.32f, 0.42f, 0.58f, 1f) : new Color(0.12f, 0.14f, 0.18f, 1f);
                var btn = UIStyleFactory.CreateButton($"EqW_{i}", shopWeaponSlotsRoot, "", bg, () =>
                {
                    selectedWeaponSlotIndex = idx;
                    AudioManager.Instance?.PlaySfx("WeaponButtonClick", 0.6f);
                    RefreshShopPanel();
                });
                var le = btn.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 108;

                var border = UIStyleFactory.CreateImage("Tier", btn.transform, ArtLibrary.WhiteSprite, ArtLibrary.GetTierColor(w.Level));
                border.rectTransform.anchorMin = new Vector2(0f, 0.90f);
                border.rectTransform.anchorMax = new Vector2(1f, 1f);
                border.rectTransform.offsetMin = Vector2.zero;
                border.rectTransform.offsetMax = Vector2.zero;
                border.raycastTarget = false;

                var icon = UIStyleFactory.CreateImage("Icon", btn.transform, ArtLibrary.GetSprite(w.Config.IconPath), Color.white);
                icon.rectTransform.anchorMin = new Vector2(0.5f, 0.58f);
                icon.rectTransform.anchorMax = new Vector2(0.5f, 0.58f);
                icon.rectTransform.sizeDelta = new Vector2(64, 64);
                icon.raycastTarget = false;

                var lbl = UIStyleFactory.CreateText("Lbl", btn.transform, $"{w.Config.DisplayName} Lv.{w.Level}", 15, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
                lbl.rectTransform.anchorMin = new Vector2(0f, 0.04f);
                lbl.rectTransform.anchorMax = new Vector2(1f, 0.28f);
                lbl.rectTransform.offsetMin = Vector2.zero;
                lbl.rectTransform.offsetMax = Vector2.zero;
                lbl.raycastTarget = false;
            }

            // 更新武器操作条
            if (selectedWeaponSlotIndex >= 0 && selectedWeaponSlotIndex < run.EquippedWeapons.Count)
            {
                var w = run.EquippedWeapons[selectedWeaponSlotIndex];
                bool canCombine = run.CanCombineWeaponAt(selectedWeaponSlotIndex);
                bool canSell = run.EquippedWeapons.Count > 1;
                int sellPrice = run.GetWeaponSellPrice(w);
                shopWeaponActionInfo.text = $"已选中：{w.Config.DisplayName} Lv.{w.Level}  |  {(canCombine ? "存在同名同级武器，可合成升级！" : "收集同名同级武器可合成")}";
                shopCombineBtn.interactable = canCombine;
                shopCombineBtn.GetComponentInChildren<Text>().text = canCombine ? $"合成 → Lv.{w.Level + 1}" : "无法合成";
                shopSellBtn.interactable = canSell;
                shopSellBtn.GetComponentInChildren<Text>().text = canSell ? $"出售 (+{sellPrice})" : "至少保留1把";
            }
            else
            {
                shopWeaponActionInfo.text = "点击上方武器槽位，可进行【同名同级合成】或【出售】";
                shopCombineBtn.interactable = false;
                shopCombineBtn.GetComponentInChildren<Text>().text = "合成升级";
                shopSellBtn.interactable = false;
                shopSellBtn.GetComponentInChildren<Text>().text = "出售";
            }

            // 3. 已拥有道具汇总
            foreach (Transform c in shopItemListRoot) Destroy(c.gameObject);
            var counts = new Dictionary<string, int>();
            foreach (var id in run.OwnedItemIds)
            {
                counts[id] = counts.TryGetValue(id, out var n) ? n + 1 : 1;
            }

            if (counts.Count == 0)
            {
                var empty = UIStyleFactory.CreateText("EmptyItems", shopItemListRoot, "尚未拥有道具（可在商店购买或开启宝箱获得）", 18, TextAnchor.MiddleLeft, Color.gray);
                var le = empty.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 600;
            }
            else
            {
                foreach (var kv in counts)
                {
                    var item = GameDatabase.GetItem(kv.Key);
                    if (item == null) continue;
                    var cell = UIStyleFactory.CreateImage($"Item_{item.Id}", shopItemListRoot, ArtLibrary.WhiteSprite, new Color(0.12f, 0.14f, 0.18f, 1f));
                    var le = cell.gameObject.AddComponent<LayoutElement>();
                    le.preferredWidth = 88;

                    var icon = UIStyleFactory.CreateImage("Icon", cell.rectTransform, ArtLibrary.GetSprite(item.IconPath), Color.white);
                    icon.rectTransform.anchorMin = new Vector2(0.5f, 0.62f);
                    icon.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
                    icon.rectTransform.sizeDelta = new Vector2(54, 54);

                    var lbl = UIStyleFactory.CreateText("Name", cell.rectTransform, $"{item.DisplayName} x{kv.Value}", 13, TextAnchor.MiddleCenter, ArtLibrary.GetTierColor(item.Tier));
                    lbl.rectTransform.anchorMin = new Vector2(0f, 0.04f);
                    lbl.rectTransform.anchorMax = new Vector2(1f, 0.30f);
                    lbl.rectTransform.offsetMin = Vector2.zero;
                    lbl.rectTransform.offsetMax = Vector2.zero;
                }
            }

            // 4. 右侧属性栏
            shopStatsText.text = "<color=#FFD866><b>当前角色属性</b></color>\n\n" + UIStyleFactory.BuildFullStatsRichText(run.ComputedStats);
        }

        private void TryBuyOffer(int index)
        {
            var run = GameController.Instance.Run;
            var offer = run.ShopOffers[index];
            if (offer == null || offer.IsPurchased) return;
            if (run.Coins < offer.Price) return;

            if (offer.IsWeapon)
            {
                if (!run.TryAddWeapon(offer.ConfigId, offer.Level))
                {
                    shopWeaponActionInfo.text = "<color=#FF7777>武器槽已满，且没有同名同级武器可自动合成！请先出售或扩容。</color>";
                    return;
                }
            }
            else
            {
                run.AddItem(offer.ConfigId);
            }

            run.SpendCoins(offer.Price);
            offer.IsPurchased = true;
            offer.IsLocked = false;
            AudioManager.Instance?.PlaySfx("GetCoin");
            RefreshShopPanel();
        }
        #endregion

        #region 结算界面
        private void BuildGameOverPanel(RectTransform root)
        {
            var panel = UIStyleFactory.CreateFullStretchPanel("GameOverPanel", root, UIStyleFactory.BgDark);
            overPanel = panel.gameObject;

            overTitle = UIStyleFactory.CreateText("Title", panel, "游戏结束", 58, TextAnchor.MiddleCenter, UIStyleFactory.AccentGold, FontStyle.Bold);
            overTitle.rectTransform.anchorMin = new Vector2(0.5f, 0.86f);
            overTitle.rectTransform.anchorMax = new Vector2(0.5f, 0.86f);
            overTitle.rectTransform.sizeDelta = new Vector2(900, 90);

            overUnlockBanner = UIStyleFactory.CreateText("Unlock", panel, "", 26, TextAnchor.MiddleCenter, new Color(0.55f, 1f, 0.65f), FontStyle.Bold);
            overUnlockBanner.rectTransform.anchorMin = new Vector2(0.5f, 0.77f);
            overUnlockBanner.rectTransform.anchorMax = new Vector2(0.5f, 0.77f);
            overUnlockBanner.rectTransform.sizeDelta = new Vector2(1100, 50);

            var box = UIStyleFactory.CreateImage("SummaryBox", panel, ArtLibrary.WhiteSprite, UIStyleFactory.CardBg);
            box.rectTransform.anchorMin = new Vector2(0.15f, 0.24f);
            box.rectTransform.anchorMax = new Vector2(0.85f, 0.72f);
            box.rectTransform.offsetMin = Vector2.zero;
            box.rectTransform.offsetMax = Vector2.zero;

            overSummary = UIStyleFactory.CreateText("Summary", box.rectTransform, "", 24, TextAnchor.UpperLeft, Color.white);
            overSummary.rectTransform.anchorMin = new Vector2(0.05f, 0.50f);
            overSummary.rectTransform.anchorMax = new Vector2(0.95f, 0.94f);
            overSummary.rectTransform.offsetMin = Vector2.zero;
            overSummary.rectTransform.offsetMax = Vector2.zero;

            overBuildSummary = UIStyleFactory.CreateText("BuildSummary", box.rectTransform, "", 20, TextAnchor.UpperLeft, new Color(0.88f, 0.92f, 0.96f));
            overBuildSummary.rectTransform.anchorMin = new Vector2(0.05f, 0.06f);
            overBuildSummary.rectTransform.anchorMax = new Vector2(0.95f, 0.48f);
            overBuildSummary.rectTransform.offsetMin = Vector2.zero;
            overBuildSummary.rectTransform.offsetMax = Vector2.zero;

            var retryBtn = UIStyleFactory.CreateButton("RetryBtn", panel, "再来一局", UIStyleFactory.AccentGreen, () => GameController.Instance.StartRunWithDifficulty(GameController.Instance.Run.SelectedDifficulty.Level), 26, new Vector2(260, 64));
            var rt1 = retryBtn.GetComponent<RectTransform>();
            rt1.anchorMin = new Vector2(0.38f, 0.13f);
            rt1.anchorMax = new Vector2(0.38f, 0.13f);

            var menuBtn = UIStyleFactory.CreateButton("MenuBtn", panel, "返回主菜单", UIStyleFactory.AccentBlue, () => GameController.Instance.EnterMainMenu(), 26, new Vector2(260, 64));
            var rt2 = menuBtn.GetComponent<RectTransform>();
            rt2.anchorMin = new Vector2(0.62f, 0.13f);
            rt2.anchorMax = new Vector2(0.62f, 0.13f);
        }

        private void RefreshGameOverPanel()
        {
            var run = GameController.Instance.Run;
            overTitle.text = run.LastRunVictory ? "★ 挑战成功 · 恭喜通关！ ★" : "挑战失败 · 下次一定行！";
            overTitle.color = run.LastRunVictory ? UIStyleFactory.AccentGold : UIStyleFactory.AccentRed;

            if (run.NewlyUnlockedRoles != null && run.NewlyUnlockedRoles.Count > 0)
            {
                var names = new List<string>();
                foreach (var id in run.NewlyUnlockedRoles) names.Add(GameDatabase.GetRole(id).DisplayName);
                overUnlockBanner.text = $"🎉 解锁新角色：{string.Join("、", names)}！";
            }
            else
            {
                overUnlockBanner.text = "";
            }

            overSummary.text =
                $"角色：{run.SelectedRole.DisplayName}    |    难度：{run.SelectedDifficulty.DisplayName}\n" +
                $"到达波次：第 {run.CurrentWave} / {GameDatabase.Waves.Count} 波    |    最终等级：Lv.{run.Level}\n" +
                $"本局击杀：{run.KillsThisRun}    |    累计造成伤害：{Mathf.RoundToInt(run.TotalDamageDealt)}    |    剩余金币：{run.Coins}";

            var sb = new StringBuilder();
            sb.Append("<color=#FFD866>携带武器：</color>");
            for (int i = 0; i < run.EquippedWeapons.Count; i++)
            {
                var w = run.EquippedWeapons[i];
                sb.Append($"{w.Config.DisplayName}(Lv.{w.Level})");
                if (i < run.EquippedWeapons.Count - 1) sb.Append("、");
            }
            sb.AppendLine();
            sb.Append("<color=#FFD866>拥有道具：</color>");
            if (run.OwnedItemIds.Count == 0)
            {
                sb.Append("无");
            }
            else
            {
                var counts = new Dictionary<string, int>();
                foreach (var id in run.OwnedItemIds) counts[id] = counts.TryGetValue(id, out var n) ? n + 1 : 1;
                var list = new List<string>();
                foreach (var kv in counts)
                {
                    var it = GameDatabase.GetItem(kv.Key);
                    if (it != null) list.Add($"{it.DisplayName}x{kv.Value}");
                }
                sb.Append(string.Join("、", list));
            }
            overBuildSummary.text = sb.ToString();
        }
        #endregion

        #region 暂停与游戏设置弹窗
        private void BuildPauseModal(RectTransform root)
        {
            var overlay = UIStyleFactory.CreateFullStretchPanel("PauseModal", root, new Color(0f, 0f, 0f, 0.72f));
            pauseModal = overlay.gameObject;

            var card = UIStyleFactory.CreateImage("Card", overlay, ArtLibrary.WhiteSprite, UIStyleFactory.CardBg);
            card.rectTransform.anchorMin = new Vector2(0.30f, 0.16f);
            card.rectTransform.anchorMax = new Vector2(0.70f, 0.84f);
            card.rectTransform.offsetMin = Vector2.zero;
            card.rectTransform.offsetMax = Vector2.zero;

            pauseTitleText = UIStyleFactory.CreateText("Title", card.rectTransform, "暂停 / 游戏设置", 34, TextAnchor.MiddleCenter, UIStyleFactory.AccentGold, FontStyle.Bold);
            pauseTitleText.rectTransform.anchorMin = new Vector2(0.05f, 0.85f);
            pauseTitleText.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);
            pauseTitleText.rectTransform.offsetMin = Vector2.zero;
            pauseTitleText.rectTransform.offsetMax = Vector2.zero;

            masterSlider = AddVolumeRow(card.rectTransform, "主音量", 0.74f, v => ApplySliders());
            bgmSlider = AddVolumeRow(card.rectTransform, "背景音乐", 0.63f, v => ApplySliders());
            sfxSlider = AddVolumeRow(card.rectTransform, "战斗音效", 0.52f, v => ApplySliders());

            // 显示模式切换行（支持点击切换及 Alt+Enter 快捷键）
            var dispLbl = UIStyleFactory.CreateText("DisplayModeLbl", card.rectTransform, "显示模式", 22, TextAnchor.MiddleLeft, Color.white);
            dispLbl.rectTransform.anchorMin = new Vector2(0.08f, 0.35f);
            dispLbl.rectTransform.anchorMax = new Vector2(0.32f, 0.45f);
            dispLbl.rectTransform.offsetMin = Vector2.zero;
            dispLbl.rectTransform.offsetMax = Vector2.zero;

            displayModeBtn = UIStyleFactory.CreateButton("DisplayModeBtn", card.rectTransform, "全屏模式 (Alt+Enter)", UIStyleFactory.AccentBlue, () =>
            {
                AudioManager.Instance?.PlaySfx("ButtonOnclick");
                GameController.Instance?.ToggleDisplayMode();
                RefreshDisplayModeLabel();
            }, 20);
            var dmRt = displayModeBtn.GetComponent<RectTransform>();
            dmRt.anchorMin = new Vector2(0.35f, 0.36f);
            dmRt.anchorMax = new Vector2(0.92f, 0.44f);
            dmRt.offsetMin = Vector2.zero;
            dmRt.offsetMax = Vector2.zero;
            displayModeBtnText = displayModeBtn.GetComponentInChildren<Text>();

            resumeBtn = UIStyleFactory.CreateButton("ResumeBtn", card.rectTransform, "继续 / 关闭", UIStyleFactory.AccentGreen, () =>
            {
                if (GameController.Instance.IsPaused) GameController.Instance.SetPause(false);
                else pauseModal.SetActive(false);
            }, 24, new Vector2(280, 54));
            var rRt = resumeBtn.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.5f, 0.22f);
            rRt.anchorMax = new Vector2(0.5f, 0.22f);

            backToMenuBtn = UIStyleFactory.CreateButton("BackMenuBtn", card.rectTransform, "放弃本局并返回主菜单", UIStyleFactory.AccentRed, () => GameController.Instance.EnterMainMenu(), 21, new Vector2(280, 48));
            var bRt = backToMenuBtn.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0.10f);
            bRt.anchorMax = new Vector2(0.5f, 0.10f);

            pauseModal.SetActive(false);
        }

        private Slider AddVolumeRow(RectTransform parent, string label, float anchorY, UnityEngine.Events.UnityAction<float> onChanged)
        {
            var txt = UIStyleFactory.CreateText(label + "Lbl", parent, label, 22, TextAnchor.MiddleLeft, Color.white);
            txt.rectTransform.anchorMin = new Vector2(0.08f, anchorY - 0.05f);
            txt.rectTransform.anchorMax = new Vector2(0.32f, anchorY + 0.05f);
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;

            var slider = UIStyleFactory.CreateSlider(label + "Slider", parent, 0.75f, onChanged);
            var sRt = slider.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.35f, anchorY - 0.03f);
            sRt.anchorMax = new Vector2(0.92f, anchorY + 0.03f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;
            return slider;
        }

        private void SyncSettingsModal(bool showBackToMenu)
        {
            if (pauseTitleText != null)
                pauseTitleText.text = showBackToMenu ? "暂停 / 游戏设置" : "游戏设置";

            if (AudioManager.Instance != null)
            {
                masterSlider.SetValueWithoutNotify(AudioManager.Instance.MasterVolume);
                bgmSlider.SetValueWithoutNotify(AudioManager.Instance.BgmVolume);
                sfxSlider.SetValueWithoutNotify(AudioManager.Instance.SfxVolume);
            }
            RefreshDisplayModeLabel();
            backToMenuBtn.gameObject.SetActive(showBackToMenu);
        }

        private void RefreshDisplayModeLabel()
        {
            if (displayModeBtnText == null || GameController.Instance == null) return;
            bool isFs = GameController.Instance.IsFullscreen;
            displayModeBtnText.text = isFs ? "当前：全屏模式（点击切窗口 / Alt+Enter）" : "当前：窗口模式（点击切全屏 / Alt+Enter）";
        }

        private void ApplySliders()
        {
            AudioManager.Instance?.SetVolumes(masterSlider.value, bgmSlider.value, sfxSlider.value);
        }
        #endregion
    }
}
