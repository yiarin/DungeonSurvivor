using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonSurvivor
{
    /// <summary>
    /// 局外流程界面：开始界面、角色选择、初始武器选择、难度选择（1~5）。
    /// </summary>
    public class PreRunPanels : MonoBehaviour
    {
        private GameObject mainMenuPanel;
        private Text mainMenuStatsText;
        private bool confirmResetPending;
        private Text resetBtnLabel;

        private GameObject rolePanel;
        private Transform roleListRoot;
        private Text roleDetailTitle;
        private Text roleDetailDesc;
        private Image rolePreviewImg;
        private Button roleConfirmBtn;
        private string previewRoleId = "Almighty";

        private GameObject weaponPanel;
        private Transform weaponListRoot;
        private Text weaponHeaderText;

        private GameObject diffPanel;
        private Transform diffListRoot;
        private Text diffHeaderText;

        public void Initialize(RectTransform canvasRoot, System.Action onOpenSettings)
        {
            BuildMainMenu(canvasRoot, onOpenSettings);
            BuildRolePanel(canvasRoot);
            BuildWeaponPanel(canvasRoot);
            BuildDifficultyPanel(canvasRoot);
        }

        public void RefreshForState(GameFlowState state)
        {
            mainMenuPanel.SetActive(state == GameFlowState.MainMenu);
            rolePanel.SetActive(state == GameFlowState.RoleSelect);
            weaponPanel.SetActive(state == GameFlowState.WeaponSelect);
            diffPanel.SetActive(state == GameFlowState.DifficultySelect);

            if (state == GameFlowState.MainMenu) RefreshMainMenu();
            else if (state == GameFlowState.RoleSelect) RefreshRolePanel();
            else if (state == GameFlowState.WeaponSelect) RefreshWeaponPanel();
            else if (state == GameFlowState.DifficultySelect) RefreshDifficultyPanel();
        }

        private void BuildMainMenu(RectTransform root, System.Action onOpenSettings)
        {
            var panel = UIStyleFactory.CreateFullStretchPanel("MainMenuPanel", root, UIStyleFactory.BgDark);
            mainMenuPanel = panel.gameObject;

            var bg = UIStyleFactory.CreateImage("MenuBg", panel, ArtLibrary.GetSprite("UI/BeginPanel/BG"), new Color(0.86f, 0.86f, 0.92f, 0.94f));
            bg.preserveAspect = false;
            bg.rectTransform.anchorMin = Vector2.zero;
            bg.rectTransform.anchorMax = Vector2.one;
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            var title = UIStyleFactory.CreateText("Title", panel, "Dungeon Survivor", 62, TextAnchor.MiddleCenter, UIStyleFactory.AccentGold, FontStyle.Bold);
            title.rectTransform.anchorMin = new Vector2(0.5f, 0.76f);
            title.rectTransform.anchorMax = new Vector2(0.5f, 0.76f);
            title.rectTransform.sizeDelta = new Vector2(1000, 100);

            var sub = UIStyleFactory.CreateText("SubTitle", panel, "像素地牢生存射击  ·  玩法参考《土豆兄弟》(Brotato)  ·  WASD 移动 / 自动攻击 / Esc 暂停", 22, TextAnchor.MiddleCenter, new Color(0.86f, 0.88f, 0.92f));
            sub.rectTransform.anchorMin = new Vector2(0.5f, 0.67f);
            sub.rectTransform.anchorMax = new Vector2(0.5f, 0.67f);
            sub.rectTransform.sizeDelta = new Vector2(1000, 44);

            var startBtn = UIStyleFactory.CreateButton("StartBtn", panel, "开始游戏", UIStyleFactory.AccentGreen, () => GameController.Instance.OpenRoleSelect(), 32, new Vector2(320, 72));
            startBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 56);

            var setBtn = UIStyleFactory.CreateButton("SettingsBtn", panel, "游戏设置", UIStyleFactory.AccentBlue, () => onOpenSettings?.Invoke(), 26, new Vector2(320, 60));
            setBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -24);

            var quitBtn = UIStyleFactory.CreateButton("QuitBtn", panel, "退出游戏", new Color(0.28f, 0.32f, 0.40f, 1f), () => GameController.Instance.QuitGame(), 24, new Vector2(320, 56));
            quitBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -96);

            // 将重置存档按钮放在右下角并保持低饱和暗红色，与主操作区及退出按钮明确区分
            var resetBtn = UIStyleFactory.CreateButton("ResetSaveBtn", panel, "重置本地存档", new Color(0.45f, 0.20f, 0.20f, 0.92f), OnClickResetSave, 18, new Vector2(210, 44));
            var resetRt = resetBtn.GetComponent<RectTransform>();
            resetRt.anchorMin = new Vector2(1f, 0f);
            resetRt.anchorMax = new Vector2(1f, 0f);
            resetRt.pivot = new Vector2(1f, 0f);
            resetRt.anchoredPosition = new Vector2(-24, 24);
            resetBtnLabel = resetBtn.GetComponentInChildren<Text>();

            mainMenuStatsText = UIStyleFactory.CreateText("SaveStats", panel, "", 21, TextAnchor.MiddleCenter, new Color(0.8f, 0.84f, 0.9f));
            mainMenuStatsText.rectTransform.anchorMin = new Vector2(0.5f, 0.14f);
            mainMenuStatsText.rectTransform.anchorMax = new Vector2(0.5f, 0.14f);
            mainMenuStatsText.rectTransform.sizeDelta = new Vector2(1000, 80);
        }

        private void OnClickResetSave()
        {
            if (!confirmResetPending)
            {
                confirmResetPending = true;
                resetBtnLabel.text = "再次点击确认清空进度";
                return;
            }
            confirmResetPending = false;
            resetBtnLabel.text = "重置本地存档";
            SaveManager.ResetProgress();
            RefreshMainMenu();
        }

        private void RefreshMainMenu()
        {
            confirmResetPending = false;
            if (resetBtnLabel != null) resetBtnLabel.text = "重置本地存档";
            var d = SaveManager.Data;
            mainMenuStatsText.text = $"本地存档统计：总对局 {d.totalRuns} 场  |  通关 {d.totalWins} 次  |  累计击杀 {d.totalKills}  |  已解锁角色 {d.unlockedRoles.Count}/{GameDatabase.Roles.Count}";
        }

        private void BuildRolePanel(RectTransform root)
        {
            var panel = UIStyleFactory.CreateFullStretchPanel("RoleSelectPanel", root, UIStyleFactory.BgDark);
            rolePanel = panel.gameObject;

            var header = UIStyleFactory.CreateText("Header", panel, "第一步：选择角色", 42, TextAnchor.MiddleCenter, UIStyleFactory.AccentGold, FontStyle.Bold);
            header.rectTransform.anchorMin = new Vector2(0.5f, 0.90f);
            header.rectTransform.anchorMax = new Vector2(0.5f, 0.90f);
            header.rectTransform.sizeDelta = new Vector2(800, 70);

            var backBtn = UIStyleFactory.CreateButton("BackBtn", panel, "返回主菜单", new Color(0.32f, 0.35f, 0.42f), () => GameController.Instance.EnterMainMenu(), 22, new Vector2(180, 50));
            var backRt = backBtn.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(0.08f, 0.90f);
            backRt.anchorMax = new Vector2(0.08f, 0.90f);

            // 左侧角色卡片区
            var listObj = UIStyleFactory.CreateRect("RoleList", panel);
            listObj.anchorMin = new Vector2(0.06f, 0.22f);
            listObj.anchorMax = new Vector2(0.56f, 0.80f);
            listObj.offsetMin = Vector2.zero;
            listObj.offsetMax = Vector2.zero;
            var hlg = listObj.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 24;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            roleListRoot = listObj;

            // 右侧详情面板
            var detail = UIStyleFactory.CreateImage("DetailBox", panel, ArtLibrary.WhiteSprite, UIStyleFactory.CardBg);
            detail.rectTransform.anchorMin = new Vector2(0.60f, 0.22f);
            detail.rectTransform.anchorMax = new Vector2(0.94f, 0.80f);
            detail.rectTransform.offsetMin = Vector2.zero;
            detail.rectTransform.offsetMax = Vector2.zero;

            rolePreviewImg = UIStyleFactory.CreateImage("Preview", detail.rectTransform, null, Color.white);
            rolePreviewImg.rectTransform.anchorMin = new Vector2(0.5f, 0.78f);
            rolePreviewImg.rectTransform.anchorMax = new Vector2(0.5f, 0.78f);
            rolePreviewImg.rectTransform.sizeDelta = new Vector2(140, 140);

            roleDetailTitle = UIStyleFactory.CreateText("RoleTitle", detail.rectTransform, "", 32, TextAnchor.MiddleCenter, UIStyleFactory.AccentGold, FontStyle.Bold);
            roleDetailTitle.rectTransform.anchorMin = new Vector2(0.05f, 0.57f);
            roleDetailTitle.rectTransform.anchorMax = new Vector2(0.95f, 0.66f);
            roleDetailTitle.rectTransform.offsetMin = Vector2.zero;
            roleDetailTitle.rectTransform.offsetMax = Vector2.zero;

            roleDetailDesc = UIStyleFactory.CreateText("RoleDesc", detail.rectTransform, "", 21, TextAnchor.UpperLeft, Color.white);
            roleDetailDesc.rectTransform.anchorMin = new Vector2(0.07f, 0.16f);
            roleDetailDesc.rectTransform.anchorMax = new Vector2(0.93f, 0.56f);
            roleDetailDesc.rectTransform.offsetMin = Vector2.zero;
            roleDetailDesc.rectTransform.offsetMax = Vector2.zero;

            roleConfirmBtn = UIStyleFactory.CreateButton("ConfirmRoleBtn", detail.rectTransform, "选择此角色 → 选武器", UIStyleFactory.AccentGreen, () =>
            {
                GameController.Instance.ConfirmRoleAndOpenWeaponSelect(previewRoleId);
            }, 24, new Vector2(320, 62));
            var cRt = roleConfirmBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.08f);
            cRt.anchorMax = new Vector2(0.5f, 0.08f);
        }

        private void RefreshRolePanel()
        {
            foreach (Transform child in roleListRoot) Destroy(child.gameObject);

            foreach (var role in GameDatabase.Roles)
            {
                bool unlocked = SaveManager.IsRoleUnlocked(role.Id);
                int maxDiff = SaveManager.GetHighestDifficultyCleared(role.Id);
                var cardBgColor = role.Id == previewRoleId ? new Color(0.24f, 0.32f, 0.44f, 1f) : UIStyleFactory.CardBg;

                var card = UIStyleFactory.CreateButton($"Role_{role.Id}", roleListRoot, "", cardBgColor, () =>
                {
                    AudioManager.Instance?.PlaySfx("ButtonInto", 0.5f);
                    previewRoleId = role.Id;
                    RefreshRolePanel();
                });

                var icon = UIStyleFactory.CreateImage("Icon", card.transform, ArtLibrary.GetSprite(unlocked ? role.IconPath : "Role/Lock_Icon"), Color.white);
                icon.rectTransform.anchorMin = new Vector2(0.5f, 0.65f);
                icon.rectTransform.anchorMax = new Vector2(0.5f, 0.65f);
                icon.rectTransform.sizeDelta = new Vector2(150, 150);
                icon.raycastTarget = false;

                var nameTxt = UIStyleFactory.CreateText("Name", card.transform, role.DisplayName, 28, TextAnchor.MiddleCenter, unlocked ? Color.white : Color.gray, FontStyle.Bold);
                nameTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.32f);
                nameTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.44f);
                nameTxt.rectTransform.offsetMin = Vector2.zero;
                nameTxt.rectTransform.offsetMax = Vector2.zero;
                nameTxt.raycastTarget = false;

                string statusStr = !unlocked ? $"<color=#FF7777>未解锁</color>\n{role.LockHint}" :
                    (maxDiff > 0 ? $"<color=#FFD866>最高通关：难度 {maxDiff}</color>" : "<color=#7CFF96>已解锁</color>");
                var statusTxt = UIStyleFactory.CreateText("Status", card.transform, statusStr, 19, TextAnchor.MiddleCenter, Color.white);
                statusTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.08f);
                statusTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.30f);
                statusTxt.rectTransform.offsetMin = Vector2.zero;
                statusTxt.rectTransform.offsetMax = Vector2.zero;
                statusTxt.raycastTarget = false;
            }

            UpdateRoleDetail();
        }

        private void UpdateRoleDetail()
        {
            var role = GameDatabase.GetRole(previewRoleId);
            bool unlocked = SaveManager.IsRoleUnlocked(role.Id);
            rolePreviewImg.sprite = ArtLibrary.GetSprite(unlocked ? role.SpritePath : "Role/Lock_Icon");
            roleDetailTitle.text = role.DisplayName;

            var sb = new StringBuilder();
            sb.AppendLine(role.Description);
            sb.AppendLine();
            sb.AppendLine("<color=#FFD866>初始属性加成：</color>");
            foreach (var kv in role.InitMain)
                sb.AppendLine($"  <color=#7CFF96>{StatBlock.FormatModifier(kv.Key, kv.Value)}</color>");
            foreach (var kv in role.InitSecondary)
                sb.AppendLine($"  <color=#7CFF96>{StatBlock.FormatModifier(kv.Key, kv.Value)}</color>");
            foreach (var kv in role.BonusPercentMain)
                sb.AppendLine($"  <color=#66CCFF>+{kv.Value:0}% {StatBlock.GetDisplayName(kv.Key)} 收益</color>");

            if (!unlocked)
                sb.AppendLine($"\n<color=#FF7777>解锁条件：{role.LockHint}</color>");

            roleDetailDesc.text = sb.ToString();
            roleConfirmBtn.interactable = unlocked;
            roleConfirmBtn.GetComponentInChildren<Text>().text = unlocked ? "确认角色 → 选择武器" : "尚未解锁";
        }

        private void BuildWeaponPanel(RectTransform root)
        {
            var panel = UIStyleFactory.CreateFullStretchPanel("WeaponSelectPanel", root, UIStyleFactory.BgDark);
            weaponPanel = panel.gameObject;

            weaponHeaderText = UIStyleFactory.CreateText("Header", panel, "第二步：选择初始武器", 42, TextAnchor.MiddleCenter, UIStyleFactory.AccentGold, FontStyle.Bold);
            weaponHeaderText.rectTransform.anchorMin = new Vector2(0.5f, 0.90f);
            weaponHeaderText.rectTransform.anchorMax = new Vector2(0.5f, 0.90f);
            weaponHeaderText.rectTransform.sizeDelta = new Vector2(1000, 70);

            var backBtn = UIStyleFactory.CreateButton("BackBtn", panel, "返回选角色", new Color(0.32f, 0.35f, 0.42f), () => GameController.Instance.OpenRoleSelect(), 22, new Vector2(180, 50));
            var backRt = backBtn.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(0.08f, 0.90f);
            backRt.anchorMax = new Vector2(0.08f, 0.90f);

            var listObj = UIStyleFactory.CreateRect("WeaponList", panel);
            listObj.anchorMin = new Vector2(0.10f, 0.20f);
            listObj.anchorMax = new Vector2(0.90f, 0.80f);
            listObj.offsetMin = Vector2.zero;
            listObj.offsetMax = Vector2.zero;
            var hlg = listObj.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 30;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            weaponListRoot = listObj;
        }

        private void RefreshWeaponPanel()
        {
            foreach (Transform child in weaponListRoot) Destroy(child.gameObject);
            var run = GameController.Instance.Run;
            run.RecalculateStats();
            weaponHeaderText.text = $"第二步：为【{run.SelectedRole.DisplayName}】选择初始武器";

            foreach (var choice in run.SelectedRole.StartingWeaponChoices)
            {
                var cfg = GameDatabase.GetWeapon(choice.weaponId);
                int lvl = choice.level;
                var card = UIStyleFactory.CreateButton($"Weapon_{cfg.Id}", weaponListRoot, "", UIStyleFactory.CardBg, () =>
                {
                    GameController.Instance.ConfirmWeaponAndOpenDifficultySelect(cfg.Id, lvl);
                });

                var tierBar = UIStyleFactory.CreateImage("TierBar", card.transform, ArtLibrary.WhiteSprite, ArtLibrary.GetTierColor(lvl));
                tierBar.rectTransform.anchorMin = new Vector2(0f, 0.96f);
                tierBar.rectTransform.anchorMax = new Vector2(1f, 1f);
                tierBar.rectTransform.offsetMin = Vector2.zero;
                tierBar.rectTransform.offsetMax = Vector2.zero;
                tierBar.raycastTarget = false;

                var icon = UIStyleFactory.CreateImage("Icon", card.transform, ArtLibrary.GetSprite(cfg.IconPath), Color.white);
                icon.rectTransform.anchorMin = new Vector2(0.5f, 0.72f);
                icon.rectTransform.anchorMax = new Vector2(0.5f, 0.72f);
                icon.rectTransform.sizeDelta = new Vector2(140, 140);
                icon.raycastTarget = false;

                var title = UIStyleFactory.CreateText("Name", card.transform, $"{cfg.DisplayName}  Lv.{lvl}", 30, TextAnchor.MiddleCenter, ArtLibrary.GetTierColor(lvl), FontStyle.Bold);
                title.rectTransform.anchorMin = new Vector2(0.05f, 0.48f);
                title.rectTransform.anchorMax = new Vector2(0.95f, 0.58f);
                title.rectTransform.offsetMin = Vector2.zero;
                title.rectTransform.offsetMax = Vector2.zero;
                title.raycastTarget = false;

                var stats = UIStyleFactory.CreateText("Stats", card.transform,
                    UIStyleFactory.BuildWeaponStatsRichText(run, cfg, lvl) + "\n\n" + cfg.Description,
                    20, TextAnchor.UpperCenter, new Color(0.9f, 0.92f, 0.96f));
                stats.rectTransform.anchorMin = new Vector2(0.07f, 0.14f);
                stats.rectTransform.anchorMax = new Vector2(0.93f, 0.46f);
                stats.rectTransform.offsetMin = Vector2.zero;
                stats.rectTransform.offsetMax = Vector2.zero;
                stats.raycastTarget = false;

                var hint = UIStyleFactory.CreateText("Hint", card.transform, "点击选择此武器", 20, TextAnchor.MiddleCenter, UIStyleFactory.AccentGold, FontStyle.Bold);
                hint.rectTransform.anchorMin = new Vector2(0.05f, 0.04f);
                hint.rectTransform.anchorMax = new Vector2(0.95f, 0.12f);
                hint.rectTransform.offsetMin = Vector2.zero;
                hint.rectTransform.offsetMax = Vector2.zero;
                hint.raycastTarget = false;
            }
        }

        private void BuildDifficultyPanel(RectTransform root)
        {
            var panel = UIStyleFactory.CreateFullStretchPanel("DifficultyPanel", root, UIStyleFactory.BgDark);
            diffPanel = panel.gameObject;

            diffHeaderText = UIStyleFactory.CreateText("Header", panel, "第三步：选择挑战难度", 42, TextAnchor.MiddleCenter, UIStyleFactory.AccentGold, FontStyle.Bold);
            diffHeaderText.rectTransform.anchorMin = new Vector2(0.5f, 0.90f);
            diffHeaderText.rectTransform.anchorMax = new Vector2(0.5f, 0.90f);
            diffHeaderText.rectTransform.sizeDelta = new Vector2(1000, 70);

            var backBtn = UIStyleFactory.CreateButton("BackBtn", panel, "返回选武器", new Color(0.32f, 0.35f, 0.42f), () => GameController.Instance.SetFlowState(GameFlowState.WeaponSelect), 22, new Vector2(180, 50));
            var backRt = backBtn.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(0.08f, 0.90f);
            backRt.anchorMax = new Vector2(0.08f, 0.90f);

            var listObj = UIStyleFactory.CreateRect("DiffList", panel);
            listObj.anchorMin = new Vector2(0.05f, 0.20f);
            listObj.anchorMax = new Vector2(0.95f, 0.78f);
            listObj.offsetMin = Vector2.zero;
            listObj.offsetMax = Vector2.zero;
            var hlg = listObj.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 18;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            diffListRoot = listObj;
        }

        private void RefreshDifficultyPanel()
        {
            foreach (Transform child in diffListRoot) Destroy(child.gameObject);
            var run = GameController.Instance.Run;
            int cleared = SaveManager.GetHighestDifficultyCleared(run.SelectedRole.Id);
            diffHeaderText.text = $"第三步：选择难度（{run.SelectedRole.DisplayName} · {GameDatabase.GetWeapon(run.SelectedStartWeaponId).DisplayName} Lv.{run.SelectedStartWeaponLevel}）";

            foreach (var d in GameDatabase.Difficulties)
            {
                int level = d.Level;
                var card = UIStyleFactory.CreateButton($"Diff_{level}", diffListRoot, "", UIStyleFactory.CardBg, () =>
                {
                    GameController.Instance.StartRunWithDifficulty(level);
                });

                var icon = UIStyleFactory.CreateImage("Icon", card.transform, ArtLibrary.GetSprite(d.IconPath), Color.white);
                icon.rectTransform.anchorMin = new Vector2(0.5f, 0.75f);
                icon.rectTransform.anchorMax = new Vector2(0.5f, 0.75f);
                icon.rectTransform.sizeDelta = new Vector2(110, 110);
                icon.raycastTarget = false;

                var title = UIStyleFactory.CreateText("Name", card.transform, d.DisplayName, 24, TextAnchor.MiddleCenter, ArtLibrary.GetTierColor(level), FontStyle.Bold);
                title.rectTransform.anchorMin = new Vector2(0.05f, 0.50f);
                title.rectTransform.anchorMax = new Vector2(0.95f, 0.62f);
                title.rectTransform.offsetMin = Vector2.zero;
                title.rectTransform.offsetMax = Vector2.zero;
                title.raycastTarget = false;

                string clearedTag = cleared >= level ? "\n<color=#7CFF96>★ 已通关</color>" : "";
                var desc = UIStyleFactory.CreateText("Desc", card.transform,
                    $"{d.Description}\n\n敌人生命 x{d.EnemyHpMultiplier:0.00}\n敌人伤害 x{d.EnemyDamageMultiplier:0.00}\n刷怪量 x{d.SpawnCountMultiplier:0.00}{clearedTag}",
                    19, TextAnchor.UpperCenter, new Color(0.88f, 0.9f, 0.95f));
                desc.rectTransform.anchorMin = new Vector2(0.06f, 0.14f);
                desc.rectTransform.anchorMax = new Vector2(0.94f, 0.48f);
                desc.rectTransform.offsetMin = Vector2.zero;
                desc.rectTransform.offsetMax = Vector2.zero;
                desc.raycastTarget = false;

                var goTxt = UIStyleFactory.CreateText("Go", card.transform, "开始挑战", 21, TextAnchor.MiddleCenter, UIStyleFactory.AccentGold, FontStyle.Bold);
                goTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.04f);
                goTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.12f);
                goTxt.rectTransform.offsetMin = Vector2.zero;
                goTxt.rectTransform.offsetMax = Vector2.zero;
                goTxt.raycastTarget = false;
            }
        }
    }
}
