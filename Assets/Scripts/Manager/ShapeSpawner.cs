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
        [SerializeField] private float slotSpacing = 1.85f;
        [Tooltip("Độ cao Y của khay chứa (tính từ đáy màn hình)")]
        [SerializeField] private float trayY = -3.2f;

        [Header("Touch Hitbox Settings (Chia 3 Vùng Chạm)")]
        [Tooltip("Khoảng hở (Gap) giữa 3 vùng chọn để không bị chạm nhầm sang khối bên cạnh")]
        [SerializeField] private float slotGap = 0.2f;
        [Tooltip("Chiều cao vùng chạm ngón tay của mỗi khay")]
        [SerializeField] private float slotTouchHeight = 3.2f;

        [Header("Visual Resources")]
        [Tooltip("Sử dụng Sprite khối vát cạnh 3D nền trắng chuẩn để màu các khối lên rực rỡ và nổi bật 100% (không bị ám màu xanh của sprite gốc)")]
        [SerializeField] private bool useVibrantBeveledSprite = true;
        [Tooltip("Sprite gạch tùy chỉnh (chỉ dùng khi tắt useVibrantBeveledSprite)")]
        [SerializeField] private Sprite defaultBlockSprite;

        private float slotTouchWidth = 1.65f;
        private readonly DraggableShape[] currentShapes = new DraggableShape[SlotCount];
        private readonly DraggableShape[] pooledSlotShapes = new DraggableShape[SlotCount];
        private readonly List<ShapeDefinition> shapePool = new List<ShapeDefinition>();
        private static Sprite cachedBeveledBlockSprite;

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

            if (useVibrantBeveledSprite || defaultBlockSprite == null)
            {
                if (cachedBeveledBlockSprite == null)
                {
                    cachedBeveledBlockSprite = CreateDefaultBlockSprite();
                }
                defaultBlockSprite = cachedBeveledBlockSprite;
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
                float totalHeight = cam.orthographicSize * 2f;
                float bottomOfScreen = cam.transform.position.y - cam.orthographicSize;
                float screenWorldWidth = totalHeight * cam.aspect;

                // Chia đều chiều ngang thành 3 phần cho 3 khay
                slotSpacing = screenWorldWidth / 3f;
                trayY = bottomOfScreen + (totalHeight * 0.17f);

                // Chiều rộng vùng chạm = 1/3 chiều ngang trừ đi khoảng Gap
                slotTouchWidth = Mathf.Max(0.5f, slotSpacing - slotGap);
                slotTouchHeight = totalHeight * 0.32f;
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

            DraggableShape draggable = pooledSlotShapes[slotIndex];
            if (draggable == null)
            {
                GameObject shapeObj = new GameObject($"Shape_Slot_{slotIndex}");
                shapeObj.transform.SetParent(transform, false);

                draggable = shapeObj.AddComponent<DraggableShape>();
                draggable.OnShapePlaced += HandleShapePlaced;
                pooledSlotShapes[slotIndex] = draggable;
            }
            else
            {
                draggable.gameObject.SetActive(true);
            }

            Vector2 hitboxSize = new Vector2(slotTouchWidth, slotTouchHeight);
            draggable.Init(chosenDef, slotIndex, slotPos, defaultBlockSprite, hitboxSize);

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
                    currentShapes[i].gameObject.SetActive(false);
                    currentShapes[i] = null;
                }
            }

            SpawnThreeShapes();
        }

        private Sprite CreateDefaultBlockSprite()
        {
            const int size = 64;
            const int bevel = 6;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Bo nhẹ 4 góc 2px để khối gạch mềm mại và tách bạch
                    bool isCornerCut =
                        (x + y < 2) ||
                        ((size - 1 - x) + y < 2) ||
                        (x + (size - 1 - y) < 2) ||
                        ((size - 1 - x) + (size - 1 - y) < 2);

                    if (isCornerCut)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    // Viền ngoài 1px
                    if (x == 0 || x == size - 1 || y == 0 || y == size - 1)
                    {
                        pixels[y * size + x] = new Color(0.72f, 0.72f, 0.78f, 1f);
                    }
                    // Cạnh vát sáng (Top & Left Bevel)
                    else if (y >= size - bevel || x < bevel)
                    {
                        pixels[y * size + x] = new Color(1f, 1f, 1f, 1f);
                    }
                    // Cạnh vát đổ bóng nhẹ (Bottom & Right Bevel)
                    else if (y < bevel || x >= size - bevel)
                    {
                        pixels[y * size + x] = new Color(0.80f, 0.80f, 0.85f, 1f);
                    }
                    // Mặt trung tâm sáng rõ 100% để giữ màu gốc tươi rực rỡ
                    else
                    {
                        pixels[y * size + x] = new Color(0.96f, 0.96f, 0.98f, 1f);
                    }
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();

            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0f, 1f, 0.2f, 0.35f);
            for (int i = 0; i < SlotCount; i++)
            {
                Vector3 slotPos = GetSlotPosition(i);
                Gizmos.DrawWireCube(slotPos, new Vector3(slotTouchWidth, slotTouchHeight, 0.1f));
            }
        }
    }
}
