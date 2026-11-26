using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockClash.Audio;
using BlockClash.Cloud;

namespace BlockClash.UI
{
    public class SettingsPopupUI : MonoBehaviour
    {
        [Header("Settings Controls")]
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TMP_Text volumeValueText;
        [SerializeField] private Toggle soundToggle;
        [SerializeField] private TMP_InputField playerNameInput;
        [SerializeField] private Button closeSettingsButton;

        public bool IsOpen => gameObject.activeInHierarchy;

        private void Awake()
        {
            BindControls();
        }

        private void OnDestroy()
        {
            if (closeSettingsButton != null) closeSettingsButton.onClick.RemoveListener(OnCloseSettingsClicked);
            if (volumeSlider != null) volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);
            if (soundToggle != null) soundToggle.onValueChanged.RemoveListener(OnSoundToggleChanged);
        }

        private void BindControls()
        {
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

        public void Show()
        {
            LoadSettingsValuesToUI();
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            SavePlayerNameIfChanged();
            gameObject.SetActive(false);
        }

        public void LoadSettingsValuesToUI()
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

            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(vol);
            if (volumeValueText != null) volumeValueText.text = $"Âm lượng: {Mathf.RoundToInt(vol * 100f)}%";
            if (soundToggle != null) soundToggle.SetIsOnWithoutNotify(!muted);

            if (playerNameInput != null && CloudDataManager.Instance != null && CloudDataManager.Instance.CurrentPlayer != null)
            {
                playerNameInput.text = CloudDataManager.Instance.CurrentPlayer.playerName;
            }
        }

        private void SavePlayerNameIfChanged()
        {
            if (playerNameInput != null && !string.IsNullOrWhiteSpace(playerNameInput.text))
            {
                if (CloudDataManager.Instance != null)
                {
                    CloudDataManager.Instance.SetPlayerName(playerNameInput.text);
                }
            }
        }

        private void OnVolumeChanged(float value)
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

        private void OnSoundToggleChanged(bool soundOn)
        {
            bool muted = !soundOn;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetMuted(muted);
            }
            else if (CloudDataManager.Instance != null && CloudDataManager.Instance.CurrentPlayer != null)
            {
                float currentVol = CloudDataManager.Instance.CurrentPlayer.config != null ? CloudDataManager.Instance.CurrentPlayer.config.sfxVolume : 1.0f;
                CloudDataManager.Instance.UpdateAudioSettings(currentVol, muted);
            }

            PlayClick();
        }

        public void OnCloseSettingsClicked()
        {
            PlayClick();
            Hide();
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
