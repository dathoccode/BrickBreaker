using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockClash.Score;
using BlockClash.Manager;
using BlockClash.Shapes;
using BlockClash.Audio;
using BlockClash.Multiplayer;
using BlockClash.Ads;

namespace BlockClash.UI
{
    public class GameOverPopupUI : MonoBehaviour
    {
        [Header("Game Over Elements")]
        [SerializeField] private TMP_Text finalScoreText;
        [SerializeField] private TMP_Text bestScoreText;
        [SerializeField] private GameObject newRecordBadge;
        [SerializeField] private Button replayButton;
        [SerializeField] private Button reviveAdButton;

        public bool IsOpen => gameObject.activeInHierarchy;

        private void Awake()
        {
            BindButtons();
            if (finalScoreText != null) finalScoreText.raycastTarget = false;
            if (bestScoreText != null) bestScoreText.raycastTarget = false;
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
        }

        public void Show(int finalScore, int bestScore, bool isNewBest)
        {
            Time.timeScale = 1f;

            if (finalScoreText != null) finalScoreText.text = finalScore.ToString();
            if (bestScoreText != null) bestScoreText.text = $"BEST: {bestScore}";

            if (newRecordBadge != null)
            {
                newRecordBadge.SetActive(isNewBest);
            }

            // Chỉ cho phép hồi sinh bằng quảng cáo tối đa 1 lần mỗi ván
            bool canRevive = ShapeSpawner.Instance != null && ShapeSpawner.Instance.CanUseRevive;
            if (reviveAdButton != null)
            {
                reviveAdButton.gameObject.SetActive(canRevive);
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

            AdManager.Instance.ShowRewardedAd(onRewardEarned: () =>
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

            if (MultiplayerBattleManager.Instance != null &&
                MultiplayerBattleManager.Instance.CurrentMatchMode != MatchMode.Solo)
            {
                MultiplayerBattleManager.Instance.StartMatch(MultiplayerBattleManager.Instance.CurrentMatchMode);
            }
        }
    }
}
