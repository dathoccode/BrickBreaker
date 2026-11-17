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

        [Header("Slot Layout Settings")]
        [Tooltip("Khoảng cách ngang giữa 3 khay chứa khối gạch")]
        [SerializeField] private float slotSpacing = 1.65f;
        [Tooltip("Độ cao Y của khay chứa (tính từ đáy màn hình)")]
        [SerializeField] private float trayY = -3.2f;

        [Header("Visual Resources")]
        [Tooltip("Sprite gạch mặc định (kéo từ kenney_puzzle-pack-1 hoặc để trống để tự tạo hình vuông)")]
        [SerializeField] private Sprite defaultBlockSprite;

        private readonly DraggableShape[] currentShapes = new DraggableShape[SlotCount];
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

            if (defaultBlockSprite == null)
            {
                defaultBlockSprite = CreateDefaultBlockSprite();
            }
        }

        private void Start()
        {
            AdjustTrayPosition();

            // Đảm bảo GridManager đã sẵn sàng trước khi sinh khối và check Game Over
            if (GridManager.Instance != null && !GridManager.Instance.IsGridReady)
            {
                GridManager.Instance.GenerateGrid();
            }

            SpawnThreeShapes();
        }

        private void AdjustTrayPosition()
        {
            Camera cam = Camera.main;
            if (cam != null && cam.orthographic)
            {
                float bottomOfScreen = cam.transform.position.y - cam.orthographicSize;
                trayY = bottomOfScreen + (cam.orthographicSize * 2f * 0.18f);

                float screenWorldWidth = cam.orthographicSize * 2f * cam.aspect;
                slotSpacing = screenWorldWidth * 0.3f;
            }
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
            if (shapePool.Count == 0) return;

            int randIndex = UnityEngine.Random.Range(0, shapePool.Count);
            ShapeDefinition chosenDef = shapePool[randIndex];

            Vector3 slotPos = GetSlotPosition(slotIndex);

            GameObject shapeObj = new GameObject($"Shape_Slot_{slotIndex}");
            shapeObj.transform.SetParent(transform);

            DraggableShape draggable = shapeObj.AddComponent<DraggableShape>();
            draggable.Init(chosenDef, slotIndex, slotPos, defaultBlockSprite);
            draggable.OnShapePlaced += HandleShapePlaced;

            currentShapes[slotIndex] = draggable;
        }

        private Vector3 GetSlotPosition(int slotIndex)
        {
            float x = (slotIndex - 1) * slotSpacing;
            return new Vector3(x, trayY, 0f);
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
            if (GridManager.Instance == null || !GridManager.Instance.IsGridReady) return;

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
                    Destroy(currentShapes[i].gameObject);
                    currentShapes[i] = null;
                }
            }

            SpawnThreeShapes();
        }

        private Sprite CreateDefaultBlockSprite()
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
