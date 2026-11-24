using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockClash.Score;
using BlockClash.Manager;
using BlockClash.Shapes;
using BlockClash.Audio;
using BlockClash.Multiplayer;

namespace BlockClash.UI
{
    public class GameOverPopupUI : MonoBehaviour
    {
        [Header("Game Over Elements")]
        [SerializeField] private TMP_Text finalScoreText;
        [SerializeField] private TMP_Text bestScoreText;
        [SerializeField] private GameObject newRecordBadge;
        [SerializeField] private Button replayButton;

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
        }

        private void BindButtons()
        {
            if (replayButton != null)
            {
                replayButton.onClick.RemoveListener(OnReplayButtonClicked);
                replayButton.onClick.AddListener(OnReplayButtonClicked);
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

            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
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
