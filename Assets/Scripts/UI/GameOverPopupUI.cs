using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockClash.Score;
using BlockClash.Manager;
using BlockClash.Shapes;
using BlockClash.Audio;
using BlockClash.Multiplayer;
using BlockClash.Ads;
using UnityEngine.SceneManagement;

namespace BlockClash.UI
{
    public class GameOverPopupUI : MonoBehaviour
    {
        [Header("Game Over Elements")]
        [SerializeField] private TMP_Text finalScoreText;
        [SerializeField] private TMP_Text highScoreText;
        [SerializeField] private GameObject newRecordBadge;
        [SerializeField] private Button replayButton;
        [SerializeField] private Button reviveAdButton;
        [SerializeField] private Button menuButton;

        public bool IsOpen => gameObject.activeInHierarchy;

        private void Awake()
        {
            BindButtons();
            if (finalScoreText != null) finalScoreText.raycastTarget = false;
            if (highScoreText != null) highScoreText.raycastTarget = false;
        }

        private void OnDestroy()
        {
            if (replayButton != null)
            {
                replayButton.onClick.RemoveListener(OnReplayButtonClicked);
            }

            if (reviveAdButton != null)
            {
                reviveAdButton.onClick.RemoveListener(OnReviveAdButtonClicked);
            }
        }

        private void BindButtons()
        {
            if (replayButton != null)
            {
                replayButton.onClick.RemoveListener(OnReplayButtonClicked);
                replayButton.onClick.AddListener(OnReplayButtonClicked);
            }

            if (reviveAdButton != null)
            {
                reviveAdButton.onClick.RemoveListener(OnReviveAdButtonClicked);
                reviveAdButton.onClick.AddListener(OnReviveAdButtonClicked);
            }

            if (menuButton != null)
            {
                menuButton.onClick.RemoveListener(OnMenuButtonClicked);
                menuButton.onClick.AddListener(OnMenuButtonClicked);
            }
        }

        public void Show(int finalScore, int bestScore, bool isNewBest)
        {
            Time.timeScale = 1f;

            if (finalScoreText != null) finalScoreText.text = $"Score: {finalScore}";
            if (highScoreText != null) highScoreText.text = $"High Score: {bestScore}";

            if (newRecordBadge != null)
            {
                newRecordBadge.SetActive(isNewBest);
            }

            // Chỉ cho phép hồi sinh bằng quảng cáo tối đa 1 lần mỗi ván ở chế độ Solo
            bool isSolo = MatchManager.Instance == null || MatchManager.Instance.CurrentMatchMode == MatchMode.Solo;
            bool canRevive = isSolo && ShapeSpawner.Instance != null && ShapeSpawner.Instance.CanUseRevive;
            if (reviveAdButton != null)
            {
                reviveAdButton.gameObject.SetActive(canRevive);
            }

            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        public void ShowMatchResult(bool isVictory, int finalScore, int eloDelta, int goldReward)
        {
            Time.timeScale = 1f;

            if (finalScoreText != null)
            {
                finalScoreText.text = $"Score: {finalScore}";
            }

            if (highScoreText != null)
            {
                string resultLabel = isVictory ? "CHIẾN THẮNG!" : "THẤT BẠI!";
                string eloSign = isVictory ? "+" : "-";
                highScoreText.text = $"{resultLabel} ({eloSign}{eloDelta} Elo | +{goldReward} Vàng)";
            }

            if (newRecordBadge != null)
            {
                newRecordBadge.SetActive(isVictory);
            }

            if (reviveAdButton != null)
            {
                reviveAdButton.gameObject.SetActive(false);
            }

            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void OnReviveAdButtonClicked()
        {
            if (ShapeSpawner.Instance == null || !ShapeSpawner.Instance.CanUseRevive)
            {
                return;
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }

            AdMobManager.Instance.ShowRewardedAd(onRewardEarned: () =>
            {
                Hide();
                if (ShapeSpawner.Instance != null)
                {
                    ShapeSpawner.Instance.ReviveWithCenterClear();
                }
            });
        }

        public void OnReplayButtonClicked()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }

            Time.timeScale = 1f;

            if (UIManager.Instance != null)
            {
                UIManager.Instance.CloseAllPopups();
            }
            else
            {
                Hide();
            }

            if (GridManager.Instance != null)
            {
                GridManager.Instance.ResetGrid();
            }

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.ResetScore();
            }

            if (ShapeSpawner.Instance != null)
            {
                ShapeSpawner.Instance.ResetGame();
            }

            if (MatchManager.Instance != null &&
                MatchManager.Instance.CurrentMatchMode != MatchMode.Solo)
            {
                MatchManager.Instance.StartMatch(MatchManager.Instance.CurrentMatchMode);
            }
        }

        public void OnMenuButtonClicked()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }

            Time.timeScale = 1f;

            SceneManager.LoadScene(GameConstants.Scenes.MainMenu);
        }
    }
}
