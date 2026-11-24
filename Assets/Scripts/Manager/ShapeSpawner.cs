using System;
using System.Collections.Generic;
using UnityEngine;
using BlockClash.Manager;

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

            if (slotTransforms == null || slotTransforms.Length != SlotCount || slotTransforms[0] == null)
            {
                Debug.LogError( transform.name + ": Slot transforms are not properly assigned.");
            }
        }

        private void Start()
        {
            SpawnThreeShapes();
        }

        public void SpawnThreeShapes()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (currentShapes[i] == null)
                {
                    SpawnShapeAtSlot(i);
                }
            }

            CheckGameOver();
        }

        private void SpawnShapeAtSlot(int slotIndex)
        {
            if (shapePool.Count == 0 || slotTransforms == null || slotIndex >= slotTransforms.Length) return;

            RectTransform slotRect = slotTransforms[slotIndex];

            if (slotRect == null) return;

            int randIndex = UnityEngine.Random.Range(0, shapePool.Count);
            ShapeDefinition chosenDef = shapePool[randIndex];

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
        }

        public bool AreAllSlotsEmpty()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (currentShapes[i] != null) return false;
            }
            return true;
        }

        public void CheckGameOver()
        {
            if (GridManager.Instance == null) return;

            bool hasAnyValidMove = false;

            for (int i = 0; i < SlotCount; i++)
            {
                if (currentShapes[i] == null) continue;

                var offsets = currentShapes[i].Definition.offsets;

                for (int x = 0; x < GridManager.Width; x++)
                {
                    for (int y = 0; y < GridManager.Height; y++)
                    {
                        if (GridManager.Instance.CanPlaceShape(offsets, x, y))
                        {
                            hasAnyValidMove = true;
                            break;
                        }
                    }
                    if (hasAnyValidMove) break;
                }

                if (hasAnyValidMove) break;
            }

            if (!hasAnyValidMove)
            {
                Debug.Log("<color=red>GAME OVER! Không còn vị trí nào vừa với các khối còn lại.</color>");
                OnGameOver?.Invoke();
            }
        }

        public void ResetGame()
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
    }
}
