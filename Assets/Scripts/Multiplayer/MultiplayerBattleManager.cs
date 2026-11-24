using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BlockClash.Manager;
using BlockClash.Cloud;
using BlockClash.Shapes;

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

    public class MultiplayerBattleManager : MonoBehaviour
    {
        public static MultiplayerBattleManager Instance { get; private set; }

        [Header("Battle Settings")]
        [Tooltip("Chế độ thi đấu (BotDuel = đấu đối kháng 1v1 với AI mô phỏng)")]
        [SerializeField] private MatchMode currentMode = MatchMode.BotDuel;
        [Tooltip("Tự động ghép trận ngay khi vào game")]
        [SerializeField] private bool autoStartOnPlay = true;

        [Header("Obstacle / Garbage Visuals")]
        [Tooltip("Sprite viên đá rác (để trống sẽ tự tạo hình vuông xám)")]
        [SerializeField] private Sprite obstacleBlockSprite;
        [SerializeField] private Color obstacleColor = new Color(0.45f, 0.45f, 0.52f, 1f);

        [Header("Bot Rival AI Settings")]
        [SerializeField] private string botName = "ShadowRival_99";
        [SerializeField] private int botElo = 1050;
        [SerializeField] private float botActionInterval = 3.2f;

        public BattleState State { get; private set; } = BattleState.Idle;
        public MatchMode CurrentMatchMode => currentMode;
        public string OpponentName => botName;
        public int OpponentElo => botElo;

        public event Action<BattleState> OnBattleStateChanged;
        public event Action<bool, int, int> OnMatchFinished; // isVictory, eloChange, goldReward
        public event Action<int> OnGarbageReceived; // count
        public event Action<string> OnAttackSent; // message

        private ulong botBoardBitmask = 0UL;
        private Coroutine matchRoutine;
        private Coroutine botRoutine;
        private readonly List<Vector2Int> emptyCellsBuffer = new List<Vector2Int>(64);
        private static Sprite cachedObstacleSprite;

        private static bool hasRequestedMode = false;
        private static MatchMode requestedMode = MatchMode.Solo;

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

            if (obstacleBlockSprite == null)
            {
                if (cachedObstacleSprite == null)
                {
                    cachedObstacleSprite = CreateDefaultObstacleSprite();
                }
                obstacleBlockSprite = cachedObstacleSprite;
            }
        }

        private void Start()
        {
            if (GridManager.Instance != null)
            {
                GridManager.Instance.OnTurnCompleted += HandleLocalTurnCompleted;
            }

            if (ShapeSpawner.Instance != null)
            {
                ShapeSpawner.Instance.OnGameOver += HandleLocalGameOver;
            }

            bool isMultiplayer = currentMode != MatchMode.Solo;
            if (OpponentMiniBoard.Instance != null)
            {
                OpponentMiniBoard.Instance.SetVisible(isMultiplayer);
            }

            if (autoStartOnPlay && isMultiplayer)
            {
                StartMatch(currentMode);
            }
        }

        private void OnDestroy()
        {
            if (GridManager.Instance != null)
            {
                GridManager.Instance.OnTurnCompleted -= HandleLocalTurnCompleted;
            }

            if (ShapeSpawner.Instance != null)
            {
                ShapeSpawner.Instance.OnGameOver -= HandleLocalGameOver;
            }
        }

        [ContextMenu("Start 1v1 Bot Match")]
        public void StartBotMatch()
        {
            StartMatch(MatchMode.BotDuel);
        }

        public void StartMatch(MatchMode mode)
        {
            currentMode = mode;
            if (OpponentMiniBoard.Instance != null)
            {
                OpponentMiniBoard.Instance.SetVisible(currentMode != MatchMode.Solo);
            }
            if (matchRoutine != null) StopCoroutine(matchRoutine);
            if (botRoutine != null) StopCoroutine(botRoutine);
            matchRoutine = StartCoroutine(MatchmakingRoutine());
        }

        private IEnumerator MatchmakingRoutine()
        {
            SetState(BattleState.SearchingMatch);
            Debug.Log("[Multiplayer] Đang tìm kiếm đối thủ xứng tầm...");

            yield return new WaitForSeconds(1.2f);

            SetState(BattleState.InBattle);
            Debug.Log($"<color=cyan>[Multiplayer] Đã kết nối đối thủ {botName} ({botElo} Elo)! TRẬN ĐẤU BẮT ĐẦU!</color>");

            if (OpponentMiniBoard.Instance != null)
            {
                OpponentMiniBoard.Instance.ClearMiniBoard();
            }

            if (currentMode == MatchMode.BotDuel)
            {
                botBoardBitmask = 0UL;
                if (botRoutine != null) StopCoroutine(botRoutine);
                botRoutine = StartCoroutine(BotAILoop());
            }
        }

        private void HandleLocalTurnCompleted(int linesCleared)
        {
            if (State != BattleState.InBattle) return;

            ulong myBitmask = CalculateLocalBoardBitmask();
            SendBoardStateToOpponent(myBitmask);

            if (linesCleared >= 2)
            {
                int garbageToSend = linesCleared - 1;
                SendGarbageAttackToOpponent(garbageToSend);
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
                        int index = y * GridManager.Width + x;
                        mask |= (1UL << index);
                    }
                }
            }
            return mask;
        }

        private void SendBoardStateToOpponent(ulong bitmask)
        {
            // Đồng bộ gói Bitmask 8-byte sang đối thủ
        }

        private void SendGarbageAttackToOpponent(int count)
        {
            string msg = $"TẤN CÔNG! Đã gửi {count} ô đá rác sang đối thủ!";
            Debug.Log($"<color=yellow>[Multiplayer] {msg}</color>");
            OnAttackSent?.Invoke(msg);

            if (currentMode == MatchMode.BotDuel)
            {
                for (int i = 0; i < count * 3; i++)
                {
                    int randCell = UnityEngine.Random.Range(0, 64);
                    botBoardBitmask |= (1UL << randCell);
                }

                if (OpponentMiniBoard.Instance != null)
                {
                    OpponentMiniBoard.Instance.UpdateFromBitmask(botBoardBitmask);
                }

                int occupiedCount = CountBits(botBoardBitmask);
                if (occupiedCount >= 52)
                {
                    OpponentDefeated();
                }
            }
        }

        public void ReceiveGarbageAttack(int count)
        {
            if (GridManager.Instance == null || State != BattleState.InBattle) return;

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
            if (State != BattleState.InBattle) return;
            FinishMatch(false);
        }

        public void OpponentDefeated()
        {
            if (State != BattleState.InBattle) return;
            FinishMatch(true);
        }

        private void FinishMatch(bool isVictory)
        {
            SetState(BattleState.BattleEnded);

            if (botRoutine != null)
            {
                StopCoroutine(botRoutine);
                botRoutine = null;
            }

            int eloDelta = isVictory ? 25 : 15;
            int goldReward = isVictory ? 50 : 10;

            if (CloudDataManager.Instance != null)
            {
                CloudDataManager.Instance.RecordMatchResult(isVictory, eloDelta, goldReward);
            }

            Debug.Log(isVictory
                ? $"<color=green>[Multiplayer] VICTORY! Bạn đã thắng đối thủ! (+{eloDelta} Elo, +{goldReward} Vàng)</color>"
                : $"<color=red>[Multiplayer] DEFEAT! Đối thủ đã đánh bại bạn! (-{eloDelta} Elo)</color>");

            OnMatchFinished?.Invoke(isVictory, eloDelta, goldReward);
        }

        private IEnumerator BotAILoop()
        {
            while (State == BattleState.InBattle)
            {
                yield return new WaitForSeconds(UnityEngine.Random.Range(botActionInterval * 0.85f, botActionInterval * 1.25f));
                if (State != BattleState.InBattle) yield break;

                int blocksPlaced = UnityEngine.Random.Range(2, 5);
                for (int i = 0; i < blocksPlaced; i++)
                {
                    int cellIndex = UnityEngine.Random.Range(0, 64);
                    botBoardBitmask |= (1UL << cellIndex);
                }

                if (UnityEngine.Random.value < 0.25f)
                {
                    int row = UnityEngine.Random.Range(0, 8);
                    for (int x = 0; x < 8; x++)
                    {
                        botBoardBitmask &= ~(1UL << (row * 8 + x));
                    }

                    ReceiveGarbageAttack(1);
                }

                if (OpponentMiniBoard.Instance != null)
                {
                    OpponentMiniBoard.Instance.UpdateFromBitmask(botBoardBitmask);
                }

                if (CountBits(botBoardBitmask) >= 56)
                {
                    OpponentDefeated();
                    yield break;
                }
            }
        }

        private int CountBits(ulong n)
        {
            int count = 0;
            while (n > 0)
            {
                count += (int)(n & 1UL);
                n >>= 1;
            }
            return count;
        }

        private void SetState(BattleState newState)
        {
            State = newState;
            OnBattleStateChanged?.Invoke(newState);
        }

        private Sprite CreateDefaultObstacleSprite()
        {
            Texture2D texture = new Texture2D(32, 32);
            Color[] colors = new Color[32 * 32];
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            texture.SetPixels(colors);
            texture.Apply();

            return Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32);
        }
    }
}
