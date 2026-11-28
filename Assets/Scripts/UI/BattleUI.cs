using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BlockClash.Multiplayer;
using BlockClash.Manager;
using BlockClash.Shapes;
using BlockClash.Score;
using BlockClash.Audio;

namespace BlockClash.UI
{
    public class BattleUI : MonoBehaviour
    {
        public static BattleUI Instance { get; private set; }

        [Header("Matchmaking & Battle Status (Tùy chọn)")]
        [SerializeField] private Button findMatchButton;
        [SerializeField] private GameObject matchmakingOverlay;
        [SerializeField] private TMP_Text matchmakingStatusText;
        [SerializeField] private TMP_Text notificationBannerText;

        [Header("Match Result Popup (Để trống nếu dùng chung GameOverPopup của UIManager)")]
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private TMP_Text resultTitleText;
        [SerializeField] private TMP_Text eloChangeText;
        [SerializeField] private TMP_Text goldRewardText;
        [SerializeField] private Button playAgainButton;

        public bool HasResultPanel => resultPanel != null;

        private Coroutine bannerCoroutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (matchmakingOverlay != null) matchmakingOverlay.SetActive(false);
            if (resultPanel != null) resultPanel.SetActive(false);
            if (notificationBannerText != null) notificationBannerText.gameObject.SetActive(false);

            if (playAgainButton != null)
            {
                playAgainButton.onClick.AddListener(OnPlayAgainClicked);
            }

            if (findMatchButton != null)
            {
                findMatchButton.onClick.AddListener(OnFindMatchClicked);
            }
        }

        private void Start()
        {
            if (MatchManager.Instance != null)
            {
                MatchManager.Instance.OnBattleStateChanged += HandleStateChanged;
                MatchManager.Instance.OnMatchFinished += HandleMatchFinished;
                MatchManager.Instance.OnAttackSent += ShowBanner;
                MatchManager.Instance.OnGarbageReceived += HandleGarbageReceived;

                HandleStateChanged(MatchManager.Instance.State);
            }
        }

        private void OnDestroy()
        {
            if (MatchManager.Instance != null)
            {
                MatchManager.Instance.OnBattleStateChanged -= HandleStateChanged;
                MatchManager.Instance.OnMatchFinished -= HandleMatchFinished;
                MatchManager.Instance.OnAttackSent -= ShowBanner;
                MatchManager.Instance.OnGarbageReceived -= HandleGarbageReceived;
            }

            if (playAgainButton != null)
            {
                playAgainButton.onClick.RemoveListener(OnPlayAgainClicked);
            }

            if (findMatchButton != null)
            {
                findMatchButton.onClick.RemoveListener(OnFindMatchClicked);
            }
        }

        private void HandleGarbageReceived(int count)
        {
            ShowBanner($"Đối thủ phản công: +{count} đá rác!");
        }

        private void HandleStateChanged(BattleState state)
        {
            if (findMatchButton != null)
            {
                findMatchButton.gameObject.SetActive(state == BattleState.Idle);
            }

            if (matchmakingOverlay != null)
            {
                matchmakingOverlay.SetActive(state == BattleState.SearchingMatch);
                if (state == BattleState.SearchingMatch && matchmakingStatusText != null)
                {
                    matchmakingStatusText.text = "Đang tìm kiếm đối thủ 1v1...";
                }
            }

            if (state == BattleState.InBattle)
            {
                ShowBanner("TRẬN ĐẤU BẮT ĐẦU! ĂN TỪ 2 HÀNG ĐỂ TẤN CÔNG!");
            }
        }

        private void HandleMatchFinished(bool isVictory, int eloDelta, int goldReward)
        {
            if (resultPanel == null)
            {
                // Nếu chưa tạo ResultPanel riêng, hiển thị thông báo trên Banner
                ShowBanner(isVictory
                    ? $"CHIẾN THẮNG! +{eloDelta} Elo | +{goldReward} Vàng"
                    : $"THẤT BẠI! -{eloDelta} Elo");
                return;
            }

            if (resultTitleText != null)
            {
                resultTitleText.text = isVictory ? "CHIẾN THẮNG!" : "THẤT BẠI!";
                resultTitleText.color = isVictory ? new Color(1f, 0.85f, 0.2f) : new Color(0.95f, 0.3f, 0.3f);
            }

            if (eloChangeText != null)
            {
                eloChangeText.text = isVictory ? $"+{eloDelta} Elo" : $"-{eloDelta} Elo";
                eloChangeText.color = isVictory ? Color.green : Color.red;
            }

            if (goldRewardText != null)
            {
                goldRewardText.text = $"+{goldReward} Vàng";
            }

            resultPanel.SetActive(true);
        }

        public void ShowBanner(string message)
        {
            if (notificationBannerText == null) return;

            notificationBannerText.text = message;
            if (bannerCoroutine != null) StopCoroutine(bannerCoroutine);
            bannerCoroutine = StartCoroutine(BannerRoutine());
        }

        private IEnumerator BannerRoutine()
        {
            notificationBannerText.gameObject.SetActive(true);
            yield return new WaitForSeconds(2.2f);
            notificationBannerText.gameObject.SetActive(false);
        }

        public void OnFindMatchClicked()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
            if (MatchManager.Instance != null)
            {
                MatchMode targetMode = MatchManager.Instance.CurrentMatchMode != MatchMode.Solo
                    ? MatchManager.Instance.CurrentMatchMode
                    : MatchMode.OnlineP2P;
                MatchManager.Instance.StartMatch(targetMode);
            }
        }

        public void OnPlayAgainClicked()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
            if (resultPanel != null) resultPanel.SetActive(false);

            if (GridManager.Instance != null) GridManager.Instance.ResetGrid();
            if (ScoreManager.Instance != null) ScoreManager.Instance.ResetScore();
            if (ShapeSpawner.Instance != null) ShapeSpawner.Instance.ResetGame();

            if (MatchManager.Instance != null)
            {
                MatchMode targetMode = MatchManager.Instance.CurrentMatchMode != MatchMode.Solo
                    ? MatchManager.Instance.CurrentMatchMode
                    : MatchMode.OnlineP2P;
                MatchManager.Instance.StartMatch(targetMode);
            }
        }
    }
}
