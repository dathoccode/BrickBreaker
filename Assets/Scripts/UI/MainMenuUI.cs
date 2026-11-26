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
        [Header("Main Menu Buttons")]
        [SerializeField] private Button startSoloButton;
        [SerializeField] private Button botDuelButton;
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

            if (botDuelButton != null)
                botDuelButton.onClick.AddListener(OnBotDuelButtonClicked);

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
            else if (playerSummaryText != null)
            {
                playerSummaryText.text = "Kỷ lục: 0";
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
            if (botDuelButton != null) botDuelButton.onClick.RemoveListener(OnMatchmakingClicked);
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

            LoadSettingsToUI();
        }

        private void LoadSettingsToUI()
        {
            ConfigurationData cfg = CloudDataManager.Instance != null && CloudDataManager.Instance.CurrentPlayer != null
                ? CloudDataManager.Instance.CurrentPlayer.config
                : null;

            float vol = AudioManager.Instance != null
                ? AudioManager.Instance.Volume
                : (cfg != null ? cfg.sfxVolume : 1.0f);

            bool muted = AudioManager.Instance != null
                ? AudioManager.Instance.IsMuted
                : (cfg != null && cfg.sfxMuted);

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
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }
            MultiplayerBattleManager.SetLaunchMode(MatchMode.Solo);
            SceneManager.LoadScene(GameConstants.Scenes.GameScene);
        }

        public void OnMatchmakingClicked()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }
            MultiplayerBattleManager.SetLaunchMode(MatchMode.OnlineP2P);
            SceneManager.LoadScene(GameConstants.Scenes.GameScene);
        }

        public void OnBotDuelButtonClicked()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }
            MultiplayerBattleManager.SetLaunchMode(MatchMode.BotDuel);
            SceneManager.LoadScene(GameConstants.Scenes.GameScene);
        }

        public void OnOpenSettingsClicked()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }
            LoadSettingsToUI();
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(true);
            }
        }

        public void OnSaveAndCloseSettingsClicked()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }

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
            else if (CloudDataManager.Instance != null && CloudDataManager.Instance.CurrentPlayer != null)
            {
                bool currentMuted = CloudDataManager.Instance.CurrentPlayer.config != null && CloudDataManager.Instance.CurrentPlayer.config.sfxMuted;
                CloudDataManager.Instance.UpdateAudioSettings(value, currentMuted);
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
            else if (CloudDataManager.Instance != null && CloudDataManager.Instance.CurrentPlayer != null)
            {
                float currentVol = CloudDataManager.Instance.CurrentPlayer.config != null ? CloudDataManager.Instance.CurrentPlayer.config.sfxVolume : 1.0f;
                CloudDataManager.Instance.UpdateAudioSettings(currentVol, isMuted);
            }
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }
        }

        public void OnQuitClicked()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }
            Debug.Log("[MainMenuUI] Thoát trò chơi.");
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
