using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace BlockClash.Multiplayer
{
    public class UgsMatchmakingService : MonoBehaviour
    {
        private const string RelayJoinCodeKey = "RelayJoinCode";
        private const int MaxPlayers = 2;

        [Header("Required Network References")]
        [SerializeField] private NetworkManager networkManager;
        [SerializeField] private UnityTransport unityTransport;

        private static readonly HashSet<string> deadLobbyIds = new HashSet<string>();

        private Lobby currentLobby;
        private Coroutine heartbeatCoroutine;
        private bool isBusy;

        public bool IsHostingWaitingForOpponent =>
            currentLobby != null &&
            networkManager != null &&
            networkManager.IsListening &&
            networkManager.IsServer &&
            networkManager.ConnectedClientsIds.Count < 2;

        private void Awake()
        {
            if (!ValidateReferences()) return;

            // Netcode tự động gọi DontDestroyOnLoad trên NetworkManager.
            // Nếu có instance cũ từ lần load scene trước còn tồn tại, hủy bản cũ và đặt bản của scene hiện tại làm Singleton.
            if (NetworkManager.Singleton != null && NetworkManager.Singleton != networkManager)
            {
                NetworkManager oldManager = NetworkManager.Singleton;
                if (oldManager.IsListening)
                {
                    oldManager.Shutdown();
                }
                Destroy(oldManager.gameObject);
            }

            if (NetworkManager.Singleton != networkManager)
            {
                networkManager.SetSingleton();
            }
        }

        private void OnDestroy()
        {
            if (networkManager != null)
            {
                if (networkManager.IsListening)
                {
                    networkManager.Shutdown();
                }
                Destroy(networkManager.gameObject);
            }

            _ = LeaveLobbyOnlyAsync();
        }

        private bool ValidateReferences()
        {
            bool isValid = true;

            if (networkManager == null)
            {
                Debug.LogWarning($"[{nameof(UgsMatchmakingService)}] Thiếu reference 'networkManager' trên {name}!", this);
                isValid = false;
            }

            if (unityTransport == null)
            {
                Debug.LogWarning($"[{nameof(UgsMatchmakingService)}] Thiếu reference 'unityTransport' trên {name}!", this);
                isValid = false;
            }

            return isValid;
        }

        public async Task<bool> StartMatchmakingAsync(string profileTag = "")
        {
            if (!ValidateReferences() || isBusy) return false;
            isBusy = true;

            try
            {
                await InitializeAndSignInAsync(profileTag);
                if (this == null || !isActiveAndEnabled)
                {
                    isBusy = false;
                    return false;
                }

                // Bước 0: Xóa toàn bộ phòng cũ (zombie lobbies) của chính mình còn sót lại từ lần bấm Play trước
                await PurgeOwnStaleLobbiesAsync();
                if (this == null || !isActiveAndEnabled)
                {
                    isBusy = false;
                    return false;
                }

                // Bước 1: Tìm phòng mới nhất đang mở và xác thực kết nối Relay thực tế
                bool joinedExisting = await TryJoinNewestActiveLobbyAsync(respectTieBreaker: false);
                if (joinedExisting)
                {
                    isBusy = false;
                    return true;
                }

                if (this == null || !isActiveAndEnabled)
                {
                    isBusy = false;
                    return false;
                }

                // Bước 2: Nếu chưa có phòng sống nào, tạo Relay + Lobby mới và làm Host
                bool createdHost = await CreateRelayAndLobbyAsHostAsync();
                isBusy = false;
                return createdHost;
            }
            catch (Exception ex)
            {
                if (this != null)
                {
                    Debug.LogWarning($"[{nameof(UgsMatchmakingService)}] Lỗi khi ghép trận UGS: {ex.Message}", this);
                }
                isBusy = false;
                return false;
            }
        }

        /// <summary>
        /// Xử lý trường hợp cả 2 máy cùng bấm Play cùng 1 giây và cả 2 đều tự tạo phòng làm Host.
        /// Máy có PlayerId nhỏ hơn (theo thứ tự từ điển) sẽ tự hủy phòng trống của mình và chuyển sang làm Client vào phòng của máy kia.
        /// </summary>
        public async Task<bool> TryResolveHostCollisionAsync()
        {
            if (isBusy || !IsHostingWaitingForOpponent || this == null || !isActiveAndEnabled)
                return false;

            isBusy = true;
            try
            {
                bool switched = await TryJoinNewestActiveLobbyAsync(respectTieBreaker: true);
                isBusy = false;
                return switched;
            }
            catch (Exception)
            {
                isBusy = false;
                return false;
            }
        }

        private async Task InitializeAndSignInAsync(string profileTag)
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                InitializationOptions options = new InitializationOptions();

                // Tự động tạo Profile theo Process ID nếu không truyền vào, giúp mở 2 cửa sổ trên cùng 1 máy tính không bao giờ bị trùng PlayerId
                string effectiveProfile = string.IsNullOrWhiteSpace(profileTag)
                    ? $"P_{System.Diagnostics.Process.GetCurrentProcess().Id}"
                    : profileTag.Trim();

                options.SetProfile(effectiveProfile);
                await UnityServices.InitializeAsync(options);
            }

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
                Debug.Log($"[UGS] Đã đăng nhập Anonymous! PlayerId: {AuthenticationService.Instance.PlayerId}");
            }
        }

        private async Task PurgeOwnStaleLobbiesAsync()
        {
            if (AuthenticationService.Instance == null || !AuthenticationService.Instance.IsSignedIn)
                return;

            string myPlayerId = AuthenticationService.Instance.PlayerId;

            try
            {
                List<string> joinedIds = await LobbyService.Instance.GetJoinedLobbiesAsync();
                if (joinedIds == null || joinedIds.Count == 0) return;

                for (int i = 0; i < joinedIds.Count; i++)
                {
                    string staleLobbyId = joinedIds[i];
                    if (string.IsNullOrWhiteSpace(staleLobbyId)) continue;

                    try
                    {
                        await LobbyService.Instance.DeleteLobbyAsync(staleLobbyId);
                        deadLobbyIds.Add(staleLobbyId);
                        Debug.Log($"[UGS] Đã dọn phòng cũ còn sót lại: {staleLobbyId}");
                    }
                    catch (Exception)
                    {
                        try
                        {
                            await LobbyService.Instance.RemovePlayerAsync(staleLobbyId, myPlayerId);
                        }
                        catch (Exception)
                        {
                            // Bỏ qua nếu phòng đã đóng
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Bỏ qua nếu không truy vấn được danh sách phòng cũ
            }
        }

        private async Task<bool> TryJoinNewestActiveLobbyAsync(bool respectTieBreaker)
        {
            if (AuthenticationService.Instance == null || !AuthenticationService.Instance.IsSignedIn)
                return false;

            string myPlayerId = AuthenticationService.Instance.PlayerId;
            string myCurrentLobbyId = currentLobby != null ? currentLobby.Id : string.Empty;

            try
            {
                QueryLobbiesOptions queryOptions = new QueryLobbiesOptions
                {
                    Count = 10,
                    Filters = new List<QueryFilter>
                    {
                        new QueryFilter(QueryFilter.FieldOptions.AvailableSlots, "0", QueryFilter.OpOptions.GT)
                    },
                    Order = new List<QueryOrder>
                    {
                        new QueryOrder(asc: false, QueryOrder.FieldOptions.Created)
                    }
                };

                QueryResponse response = await LobbyService.Instance.QueryLobbiesAsync(queryOptions);
                if (this == null || !isActiveAndEnabled || response == null || response.Results == null || response.Results.Count == 0)
                    return false;

                for (int i = 0; i < response.Results.Count; i++)
                {
                    Lobby candidate = response.Results[i];
                    if (candidate == null || string.IsNullOrWhiteSpace(candidate.Id))
                        continue;

                    if (candidate.Id == myCurrentLobbyId || deadLobbyIds.Contains(candidate.Id))
                        continue;

                    if (candidate.HostId == myPlayerId)
                    {
                        // Phòng ma của chính mình từ phiên trước -> xóa luôn
                        deadLobbyIds.Add(candidate.Id);
                        try { await LobbyService.Instance.DeleteLobbyAsync(candidate.Id); } catch (Exception) { }
                        continue;
                    }

                    if (respectTieBreaker && string.CompareOrdinal(myPlayerId, candidate.HostId) > 0)
                    {
                        // Khi cả 2 cùng đang làm Host, chỉ máy có PlayerId nhỏ hơn mới hủy phòng để nhảy sang làm Client
                        continue;
                    }

                    // Nếu mình đang làm Host của một phòng trống và quyết định nhảy sang phòng của đối thủ
                    if (currentLobby != null)
                    {
                        await LeaveAndCleanupAsync();
                        if (this == null || !isActiveAndEnabled) return false;
                    }

                    try
                    {
                        Lobby joinedLobby = await LobbyService.Instance.JoinLobbyByIdAsync(candidate.Id);
                        if (this == null || !isActiveAndEnabled)
                        {
                            if (joinedLobby != null)
                            {
                                try { await LobbyService.Instance.RemovePlayerAsync(joinedLobby.Id, myPlayerId); } catch (Exception) { }
                            }
                            return false;
                        }

                        currentLobby = joinedLobby;
                        if (currentLobby == null ||
                            currentLobby.Data == null ||
                            !currentLobby.Data.TryGetValue(RelayJoinCodeKey, out DataObject joinCodeObj) ||
                            string.IsNullOrWhiteSpace(joinCodeObj.Value))
                        {
                            deadLobbyIds.Add(candidate.Id);
                            await LeaveLobbyOnlyAsync();
                            continue;
                        }

                        string joinCode = joinCodeObj.Value;
                        JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);
                        if (this == null || !isActiveAndEnabled || unityTransport == null || networkManager == null)
                        {
                            await LeaveLobbyOnlyAsync();
                            return false;
                        }

                        unityTransport.SetRelayServerData(AllocationUtils.ToRelayServerData(joinAllocation, "dtls"));

                        if (networkManager.IsListening)
                        {
                            networkManager.Shutdown();
                        }

                        bool started = networkManager.StartClient();
                        if (!started)
                        {
                            deadLobbyIds.Add(candidate.Id);
                            await LeaveLobbyOnlyAsync();
                            continue;
                        }

                        Debug.Log($"<color=cyan>[UGS] Đã vào phòng Lobby ({candidate.Id})! Đang kết nối Relay tới Host (JoinCode={joinCode})...</color>");

                        // Đợi tối đa 3.5 giây để xác thực Host trong phòng này còn sống thực sự trên Relay
                        float verifyElapsed = 0f;
                        while (verifyElapsed < 3.5f)
                        {
                            if (this == null || !isActiveAndEnabled || networkManager == null || !networkManager.IsListening)
                                return false;

                            if (networkManager.IsConnectedClient)
                            {
                                Debug.Log($"<color=cyan>[UGS] Kết nối Relay tới Host thành công! (JoinCode={joinCode})</color>");
                                return true;
                            }

                            await Task.Delay(100);
                            verifyElapsed += 0.1f;
                        }

                        // Quá 3.5s mà Host không phản hồi -> Đây là phòng ma (Zombie Lobby) từ lần chạy trước!
                        Debug.LogWarning($"[UGS] Phòng {candidate.Id} (JoinCode={joinCode}) không phản hồi (Host đã thoát). Đánh dấu bỏ qua và tìm phòng khác!");
                        deadLobbyIds.Add(candidate.Id);
                        if (networkManager != null && networkManager.IsListening)
                        {
                            networkManager.Shutdown();
                        }
                        await LeaveLobbyOnlyAsync();
                    }
                    catch (Exception)
                    {
                        deadLobbyIds.Add(candidate.Id);
                        await LeaveLobbyOnlyAsync();
                    }
                }

                return false;
            }
            catch (LobbyServiceException)
            {
                return false;
            }
        }

        private async Task<bool> CreateRelayAndLobbyAsHostAsync()
        {
            if (this == null || !isActiveAndEnabled || unityTransport == null || networkManager == null)
                return false;

            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(MaxPlayers - 1);
            if (this == null || !isActiveAndEnabled) return false;

            string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            if (this == null || !isActiveAndEnabled) return false;

            CreateLobbyOptions lobbyOptions = new CreateLobbyOptions
            {
                IsPrivate = false,
                Data = new Dictionary<string, DataObject>
                {
                    {
                        RelayJoinCodeKey,
                        new DataObject(DataObject.VisibilityOptions.Member, joinCode)
                    }
                }
            };

            string lobbyName = $"BlockClash_{UnityEngine.Random.Range(1000, 9999)}";
            Lobby createdLobby = await LobbyService.Instance.CreateLobbyAsync(lobbyName, MaxPlayers, lobbyOptions);

            // Nếu người chơi đã thoát scene trong lúc đang chờ HTTP tạo Lobby, xóa ngay Lobby vừa tạo để không thành phòng ma
            if (this == null || !isActiveAndEnabled || unityTransport == null || networkManager == null)
            {
                if (createdLobby != null)
                {
                    try { await LobbyService.Instance.DeleteLobbyAsync(createdLobby.Id); } catch (Exception) { }
                }
                return false;
            }

            currentLobby = createdLobby;

            if (heartbeatCoroutine != null) StopCoroutine(heartbeatCoroutine);
            heartbeatCoroutine = StartCoroutine(LobbyHeartbeatRoutine(currentLobby.Id));

            unityTransport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, "dtls"));

            if (networkManager.IsListening)
            {
                networkManager.Shutdown();
            }

            bool started = networkManager.StartHost();
            Debug.Log($"<color=cyan>[UGS] Đã tạo phòng chờ mới! Đang làm Host (JoinCode={joinCode}, Started={started})</color>");
            return started;
        }

        private IEnumerator LobbyHeartbeatRoutine(string lobbyId)
        {
            WaitForSecondsRealtime wait = new WaitForSecondsRealtime(15f);
            while (currentLobby != null && currentLobby.Id == lobbyId)
            {
                LobbyService.Instance.SendHeartbeatPingAsync(lobbyId);
                yield return wait;
            }
        }

        public async Task LeaveAndCleanupAsync()
        {
            if (heartbeatCoroutine != null)
            {
                StopCoroutine(heartbeatCoroutine);
                heartbeatCoroutine = null;
            }

            await LeaveLobbyOnlyAsync();

            if (networkManager != null && networkManager.IsListening)
            {
                networkManager.Shutdown();
            }
        }

        private async Task LeaveLobbyOnlyAsync()
        {
            if (currentLobby == null) return;

            string lobbyId = currentLobby.Id;
            string hostId = currentLobby.HostId;
            currentLobby = null;

            try
            {
                if (AuthenticationService.Instance != null &&
                    AuthenticationService.Instance.IsSignedIn)
                {
                    if (hostId == AuthenticationService.Instance.PlayerId)
                    {
                        await LobbyService.Instance.DeleteLobbyAsync(lobbyId);
                    }
                    else
                    {
                        await LobbyService.Instance.RemovePlayerAsync(lobbyId, AuthenticationService.Instance.PlayerId);
                    }
                }
            }
            catch (Exception)
            {
                // Bỏ qua nếu Lobby đã tự đóng trước đó
            }
        }
    }
}
