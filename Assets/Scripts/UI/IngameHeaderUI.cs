using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockClash.Score;
using BlockClash.Audio;
using BlockClash.Cloud;
using BlockClash.Multiplayer;

namespace BlockClash.UI
{
    public class IngameHeaderUI : MonoBehaviour
    {
        [Header("Common Header Elements")]
        [SerializeField] private TMP_Text playerNameText;
        [SerializeField] private TMP_Text playerScoreText;
        [SerializeField] private TMP_Text comboPopupText;
        [SerializeField] private Button pauseButton;

        [Header("Solo Mode Elements")]
        [SerializeField] private TMP_Text highScoreText;

        [Header("Matching Mode Elements")]
        [SerializeField] private TMP_Text opponentNameText;
        [SerializeField] private TMP_Text opponentScoreText;
        [SerializeField] private TMP_Text timerText;

        private Coroutine comboCoroutine;
        private bool isBound;

        private void Awake()
        {
            BindButtons();

            if (comboPopupText != null)
            {
                comboPopupText.raycastTarget = false;
                comboPopupText.gameObject.SetActive(false);
            }

            if (playerNameText != null) playerNameText.raycastTarget = false;
            if (playerScoreText != null) playerScoreText.raycastTarget = false;
            if (highScoreText != null) highScoreText.raycastTarget = false;
            if (opponentNameText != null) opponentNameText.raycastTarget = false;
            if (opponentScoreText != null) opponentScoreText.raycastTarget = false;
            if (timerText != null) timerText.raycastTarget = false;
        }

        private void OnEnable()
        {
            SubscribeEvents();
            RefreshAllDisplays();
        }

        private void Start()
        {
            SubscribeEvents();
            RefreshAllDisplays();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (pauseButton != null)
            {
                pauseButton.onClick.RemoveListener(OnPauseButtonClicked);
            }
        }

        private void BindButtons()
        {
            if (pauseButton != null)
            {
                pauseButton.onClick.RemoveListener(OnPauseButtonClicked);
                pauseButton.onClick.AddListener(OnPauseButtonClicked);
            }
        }

        private void SubscribeEvents()
        {
            if (isBound) return;

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnScoreUpdated += UpdateScoreDisplay;
                ScoreManager.Instance.OnComboTriggered += ShowComboPopup;
            }

            if (CloudDataManager.Instance != null)
            {
                CloudDataManager.Instance.OnDataLoaded += UpdatePlayerProfileUI;
            }

            isBound = true;
        }

        private void UnsubscribeEvents()
        {
            if (!isBound) return;

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnScoreUpdated -= UpdateScoreDisplay;
                ScoreManager.Instance.OnComboTriggered -= ShowComboPopup;
            }

            if (CloudDataManager.Instance != null)
            {
                CloudDataManager.Instance.OnDataLoaded -= UpdatePlayerProfileUI;
            }

            isBound = false;
        }

        public void RefreshAllDisplays()
        {
            if (ScoreManager.Instance != null)
            {
                UpdateScoreDisplay(ScoreManager.Instance.CurrentScore, ScoreManager.Instance.HighScore);
            }

            if (CloudDataManager.Instance != null && CloudDataManager.Instance.CurrentPlayer != null)
            {
                UpdatePlayerProfileUI(CloudDataManager.Instance.CurrentPlayer);
            }

            if (MatchManager.Instance != null && opponentNameText != null)
            {
                opponentNameText.text = MatchManager.Instance.OpponentName;
            }
        }

        public void UpdatePlayerProfileUI(PlayerData player)
        {
            if (player == null || playerNameText == null) return;
            playerNameText.text = player.playerName;
        }

        public void UpdateScoreDisplay(int currentScore, int highScore)
        {
            if (playerScoreText != null)
            {
                playerScoreText.text = currentScore.ToString();
            }

            if (highScoreText != null)
            {
                highScoreText.text = highScore.ToString();
            }
        }

        public void UpdateOpponentDisplay(string opponentName, int opponentScore)
        {
            if (opponentNameText != null && !string.IsNullOrEmpty(opponentName))
            {
                opponentNameText.text = opponentName;
            }

            if (opponentScoreText != null)
            {
                opponentScoreText.text = opponentScore.ToString();
            }
        }

        public void UpdateTimerDisplay(string formattedTime)
        {
            if (timerText != null)
            {
                timerText.text = formattedTime;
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

            if (comboCoroutine != null)
            {
                StopCoroutine(comboCoroutine);
            }
            comboCoroutine = StartCoroutine(AnimateComboPopup(1.0f));
        }

        public void ShowStatusNotice(string message, float duration = 2.2f)
        {
            if (comboPopupText == null || string.IsNullOrWhiteSpace(message)) return;

            comboPopupText.text = message;
            if (comboCoroutine != null)
            {
                StopCoroutine(comboCoroutine);
            }
            comboCoroutine = StartCoroutine(AnimateComboPopup(Mathf.Max(1.0f, duration)));
        }

        private IEnumerator AnimateComboPopup(float duration)
        {
            comboPopupText.gameObject.SetActive(true);
            Transform tr = comboPopupText.transform;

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

        private void OnPauseButtonClicked()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.OpenPausePopup();
            }
        }
    }
}
