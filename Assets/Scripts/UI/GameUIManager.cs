using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DungeonSurvivor
{
    /// <summary>
    /// 全局 UI 管理器：创建自适应 1920x1080 Canvas 与 InputSystem EventSystem，统一调度所有界面面板。
    /// </summary>
    public class GameUIManager : MonoBehaviour
    {
        public static GameUIManager Instance { get; private set; }

        private PreRunPanels preRunPanels;
        private CombatHudPanel combatHud;
        private PostWavePanels postWavePanels;
        private FloatingTextManager floatingText;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EnsureEventSystem();
            var canvasRoot = BuildCanvas();

            floatingText = gameObject.AddComponent<FloatingTextManager>();
            floatingText.Initialize(canvasRoot);

            combatHud = gameObject.AddComponent<CombatHudPanel>();
            combatHud.Initialize(canvasRoot);

            postWavePanels = gameObject.AddComponent<PostWavePanels>();
            postWavePanels.Initialize(canvasRoot);

            preRunPanels = gameObject.AddComponent<PreRunPanels>();
            preRunPanels.Initialize(canvasRoot, () => postWavePanels.OpenSettingsOnly());

            GameEvents.OnGameStateChanged += RefreshAll;
        }

        private void OnDestroy()
        {
            GameEvents.OnGameStateChanged -= RefreshAll;
        }

        private void EnsureEventSystem()
        {
            var existing = FindFirstObjectByType<EventSystem>();
            if (existing == null)
            {
                var esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
                esObj.AddComponent<InputSystemUIInputModule>();
            }
            else if (existing.GetComponent<InputSystemUIInputModule>() == null)
            {
                var legacy = existing.GetComponent<StandaloneInputModule>();
                if (legacy != null) Destroy(legacy);
                existing.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private RectTransform BuildCanvas()
        {
            var go = new GameObject("DungeonSurvivorCanvas");
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return go.GetComponent<RectTransform>();
        }

        public void RefreshAll()
        {
            if (GameController.Instance == null) return;
            var state = GameController.Instance.FlowState;
            bool paused = GameController.Instance.IsPaused;

            preRunPanels.RefreshForState(state);
            combatHud.SetVisible(state == GameFlowState.WaveCombat);
            postWavePanels.RefreshForState(state, paused);
        }
    }
}
