using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using BlockClash.Score;
using BlockClash.Manager;
using BlockClash.Shapes;
using BlockClash.Audio;
using BlockClash.Cloud;
using BlockClash.Multiplayer;

namespace BlockClash.UI
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("Top HUD Elements")]
        [SerializeField] private TMP_Text currentScoreText;
        [SerializeField] private TMP_Text highScoreText;
        [SerializeField] private TMP_Text comboPopupText;
        [SerializeField] private TMP_Text playerProfileText;

        [Header("Game Over Popup")]
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private TMP_Text finalScoreText;
        [SerializeField] private TMP_Text bestScoreText;
        [SerializeField] private GameObject newRecordBadge;
        [SerializeField] private Button restartButton;
        [SerializeField] private string menuSceneName = "MainMenu";

        [Header("In-Game Pause Menu")]
        [SerializeField] private Button pauseButton;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button openSettingsButton;
        [SerializeField] private Button backToMenuButton;

        [Header("In-Game Settings Popup")]
        [SerializeField] private GameObject inGameSettingsPanel;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TMP_Text volumeValueText;
        [SerializeField] private Toggle soundToggle;
        [SerializeField] private TMP_InputField playerNameInput;
        [SerializeField] private Button closeSettingsButton;

        [Header("Popup Background Opacity")]
        [Range(0.85f, 1f)]
        [SerializeField] private float popupBackgroundAlpha = 0.96f;

        private const string PrefKeyVolume = "BLOCK_CLASH_SFX_VOLUME";
        private const string PrefKeyMuted = "BLOCK_CLASH_SFX_MUTED";

        private Coroutine comboCoroutine;
        private bool isPaused = false;
        private int lastDisplayedScore = -1;
        private int lastDisplayedHigh = -1;

        // Solve no actions when game is paused or game over or settings open
        public bool IsBlockingGameplayInput =>
            isPaused ||
            (gameOverPanel != null && gameOverPanel.activeInHierarchy) ||
            (pausePanel != null && pausePanel.activeInHierarchy) ||
            (inGameSettingsPanel != null && inGameSettingsPanel.activeInHierarchy);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;

            FixBlockingRaycastTargetsAndOpacity();

            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (inGameSettingsPanel != null) inGameSettingsPanel.SetActive(false);
            if (comboPopupText != null) comboPopupText.gameObject.SetActive(false);

            BindButtons();
        }

        private void BindButtons()
        {
            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(OnRestartButtonClicked);
                restartButton.onClick.AddListener(OnRestartButtonClicked);
            }

            if (pauseButton != null)
            {
                pauseButton.onClick.RemoveListener(OnPauseButtonClicked);
                pauseButton.onClick.AddListener(OnPauseButtonClicked);
            }

            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveListener(OnResumeButtonClicked);
                resumeButton.onClick.AddListener(OnResumeButtonClicked);
            }

            if (openSettingsButton != null)
            {
                openSettingsButton.onClick.RemoveListener(OnOpenSettingsClicked);
                openSettingsButton.onClick.AddListener(OnOpenSettingsClicked);
            }

            if (backToMenuButton != null)
            {
                backToMenuButton.onClick.RemoveListener(OnBackToMenuClicked);
                backToMenuButton.onClick.AddListener(OnBackToMenuClicked);
            }

            if (closeSettingsButton != null)
            {
                closeSettingsButton.onClick.RemoveListener(OnCloseSettingsClicked);
                closeSettingsButton.onClick.AddListener(OnCloseSettingsClicked);
            }

            if (volumeSlider != null)
            {
                volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);
                volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            }

            if (soundToggle != null)
            {
                soundToggle.onValueChanged.RemoveListener(OnSoundToggleChanged);
                soundToggle.onValueChanged.AddListener(OnSoundToggleChanged);
            }
        }

        public void FixBlockingRaycastTargetsAndOpacity()
        {
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas != null)
            {
                Image[] allImages = canvas.GetComponentsInChildren<Image>(true);
                foreach (Image img in allImages)
                {
                    if (img == null) continue;
                    bool isInteractive = img.GetComponent<Selectable>() != null;
                    if (!isInteractive && img.color.a < 0.05f)
                    {
                        img.raycastTarget = false;
                    }
                }
            }

            DisableTextRaycast(currentScoreText);
            DisableTextRaycast(highScoreText);
            DisableTextRaycast(comboPopupText);
            DisableTextRaycast(playerProfileText);
            DisableTextRaycast(finalScoreText);
            DisableTextRaycast(bestScoreText);

            if (gameOverPanel != null)
            {
                Image bg = gameOverPanel.GetComponent<Image>();
                if (bg != null)
                {
                    bg.color = new Color(0.06f, 0.08f, 0.14f, popupBackgroundAlpha);
                    bg.raycastTarget = true;
                }
                gameOverPanel.transform.SetAsLastSibling();
            }

            if (pausePanel != null)
            {
                Image bg = pausePanel.GetComponent<Image>();
                if (bg != null)
                {
                    bg.color = new Color(0.06f, 0.08f, 0.14f, popupBackgroundAlpha);
                    bg.raycastTarget = true;
                }
                pausePanel.transform.SetAsLastSibling();
            }

            if (inGameSettingsPanel != null)
            {
                Image bg = inGameSettingsPanel.GetComponent<Image>();
                if (bg != null)
                {
                    bg.color = new Color(0.05f, 0.07f, 0.12f, 0.98f);
                    bg.raycastTarget = true;
                }
                inGameSettingsPanel.transform.SetAsLastSibling();
            }
        }

        private void DisableTextRaycast(TMP_Text txt)
        {
            if (txt != null) txt.raycastTarget = false;
        }

        private void Start()
        {
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnScoreUpdated += UpdateScoreDisplay;
                ScoreManager.Instance.OnComboTriggered += ShowComboPopup;
                ScoreManager.Instance.OnGameOverEvent += ShowGameOverPopup;

                UpdateScoreDisplay(ScoreManager.Instance.CurrentScore, ScoreManager.Instance.HighScore);
            }

            if (CloudDataManager.Instance != null)
            {
                CloudDataManager.Instance.OnDataLoaded += UpdatePlayerProfileUI;
                if (CloudDataManager.Instance.CurrentPlayer != null)
                {
                    UpdatePlayerProfileUI(CloudDataManager.Instance.CurrentPlayer);
                }
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnScoreUpdated -= UpdateScoreDisplay;
                ScoreManager.Instance.OnComboTriggered -= ShowComboPopup;
                ScoreManager.Instance.OnGameOverEvent -= ShowGameOverPopup;
            }

            if (CloudDataManager.Instance != null)
            {
                CloudDataManager.Instance.OnDataLoaded -= UpdatePlayerProfileUI;
            }
        }

        public void UpdatePlayerProfileUI(PlayerData player)
        {
            if (playerProfileText != null && player != null)
            {
                playerProfileText.text = $"{player.playerName} | Gold: {player.gold} | Elo: {player.eloRating}";
            }
        }

        public void UpdateScoreDisplay(int current, int high)
        {
            if (currentScoreText != null && current != lastDisplayedScore)
            {
                lastDisplayedScore = current;
                currentScoreText.SetText("Score: {0}", current);
            }
            if (highScoreText != null && high != lastDisplayedHigh)
            {
                lastDisplayedHigh = high;
                highScoreText.SetText("BEST: {0}", high);
            }
        }

        public void ShowComboPopup(int streak, int linesCount, int pointsEarned)
        {
            if (comboPopupText == null) return;

            string message = "";
            if (linesCount > 1)
            {
                message = linesCount switch
                {
                    2 => "DOUBLE CLEAR!",
                    3 => "TRIPLE CLEAR!",
                    _ => "MEGA COMBO!"
                };
            }
            else if (streak > 1)
            {
                message = $"STREAK x{streak}!";
            }

            message += $"\n+{pointsEarned}";

            comboPopupText.text = message;

            if (comboCoroutine != null) StopCoroutine(comboCoroutine);
            comboCoroutine = StartCoroutine(AnimateComboPopup());
        }

        private IEnumerator AnimateComboPopup()
        {
            comboPopupText.gameObject.SetActive(true);
            Transform tr = comboPopupText.transform;

            float duration = 1.0f;
            float elapsed = 0f;

            tr.localScale = Vector3.one * 0.3f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / duration;

                if (progress < 0.25f)
                {
                    tr.localScale = Vector3.Lerp(Vector3.one * 0.3f, Vector3.one * 1.25f, progress / 0.25f);
                }
                else if (progress < 0.4f)
                {
                    tr.localScale = Vector3.Lerp(Vector3.one * 1.25f, Vector3.one, (progress - 0.25f) / 0.15f);
                }
                else if (progress > 0.75f)
                {
                    tr.localScale = Vector3.Lerp(Vector3.one, Vector3.zero, (progress - 0.75f) / 0.25f);
                }

                yield return null;
            }

            comboPopupText.gameObject.SetActive(false);
        }

        public void ShowGameOverPopup(int finalScore, int bestScore, bool isNewBest)
        {
            if (MultiplayerBattleManager.Instance != null &&
                MultiplayerBattleManager.Instance.CurrentMatchMode != MatchMode.Solo &&
                BattleUI.Instance != null &&
                BattleUI.Instance.HasResultPanel)
            {
                return;
            }

            if (gameOverPanel == null) return;

            Time.timeScale = 1f;
            isPaused = false;
            if (pausePanel != null) pausePanel.SetActive(false);
            if (inGameSettingsPanel != null) inGameSettingsPanel.SetActive(false);

            if (finalScoreText != null) finalScoreText.text = $"SCORE: {finalScore}"; 
            if (bestScoreText != null) bestScoreText.text = $"BEST: {bestScore}";

            if (newRecordBadge != null)
            {
                newRecordBadge.SetActive(isNewBest);
            }

            gameOverPanel.transform.SetAsLastSibling();
            gameOverPanel.SetActive(true);
        }

        public void OnRestartButtonClicked()
        {
            PlayClick();

            Time.timeScale = 1f;
            isPaused = false;

            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (inGameSettingsPanel != null) inGameSettingsPanel.SetActive(false);

            if (GridManager.Instance != null)
            {
                GridManager.Instance.GenerateGrid();
            }

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.ResetScore();
            }

            if (ShapeSpawner.Instance != null)
            {
                ShapeSpawner.Instance.ResetGame();
            }

            if (MultiplayerBattleManager.Instance != null &&
                MultiplayerBattleManager.Instance.CurrentMatchMode != MatchMode.Solo)
            {
                MultiplayerBattleManager.Instance.StartMatch(MultiplayerBattleManager.Instance.CurrentMatchMode);
            }
        }

        public void OnPauseButtonClicked()
        {
            if (gameOverPanel != null && gameOverPanel.activeInHierarchy) return;

            PlayClick();
            isPaused = true;
            Time.timeScale = 0f;

            if (pausePanel != null)
            {
                pausePanel.transform.SetAsLastSibling();
                pausePanel.SetActive(true);
            }
        }

        public void OnResumeButtonClicked()
        {
            PlayClick();
            isPaused = false;
            Time.timeScale = 1f;

            if (inGameSettingsPanel != null) inGameSettingsPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
        }

        public void OnOpenSettingsClicked()
        {
            PlayClick();
            LoadSettingsValuesToUI();

            if (inGameSettingsPanel != null)
            {
                inGameSettingsPanel.transform.SetAsLastSibling();
                inGameSettingsPanel.SetActive(true);
            }
        }

        public void OnCloseSettingsClicked()
        {
            PlayClick();

            if (playerNameInput != null && !string.IsNullOrWhiteSpace(playerNameInput.text))
            {
                if (CloudDataManager.Instance != null)
                {
                    CloudDataManager.Instance.SetPlayerName(playerNameInput.text);
                }
            }

            if (inGameSettingsPanel != null)
            {
                inGameSettingsPanel.SetActive(false);
            }
        }

        public void OnBackToMenuClicked()
        {
            PlayClick();
            isPaused = false;
            Time.timeScale = 1f;

            if (!string.IsNullOrEmpty(menuSceneName))
            {
                SceneManager.LoadScene(menuSceneName);
            }
        }

        private void LoadSettingsValuesToUI()
        {
            float vol = AudioManager.Instance != null
                ? AudioManager.Instance.Volume
                : PlayerPrefs.GetFloat(PrefKeyVolume, 1.0f);

            bool muted = AudioManager.Instance != null
                ? AudioManager.Instance.IsMuted
                : PlayerPrefs.GetInt(PrefKeyMuted, 0) == 1;

            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(vol);
            if (volumeValueText != null) volumeValueText.text = $"Âm lượng: {Mathf.RoundToInt(vol * 100f)}%";
            if (soundToggle != null) soundToggle.SetIsOnWithoutNotify(!muted);

            if (playerNameInput != null && CloudDataManager.Instance != null && CloudDataManager.Instance.CurrentPlayer != null)
            {
                playerNameInput.text = CloudDataManager.Instance.CurrentPlayer.playerName;
            }
        }

        private void OnVolumeChanged(float value)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetVolume(value);
            }
            else
            {
                PlayerPrefs.SetFloat(PrefKeyVolume, Mathf.Clamp01(value));
                PlayerPrefs.Save();
            }

            if (volumeValueText != null)
            {
                volumeValueText.text = $"Âm lượng: {Mathf.RoundToInt(value * 100f)}%";
            }
        }

        private void OnSoundToggleChanged(bool soundOn)
        {
            bool muted = !soundOn;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetMuted(muted);
            }
            else
            {
                PlayerPrefs.SetInt(PrefKeyMuted, muted ? 1 : 0);
                PlayerPrefs.Save();
            }
            PlayClick();
        }

        private void PlayClick()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }
        }
    }
}
