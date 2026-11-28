using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using BlockClash.Audio;
using BlockClash.Multiplayer;

namespace BlockClash.UI
{
    public class MatchmakingPopupUI : MonoBehaviour
    {
        [Header("Matchmaking UI Elements")]
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text elapsedTimeText;
        [SerializeField] private Button cancelButton;

        [Header("Optional Loading Spinner")]
        [Tooltip("Icon xoay tròn khi đang tìm trận (tùy chọn)")]
        [SerializeField] private RectTransform spinnerIcon;
        [SerializeField] private float spinnerRotateSpeed = 240f;

        public bool IsOpen => gameObject.activeInHierarchy;

        private float searchElapsedSeconds;
        private int lastDisplayedSecond = -1;
        private int lastDotCount = -1;

        private void Awake()
        {
            ValidateReferences();
            BindButtons();

            if (statusText != null) statusText.raycastTarget = false;
            if (elapsedTimeText != null) elapsedTimeText.raycastTarget = false;
        }

        private void OnDestroy()
        {
            if (cancelButton != null)
            {
                cancelButton.onClick.RemoveListener(OnCancelButtonClicked);
            }
        }

        private void ValidateReferences()
        {
            if (statusText == null)
            {
                Debug.LogWarning($"[{nameof(MatchmakingPopupUI)}] Thiếu reference 'statusText' trên {name}!", this);
            }

            if (elapsedTimeText == null)
            {
                Debug.LogWarning($"[{nameof(MatchmakingPopupUI)}] Thiếu reference 'elapsedTimeText' trên {name}!", this);
            }

            if (cancelButton == null)
            {
                Debug.LogWarning($"[{nameof(MatchmakingPopupUI)}] Thiếu reference 'cancelButton' trên {name}!", this);
            }
        }

        private void BindButtons()
        {
            if (cancelButton != null)
            {
                cancelButton.onClick.RemoveListener(OnCancelButtonClicked);
                cancelButton.onClick.AddListener(OnCancelButtonClicked);
            }
        }

        public void Show()
        {
            searchElapsedSeconds = 0f;
            lastDisplayedSecond = -1;
            lastDotCount = -1;

            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            RefreshTexts(force: true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void Update()
        {
            searchElapsedSeconds += Time.unscaledDeltaTime;

            if (spinnerIcon != null)
            {
                spinnerIcon.Rotate(0f, 0f, -spinnerRotateSpeed * Time.unscaledDeltaTime);
            }

            RefreshTexts(force: false);
        }

        private void RefreshTexts(bool force)
        {
            int currentSecond = Mathf.FloorToInt(searchElapsedSeconds);
            if (force || currentSecond != lastDisplayedSecond)
            {
                lastDisplayedSecond = currentSecond;
                if (elapsedTimeText != null)
                {
                    int minutes = currentSecond / 60;
                    int seconds = currentSecond % 60;
                    elapsedTimeText.text = $"{minutes:00}:{seconds:00}";
                }
            }

            int dotCount = (Mathf.FloorToInt(searchElapsedSeconds * 2.5f) % 3) + 1;
            if (force || dotCount != lastDotCount)
            {
                lastDotCount = dotCount;
                if (statusText != null)
                {
                    bool isBotMode = MatchManager.Instance != null &&
                                     MatchManager.Instance.CurrentMatchMode == MatchMode.BotDuel;
                    string baseLabel = isBotMode ? "Đang khởi tạo đối thủ AI" : "Đang tìm đối thủ";
                    string dots = dotCount switch
                    {
                        1 => ".",
                        2 => "..",
                        _ => "..."
                    };
                    statusText.text = baseLabel + dots;
                }
            }
        }

        public void OnCancelButtonClicked()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }

            if (MatchManager.Instance != null)
            {
                MatchManager.Instance.CancelSearch();
            }

            Hide();
            SceneManager.LoadScene(GameConstants.Scenes.MainMenu);
        }
    }
}
