using UnityEngine;
using UnityEngine.InputSystem;

namespace DungeonSurvivor
{
    /// <summary>
    /// 游戏主控制器与运行时自举入口：在场景加载后自动装配系统并禁用旧原型冲突组件，
    /// 驱动完整的局外选人/选武器/选难度 → 战斗波次 → 升级/开箱/商店 → 结算循环。
    /// </summary>
    public class GameController : MonoBehaviour
    {
        public static GameController Instance { get; private set; }

        public RunState Run { get; private set; } = new RunState();
        public GameFlowState FlowState { get; private set; } = GameFlowState.MainMenu;
        public bool IsPaused { get; private set; }
        public bool IsFullscreen => SaveManager.Data.isFullscreen;

        private ItemConfig currentCrateItem;
        private int currentCrateType;

        public ItemConfig CurrentCrateItem => currentCrateItem;
        public int CurrentCrateType => currentCrateType;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapOnSceneLoad()
        {
            if (Instance != null) return;

            EnsureMainCamera();

            var root = new GameObject("DungeonSurvivorRoot");
            root.AddComponent<ObjectPool>();
            root.AddComponent<AudioManager>();
            root.AddComponent<ArenaBuilder>();
            root.AddComponent<WaveDirector>();

            var playerObj = new GameObject("Player");
            playerObj.AddComponent<PlayerController>();
            playerObj.SetActive(false);

            var controller = root.AddComponent<GameController>();
            root.AddComponent<GameUIManager>();

            controller.EnterMainMenu();
        }

        private static void EnsureMainCamera()
        {
            if (Camera.main == null)
            {
                var camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                var cam = camObj.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 7.5f;
                cam.backgroundColor = new Color(0.11f, 0.11f, 0.14f, 1f);
                camObj.transform.position = new Vector3(0f, 0f, -10f);
                camObj.AddComponent<AudioListener>();
            }
            else
            {
                Camera.main.orthographic = true;
                Camera.main.orthographicSize = 7.5f;
                Camera.main.backgroundColor = new Color(0.11f, 0.11f, 0.14f, 1f);
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            SaveManager.Load();
            ApplySavedDisplayMode();
        }

        private void ApplySavedDisplayMode()
        {
            // 若启动命令行显式指定了窗口参数，则尊重命令行参数不强行覆盖
            foreach (var arg in System.Environment.GetCommandLineArgs())
            {
                if (arg == "-screen-fullscreen" || arg == "-popupwindow")
                    return;
            }
            ApplyDisplayMode(SaveManager.Data.isFullscreen, saveToDisk: false);
        }

        public void SetDisplayMode(bool fullscreen)
        {
            ApplyDisplayMode(fullscreen, saveToDisk: true);
            GameEvents.RaiseGameStateChanged();
        }

        public void ToggleDisplayMode()
        {
            SetDisplayMode(!IsFullscreen);
        }

        private void ApplyDisplayMode(bool fullscreen, bool saveToDisk)
        {
            if (fullscreen)
            {
                int w = Display.main != null && Display.main.systemWidth > 0 ? Display.main.systemWidth : Screen.currentResolution.width;
                int h = Display.main != null && Display.main.systemHeight > 0 ? Display.main.systemHeight : Screen.currentResolution.height;
                Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            }

            if (saveToDisk)
            {
                SaveManager.Data.isFullscreen = fullscreen;
                SaveManager.Save();
            }
        }

        public void QuitGame()
        {
            SaveManager.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                bool altHeld = kb.leftAltKey.isPressed || kb.rightAltKey.isPressed;
                bool enterPressed = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
                if (altHeld && enterPressed)
                {
                    ToggleDisplayMode();
                    return;
                }

                if (kb.escapeKey.wasPressedThisFrame)
                {
                    if (FlowState == GameFlowState.WaveCombat || FlowState == GameFlowState.Shop ||
                        FlowState == GameFlowState.LevelUpReward || FlowState == GameFlowState.CrateReward)
                    {
                        TogglePause();
                    }
                }
            }
        }

        public void SetFlowState(GameFlowState next)
        {
            FlowState = next;
            UpdateBgmDuckForCurrentState();
            GameEvents.RaiseGameStateChanged();
        }

        private void UpdateBgmDuckForCurrentState()
        {
            if (AudioManager.Instance == null) return;
            if (IsPaused)
            {
                AudioManager.Instance.SetBgmDuckFactor(0.38f);
                return;
            }

            bool isIntermission = FlowState == GameFlowState.Shop ||
                                  FlowState == GameFlowState.LevelUpReward ||
                                  FlowState == GameFlowState.CrateReward;
            AudioManager.Instance.SetBgmDuckFactor(isIntermission ? 0.48f : 1.0f);
        }

        public void EnterMainMenu()
        {
            SetPause(false);
            WaveDirector.Instance?.StopWaveAndCleanup();
            if (PlayerController.Instance != null)
                PlayerController.Instance.gameObject.SetActive(false);

            AudioManager.Instance?.PlayBgm(AudioManager.BgmMenu);
            SetFlowState(GameFlowState.MainMenu);
        }

        public void OpenRoleSelect()
        {
            AudioManager.Instance?.PlaySfx("ButtonOnclick");
            SetFlowState(GameFlowState.RoleSelect);
        }

        public void ConfirmRoleAndOpenWeaponSelect(string roleId)
        {
            if (!SaveManager.IsRoleUnlocked(roleId)) return;
            AudioManager.Instance?.PlaySfx("ButtonOnclick");
            Run.SelectRole(roleId);
            SetFlowState(GameFlowState.WeaponSelect);
        }

        public void ConfirmWeaponAndOpenDifficultySelect(string weaponId, int level)
        {
            AudioManager.Instance?.PlaySfx("WeaponButtonClick");
            Run.SelectStartWeapon(weaponId, level);
            SetFlowState(GameFlowState.DifficultySelect);
        }

        public void StartRunWithDifficulty(int difficultyLevel)
        {
            AudioManager.Instance?.PlaySfx("ButtonOnclick");
            Run.SelectDifficulty(difficultyLevel);
            Run.BeginNewRun();
            BeginCurrentWave();
        }

        public void BeginCurrentWave()
        {
            SetPause(false);
            ArenaBuilder.Instance?.BuildArena(Run.ComputedStats.Get(SecondaryStatType.MapSize));

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.gameObject.SetActive(true);
                PlayerController.Instance.PrepareForWave(Run);
            }

            SetFlowState(GameFlowState.WaveCombat);
            AudioManager.Instance?.PlayBgm(AudioManager.BgmBattle);
            WaveDirector.Instance?.StartWave(Run);
        }

        public void OnWaveSurvived()
        {
            Run.ApplyHarvestAtWaveEnd();

            if (Run.CurrentWave >= GameDatabase.Waves.Count)
            {
                // 全部波次通关！
                FinishRun(victory: true);
                return;
            }

            ProceedAfterWaveOrReward();
        }

        public void ProceedAfterWaveOrReward()
        {
            // 1. 先领所有待领取的升级四选一
            if (Run.PendingLevelUps > 0)
            {
                Run.PrepareUpgradeOffers(resetRefresh: true);
                SetFlowState(GameFlowState.LevelUpReward);
                return;
            }

            // 2. 再开所有拾取的宝箱
            if (Run.PendingCrates.Count > 0)
            {
                currentCrateType = Run.PendingCrates.Dequeue();
                currentCrateItem = Run.RollCrateItem(currentCrateType);
                SetFlowState(GameFlowState.CrateReward);
                return;
            }

            // 3. 进入波次间商店
            Run.PrepareShopForNewWave();
            SetFlowState(GameFlowState.Shop);
        }

        public void PickUpgrade(int index)
        {
            if (index < 0 || index >= Run.CurrentUpgradeOffers.Length) return;
            var offer = Run.CurrentUpgradeOffers[index];
            if (offer == null) return;

            AudioManager.Instance?.PlaySfx("ButtonOnclick");
            Run.ApplyUpgrade(offer);
            Run.PendingLevelUps = Mathf.Max(0, Run.PendingLevelUps - 1);
            ProceedAfterWaveOrReward();
        }

        public void ClaimCurrentCrate(bool keepItem)
        {
            AudioManager.Instance?.PlaySfx("ButtonOnclick");
            if (currentCrateItem != null)
            {
                if (keepItem)
                    Run.AddItem(currentCrateItem.Id);
                else
                    Run.AddCoinsOnly(Mathf.Max(8, Mathf.RoundToInt(Run.GetItemShopPrice(currentCrateItem) * 0.6f)));
            }
            currentCrateItem = null;
            ProceedAfterWaveOrReward();
        }

        public void FinishShopAndStartNextWave()
        {
            AudioManager.Instance?.PlaySfx("ButtonOnclick");
            Run.CurrentWave++;
            BeginCurrentWave();
        }

        public void OnPlayerDefeated()
        {
            WaveDirector.Instance?.StopWaveAndCleanup();
            FinishRun(victory: false);
        }

        private void FinishRun(bool victory)
        {
            SetPause(false);
            Run.LastRunVictory = victory;
            Run.NewlyUnlockedRoles = SaveManager.RecordRunResult(
                Run.SelectedRole.Id,
                Run.SelectedDifficulty.Level,
                victory,
                Run.KillsThisRun);

            if (PlayerController.Instance != null)
                PlayerController.Instance.gameObject.SetActive(false);

            AudioManager.Instance?.PlayBgm(AudioManager.BgmMenu);
            SetFlowState(GameFlowState.GameOver);
        }

        public void TogglePause()
        {
            SetPause(!IsPaused);
        }

        public void SetPause(bool paused)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            UpdateBgmDuckForCurrentState();
            GameEvents.RaiseGameStateChanged();
        }
    }
}
