using System;
using System.Collections.Generic;
using UnityEngine;
using BlockClash.Manager;
using BlockClash.Cloud;
using BlockClash.Score;
using BlockClash.Multiplayer;

namespace BlockClash.Shapes
{
    public class ShapeSpawner : MonoBehaviour
    {
        public static ShapeSpawner Instance { get; private set; }

        public const int SlotCount = 3;

        [Header("UI Spawn Panel & Slots")]
        [SerializeField] private RectTransform spawnPanel;
        [SerializeField] private RectTransform[] slotTransforms = new RectTransform[SlotCount];

        [Header("Visual Resources")]
        [SerializeField] private Sprite defaultBlockSprite;

        // shape currently spawned in each slot
        private readonly DraggableShape[] currentShapes = new DraggableShape[SlotCount];
        // pooled shapes for each slot to avoid frequent instantiation (Object pooling)
        private readonly DraggableShape[] pooledSlotShapes = new DraggableShape[SlotCount];
        private readonly List<ShapeDefinition> shapePool = new List<ShapeDefinition>();
        private readonly ShapeDefinition[] pendingBatchDefs = new ShapeDefinition[SlotCount];

        private bool hasUsedRevive = false;
        private bool hasRestoredSession = false;
        private bool hasPlacedMoveInSession = false;

        public bool HasUsedRevive => hasUsedRevive;
        public bool CanUseRevive => !hasUsedRevive;

        public event Action OnGameOver;
        public event Action<int> OnShapePlacedSuccess;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            shapePool.AddRange(DefaultShapes.Presets);

            if (spawnPanel == null)
            {
                Debug.LogWarning($"[{nameof(ShapeSpawner)}] Thiếu reference 'spawnPanel' trên {name}!", this);
            }

            if (defaultBlockSprite == null)
            {
                Debug.LogWarning($"[{nameof(ShapeSpawner)}] Thiếu reference 'defaultBlockSprite' trên {name}!", this);
            }

            if (slotTransforms == null || slotTransforms.Length != SlotCount)
            {
                Debug.LogWarning($"[{nameof(ShapeSpawner)}] Mảng 'slotTransforms' trên {name} chưa được gán đủ {SlotCount} slot!", this);
            }
            else
            {
                for (int i = 0; i < slotTransforms.Length; i++)
                {
                    if (slotTransforms[i] == null)
                    {
                        Debug.LogWarning($"[{nameof(ShapeSpawner)}] Thiếu reference tại 'slotTransforms[{i}]' trên {name}!", this);
                    }
                }
            }
        }

        private void Start()
        {
            if (CloudDataManager.Instance != null)
            {
                CloudDataManager.Instance.OnDataLoaded += HandleCloudDataLoaded;
            }

            if (IsSoloMode() && TryRestoreSavedSession())
            {
                return;
            }

            hasUsedRevive = false;
            SpawnThreeShapes();
        }

        private void OnDestroy()
        {
            if (CloudDataManager.Instance != null)
            {
                CloudDataManager.Instance.OnDataLoaded -= HandleCloudDataLoaded;
            }
        }

        private bool IsSoloMode()
        {
            return MultiplayerBattleManager.Instance == null ||
                   MultiplayerBattleManager.Instance.CurrentMatchMode == MatchMode.Solo;
        }

        private void HandleCloudDataLoaded(PlayerData player)
        {
            if (!hasRestoredSession && !hasPlacedMoveInSession && IsSoloMode())
            {
                TryRestoreSavedSession();
            }
        }

        public void SpawnThreeShapes()
        {
            if (shapePool.Count == 0) return;

            bool hasAtLeastOnePlaceable = false;

            for (int i = 0; i < SlotCount; i++)
            {
                ShapeDefinition randomDef = shapePool[UnityEngine.Random.Range(0, shapePool.Count)];
                pendingBatchDefs[i] = randomDef;

                if (!hasAtLeastOnePlaceable && CanShapeFitOnBoard(randomDef))
                {
                    hasAtLeastOnePlaceable = true;
                }
            }

            // Nếu cả 3 khối ngẫu nhiên đều không đặt vừa bàn cờ hiện tại,
            // thay thế ngẫu nhiên 1 slot bằng các khối chưa từng được thử trong lượt này cho đến khi tìm được khối đặt vừa
            if (!hasAtLeastOnePlaceable)
            {
                ShapeDefinition placeableDef = GetRandomUntriedPlaceableShape();
                if (placeableDef != null)
                {
                    int targetSlot = UnityEngine.Random.Range(0, SlotCount);
                    pendingBatchDefs[targetSlot] = placeableDef;
                }
            }

            for (int i = 0; i < SlotCount; i++)
            {
                SpawnShapeAtSlot(i, pendingBatchDefs[i]);
                pendingBatchDefs[i] = null;
            }

            CheckGameOver();
        }

        private ShapeDefinition GetRandomUntriedPlaceableShape()
        {
            int remaining = shapePool.Count;

            // Loại trừ trước 3 khối vừa bốc ở lượt này nhưng không đặt vừa (đẩy về cuối danh sách)
            for (int i = 0; i < SlotCount; i++)
            {
                ShapeDefinition triedDef = pendingBatchDefs[i];
                if (triedDef == null) continue;

                for (int j = 0; j < remaining; j++)
                {
                    if (shapePool[j] == triedDef)
                    {
                        remaining--;
                        shapePool[j] = shapePool[remaining];
                        shapePool[remaining] = triedDef;
                        break;
                    }
                }
            }

            // Bốc ngẫu nhiên không hoàn lại (Partial Fisher-Yates) từ các khối chưa thử và thoát sớm ngay khi có 1 khối đặt vừa
            while (remaining > 0)
            {
                int pickIndex = UnityEngine.Random.Range(0, remaining);
                ShapeDefinition candidate = shapePool[pickIndex];

                remaining--;
                shapePool[pickIndex] = shapePool[remaining];
                shapePool[remaining] = candidate;

                if (CanShapeFitOnBoard(candidate))
                {
                    return candidate;
                }
            }

            return null;
        }

        private bool CanShapeFitOnBoard(ShapeDefinition def)
        {
            if (def == null || def.offsets == null) return false;
            if (GridManager.Instance == null) return true;

            Vector2Int[] offsets = def.offsets;
            for (int x = 0; x < GridManager.Width; x++)
            {
                for (int y = 0; y < GridManager.Height; y++)
                {
                    if (GridManager.Instance.CanPlaceShape(offsets, x, y))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void SpawnShapeAtSlot(int slotIndex, ShapeDefinition specificDef = null)
        {
            if (shapePool.Count == 0 || slotTransforms == null || slotIndex >= slotTransforms.Length) return;

            RectTransform slotRect = slotTransforms[slotIndex];

            if (slotRect == null) return;

            ShapeDefinition chosenDef = specificDef;
            if (chosenDef == null)
            {
                int randIndex = UnityEngine.Random.Range(0, shapePool.Count);
                chosenDef = shapePool[randIndex];
            }

            DraggableShape draggable = pooledSlotShapes[slotIndex];
            if (draggable == null)
            {
                GameObject shapeObj = new GameObject($"Shape_Slot_{slotIndex}", typeof(RectTransform));
                shapeObj.transform.SetParent(slotRect, false);

                draggable = shapeObj.AddComponent<DraggableShape>();
                draggable.OnShapePlaced += HandleShapePlaced;
                pooledSlotShapes[slotIndex] = draggable;
            }
            else
            {
                if (draggable.transform.parent != slotRect)
                {
                    draggable.transform.SetParent(slotRect, false);
                }
                draggable.gameObject.SetActive(true);
            }

            draggable.Init(chosenDef, slotIndex, slotRect, defaultBlockSprite);
            currentShapes[slotIndex] = draggable;
        }

        private void HandleShapePlaced(DraggableShape shape)
        {
            hasPlacedMoveInSession = true;
            int index = shape.SlotIndex;
            if (index >= 0 && index < SlotCount)
            {
                currentShapes[index] = null;
            }

            OnShapePlacedSuccess?.Invoke(index);

            if (AreAllSlotsEmpty())
            {
                SpawnThreeShapes();
            }
            else
            {
                CheckGameOver();
            }

            if (IsSoloMode() && HasAnyValidMoveForCurrentShapes())
            {
                SaveCurrentSessionState(syncImmediate: false);
            }
        }

        public bool AreAllSlotsEmpty()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (currentShapes[i] != null) return false;
            }
            return true;
        }

        private bool HasAnyValidMoveForCurrentShapes()
        {
            if (GridManager.Instance == null) return true;

            for (int i = 0; i < SlotCount; i++)
            {
                if (currentShapes[i] == null) continue;

                if (CanShapeFitOnBoard(currentShapes[i].Definition))
                {
                    return true;
                }
            }

            return false;
        }

        public void CheckGameOver()
        {
            if (GridManager.Instance == null) return;

            if (!HasAnyValidMoveForCurrentShapes())
            {
                if (IsSoloMode() && CloudDataManager.Instance != null)
                {
                    CloudDataManager.Instance.ClearSavedSession(syncImmediate: true);
                }

                Debug.Log("<color=red>GAME OVER! Không còn vị trí nào vừa với các khối còn lại.</color>");
                OnGameOver?.Invoke();
            }
        }

        public void ReviveWithCenterClear()
        {
            if (hasUsedRevive) return;

            hasUsedRevive = true;

            if (GridManager.Instance != null)
            {
                GridManager.Instance.ClearCenterArea(4, 4);
            }

            RerollAllShapes();

            if (IsSoloMode())
            {
                SaveCurrentSessionState(syncImmediate: true);
            }
        }

        public void RerollAllShapes()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (currentShapes[i] != null)
                {
                    currentShapes[i].gameObject.SetActive(false);
                    currentShapes[i] = null;
                }
            }

            SpawnThreeShapes();
        }

        public void ResetGame()
        {
            hasUsedRevive = false;
            hasPlacedMoveInSession = false;

            for (int i = 0; i < SlotCount; i++)
            {
                if (currentShapes[i] != null)
                {
                    currentShapes[i].gameObject.SetActive(false);
                    currentShapes[i] = null;
                }
            }

            if (IsSoloMode() && CloudDataManager.Instance != null)
            {
                CloudDataManager.Instance.ClearSavedSession(syncImmediate: true);
            }

            SpawnThreeShapes();
        }

        public void SaveCurrentSessionState(bool syncImmediate)
        {
            if (!IsSoloMode() || CloudDataManager.Instance == null || GridManager.Instance == null)
            {
                return;
            }

            SavedSessionData session = new SavedSessionData
            {
                hasActiveSession = true,
                currentScore = ScoreManager.Instance != null ? ScoreManager.Instance.CurrentScore : 0,
                currentStreak = ScoreManager.Instance != null ? ScoreManager.Instance.CurrentStreak : 0,
                hasUsedRevive = hasUsedRevive,
                cellColorHexes = GridManager.Instance.ExportGridColorsHex(),
                slotShapeNames = new string[SlotCount]
            };

            for (int i = 0; i < SlotCount; i++)
            {
                session.slotShapeNames[i] = currentShapes[i] != null && currentShapes[i].Definition != null
                    ? currentShapes[i].Definition.shapeName
                    : string.Empty;
            }

            CloudDataManager.Instance.SaveSessionState(session, syncImmediate);
        }

        public bool TryRestoreSavedSession()
        {
            if (CloudDataManager.Instance == null ||
                CloudDataManager.Instance.CurrentPlayer == null ||
                CloudDataManager.Instance.CurrentPlayer.savedSession == null ||
                !CloudDataManager.Instance.CurrentPlayer.savedSession.hasActiveSession)
            {
                return false;
            }

            SavedSessionData session = CloudDataManager.Instance.CurrentPlayer.savedSession;
            if (session.cellColorHexes == null || session.cellColorHexes.Length < GridManager.Width * GridManager.Height)
            {
                return false;
            }

            hasRestoredSession = true;
            hasUsedRevive = session.hasUsedRevive;

            if (GridManager.Instance != null)
            {
                GridManager.Instance.RestoreGridFromColorsHex(session.cellColorHexes, defaultBlockSprite);
            }

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.RestoreScoreState(session.currentScore, session.currentStreak);
            }

            for (int i = 0; i < SlotCount; i++)
            {
                if (currentShapes[i] != null)
                {
                    currentShapes[i].gameObject.SetActive(false);
                    currentShapes[i] = null;
                }
            }

            bool restoredAnySlot = false;
            if (session.slotShapeNames != null)
            {
                for (int i = 0; i < SlotCount && i < session.slotShapeNames.Length; i++)
                {
                    string shapeName = session.slotShapeNames[i];
                    if (string.IsNullOrEmpty(shapeName)) continue;

                    ShapeDefinition def = FindShapeDefinitionByName(shapeName);
                    if (def != null)
                    {
                        SpawnShapeAtSlot(i, def);
                        restoredAnySlot = true;
                    }
                }
            }

            if (!restoredAnySlot || AreAllSlotsEmpty())
            {
                SpawnThreeShapes();
            }
            else
            {
                CheckGameOver();
            }

            Debug.Log($"<color=cyan>[ShapeSpawner] Đã khôi phục ván chơi trước đó! (Score={session.currentScore}, ReviveUsed={hasUsedRevive})</color>");
            return true;
        }

        private ShapeDefinition FindShapeDefinitionByName(string shapeName)
        {
            for (int i = 0; i < shapePool.Count; i++)
            {
                if (string.Equals(shapePool[i].shapeName, shapeName, StringComparison.Ordinal))
                {
                    return shapePool[i];
                }
            }
            return null;
        }
    }
}
