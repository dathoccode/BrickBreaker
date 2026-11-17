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

        [Header("Responsive / Auto-Fit Settings")]
        [Tooltip("Tự động tính kích thước ô để luôn vừa vặn 100% với màn hình của thiết bị")]
        [SerializeField] private bool autoFitToScreen = true;
        [Tooltip("Tỷ lệ chiếm chiều ngang màn hình (0.88 = chiếm 88% chiều ngang)")]
        [Range(0.6f, 0.95f)]
        [SerializeField] private float screenWidthPercentage = 0.88f;
        [Tooltip("Tỷ lệ khoảng cách giữa các ô so với kích thước ô")]
        [Range(0.01f, 0.2f)]
        [SerializeField] private float spacingRatio = 0.08f;

        [Header("Vertical Positioning (Neo Bàn Cờ Lên Nửa Trên)")]
        [Tooltip("Bật để tự động đẩy bàn cờ lên sát nửa trên màn hình")]
        [SerializeField] private bool anchorToTop = true;
        [Tooltip("Khoảng cách từ mép trên màn hình xuống mép trên bàn cờ")]
        [SerializeField] private float topPadding = 1.3f;
        [Tooltip("Tọa độ tâm bàn cờ thủ công (chỉ dùng khi tắt anchorToTop)")]
        [SerializeField] private Vector2 manualGridCenter = new Vector2(0f, 1.4f);

        [Header("Cell Visuals")]
        [SerializeField] private Sprite cellBackgroundSprite;
        [SerializeField] private Color emptyCellColor = new Color(0.18f, 0.18f, 0.24f, 0.9f);
        [SerializeField] private Color highlightValidColor = new Color(0.35f, 0.65f, 0.35f, 0.9f);

        private float currentCellSize = 0.58f;
        private float currentCellSpacing = 0.046f;
        private Vector2 calculatedGridCenter;
        private readonly GridCell[,] cells = new GridCell[Width, Height];
        private Transform gridParent;
        private bool isGridReady = false;

        public float CellSize => currentCellSize;
        public float StepSize => currentCellSize + currentCellSpacing;
        public bool IsGridReady => isGridReady;

        public event Action<int> OnLinesCleared;
        public event Action OnBlockPlaced;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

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
        }

        public void GenerateGrid()
        {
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

            Vector2 origin = GetGridOrigin();

            Sprite activeSprite = cellBackgroundSprite;
            if (activeSprite == null)
            {
                activeSprite = CreateDefaultSquareSprite();
            }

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
            float totalWidth = (Width - 1) * StepSize;
            float totalHeight = (Height - 1) * StepSize;
            return new Vector2(
                calculatedGridCenter.x - totalWidth * 0.5f,
                calculatedGridCenter.y - totalHeight * 0.5f
            );
        }

        public Vector3 GetWorldPosition(int x, int y)
        {
            Vector2 origin = GetGridOrigin();
            return new Vector3(origin.x + x * StepSize, origin.y + y * StepSize, 0f);
        }

        public Vector2Int WorldToGrid(Vector3 worldPosition)
        {
            Vector2 origin = GetGridOrigin();
            float relX = (worldPosition.x - origin.x) / StepSize;
            float relY = (worldPosition.y - origin.y) / StepSize;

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
            CheckAndClearLines();
            return true;
        }

        public int CheckAndClearLines()
        {
            if (!isGridReady) return 0;

            List<int> fullRows = new List<int>();
            List<int> fullCols = new List<int>();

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
                if (isRowFull) fullRows.Add(y);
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
                if (isColFull) fullCols.Add(x);
            }

            int totalLinesCleared = fullRows.Count + fullCols.Count;
            if (totalLinesCleared > 0)
            {
                foreach (int y in fullRows)
                {
                    for (int x = 0; x < Width; x++)
                    {
                        if (cells[x, y] != null) cells[x, y].Clear();
                    }
                }

                foreach (int x in fullCols)
                {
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
        /// Hiển thị preview vị trí: Chỉ hiển thị hiệu ứng nếu vị trí đó ĐẶT ĐƯỢC.
        /// Nếu không đặt được thì không hiển thị bất kỳ hiệu ứng nào trên grid.
        /// </summary>
        public void HighlightShapePreview(Vector2Int[] offsets, int anchorX, int anchorY, bool isValid)
        {
            ClearAllHighlights();

            // Nếu vị trí KHÔNG hợp lệ, không hiển thị bất kỳ ô nào
            if (!isValid || offsets == null || !isGridReady) return;

            // Nếu ĐẶT ĐƯỢC: Chỉ hiển thị các ô tương ứng với highlightValidColor
            foreach (var offset in offsets)
            {
                int targetX = anchorX + offset.x;
                int targetY = anchorY + offset.y;
                if (IsValidCell(targetX, targetY) && cells[targetX, targetY] != null)
                {
                    cells[targetX, targetY].SetHighlight(highlightValidColor);
                }
            }
        }

        public void ClearAllHighlights()
        {
            if (!isGridReady) return;

            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    if (cells[x, y] != null)
                    {
                        cells[x, y].ResetHighlight();
                    }
                }
            }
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

        private Sprite CreateDefaultSquareSprite()
        {
            Texture2D texture = new Texture2D(32, 32);
            Color[] colors = new Color[32 * 32];
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            texture.SetPixels(colors);
            texture.Apply();

            return Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32);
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
