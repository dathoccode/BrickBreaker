using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace BlockClash.Multiplayer
{
    public class BattleNetworkMessenger : MonoBehaviour
    {
        private const string MsgProfile = "BC_Profile";
        private const string MsgBoard = "BC_Board";
        private const string MsgGarbage = "BC_Garbage";
        private const string MsgBoardLocked = "BC_Locked";
        private const string MsgDefeated = "BC_Defeated";

        [Header("Required Network Reference")]
        [SerializeField] private NetworkManager networkManager;

        public event Action<string, int, bool> OnOpponentProfileReceived;
        public event Action<ulong, int> OnOpponentBoardUpdated;
        public event Action<int> OnOpponentGarbageAttackReceived;
        public event Action<int> OnOpponentBoardLockedReceived;
        public event Action OnOpponentDefeatedReceived;
        public event Action OnBothPlayersReady;
        public event Action OnOpponentDisconnected;

        private bool callbacksBound;
        private bool handlersRegistered;

        public bool IsOpponentConnected
        {
            get
            {
                if (networkManager == null || !networkManager.IsListening)
                    return false;

                EnsureHandlersRegistered();

                if (networkManager.IsServer)
                    return networkManager.ConnectedClientsIds.Count >= 2;

                return networkManager.IsConnectedClient;
            }
        }

        private void Awake()
        {
            if (networkManager == null)
            {
                Debug.LogWarning($"[{nameof(BattleNetworkMessenger)}] Thiếu reference 'networkManager' trên {name}!", this);
            }
        }

        private void OnEnable()
        {
            BindNetworkCallbacks();
        }

        private void OnDisable()
        {
            UnbindNetworkCallbacks();
        }

        private void OnDestroy()
        {
            UnbindNetworkCallbacks();
        }

        public void BindNetworkCallbacks()
        {
            if (callbacksBound || networkManager == null) return;

            networkManager.OnClientConnectedCallback += HandleClientConnected;
            networkManager.OnClientDisconnectCallback += HandleClientDisconnected;
            callbacksBound = true;
            handlersRegistered = false;
        }

        public void UnbindNetworkCallbacks()
        {
            if (!callbacksBound || networkManager == null) return;

            UnregisterMessageHandlers();
            networkManager.OnClientConnectedCallback -= HandleClientConnected;
            networkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
            callbacksBound = false;
        }

        private void EnsureHandlersRegistered()
        {
            if (handlersRegistered || networkManager == null || networkManager.CustomMessagingManager == null)
                return;

            CustomMessagingManager msgMgr = networkManager.CustomMessagingManager;
            msgMgr.RegisterNamedMessageHandler(MsgProfile, ReceiveProfileMessage);
            msgMgr.RegisterNamedMessageHandler(MsgBoard, ReceiveBoardMessage);
            msgMgr.RegisterNamedMessageHandler(MsgGarbage, ReceiveGarbageMessage);
            msgMgr.RegisterNamedMessageHandler(MsgBoardLocked, ReceiveBoardLockedMessage);
            msgMgr.RegisterNamedMessageHandler(MsgDefeated, ReceiveDefeatedMessage);
            handlersRegistered = true;
        }

        private void UnregisterMessageHandlers()
        {
            if (!handlersRegistered || networkManager == null || networkManager.CustomMessagingManager == null)
            {
                handlersRegistered = false;
                return;
            }

            CustomMessagingManager msgMgr = networkManager.CustomMessagingManager;
            msgMgr.UnregisterNamedMessageHandler(MsgProfile);
            msgMgr.UnregisterNamedMessageHandler(MsgBoard);
            msgMgr.UnregisterNamedMessageHandler(MsgGarbage);
            msgMgr.UnregisterNamedMessageHandler(MsgBoardLocked);
            msgMgr.UnregisterNamedMessageHandler(MsgDefeated);
            handlersRegistered = false;
        }

        private void HandleClientConnected(ulong clientId)
        {
            if (networkManager == null) return;

            EnsureHandlersRegistered();

            if (networkManager.IsServer && clientId != networkManager.LocalClientId)
            {
                OnBothPlayersReady?.Invoke();
            }
            else if (networkManager.IsClient && !networkManager.IsServer && clientId == networkManager.LocalClientId)
            {
                OnBothPlayersReady?.Invoke();
            }
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            if (networkManager == null) return;

            if (clientId != networkManager.LocalClientId || !networkManager.IsServer)
            {
                OnOpponentDisconnected?.Invoke();
            }
        }

        private bool TryGetOpponentClientId(out ulong targetClientId)
        {
            targetClientId = 0UL;
            if (!IsOpponentConnected || networkManager.CustomMessagingManager == null)
                return false;

            if (networkManager.IsServer)
            {
                var connectedIds = networkManager.ConnectedClientsIds;
                for (int i = 0; i < connectedIds.Count; i++)
                {
                    if (connectedIds[i] != networkManager.LocalClientId)
                    {
                        targetClientId = connectedIds[i];
                        return true;
                    }
                }
                return false;
            }

            targetClientId = NetworkManager.ServerClientId;
            return true;
        }

        public void SendLocalProfile(string playerName, int elo, bool isReply = false)
        {
            if (!TryGetOpponentClientId(out ulong targetId)) return;

            FixedString64Bytes safeName = new FixedString64Bytes(
                string.IsNullOrWhiteSpace(playerName) ? "Player" : playerName.Trim()
            );
            byte replyFlag = isReply ? (byte)1 : (byte)0;

            using FastBufferWriter writer = new FastBufferWriter(128, Allocator.Temp);
            writer.WriteValueSafe(in safeName);
            writer.WriteValueSafe(in elo);
            writer.WriteValueSafe(in replyFlag);
            networkManager.CustomMessagingManager.SendNamedMessage(MsgProfile, targetId, writer, NetworkDelivery.ReliableSequenced);
        }

        public void SendBoardAndScore(ulong boardBitmask, int currentScore)
        {
            if (!TryGetOpponentClientId(out ulong targetId)) return;

            using FastBufferWriter writer = new FastBufferWriter(32, Allocator.Temp);
            writer.WriteValueSafe(in boardBitmask);
            writer.WriteValueSafe(in currentScore);
            networkManager.CustomMessagingManager.SendNamedMessage(MsgBoard, targetId, writer, NetworkDelivery.ReliableSequenced);
        }

        public void SendGarbageAttack(int garbageCount)
        {
            if (garbageCount <= 0 || !TryGetOpponentClientId(out ulong targetId)) return;

            using FastBufferWriter writer = new FastBufferWriter(16, Allocator.Temp);
            writer.WriteValueSafe(in garbageCount);
            networkManager.CustomMessagingManager.SendNamedMessage(MsgGarbage, targetId, writer, NetworkDelivery.ReliableSequenced);
        }

        public void SendBoardLocked(int lockedScore)
        {
            if (!TryGetOpponentClientId(out ulong targetId)) return;

            using FastBufferWriter writer = new FastBufferWriter(16, Allocator.Temp);
            writer.WriteValueSafe(in lockedScore);
            networkManager.CustomMessagingManager.SendNamedMessage(MsgBoardLocked, targetId, writer, NetworkDelivery.ReliableSequenced);
        }

        public void SendDefeated()
        {
            if (!TryGetOpponentClientId(out ulong targetId)) return;

            byte defeatedFlag = 1;
            using FastBufferWriter writer = new FastBufferWriter(8, Allocator.Temp);
            writer.WriteValueSafe(in defeatedFlag);
            networkManager.CustomMessagingManager.SendNamedMessage(MsgDefeated, targetId, writer, NetworkDelivery.ReliableSequenced);
        }

        private void ReceiveProfileMessage(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out FixedString64Bytes playerName);
            reader.ReadValueSafe(out int elo);
            byte replyFlag = 0;
            if (reader.TryBeginReadValue(in replyFlag))
            {
                reader.ReadValue(out replyFlag);
            }
            OnOpponentProfileReceived?.Invoke(playerName.ToString(), elo, replyFlag == 1);
        }

        private void ReceiveBoardMessage(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out ulong boardBitmask);
            reader.ReadValueSafe(out int currentScore);
            OnOpponentBoardUpdated?.Invoke(boardBitmask, currentScore);
        }

        private void ReceiveGarbageMessage(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out int garbageCount);
            OnOpponentGarbageAttackReceived?.Invoke(garbageCount);
        }

        private void ReceiveBoardLockedMessage(ulong senderClientId, FastBufferReader reader)
        {
            reader.ReadValueSafe(out int lockedScore);
            OnOpponentBoardLockedReceived?.Invoke(lockedScore);
        }

        private void ReceiveDefeatedMessage(ulong senderClientId, FastBufferReader reader)
        {
            OnOpponentDefeatedReceived?.Invoke();
        }
    }
}
