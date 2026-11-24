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

        private const string PrefKeyVolume = "BLOCK_CLASH_SFX_VOLUME";
        private const string PrefKeyMuted = "BLOCK_CLASH_SFX_MUTED";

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
