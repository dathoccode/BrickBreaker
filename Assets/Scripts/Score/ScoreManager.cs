using System;
using UnityEngine;
using BlockClash.Manager;
using BlockClash.Shapes;
using BlockClash.Audio;
using BlockClash.Cloud;

namespace BlockClash.Score
{
    public class ScoreManager : MonoBehaviour
    {
        public static ScoreManager Instance { get; private set; }

        private const string PrefKeyHighScore = "BLOCK_CLASH_HIGH_SCORE";

        public int CurrentScore { get; private set; }
        public int HighScore { get; private set; }
        public int CurrentStreak { get; private set; }

        private int pendingPlacementPoints;
        private bool isHighScoreDirty;

        public event Action<int, int> OnScoreUpdated;
        public event Action<int, int, int> OnComboTriggered; // streak, linesCount, pointsEarned
        public event Action<int, int, bool> OnGameOverEvent; // finalScore, highScore, isNewBest

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (CloudDataManager.Instance != null && CloudDataManager.Instance.CurrentPlayer != null)
            {
                HighScore = CloudDataManager.Instance.CurrentPlayer.highScore;
            }
            else
            {
                HighScore = PlayerPrefs.GetInt(PrefKeyHighScore, 0);
            }
        }

        private void Start()
        {
            if (GridManager.Instance != null)
            {
                GridManager.Instance.OnBlockPlaced += HandleBlockPlaced;
                GridManager.Instance.OnTurnCompleted += HandleTurnCompleted;
            }

            if (ShapeSpawner.Instance != null)
            {
                ShapeSpawner.Instance.OnGameOver += HandleGameOver;
            }

            if (CloudDataManager.Instance != null)
            {
                CloudDataManager.Instance.OnDataLoaded += HandleCloudDataLoaded;
                if (CloudDataManager.Instance.CurrentPlayer != null)
                {
                    HighScore = CloudDataManager.Instance.CurrentPlayer.highScore;
                }
            }

            OnScoreUpdated?.Invoke(CurrentScore, HighScore);
        }

        private void OnDestroy()
        {
            FlushHighScoreIfNeeded(syncCloud: false);

            if (GridManager.Instance != null)
            {
                GridManager.Instance.OnBlockPlaced -= HandleBlockPlaced;
                GridManager.Instance.OnTurnCompleted -= HandleTurnCompleted;
            }

            if (ShapeSpawner.Instance != null)
            {
                ShapeSpawner.Instance.OnGameOver -= HandleGameOver;
            }

            if (CloudDataManager.Instance != null)
            {
                CloudDataManager.Instance.OnDataLoaded -= HandleCloudDataLoaded;
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                FlushHighScoreIfNeeded(syncCloud: false);
            }
        }

        private void OnApplicationQuit()
        {
            FlushHighScoreIfNeeded(syncCloud: false);
        }

        private void HandleCloudDataLoaded(PlayerData player)
        {
            if (player != null)
            {
                HighScore = player.highScore;
                PlayerPrefs.SetInt(PrefKeyHighScore, HighScore);
                OnScoreUpdated?.Invoke(CurrentScore, HighScore);
            }
        }

        private void HandleBlockPlaced()
        {
            // Gom 10 điểm cơ bản để cộng chung 1 lần duy nhất trong HandleTurnCompleted (tránh rebuild TextMeshPro 2 lần/frame)
            pendingPlacementPoints += 10;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayPlace();
            }
        }

        private void HandleTurnCompleted(int linesCleared)
        {
            int turnPoints = pendingPlacementPoints;
            pendingPlacementPoints = 0;

            if (linesCleared > 0)
            {
                // Tăng chuỗi ăn liên tiếp (Streak)
                CurrentStreak++;

                int basePoints = linesCleared switch
                {
                    1 => 100,
                    2 => 300,
                    3 => 600,
                    _ => 1000 + (linesCleared - 4) * 500
                };

                // Nếu có chuỗi ăn liên tiếp qua các lượt, nhân hệ số thưởng Streak
                int streakMultiplier = Mathf.Max(1, CurrentStreak);
                int totalEarned = basePoints * streakMultiplier;

                AddScore(turnPoints + totalEarned);

                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayLineClear(linesCleared);
                    if (CurrentStreak > 1 || linesCleared > 1)
                    {
                        AudioManager.Instance.PlayCombo();
                    }
                }

                if (CurrentStreak > 1 || linesCleared > 1)
                {
                    OnComboTriggered?.Invoke(CurrentStreak, linesCleared, totalEarned);
                }
            }
            else
            {
                // Lượt này KHÔNG phá hủy hàng/cột nào -> Reset ngay chuỗi liên tiếp về 0!
                CurrentStreak = 0;
                if (turnPoints > 0)
                {
                    AddScore(turnPoints);
                }
            }
        }

        private void AddScore(int amount)
        {
            CurrentScore += amount;
            if (CurrentScore > HighScore)
            {
                HighScore = CurrentScore;
                isHighScoreDirty = true;

                // Chỉ cập nhật trong bộ nhớ RAM khi đang kéo thả để tránh ghi đĩa (File.WriteAllText/PlayerPrefs.Save) và bắn HTTP PUT mỗi lượt
                PlayerPrefs.SetInt(PrefKeyHighScore, HighScore);
                if (CloudDataManager.Instance != null)
                {
                    CloudDataManager.Instance.UpdateHighScoreInMemory(HighScore);
                }
            }

            OnScoreUpdated?.Invoke(CurrentScore, HighScore);
        }

        public void FlushHighScoreIfNeeded(bool syncCloud)
        {
            if (!isHighScoreDirty) return;
            isHighScoreDirty = false;

            PlayerPrefs.SetInt(PrefKeyHighScore, HighScore);
            if (CloudDataManager.Instance != null)
            {
                CloudDataManager.Instance.UpdateHighScore(HighScore, syncCloud);
            }
            else
            {
                PlayerPrefs.Save();
            }
        }

        private void HandleGameOver()
        {
            bool isNewRecord = CurrentScore >= HighScore && CurrentScore > 0;
            isHighScoreDirty = false;

            if (CloudDataManager.Instance != null)
            {
                CloudDataManager.Instance.UpdateHighScoreInMemory(HighScore);
                int goldReward = Mathf.Max(5, CurrentScore / 50);
                CloudDataManager.Instance.AddGold(goldReward);
                CloudDataManager.Instance.SaveLocalData();
                CloudDataManager.Instance.SyncWithCloud();
            }
            else
            {
                PlayerPrefs.Save();
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayGameOver();
            }

            OnGameOverEvent?.Invoke(CurrentScore, HighScore, isNewRecord);
        }

        public void ResetScore()
        {
            FlushHighScoreIfNeeded(syncCloud: true);
            CurrentScore = 0;
            CurrentStreak = 0;
            pendingPlacementPoints = 0;
            OnScoreUpdated?.Invoke(CurrentScore, HighScore);
        }

        public void RestoreScoreState(int savedScore, int savedStreak)
        {
            CurrentScore = Mathf.Max(0, savedScore);
            CurrentStreak = Mathf.Max(0, savedStreak);
            pendingPlacementPoints = 0;
            if (CurrentScore > HighScore)
            {
                HighScore = CurrentScore;
            }
            OnScoreUpdated?.Invoke(CurrentScore, HighScore);
        }
    }
}
