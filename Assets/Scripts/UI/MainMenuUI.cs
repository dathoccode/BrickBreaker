using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using BlockClash.Audio;
using BlockClash.Cloud;
using BlockClash.Multiplayer;

namespace BlockClash.UI
{
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Scene Navigation")]
        [SerializeField] private string gameplaySceneName = "SampleScene";

        [Header("Main Menu Buttons")]
        [SerializeField] private Button startSoloButton;
        [SerializeField] private Button matchmakingButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;

        [Header("Player Profile Info")]
        [SerializeField] private TMP_Text playerSummaryText;

        [Header("Settings Popup Elements")]
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TMP_Text volumeValueText;
        [SerializeField] private Toggle muteToggle;
        [SerializeField] private TMP_InputField playerNameInput;
        [SerializeField] private Button closeSettingsButton;

        private const string PrefKeyVolume = "BLOCK_CLASH_SFX_VOLUME";
        private const string PrefKeyMuted = "BLOCK_CLASH_SFX_MUTED";

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            int refreshRate = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
            Application.targetFrameRate = Mathf.Clamp(refreshRate > 0 ? refreshRate : 60, 60, 120);

            if (settingsPanel != null)
            {
                settingsPanel.SetActive(false);
            }

            if (startSoloButton != null)
                startSoloButton.onClick.AddListener(OnStartSoloClicked);

            if (matchmakingButton != null)
                matchmakingButton.onClick.AddListener(OnMatchmakingClicked);

            if (settingsButton != null)
                settingsButton.onClick.AddListener(OnOpenSettingsClicked);

            if (quitButton != null)
                quitButton.onClick.AddListener(OnQuitClicked);

            if (closeSettingsButton != null)
                closeSettingsButton.onClick.AddListener(OnSaveAndCloseSettingsClicked);

            if (volumeSlider != null)
                volumeSlider.onValueChanged.AddListener(OnVolumeSliderChanged);

            if (muteToggle != null)
                muteToggle.onValueChanged.AddListener(OnMuteToggleChanged);
        }

        private void Start()
        {
            if (CloudDataManager.Instance != null)
            {
                CloudDataManager.Instance.OnDataLoaded += RefreshPlayerSummary;
                if (CloudDataManager.Instance.CurrentPlayer != null)
                {
                    RefreshPlayerSummary(CloudDataManager.Instance.CurrentPlayer);
                }
            }
            else
            {
                int high = PlayerPrefs.GetInt("BLOCK_CLASH_HIGH_SCORE", 0);
                if (playerSummaryText != null)
                {
                    playerSummaryText.text = $"Kỷ lục: {high}";
                }
            }

            LoadSettingsToUI();
        }

        private void OnDestroy()
        {
            if (CloudDataManager.Instance != null)
            {
                CloudDataManager.Instance.OnDataLoaded -= RefreshPlayerSummary;
            }

            if (startSoloButton != null) startSoloButton.onClick.RemoveListener(OnStartSoloClicked);
            if (matchmakingButton != null) matchmakingButton.onClick.RemoveListener(OnMatchmakingClicked);
            if (settingsButton != null) settingsButton.onClick.RemoveListener(OnOpenSettingsClicked);
            if (quitButton != null) quitButton.onClick.RemoveListener(OnQuitClicked);
            if (closeSettingsButton != null) closeSettingsButton.onClick.RemoveListener(OnSaveAndCloseSettingsClicked);
            if (volumeSlider != null) volumeSlider.onValueChanged.RemoveListener(OnVolumeSliderChanged);
            if (muteToggle != null) muteToggle.onValueChanged.RemoveListener(OnMuteToggleChanged);
        }

        private void RefreshPlayerSummary(PlayerData data)
        {
            if (data == null) return;

            if (playerSummaryText != null)
            {
                playerSummaryText.text = $"Player Name: {data.playerName} \n" +
                    $"Best: {data.highScore}  |  Gold: {data.gold}  |  Elo: {data.eloRating}";
            }

            if (playerNameInput != null && !playerNameInput.isFocused)
            {
                playerNameInput.text = data.playerName;
            }
        }

        private void LoadSettingsToUI()
        {
            float vol = AudioManager.Instance != null
                ? AudioManager.Instance.Volume
                : PlayerPrefs.GetFloat(PrefKeyVolume, 1.0f);

            bool muted = AudioManager.Instance != null
                ? AudioManager.Instance.IsMuted
                : PlayerPrefs.GetInt(PrefKeyMuted, 0) == 1;

            if (volumeSlider != null)
            {
                volumeSlider.SetValueWithoutNotify(vol);
            }

            if (volumeValueText != null)
            {
                volumeValueText.text = $"Âm lượng: {Mathf.RoundToInt(vol * 100f)}%";
            }

            if (muteToggle != null)
            {
                muteToggle.SetIsOnWithoutNotify(!muted);
            }

            if (playerNameInput != null && CloudDataManager.Instance != null && CloudDataManager.Instance.CurrentPlayer != null)
            {
                playerNameInput.text = CloudDataManager.Instance.CurrentPlayer.playerName;
            }
        }

        public void OnStartSoloClicked()
        {
            PlayClickSound();
            MultiplayerBattleManager.SetLaunchMode(MatchMode.Solo);
            SceneManager.LoadScene(gameplaySceneName);
        }

        public void OnMatchmakingClicked()
        {
            PlayClickSound();
            MultiplayerBattleManager.SetLaunchMode(MatchMode.BotDuel);
            SceneManager.LoadScene(gameplaySceneName);
        }

        public void OnOpenSettingsClicked()
        {
            PlayClickSound();
            LoadSettingsToUI();
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(true);
            }
        }

        public void OnSaveAndCloseSettingsClicked()
        {
            PlayClickSound();

            if (playerNameInput != null && !string.IsNullOrWhiteSpace(playerNameInput.text))
            {
                if (CloudDataManager.Instance != null)
                {
                    CloudDataManager.Instance.SetPlayerName(playerNameInput.text);
                }
            }

            if (settingsPanel != null)
            {
                settingsPanel.SetActive(false);
            }
        }

        private void OnVolumeSliderChanged(float value)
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

        private void OnMuteToggleChanged(bool soundEnabled)
        {
            bool isMuted = !soundEnabled;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetMuted(isMuted);
            }
            else
            {
                PlayerPrefs.SetInt(PrefKeyMuted, isMuted ? 1 : 0);
                PlayerPrefs.Save();
            }
            PlayClickSound();
        }

        public void OnQuitClicked()
        {
            PlayClickSound();
            Debug.Log("[MainMenuUI] Thoát trò chơi.");
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        private void PlayClickSound()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }
        }
    }
}
