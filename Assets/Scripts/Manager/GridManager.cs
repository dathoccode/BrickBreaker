using System;
using System.Collections.Generic;
using UnityEngine;
using BlockClash.Core;

namespace BlockClash.Manager
{
    public class GridManager : MonoBehaviour
    {
        public static GridManager Instance { get; private set; }

        public const int Width = 8;
        public const int Height = 8;

        [Header("Responsive Settings")]
        [SerializeField] private bool autoFitToScreen = true;
        [Range(0.6f, 0.95f)]
        [SerializeField] private float screenWidthPercentage = 0.88f;
        [Range(0.01f, 0.2f)]
        [SerializeField] private float spacingRatio = 0.08f;

        [Header("Top anchoring")]
        [SerializeField] private bool anchorToTop = true;
        [SerializeField] private float topPadding = 1.3f;
        [SerializeField] private Vector2 manualGridCenter = new Vector2(0f, 1.4f);

        [Header("Cell Visuals")]
        [SerializeField] private Sprite cellBackgroundSprite;
        [SerializeField] private Color emptyCellColor = new Color(0.18f, 0.18f, 0.24f, 0.9f);
        [SerializeField] private Color highlightValidColor = new Color(0.35f, 0.65f, 0.35f, 0.9f);

        private float currentCellSize = 0.58f;
        private float currentCellSpacing = 0.046f;
        private Vector2 calculatedGridCenter;
        private Vector2 cachedGridOrigin;
        private readonly GridCell[,] cells = new GridCell[Width, Height];
        private Transform gridParent;
        private bool isGridReady = false;
        private static Sprite cachedDefaultSquareSprite;

        // Bộ đệm tái sử dụng khi kiểm tra ăn hàng/cột để tránh cấp phát GC mỗi lượt
        private readonly List<int> fullRowsBuffer = new List<int>(Height);
        private readonly List<int> fullColsBuffer = new List<int>(Width);

        // Bộ đệm tối ưu hiệu năng Preview: Chỉ cập nhật khi thay đổi ô và chỉ reset các ô đang highlight
        private readonly List<GridCell> highlightedCells = new List<GridCell>(9);
        private Vector2Int lastHighlightAnchor = new Vector2Int(-999, -999);
        private bool lastHighlightValid = false;

        public float CellSize => currentCellSize;
        public float StepSize => currentCellSize + currentCellSpacing;
        public bool IsGridReady => isGridReady;

        public event Action<int> OnLinesCleared;
        public event Action<int> OnTurnCompleted;
        public event Action OnBlockPlaced;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            // Tối ưu tốc độ khung hình cho Mobile: Hỗ trợ màn hình tần số quét cao 60Hz - 120Hz
            QualitySettings.vSyncCount = 0;
            int refreshRate = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
            Application.targetFrameRate = Mathf.Clamp(refreshRate > 0 ? refreshRate : 60, 60, 120);

            // Khởi tạo bàn cờ ngay trong Awake() để tránh Race Condition với ShapeSpawner.Start()
            CalculateDimensionsAndPosition();
            GenerateGrid();
        }

        public void CalculateDimensionsAndPosition()
        {
            Camera cam = Camera.main;
            if (cam != null && cam.orthographic)
            {
                if (autoFitToScreen)
                {
                    float screenWorldWidth = cam.orthographicSize * 2f * cam.aspect;
                    float targetGridWidth = screenWorldWidth * screenWidthPercentage;

                    float factor = Width + (Width - 1) * spacingRatio;
                    currentCellSize = targetGridWidth / factor;
                    currentCellSpacing = currentCellSize * spacingRatio;
                }

                if (anchorToTop)
                {
                    float topOfScreen = cam.transform.position.y + cam.orthographicSize;
                    float totalGridHeight = (Height - 1) * StepSize;
                    float gridCenterY = (topOfScreen - topPadding) - (totalGridHeight * 0.5f);
                    calculatedGridCenter = new Vector2(0f, gridCenterY);
                }
                else
                {
                    calculatedGridCenter = manualGridCenter;
                }
            }
            else
            {
                calculatedGridCenter = manualGridCenter;
            }

            UpdateCachedGridOrigin();
        }

        private void UpdateCachedGridOrigin()
        {
            float totalWidth = (Width - 1) * StepSize;
            float totalHeight = (Height - 1) * StepSize;
            cachedGridOrigin = new Vector2(
                calculatedGridCenter.x - totalWidth * 0.5f,
                calculatedGridCenter.y - totalHeight * 0.5f
            );
        }

        public void GenerateGrid()
        {
            UpdateCachedGridOrigin();

            // Tái sử dụng 64 ô cờ đã khởi tạo khi chơi lại (Replay), tránh Destroy & Instantiate 130 SpriteRenderers
            if (isGridReady && gridParent != null && cells[0, 0] != null)
            {
                ClearAllHighlights();
                for (int x = 0; x < Width; x++)
                {
                    for (int y = 0; y < Height; y++)
                    {
                        if (cells[x, y] != null)
                        {
                            cells[x, y].Clear();
                        }
                    }
                }
                return;
            }

            if (gridParent != null)
            {
                for (int i = gridParent.childCount - 1; i >= 0; i--)
                {
                    Destroy(gridParent.GetChild(i).gameObject);
                }
            }
            else
            {
                GameObject parentObj = new GameObject("GridContainer");
                parentObj.transform.SetParent(transform);
                gridParent = parentObj.transform;
            }

            Vector2 origin = cachedGridOrigin;

            Sprite activeSprite = cellBackgroundSprite;
            if (activeSprite == null)
            {
                activeSprite = GetOrCreateDefaultSquareSprite();
            }

            // Đảm bảo màu nền ô cờ và màu highlight đặc 100% (giảm transparent của background)
            emptyCellColor.a = 1f;
            highlightValidColor.a = 1f;

            // Tạo tấm nền khung bàn cờ đặc (Opaque Board Backing) phía sau 64 ô
            Sprite plateSprite = GetOrCreateDefaultSquareSprite();
            GameObject boardBgObj = new GameObject("BoardBackgroundPlate");
            boardBgObj.transform.SetParent(gridParent);
            boardBgObj.transform.position = new Vector3(calculatedGridCenter.x, calculatedGridCenter.y, 0f);
            float boardTotalW = Width * StepSize + currentCellSpacing * 2f;
            float boardTotalH = Height * StepSize + currentCellSpacing * 2f;
            boardBgObj.transform.localScale = new Vector3(
                boardTotalW / plateSprite.bounds.size.x,
                boardTotalH / plateSprite.bounds.size.y,
                1f
            );
            SpriteRenderer plateRenderer = boardBgObj.AddComponent<SpriteRenderer>();
            plateRenderer.sprite = plateSprite;
            plateRenderer.color = new Color(0.09f, 0.11f, 0.17f, 1f);
            plateRenderer.sortingOrder = -2;

            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    Vector3 worldPos = new Vector3(
                        origin.x + x * StepSize,
                        origin.y + y * StepSize,
                        0f
                    );

                    GameObject cellObj = new GameObject($"Cell_{x}_{y}");
                    cellObj.transform.SetParent(gridParent);
                    cellObj.transform.position = worldPos;

                    float spriteWidth = activeSprite.bounds.size.x;
                    float scaleFactor = currentCellSize / (spriteWidth > 0f ? spriteWidth : 1f);
                    cellObj.transform.localScale = Vector3.one * scaleFactor;

                    GridCell cell = cellObj.AddComponent<GridCell>();
                    cell.Init(x, y, activeSprite, emptyCellColor);

                    cells[x, y] = cell;
                }
            }

            isGridReady = true;
        }

        private Vector2 GetGridOrigin()
        {
            return cachedGridOrigin;
        }

        public Vector3 GetWorldPosition(int x, int y)
        {
            float step = StepSize;
            return new Vector3(cachedGridOrigin.x + x * step, cachedGridOrigin.y + y * step, 0f);
        }

        public Vector2Int WorldToGrid(Vector3 worldPosition)
        {
            float invStep = 1f / StepSize;
            float relX = (worldPosition.x - cachedGridOrigin.x) * invStep;
            float relY = (worldPosition.y - cachedGridOrigin.y) * invStep;

            return new Vector2Int(Mathf.RoundToInt(relX), Mathf.RoundToInt(relY));
        }

        public bool IsValidCell(int x, int y)
        {
            return x >= 0 && x < Width && y >= 0 && y < Height;
        }

        public bool IsCellOccupied(int x, int y)
        {
            if (!IsValidCell(x, y) || cells[x, y] == null) return true;
            return cells[x, y].IsOccupied;
        }

        public GridCell GetCell(int x, int y)
        {
            if (!IsValidCell(x, y)) return null;
            return cells[x, y];
        }

        public bool CanPlaceShape(Vector2Int[] offsets, int anchorX, int anchorY)
        {
            if (offsets == null || offsets.Length == 0) return false;
            if (!isGridReady) return false;

            foreach (var offset in offsets)
            {
                int targetX = anchorX + offset.x;
                int targetY = anchorY + offset.y;

                if (!IsValidCell(targetX, targetY) || cells[targetX, targetY] == null || cells[targetX, targetY].IsOccupied)
                {
                    return false;
                }
            }
            return true;
        }

        public bool PlaceShape(Vector2Int[] offsets, int anchorX, int anchorY, Sprite blockSprite, Color color)
        {
            if (!CanPlaceShape(offsets, anchorX, anchorY)) return false;

            foreach (var offset in offsets)
            {
                int targetX = anchorX + offset.x;
                int targetY = anchorY + offset.y;
                if (cells[targetX, targetY] != null)
                {
                    cells[targetX, targetY].SetOccupied(blockSprite, color);
                }
            }

            OnBlockPlaced?.Invoke();
            int linesCleared = CheckAndClearLines();
            OnTurnCompleted?.Invoke(linesCleared);
            return true;
        }

        public int CheckAndClearLines()
        {
            if (!isGridReady) return 0;

            fullRowsBuffer.Clear();
            fullColsBuffer.Clear();

            for (int y = 0; y < Height; y++)
            {
                bool isRowFull = true;
                for (int x = 0; x < Width; x++)
                {
                    if (cells[x, y] == null || !cells[x, y].IsOccupied)
                    {
                        isRowFull = false;
                        break;
                    }
                }
                if (isRowFull) fullRowsBuffer.Add(y);
            }

            for (int x = 0; x < Width; x++)
            {
                bool isColFull = true;
                for (int y = 0; y < Height; y++)
                {
                    if (cells[x, y] == null || !cells[x, y].IsOccupied)
                    {
                        isColFull = false;
                        break;
                    }
                }
                if (isColFull) fullColsBuffer.Add(x);
            }

            int totalLinesCleared = fullRowsBuffer.Count + fullColsBuffer.Count;
            if (totalLinesCleared > 0)
            {
                for (int i = 0; i < fullRowsBuffer.Count; i++)
                {
                    int y = fullRowsBuffer[i];
                    for (int x = 0; x < Width; x++)
                    {
                        if (cells[x, y] != null) cells[x, y].Clear();
                    }
                }

                for (int i = 0; i < fullColsBuffer.Count; i++)
                {
                    int x = fullColsBuffer[i];
                    for (int y = 0; y < Height; y++)
                    {
                        if (cells[x, y] != null) cells[x, y].Clear();
                    }
                }

                OnLinesCleared?.Invoke(totalLinesCleared);
            }

            return totalLinesCleared;
        }

        /// <summary>
        /// Hiển thị preview vị trí: Đã tối ưu hiệu năng mobile với Cache và Targeted Reset
        /// </summary>
        public void HighlightShapePreview(Vector2Int[] offsets, int anchorX, int anchorY, bool isValid)
        {
            if (!isGridReady || offsets == null) return;

            // Bỏ qua nếu vị trí và trạng thái không đổi so với frame trước (tránh repaint 60fps)
            if (lastHighlightAnchor.x == anchorX && lastHighlightAnchor.y == anchorY && lastHighlightValid == isValid)
            {
                return;
            }

            lastHighlightAnchor = new Vector2Int(anchorX, anchorY);
            lastHighlightValid = isValid;

            // Chỉ reset các ô đang highlight (3-5 ô), tuyệt đối không duyệt cả 64 ô
            ClearActiveHighlights();

            if (!isValid) return;

            foreach (var offset in offsets)
            {
                int targetX = anchorX + offset.x;
                int targetY = anchorY + offset.y;
                if (IsValidCell(targetX, targetY) && cells[targetX, targetY] != null && !cells[targetX, targetY].IsOccupied)
                {
                    cells[targetX, targetY].SetHighlight(highlightValidColor);
                    highlightedCells.Add(cells[targetX, targetY]);
                }
            }
        }

        public void ClearAllHighlights()
        {
            ClearActiveHighlights();
            lastHighlightAnchor = new Vector2Int(-999, -999);
            lastHighlightValid = false;
        }

        private void ClearActiveHighlights()
        {
            for (int i = 0; i < highlightedCells.Count; i++)
            {
                if (highlightedCells[i] != null)
                {
                    highlightedCells[i].ResetHighlight();
                }
            }
            highlightedCells.Clear();
        }

        public bool AddObstacleBlock(int x, int y, Sprite obstacleSprite, Color obstacleColor)
        {
            if (IsValidCell(x, y) && cells[x, y] != null && !cells[x, y].IsOccupied)
            {
                cells[x, y].SetOccupied(obstacleSprite, obstacleColor);
                return true;
            }
            return false;
        }

        private static Sprite GetOrCreateDefaultSquareSprite()
        {
            if (cachedDefaultSquareSprite != null) return cachedDefaultSquareSprite;

            Texture2D texture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            Color[] colors = new Color[32 * 32];
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            texture.SetPixels(colors);
            texture.Apply();

            cachedDefaultSquareSprite = Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32);
            return cachedDefaultSquareSprite;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Vector2 origin = GetGridOrigin();
            float totalW = Width * StepSize;
            float totalH = Height * StepSize;
            Gizmos.DrawWireCube(new Vector3(calculatedGridCenter.x, calculatedGridCenter.y, 0f), new Vector3(totalW, totalH, 0.1f));
        }
    }
}
