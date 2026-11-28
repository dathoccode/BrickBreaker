using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using BlockClash.Audio;
using BlockClash.Shapes;
using BlockClash.Multiplayer;

namespace BlockClash.UI
{
    public class PausePopupUI : MonoBehaviour
    {
        [Header("Pause Popup Buttons")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button openSettingsButton;
        [SerializeField] private Button backToMenuButton;

        public bool IsOpen => gameObject.activeInHierarchy;

        private void Awake()
        {
            BindButtons();
        }

        private void OnDestroy()
        {
            if (resumeButton != null) resumeButton.onClick.RemoveListener(OnResumeButtonClicked);
            if (openSettingsButton != null) openSettingsButton.onClick.RemoveListener(OnOpenSettingsClicked);
            if (backToMenuButton != null) backToMenuButton.onClick.RemoveListener(OnBackToMenuClicked);
        }

        private void BindButtons()
        {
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
        }

        public void Show()
        {
            bool isOnline = MatchManager.Instance != null && MatchManager.Instance.CurrentMatchMode == MatchMode.OnlineP2P;
            if (!isOnline)
            {
                Time.timeScale = 0f;
            }

            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            Time.timeScale = 1f;
            gameObject.SetActive(false);
        }

        public void OnResumeButtonClicked()
        {
            PlayClick();

            if (UIManager.Instance != null)
            {
                UIManager.Instance.CloseSettingsPopup();
            }

            Hide();
        }

        public void OnOpenSettingsClicked()
        {
            PlayClick();

            if (UIManager.Instance != null)
            {
                UIManager.Instance.OpenSettingsPopup();
            }
        }

        public void OnBackToMenuClicked()
        {
            PlayClick();
            Time.timeScale = 1f;

            if (MatchManager.Instance != null && MatchManager.Instance.CurrentMatchMode != MatchMode.Solo)
            {
                MatchManager.Instance.ForfeitAndLeaveMatch();
            }
            else if (ShapeSpawner.Instance != null)
            {
                ShapeSpawner.Instance.SaveCurrentSessionState(syncImmediate: true);
            }

            SceneManager.LoadScene(GameConstants.Scenes.MainMenu);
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
