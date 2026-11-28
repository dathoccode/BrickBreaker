using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BlockClash.Manager;
using BlockClash.Cloud;
using BlockClash.Shapes;
using BlockClash.Score;
using BlockClash.UI;

namespace BlockClash.Multiplayer
{
    public enum BattleState
    {
        Idle,
        SearchingMatch,
        InBattle,
        BattleEnded
    }

    public enum MatchMode
    {
        Solo,
        BotDuel,
        OnlineP2P
    }

    public class MatchManager : MonoBehaviour
    {
        public static MatchManager Instance { get; private set; }

        [Header("Mode Controllers & Services")]
        [SerializeField] private BotDuelController botDuelController;
        [SerializeField] private UgsMatchmakingService ugsMatchmaking;
        [SerializeField] private BattleNetworkMessenger networkMessenger;

        [Header("Online Matchmaking Settings")]
        [SerializeField] private float matchmakingTimeout = 15f;
        [SerializeField] private bool fallbackToBotOnTimeout = true;

        [Header("Battle Settings")]
        [SerializeField] private MatchMode currentMode = MatchMode.BotDuel;
        [SerializeField] private bool autoStartOnPlay = true;
        [Tooltip("Thời gian đếm ngược của trận đấu 1v1 (giây)")]
        [SerializeField] private float matchDurationSeconds = 120f;

        [Header("Obstacle / Garbage Visuals")]
        [SerializeField] private Sprite obstacleBlockSprite;
        [SerializeField] private Color obstacleColor = new Color(0.45f, 0.45f, 0.52f, 1f);

        public BattleState State { get; private set; } = BattleState.Idle;
        public MatchMode CurrentMatchMode => currentMode;
        public string OpponentName { get; private set; } = "Opponent";
        public int OpponentElo { get; private set; } = 1000;
        public int OpponentScore { get; private set; } = 0;
        public bool IsLocalBoardLocked => isLocalBoardLocked;
        public bool IsOpponentBoardLocked => isOpponentBoardLocked;
        public float RemainingMatchSeconds => Mathf.Max(0f, Mathf.Max(15f, matchDurationSeconds) - matchElapsedSeconds);

        public event Action<BattleState> OnBattleStateChanged;
        public event Action<bool, int, int> OnMatchFinished; // isVictory, eloChange, goldReward
        public event Action<int> OnGarbageReceived; // count
        public event Action<string> OnAttackSent; // message

        private readonly List<Vector2Int> emptyCellsBuffer = new List<Vector2Int>(64);
        private static bool hasRequestedMode = false;
        private static MatchMode requestedMode = MatchMode.Solo;
        private Coroutine onlineMatchmakingRoutine;
        private bool isGameplaySubscribed = false;
        private bool isNetworkSubscribed = false;
        private float matchElapsedSeconds = 0f;
        private int lastDisplayedSecond = -1;
        private bool hasReceivedOpponentProfile = false;
        private bool isLocalBoardLocked = false;
        private bool isOpponentBoardLocked = false;

        public static void SetLaunchMode(MatchMode mode)
        {
            hasRequestedMode = true;
            requestedMode = mode;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (hasRequestedMode)
            {
                currentMode = requestedMode;
                hasRequestedMode = false;
            }
        }

        private void Start()
        {
            bool isMultiplayer = currentMode != MatchMode.Solo;

            if (OpponentMiniBoard.Instance != null)
            {
                OpponentMiniBoard.Instance.SetVisible(isMultiplayer);
            }

            if (!isMultiplayer) return;

            if (obstacleBlockSprite == null)
            {
                Debug.LogWarning($"[{nameof(MatchManager)}] Thiếu reference 'obstacleBlockSprite' trên {name}!", this);
            }

            SubscribeGameplayEvents();

            if (autoStartOnPlay)
            {
                StartMatch(currentMode);
            }
        }

        private void Update()
        {
            if (State != BattleState.InBattle) return;

            matchElapsedSeconds += Time.deltaTime;
            float totalDuration = Mathf.Max(15f, matchDurationSeconds);
            float remainingSecondsFloat = Mathf.Max(0f, totalDuration - matchElapsedSeconds);
            int remainingSecond = Mathf.CeilToInt(remainingSecondsFloat);

            if (remainingSecond != lastDisplayedSecond)
            {
                lastDisplayedSecond = remainingSecond;
                int minutes = remainingSecond / 60;
                int seconds = remainingSecond % 60;

                if (UIManager.Instance != null && UIManager.Instance.ActiveHeader != null)
                {
                    UIManager.Instance.ActiveHeader.UpdateTimerDisplay($"{minutes:00}:{seconds:00}");
                }
            }

            if (remainingSecondsFloat <= 0f)
            {
                ResolveMatchByTimeUp();
            }
        }

        private void ResolveMatchByTimeUp()
        {
            if (State != BattleState.InBattle) return;

            int myScore = GetLocalScore();
            bool isVictory = myScore >= OpponentScore;
            Debug.Log($"[MatchManager] Hết giờ thi đấu! Điểm của bạn: {myScore} vs Đối thủ: {OpponentScore}");
            FinishMatch(isVictory);
        }

        private void OnDestroy()
        {
            UnsubscribeGameplayEvents();
            UnsubscribeNetworkEvents();

            if (ugsMatchmaking != null)
            {
                _ = ugsMatchmaking.LeaveAndCleanupAsync();
            }
        }

        private void SubscribeGameplayEvents()
        {
            if (isGameplaySubscribed) return;

            if (GridManager.Instance != null)
            {
                GridManager.Instance.OnTurnCompleted += HandleLocalTurnCompleted;
            }

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnScoreUpdated += HandleLocalScoreUpdated;
            }

            if (ShapeSpawner.Instance != null)
            {
                ShapeSpawner.Instance.OnGameOver += HandleLocalGameOver;
            }

            isGameplaySubscribed = true;
        }

        private void UnsubscribeGameplayEvents()
        {
            if (!isGameplaySubscribed) return;

            if (GridManager.Instance != null)
            {
                GridManager.Instance.OnTurnCompleted -= HandleLocalTurnCompleted;
            }

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnScoreUpdated -= HandleLocalScoreUpdated;
            }

            if (ShapeSpawner.Instance != null)
            {
                ShapeSpawner.Instance.OnGameOver -= HandleLocalGameOver;
            }

            isGameplaySubscribed = false;
        }

        private void SubscribeNetworkEvents()
        {
            if (isNetworkSubscribed || networkMessenger == null) return;

            networkMessenger.BindNetworkCallbacks();
            networkMessenger.OnOpponentProfileReceived += HandleOpponentProfileReceived;
            networkMessenger.OnOpponentBoardUpdated += UpdateOpponentBoardAndScore;
            networkMessenger.OnOpponentGarbageAttackReceived += ReceiveGarbageAttack;
            networkMessenger.OnOpponentBoardLockedReceived += NotifyOpponentBoardLocked;
            networkMessenger.OnOpponentDefeatedReceived += OpponentDefeated;
            networkMessenger.OnOpponentDisconnected += HandleOpponentDisconnected;
            isNetworkSubscribed = true;
        }

        private void UnsubscribeNetworkEvents()
        {
            if (!isNetworkSubscribed || networkMessenger == null) return;

            networkMessenger.OnOpponentProfileReceived -= HandleOpponentProfileReceived;
            networkMessenger.OnOpponentBoardUpdated -= UpdateOpponentBoardAndScore;
            networkMessenger.OnOpponentGarbageAttackReceived -= ReceiveGarbageAttack;
            networkMessenger.OnOpponentBoardLockedReceived -= NotifyOpponentBoardLocked;
            networkMessenger.OnOpponentDefeatedReceived -= OpponentDefeated;
            networkMessenger.OnOpponentDisconnected -= HandleOpponentDisconnected;
            isNetworkSubscribed = false;
        }

        [ContextMenu("Start 1v1 Bot Match")]
        public void StartBotMatch()
        {
            StartMatch(MatchMode.BotDuel);
        }

        public void StartMatch(MatchMode mode)
        {
            currentMode = mode;
            hasReceivedOpponentProfile = false;
            isLocalBoardLocked = false;
            isOpponentBoardLocked = false;
            StopActiveSessions();

            bool isMultiplayer = currentMode != MatchMode.Solo;
            if (OpponentMiniBoard.Instance != null)
            {
                OpponentMiniBoard.Instance.SetVisible(isMultiplayer);
                if (isMultiplayer)
                {
                    OpponentMiniBoard.Instance.ClearMiniBoard();
                }
            }

            if (!isMultiplayer)
            {
                SetState(BattleState.Idle);
                return;
            }

            SubscribeGameplayEvents();
            SetState(BattleState.SearchingMatch);

            if (currentMode == MatchMode.BotDuel)
            {
                if (botDuelController == null)
                {
                    Debug.LogWarning($"[{nameof(MatchManager)}] Thiếu reference 'botDuelController' trên {name}!", this);
                    return;
                }
                botDuelController.StartBotSession(this);
            }
            else if (currentMode == MatchMode.OnlineP2P)
            {
                if (ugsMatchmaking == null || networkMessenger == null)
                {
                    Debug.LogWarning($"[{nameof(MatchManager)}] Thiếu reference 'ugsMatchmaking' hoặc 'networkMessenger' trên {name}!", this);
                    return;
                }
                SubscribeNetworkEvents();
                onlineMatchmakingRoutine = StartCoroutine(OnlineMatchmakingRoutine());
            }
        }

        private IEnumerator OnlineMatchmakingRoutine()
        {
            Debug.Log("[MatchManager] Đang tìm đối thủ trực tuyến qua Unity Lobby & Relay...");
            var startTask = ugsMatchmaking.StartMatchmakingAsync();
            while (!startTask.IsCompleted)
            {
                yield return null;
            }

            bool startedOk = !startTask.IsFaulted && startTask.Result;
            float elapsed = 0f;
            float nextCollisionCheckTime = 2.5f;

            while (startedOk && !networkMessenger.IsOpponentConnected && elapsed < matchmakingTimeout)
            {
                elapsed += Time.unscaledDeltaTime;

                // Nếu cả 2 máy cùng bấm Play một lúc và cả 2 đều đang làm Host chờ nhau,
                // định kỳ kiểm tra để máy có PlayerId nhỏ hơn tự chuyển sang làm Client vào phòng của máy kia
                if (elapsed >= nextCollisionCheckTime && ugsMatchmaking.IsHostingWaitingForOpponent)
                {
                    nextCollisionCheckTime = elapsed + 3.0f;
                    var resolveTask = ugsMatchmaking.TryResolveHostCollisionAsync();
                    while (!resolveTask.IsCompleted)
                    {
                        elapsed += Time.unscaledDeltaTime;
                        yield return null;
                    }
                }

                yield return null;
            }

            if (startedOk && networkMessenger.IsOpponentConnected)
            {
                GetLocalProfile(out string myName, out int myElo);

                string initialOpponentName = hasReceivedOpponentProfile ? OpponentName : "Opponent";
                int initialOpponentElo = hasReceivedOpponentProfile ? OpponentElo : 1000;

                BeginBattle(initialOpponentName, initialOpponentElo);
                networkMessenger.SendLocalProfile(myName, myElo, isReply: false);
                yield break;
            }

            _ = ugsMatchmaking.LeaveAndCleanupAsync();

            if (fallbackToBotOnTimeout)
            {
                Debug.Log("<color=yellow>[MatchManager] Quá thời gian chờ người thật -> Chuyển sang đấu với Bot!</color>");
                StartMatch(MatchMode.BotDuel);
            }
            else
            {
                CancelSearch();
            }
        }

        public void BeginBattle(string opponentName, int opponentElo)
        {
            matchElapsedSeconds = 0f;
            lastDisplayedSecond = -1;
            isLocalBoardLocked = false;
            isOpponentBoardLocked = false;

            SetOpponentProfile(opponentName, opponentElo);
            UpdateOpponentBoardAndScore(0UL, 0);

            int totalSec = Mathf.CeilToInt(Mathf.Max(15f, matchDurationSeconds));
            if (UIManager.Instance != null && UIManager.Instance.ActiveHeader != null)
            {
                UIManager.Instance.ActiveHeader.UpdateTimerDisplay($"{totalSec / 60:00}:{totalSec % 60:00}");
            }

            SetState(BattleState.InBattle);
            Debug.Log($"<color=cyan>[MatchManager] Đã kết nối đối thủ {OpponentName} ({OpponentElo} Elo)! TRẬN ĐẤU BẮT ĐẦU!</color>");
        }

        public void CancelSearch()
        {
            StopActiveSessions();
            SetState(BattleState.Idle);
        }

        public void ForfeitAndLeaveMatch()
        {
            if (State == BattleState.InBattle)
            {
                if (currentMode == MatchMode.OnlineP2P && networkMessenger != null)
                {
                    networkMessenger.SendDefeated();
                }

                if (CloudDataManager.Instance != null)
                {
                    CloudDataManager.Instance.RecordMatchResult(false, 15, 0);
                }
            }

            StopActiveSessions();
            SetState(BattleState.BattleEnded);
        }

        private void HandleOpponentProfileReceived(string opponentName, int opponentElo, bool isReply)
        {
            hasReceivedOpponentProfile = true;
            SetOpponentProfile(opponentName, opponentElo);

            // Cơ chế bắt tay 2 chiều (Handshake): Khi nhận được Profile từ đối phương lần đầu, phản hồi lại Profile của mình
            // để đảm bảo nếu gói tin đầu tiên của Host gửi đi quá sớm trước khi Client đăng ký handler thì Client vẫn nhận được
            if (!isReply && currentMode == MatchMode.OnlineP2P && networkMessenger != null)
            {
                GetLocalProfile(out string myName, out int myElo);
                networkMessenger.SendLocalProfile(myName, myElo, isReply: true);
            }
        }

        private static void GetLocalProfile(out string myName, out int myElo)
        {
            myName = CloudDataManager.Instance != null && CloudDataManager.Instance.CurrentPlayer != null
                ? CloudDataManager.Instance.CurrentPlayer.playerName
                : "Player";
            myElo = CloudDataManager.Instance != null && CloudDataManager.Instance.CurrentPlayer != null
                ? CloudDataManager.Instance.CurrentPlayer.eloRating
                : 1000;
        }

        public void SetOpponentProfile(string opponentName, int opponentElo)
        {
            OpponentName = string.IsNullOrWhiteSpace(opponentName) ? "Opponent" : opponentName;
            OpponentElo = opponentElo;
            RefreshOpponentHeaderUI();
        }

        public void UpdateOpponentBoardAndScore(ulong opponentBitmask, int opponentScore)
        {
            OpponentScore = opponentScore;
            if (OpponentMiniBoard.Instance != null)
            {
                OpponentMiniBoard.Instance.UpdateFromBitmask(opponentBitmask);
            }
            RefreshOpponentHeaderUI();

            // Nếu mình đã kẹt bảng (chốt điểm) trước đó và đối thủ vừa vượt qua số điểm đã chốt -> Mình thua ngay!
            if (State == BattleState.InBattle && isLocalBoardLocked && OpponentScore > GetLocalScore())
            {
                Debug.Log($"<color=red>[MatchManager] Đối thủ đã vượt qua mức điểm chốt của bạn ({OpponentScore} > {GetLocalScore()})!</color>");
                FinishMatch(false);
            }
        }

        private void RefreshOpponentHeaderUI()
        {
            if (UIManager.Instance != null && UIManager.Instance.ActiveHeader != null)
            {
                string displayName = isOpponentBoardLocked ? $"{OpponentName} (Chốt)" : OpponentName;
                UIManager.Instance.ActiveHeader.UpdateOpponentDisplay(displayName, OpponentScore);
            }
        }

        private static int GetLocalScore()
        {
            return ScoreManager.Instance != null ? ScoreManager.Instance.CurrentScore : 0;
        }

        private void HandleLocalScoreUpdated(int currentScore, int highScore)
        {
            if (State != BattleState.InBattle) return;

            if (currentMode == MatchMode.OnlineP2P && networkMessenger != null)
            {
                ulong myBitmask = CalculateLocalBoardBitmask();
                networkMessenger.SendBoardAndScore(myBitmask, currentScore);
            }

            // Nếu đối thủ đã kẹt bảng (chốt điểm) và mình vừa ghi điểm vượt qua mốc của đối thủ -> Thắng ngay!
            if (isOpponentBoardLocked && currentScore > OpponentScore)
            {
                Debug.Log($"<color=green>[MatchManager] Bạn đã vượt qua điểm chốt của đối thủ ({currentScore} > {OpponentScore})!</color>");
                FinishMatch(true);
            }
        }

        private void HandleLocalTurnCompleted(int linesCleared)
        {
            if (State != BattleState.InBattle) return;

            if (linesCleared >= 2 && !isOpponentBoardLocked)
            {
                int garbageToSend = linesCleared - 1;
                SendGarbageAttackToOpponent(garbageToSend);
            }
        }

        private void SendGarbageAttackToOpponent(int count)
        {
            string msg = $"TẤN CÔNG! Đã gửi {count} ô đá rác sang đối thủ!";
            Debug.Log($"<color=yellow>[MatchManager] {msg}</color>");
            OnAttackSent?.Invoke(msg);

            if (currentMode == MatchMode.BotDuel && botDuelController != null)
            {
                botDuelController.ApplyGarbageFromPlayer(count);
            }
            else if (currentMode == MatchMode.OnlineP2P && networkMessenger != null)
            {
                networkMessenger.SendGarbageAttack(count);
            }
        }

        public void ReceiveGarbageAttack(int count)
        {
            if (GridManager.Instance == null || State != BattleState.InBattle || isLocalBoardLocked) return;

            emptyCellsBuffer.Clear();
            for (int x = 0; x < GridManager.Width; x++)
            {
                for (int y = 0; y < GridManager.Height; y++)
                {
                    if (!GridManager.Instance.IsCellOccupied(x, y))
                    {
                        emptyCellsBuffer.Add(new Vector2Int(x, y));
                    }
                }
            }

            int placed = 0;
            while (emptyCellsBuffer.Count > 0 && placed < count)
            {
                int r = UnityEngine.Random.Range(0, emptyCellsBuffer.Count);
                Vector2Int target = emptyCellsBuffer[r];
                emptyCellsBuffer.RemoveAt(r);

                GridManager.Instance.AddObstacleBlock(target.x, target.y, obstacleBlockSprite, obstacleColor);
                placed++;
            }

            OnGarbageReceived?.Invoke(count);

            if (ShapeSpawner.Instance != null)
            {
                ShapeSpawner.Instance.CheckGameOver();
            }
        }

        private void HandleLocalGameOver()
        {
            if (State != BattleState.InBattle || isLocalBoardLocked) return;

            isLocalBoardLocked = true;
            int myScore = GetLocalScore();

            if (currentMode == MatchMode.OnlineP2P && networkMessenger != null)
            {
                networkMessenger.SendBoardAndScore(CalculateLocalBoardBitmask(), myScore);
            }

            // Trường hợp 1: Điểm của mình đang thấp hơn đối thủ (hoặc đối thủ cũng đã kẹt mà mình không vượt được) -> Thua ngay
            if (myScore < OpponentScore || (isOpponentBoardLocked && myScore <= OpponentScore))
            {
                if (currentMode == MatchMode.OnlineP2P && networkMessenger != null)
                {
                    networkMessenger.SendDefeated();
                }
                FinishMatch(false);
                return;
            }

            // Trường hợp 2: Đối thủ đã kẹt trước đó và mình đang cao điểm hơn -> Thắng ngay
            if (isOpponentBoardLocked && myScore > OpponentScore)
            {
                FinishMatch(true);
                return;
            }

            // Trường hợp 3: Mình đang dẫn điểm và đối thủ vẫn còn nước đi -> Chốt điểm và thách đối thủ vượt qua trước khi hết giờ
            Debug.Log($"<color=yellow>[MatchManager] Đã hết nước đi! Chốt mức điểm {myScore} và chờ đối thủ trong thời gian còn lại.</color>");
            if (currentMode == MatchMode.OnlineP2P && networkMessenger != null)
            {
                networkMessenger.SendBoardLocked(myScore);
            }

            if (UIManager.Instance != null)
            {
                if (UIManager.Instance.ActiveHeader != null)
                {
                    UIManager.Instance.ActiveHeader.ShowStatusNotice($"HẾT NƯỚC ĐI!\nĐÃ CHỐT {myScore} ĐIỂM!", 3.0f);
                }

                UIManager.Instance.OpenBoardLockedPanel(myScore);
            }
        }

        public void NotifyOpponentBoardLocked(int opponentLockedScore)
        {
            if (State != BattleState.InBattle) return;

            isOpponentBoardLocked = true;
            OpponentScore = Mathf.Max(OpponentScore, opponentLockedScore);
            RefreshOpponentHeaderUI();

            int myScore = GetLocalScore();

            // Nếu điểm hiện tại của mình đã cao hơn điểm chốt của đối thủ -> Thắng ngay
            if (myScore > OpponentScore)
            {
                FinishMatch(true);
                return;
            }

            // Nếu cả 2 cùng đã kẹt bảng -> So điểm trực tiếp
            if (isLocalBoardLocked)
            {
                FinishMatch(myScore >= OpponentScore);
                return;
            }

            Debug.Log($"<color=cyan>[MatchManager] Đối thủ đã hết nước đi và chốt ở mức {OpponentScore} điểm! Hãy vượt qua {OpponentScore} điểm trước khi hết giờ!</color>");
            if (UIManager.Instance != null && UIManager.Instance.ActiveHeader != null)
            {
                UIManager.Instance.ActiveHeader.ShowStatusNotice($"ĐỐI THỦ CHỐT {OpponentScore}Đ!\nVượt qua để Thắng!", 3.0f);
            }
        }

        private void HandleOpponentDisconnected()
        {
            if (State == BattleState.InBattle && currentMode == MatchMode.OnlineP2P)
            {
                Debug.Log("<color=green>[MatchManager] Đối thủ đã rời trận! Bạn chiến thắng!</color>");
                OpponentDefeated();
            }
        }

        public void OpponentDefeated()
        {
            if (State != BattleState.InBattle) return;
            FinishMatch(true);
        }

        private void FinishMatch(bool isVictory)
        {
            SetState(BattleState.BattleEnded);
            StopActiveSessions();

            int eloDelta = isVictory ? 25 : 15;
            int goldReward = isVictory ? 50 : 10;

            if (CloudDataManager.Instance != null)
            {
                CloudDataManager.Instance.RecordMatchResult(isVictory, eloDelta, goldReward);
            }

            Debug.Log(isVictory
                ? $"<color=green>[MatchManager] VICTORY! Bạn đã thắng đối thủ! (+{eloDelta} Elo, +{goldReward} Vàng)</color>"
                : $"<color=red>[MatchManager] DEFEAT! Đối thủ đã đánh bại bạn! (-{eloDelta} Elo)</color>");

            OnMatchFinished?.Invoke(isVictory, eloDelta, goldReward);

            bool hasCustomBattleResultPanel = BattleUI.Instance != null && BattleUI.Instance.HasResultPanel;
            if (!hasCustomBattleResultPanel && UIManager.Instance != null)
            {
                int currentScore = ScoreManager.Instance != null ? ScoreManager.Instance.CurrentScore : 0;
                UIManager.Instance.OpenMatchResultPopup(isVictory, currentScore, eloDelta, goldReward);
            }
        }

        private void StopActiveSessions()
        {
            if (botDuelController != null)
            {
                botDuelController.StopBotSession();
            }

            if (onlineMatchmakingRoutine != null)
            {
                StopCoroutine(onlineMatchmakingRoutine);
                onlineMatchmakingRoutine = null;
            }

            UnsubscribeNetworkEvents();

            if (ugsMatchmaking != null)
            {
                _ = ugsMatchmaking.LeaveAndCleanupAsync();
            }
        }

        private ulong CalculateLocalBoardBitmask()
        {
            if (GridManager.Instance == null) return 0UL;

            ulong mask = 0UL;
            for (int x = 0; x < GridManager.Width; x++)
            {
                for (int y = 0; y < GridManager.Height; y++)
                {
                    if (GridManager.Instance.IsCellOccupied(x, y))
                    {
                        // Đồng bộ chuẩn thứ tự GridLayoutGroup của GridManager: bit 0 = Top-Left (0,7), bit 63 = Bottom-Right (7,0)
                        int index = ((GridManager.Height - 1) - y) * GridManager.Width + x;
                        mask |= (1UL << index);
                    }
                }
            }
            return mask;
        }

        private void SetState(BattleState newState)
        {
            State = newState;
            OnBattleStateChanged?.Invoke(newState);
        }
    }
}
