using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace BlockClash.Cloud
{
    public class CloudDataManager : MonoBehaviour
    {
        public static CloudDataManager Instance { get; private set; }

        private const string LocalSaveFileName = "player_cloud_cache.json";

        [Header("Cloud Configuration")]
        [SerializeField] private bool enableCloudSync = true;
        [SerializeField] private string customCloudEndpointUrl = "";

        public PlayerData CurrentPlayer { get; private set; }
        public SyncStatus CurrentSyncStatus { get; private set; } = SyncStatus.Idle;

        public event Action<PlayerData> OnDataLoaded;
        public event Action<SyncStatus> OnSyncStatusChanged;

        private string LocalSavePath => Path.Combine(Application.persistentDataPath, LocalSaveFileName);
        private bool HasUnsyncedLocalChanges => CurrentPlayer != null && CurrentPlayer.hasUnsyncedChanges;
        private bool lastPullFoundCloudRecord = false;
        private Coroutine debouncedSessionSyncCoroutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            LoadLocalData();
        }

        private void Start()
        {
            if (enableCloudSync)
            {
                StartCoroutine(InitialCloudSyncRoutine());
            }
        }

        private void OnApplicationQuit()
        {
            SaveLocalData();
        }

        private void MarkLocalDirty(bool isDirty)
        {
            if (CurrentPlayer != null)
            {
                CurrentPlayer.hasUnsyncedChanges = isDirty;
            }
        }

        private void LoadLocalData()
        {
            if (File.Exists(LocalSavePath))
            {
                try
                {
                    string json = File.ReadAllText(LocalSavePath);
                    CurrentPlayer = PlayerData.FromJson(json);
                    Debug.Log($"[CloudDataManager] Đã nạp dữ liệu cache cục bộ! Người chơi: {CurrentPlayer.playerName} ({CurrentPlayer.playerId}), Kỷ lục: {CurrentPlayer.highScore}, Vàng: {CurrentPlayer.gold}");
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[CloudDataManager] Không thể đọc file cache cục bộ: {ex.Message}. Khởi tạo người chơi mới.");
                    CreateNewPlayerData();
                }
            }
            else
            {
                CreateNewPlayerData();
            }

            OnDataLoaded?.Invoke(CurrentPlayer);
        }

        private void CreateNewPlayerData()
        {
            CurrentPlayer = new PlayerData();

            string deviceId = SystemInfo.deviceUniqueIdentifier;
            if (!string.IsNullOrEmpty(deviceId) && deviceId != SystemInfo.unsupportedIdentifier)
            {
                string cleanId = deviceId.Replace("-", "").Trim();
                if (cleanId.Length >= 12)
                {
                    CurrentPlayer.playerId = cleanId.Substring(0, 12);
                }
            }

            MarkLocalDirty(true);
            SaveLocalData();
        }

        public void SaveLocalData()
        {
            if (CurrentPlayer == null) return;

            CurrentPlayer.lastSyncTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            try
            {
                string json = CurrentPlayer.ToJson();
                File.WriteAllText(LocalSavePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CloudDataManager] Lỗi khi lưu dữ liệu cache cục bộ: {ex.Message}");
            }
        }

        public void UpdateHighScoreInMemory(int score)
        {
            if (CurrentPlayer == null) return;

            if (score > CurrentPlayer.highScore)
            {
                CurrentPlayer.highScore = score;
                MarkLocalDirty(true);
            }
        }

        public void UpdateHighScore(int score, bool syncToCloud = true)
        {
            if (CurrentPlayer == null) return;

            if (score >= CurrentPlayer.highScore)
            {
                CurrentPlayer.highScore = score;
                MarkLocalDirty(true);
                SaveLocalData();

                if (enableCloudSync && syncToCloud)
                {
                    SyncWithCloud();
                }
            }
        }

        public void AddGold(int amount)
        {
            if (CurrentPlayer == null) return;
            CurrentPlayer.gold = Mathf.Max(0, CurrentPlayer.gold + amount);
            MarkLocalDirty(true);
            SaveLocalData();
            OnDataLoaded?.Invoke(CurrentPlayer);
        }

        public void SetPlayerName(string newName)
        {
            if (CurrentPlayer == null || string.IsNullOrWhiteSpace(newName)) return;
            CurrentPlayer.playerName = newName.Trim();
            MarkLocalDirty(true);
            SaveLocalData();
            OnDataLoaded?.Invoke(CurrentPlayer);

            if (enableCloudSync)
            {
                SyncWithCloud();
            }
        }

        public void UpdateAudioSettings(float volume, bool muted, bool syncToCloud = true)
        {
            if (CurrentPlayer == null) return;
            if (CurrentPlayer.config == null)
            {
                CurrentPlayer.config = new ConfigurationData();
            }

            CurrentPlayer.config.sfxVolume = Mathf.Clamp01(volume);
            CurrentPlayer.config.sfxMuted = muted;
            MarkLocalDirty(true);
            SaveLocalData();

            if (enableCloudSync && syncToCloud)
            {
                if (debouncedSessionSyncCoroutine != null)
                {
                    StopCoroutine(debouncedSessionSyncCoroutine);
                }
                debouncedSessionSyncCoroutine = StartCoroutine(DebouncedSessionSyncRoutine());
            }
        }

        public void RecordMatchResult(bool isWin, int eloDelta, int goldReward)
        {
            if (CurrentPlayer == null) return;

            CurrentPlayer.matchesPlayed++;
            if (isWin)
            {
                CurrentPlayer.wins++;
                CurrentPlayer.winStreak++;
                CurrentPlayer.eloRating += eloDelta;
            }
            else
            {
                CurrentPlayer.losses++;
                CurrentPlayer.winStreak = 0;
                CurrentPlayer.eloRating = Mathf.Max(100, CurrentPlayer.eloRating - eloDelta);
            }

            if (goldReward > 0)
            {
                CurrentPlayer.gold += goldReward;
            }

            MarkLocalDirty(true);
            SaveLocalData();
            OnDataLoaded?.Invoke(CurrentPlayer);

            if (enableCloudSync)
            {
                SyncWithCloud();
            }
        }

        public void SaveSessionState(SavedSessionData sessionData, bool syncImmediate = false)
        {
            if (CurrentPlayer == null || sessionData == null) return;

            CurrentPlayer.savedSession = sessionData;
            MarkLocalDirty(true);
            SaveLocalData();

            if (!enableCloudSync) return;

            if (syncImmediate)
            {
                if (debouncedSessionSyncCoroutine != null)
                {
                    StopCoroutine(debouncedSessionSyncCoroutine);
                    debouncedSessionSyncCoroutine = null;
                }
                SyncWithCloud();
            }
            else
            {
                if (debouncedSessionSyncCoroutine != null)
                {
                    StopCoroutine(debouncedSessionSyncCoroutine);
                }
                debouncedSessionSyncCoroutine = StartCoroutine(DebouncedSessionSyncRoutine());
            }
        }

        public void ClearSavedSession(bool syncImmediate = true)
        {
            if (CurrentPlayer == null) return;

            CurrentPlayer.savedSession = new SavedSessionData { hasActiveSession = false };
            MarkLocalDirty(true);
            SaveLocalData();

            if (enableCloudSync && syncImmediate)
            {
                if (debouncedSessionSyncCoroutine != null)
                {
                    StopCoroutine(debouncedSessionSyncCoroutine);
                    debouncedSessionSyncCoroutine = null;
                }
                SyncWithCloud();
            }
        }

        private IEnumerator DebouncedSessionSyncRoutine()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            debouncedSessionSyncCoroutine = null;
            yield return StartCoroutine(SyncRoutine());
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && CurrentPlayer != null && HasUnsyncedLocalChanges)
            {
                SaveLocalData();
                if (enableCloudSync)
                {
                    SyncWithCloud();
                }
            }
        }

        private string BuildPlayerEndpointUrl()
        {
            string baseUrl = customCloudEndpointUrl.Trim().TrimEnd('/');
            if (baseUrl.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                return baseUrl;
            }
            return $"{baseUrl}/players/{CurrentPlayer.playerId}.json";
        }

        private IEnumerator InitialCloudSyncRoutine()
        {
            if (!string.IsNullOrWhiteSpace(customCloudEndpointUrl))
            {
                bool hadUnsyncedChanges = HasUnsyncedLocalChanges;

                // BƯỚC 1: Tải dữ liệu từ Cloud về trước (GET)
                yield return StartCoroutine(PullFromCloudRoutine(forceOverwrite: false));

                // BƯỚC 2: Chỉ đẩy lên Cloud (PUT) lúc khởi động nếu trên Cloud chưa có hồ sơ hoặc máy có dữ liệu offline chưa kịp đồng bộ
                if (!lastPullFoundCloudRecord || hadUnsyncedChanges)
                {
                    yield return StartCoroutine(SyncRoutine());
                }
            }
            else
            {
                yield return StartCoroutine(SyncRoutine());
            }
        }

        [ContextMenu("Test Pull From Cloud (GET)")]
        public void PullFromCloud()
        {
            StartCoroutine(PullFromCloudRoutine(forceOverwrite: true));
        }

        private IEnumerator PullFromCloudRoutine(bool forceOverwrite)
        {
            lastPullFoundCloudRecord = false;

            if (CurrentPlayer == null)
                LoadLocalData();

            if (string.IsNullOrWhiteSpace(customCloudEndpointUrl) || CurrentPlayer == null)
                yield break;

            SetSyncStatus(SyncStatus.Syncing);
            string targetUrl = BuildPlayerEndpointUrl();

            using (UnityWebRequest req = UnityWebRequest.Get(targetUrl))
            {
                req.timeout = 8;
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    string responseJson = req.downloadHandler.text;
                    if (!string.IsNullOrWhiteSpace(responseJson) && responseJson != "null")
                    {
                        PlayerData cloudData = PlayerData.FromJson(responseJson);
                        if (cloudData != null)
                        {
                            lastPullFoundCloudRecord = true;

                            if (forceOverwrite || !HasUnsyncedLocalChanges)
                            {
                                // Server-Authoritative: Lấy trực tiếp 100% số liệu trên Firebase (kể cả khi sửa giảm điểm hay giảm vàng)
                                if (!string.IsNullOrEmpty(cloudData.playerName))
                                    CurrentPlayer.playerName = cloudData.playerName;

                                CurrentPlayer.highScore = cloudData.highScore;
                                CurrentPlayer.gold = cloudData.gold;
                                CurrentPlayer.eloRating = cloudData.eloRating > 0 ? cloudData.eloRating : CurrentPlayer.eloRating;
                                CurrentPlayer.matchesPlayed = cloudData.matchesPlayed;
                                CurrentPlayer.wins = cloudData.wins;
                                CurrentPlayer.losses = cloudData.losses;
                                CurrentPlayer.winStreak = cloudData.winStreak;
                                if (cloudData.config != null)
                                {
                                    CurrentPlayer.config = cloudData.config;
                                    CurrentPlayer.config.sfxVolume = Mathf.Clamp01(CurrentPlayer.config.sfxVolume);
                                }
                                if (cloudData.savedSession != null)
                                {
                                    CurrentPlayer.savedSession = cloudData.savedSession;
                                }
                                MarkLocalDirty(false);
                            }
                            else
                            {
                                // Trường hợp máy vừa chơi offline chưa kịp đẩy lên mạng: Gộp giữ thành tích cao nhất
                                CurrentPlayer.highScore = Mathf.Max(CurrentPlayer.highScore, cloudData.highScore);
                                
                                if (cloudData.matchesPlayed > CurrentPlayer.matchesPlayed && cloudData.eloRating > 0)
                                {
                                    CurrentPlayer.eloRating = cloudData.eloRating;
                                    CurrentPlayer.winStreak = cloudData.winStreak;
                                    CurrentPlayer.wins = cloudData.wins;
                                    CurrentPlayer.losses = cloudData.losses;
                                    CurrentPlayer.matchesPlayed = cloudData.matchesPlayed;
                                    CurrentPlayer.gold = cloudData.gold;
                                }
                            }

                            SaveLocalData();
                            OnDataLoaded?.Invoke(CurrentPlayer);
                            Debug.Log($"<color=cyan>[CloudDataManager] Đã tải từ Cloud! (Firebase HighScore={cloudData.highScore}, Gold={cloudData.gold}) -> Áp dụng: HighScore={CurrentPlayer.highScore}, Gold={CurrentPlayer.gold}</color>");
                        }
                    }
                    SetSyncStatus(SyncStatus.SyncedSuccess);
                }
                else
                {
                    SetSyncStatus(SyncStatus.SyncFailed);
                    Debug.LogWarning($"[CloudDataManager] Không thể tải dữ liệu từ Cloud ({req.error}). Sẽ dùng dữ liệu cục bộ.");
                }
            }
        }

        [ContextMenu("Test Push To Cloud (PUT)")]
        public void SyncWithCloud()
        {
            StartCoroutine(SyncRoutine());
        }

        // (PUT) Sync local data to cloud
        private IEnumerator SyncRoutine()
        {
            SetSyncStatus(SyncStatus.Syncing);

            if (string.IsNullOrWhiteSpace(customCloudEndpointUrl))
            {
                yield return new WaitForSeconds(0.5f);
                CurrentPlayer.lastSyncTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                MarkLocalDirty(false);
                SaveLocalData();

                SetSyncStatus(SyncStatus.SyncedSuccess);
                Debug.Log($"<color=yellow>[CloudDataManager - SIMULATED] Chưa điền Custom Cloud Endpoint URL. Đã lưu cục bộ: HighScore={CurrentPlayer.highScore}, Gold={CurrentPlayer.gold}</color>");
            }
            else
            {
                string targetUrl = BuildPlayerEndpointUrl();
                string jsonData = CurrentPlayer.ToJson();

                using (UnityWebRequest req = new UnityWebRequest(targetUrl, "PUT"))
                {
                    byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
                    req.uploadHandler = new UploadHandlerRaw(bodyRaw);
                    req.downloadHandler = new DownloadHandlerBuffer();
                    req.SetRequestHeader("Content-Type", "application/json");
                    req.timeout = 8;

                    yield return req.SendWebRequest();

                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        MarkLocalDirty(false);
                        SaveLocalData();
                        SetSyncStatus(SyncStatus.SyncedSuccess);
                    }
                    else
                    {
                        SetSyncStatus(SyncStatus.SyncFailed);
                    }
                }
            }
        }

        private void SetSyncStatus(SyncStatus status)
        {
            CurrentSyncStatus = status;
            OnSyncStatusChanged?.Invoke(status);
        }
    }
}
