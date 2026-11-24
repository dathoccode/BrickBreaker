using UnityEngine;
using BlockClash.Score;
using BlockClash.Multiplayer;

namespace BlockClash.UI
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("In-Game Header Panels")]
        [Tooltip("Header dùng cho chế độ Solo (SoloHeaderPanel)")]
        [SerializeField] private IngameHeaderUI soloHeaderPanel;
        [Tooltip("Header dùng cho chế độ đối kháng (MatchingHeaderPanel)")]
        [SerializeField] private IngameHeaderUI matchingHeaderPanel;

        [Header("Popups")]
        [SerializeField] private PausePopupUI pausePopup;
        [SerializeField] private SettingsPopupUI settingsPopup;
        [SerializeField] private GameOverPopupUI gameOverPopup;

        public bool IsBlockingGameplayInput =>
            (pausePopup != null && pausePopup.IsOpen) ||
            (settingsPopup != null && settingsPopup.IsOpen) ||
            (gameOverPopup != null && gameOverPopup.IsOpen);

        public IngameHeaderUI ActiveHeader { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;

            CloseAllPopups();
        }

        private void Start()
        {
            RefreshHeaderByMode();

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnGameOverEvent += HandleGameOver;
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnGameOverEvent -= HandleGameOver;
            }
        }

        public void RefreshHeaderByMode()
        {
            bool isMultiplayer = MultiplayerBattleManager.Instance != null &&
                                 MultiplayerBattleManager.Instance.CurrentMatchMode != MatchMode.Solo;

            if (soloHeaderPanel != null && matchingHeaderPanel != null)
            {
                soloHeaderPanel.gameObject.SetActive(!isMultiplayer);
                matchingHeaderPanel.gameObject.SetActive(isMultiplayer);
                ActiveHeader = isMultiplayer ? matchingHeaderPanel : soloHeaderPanel;
            }
            else if (soloHeaderPanel != null)
            {
                soloHeaderPanel.gameObject.SetActive(true);
                ActiveHeader = soloHeaderPanel;
            }
            else if (matchingHeaderPanel != null)
            {
                matchingHeaderPanel.gameObject.SetActive(true);
                ActiveHeader = matchingHeaderPanel;
            }
        }

        public void OpenPausePopup()
        {
            if (gameOverPopup != null && gameOverPopup.IsOpen) return;
            if (pausePopup != null)
            {
                pausePopup.Show();
            }
        }

        public void ClosePausePopup()
        {
            if (pausePopup != null)
            {
                pausePopup.Hide();
            }
        }

        public void OpenSettingsPopup()
        {
            if (settingsPopup != null)
            {
                settingsPopup.Show();
            }
        }

        public void CloseSettingsPopup()
        {
            if (settingsPopup != null)
            {
                settingsPopup.Hide();
            }
        }

        private void HandleGameOver(int finalScore, int bestScore, bool isNewBest)
        {
            if (MultiplayerBattleManager.Instance != null &&
                MultiplayerBattleManager.Instance.CurrentMatchMode != MatchMode.Solo &&
                BattleUI.Instance != null &&
                BattleUI.Instance.HasResultPanel)
            {
                return;
            }

            OpenGameOverPopup(finalScore, bestScore, isNewBest);
        }

        public void OpenGameOverPopup(int finalScore, int bestScore, bool isNewBest)
        {
            if (pausePopup != null && pausePopup.IsOpen) pausePopup.Hide();
            if (settingsPopup != null && settingsPopup.IsOpen) settingsPopup.Hide();

            if (gameOverPopup != null)
            {
                gameOverPopup.Show(finalScore, bestScore, isNewBest);
            }
        }

        public void CloseAllPopups()
        {
            if (pausePopup != null) pausePopup.gameObject.SetActive(false);
            if (settingsPopup != null) settingsPopup.gameObject.SetActive(false);
            if (gameOverPopup != null) gameOverPopup.gameObject.SetActive(false);
        }
    }
}
