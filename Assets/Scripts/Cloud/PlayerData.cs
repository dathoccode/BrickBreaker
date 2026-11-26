using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockClash.Cloud
{
    [Serializable]
    public class PlayerData
    {
        public string playerId;
        public string playerName;
        public int highScore;
        public int gold;
        public int eloRating;
        public int matchesPlayed;
        public int wins;
        public int losses;
        public int winStreak;
        public List<string> unlockedSkins = new List<string>();
        public ConfigurationData config = new ConfigurationData();
        public long lastSyncTimestamp;
        public bool hasUnsyncedChanges;
        public SavedSessionData savedSession = new SavedSessionData();

        public PlayerData()
        {
            Guid guid = Guid.NewGuid();
            playerId = guid.ToString("N").Substring(0, 12);
            int suffix = (Math.Abs(guid.GetHashCode()) % 9000) + 1000;
            playerName = $"Player_{suffix}";
            highScore = 0;
            gold = 100;
            eloRating = 1000;
            matchesPlayed = 0;
            wins = 0;
            losses = 0;
            winStreak = 0;
            unlockedSkins = new List<string> { "default" };
            config = new ConfigurationData();
            lastSyncTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            hasUnsyncedChanges = false;
            savedSession = new SavedSessionData();
        }

        public string ToJson()
        {
            return JsonUtility.ToJson(this, true);
        }

        public static PlayerData FromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return new PlayerData();
            try
            {
                PlayerData data = JsonUtility.FromJson<PlayerData>(json);
                if (data != null && data.config == null)
                {
                    data.config = new ConfigurationData();
                }
                return data ?? new PlayerData();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[PlayerData] Lỗi phân giải JSON, dùng dữ liệu mặc định: {e.Message}");
                return new PlayerData();
            }
        }
    }

    [Serializable]
    public class SavedSessionData
    {
        public bool hasActiveSession;
        public int currentScore;
        public int currentStreak;
        public bool hasUsedRevive;
        public string[] cellColorHexes = new string[64];
        public string[] slotShapeNames = new string[3];
    }

    public enum SyncStatus
    {
        Idle,
        Syncing,
        SyncedSuccess,
        SyncFailed
    }
}
