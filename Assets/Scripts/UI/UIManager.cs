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
        [SerializeField] private MatchmakingPopupUI matchmakingPopup;
        [Tooltip("Panel thông báo khóa thao tác khi người chơi bị kẹt bảng nhưng trận đấu vẫn đang tiếp diễn")]
        [SerializeField] private BoardLockedPanelUI boardLockedPanel;

        public bool IsBlockingGameplayInput =>
            (pausePopup != null && pausePopup.IsOpen) ||
            (settingsPopup != null && settingsPopup.IsOpen) ||
            (gameOverPopup != null && gameOverPopup.IsOpen) ||
            (matchmakingPopup != null && matchmakingPopup.IsOpen) ||
            (boardLockedPanel != null && boardLockedPanel.IsOpen) ||
            (MatchManager.Instance != null &&
             MatchManager.Instance.CurrentMatchMode != MatchMode.Solo &&
             (MatchManager.Instance.State != BattleState.InBattle || MatchManager.Instance.IsLocalBoardLocked));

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

            if (MatchManager.Instance != null)
            {
                MatchManager.Instance.OnBattleStateChanged += HandleBattleStateChanged;
                HandleBattleStateChanged(MatchManager.Instance.State);
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnGameOverEvent -= HandleGameOver;
            }

            if (MatchManager.Instance != null)
            {
                MatchManager.Instance.OnBattleStateChanged -= HandleBattleStateChanged;
            }
        }

        private void HandleBattleStateChanged(BattleState state)
        {
            RefreshHeaderByMode();

            if (state != BattleState.InBattle && boardLockedPanel != null && boardLockedPanel.IsOpen)
            {
                boardLockedPanel.Hide();
            }

            if (matchmakingPopup == null) return;

            if (state == BattleState.SearchingMatch)
            {
                matchmakingPopup.Show();
            }
            else
            {
                matchmakingPopup.Hide();
            }
        }

        public void RefreshHeaderByMode()
        {
            bool isMultiplayer = MatchManager.Instance != null &&
                                 MatchManager.Instance.CurrentMatchMode != MatchMode.Solo;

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
            if (MatchManager.Instance != null &&
                MatchManager.Instance.CurrentMatchMode != MatchMode.Solo)
            {
                // Trong chế độ đối kháng (BotDuel / OnlineP2P), việc hiển thị kết quả Thắng/Thua do MatchManager.FinishMatch điều phối
                return;
            }

            OpenGameOverPopup(finalScore, bestScore, isNewBest);
        }

        public void OpenBoardLockedPanel(int lockedScore)
        {
            if (boardLockedPanel == null)
            {
                Debug.LogWarning($"[{nameof(UIManager)}] Thiếu reference 'boardLockedPanel' trên {name}!", this);
                return;
            }

            boardLockedPanel.Show(lockedScore);
        }

        public void CloseBoardLockedPanel()
        {
            if (boardLockedPanel != null)
            {
                boardLockedPanel.Hide();
            }
        }

        public void OpenMatchResultPopup(bool isVictory, int finalScore, int eloDelta, int goldReward)
        {
            if (pausePopup != null && pausePopup.IsOpen) pausePopup.Hide();
            if (settingsPopup != null && settingsPopup.IsOpen) settingsPopup.Hide();
            if (boardLockedPanel != null && boardLockedPanel.IsOpen) boardLockedPanel.Hide();

            if (gameOverPopup != null)
            {
                gameOverPopup.ShowMatchResult(isVictory, finalScore, eloDelta, goldReward);
            }
        }

        public void OpenGameOverPopup(int finalScore, int bestScore, bool isNewBest)
        {
            if (pausePopup != null && pausePopup.IsOpen) pausePopup.Hide();
            if (settingsPopup != null && settingsPopup.IsOpen) settingsPopup.Hide();
            if (boardLockedPanel != null && boardLockedPanel.IsOpen) boardLockedPanel.Hide();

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
            if (matchmakingPopup != null) matchmakingPopup.gameObject.SetActive(false);
            if (boardLockedPanel != null) boardLockedPanel.gameObject.SetActive(false);
        }
    }
}
