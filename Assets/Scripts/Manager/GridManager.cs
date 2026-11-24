using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using BlockClash.Core;

namespace BlockClash.Manager
{
    public class GridManager : MonoBehaviour
    {
        public static GridManager Instance { get; private set; }

        public const int Width = 8;
        public const int Height = 8;

        [Header("Pre-built Scene Objects")]
        [SerializeField] private Transform gridContainer;
        [SerializeField] private GridCell[] gridCells = new GridCell[Width * Height];

        [Header("Cell Visuals")]
        [SerializeField] private Sprite cellBackgroundSprite;
        [SerializeField] private Color emptyCellColor = new Color(0.18f, 0.18f, 0.24f, 1f);
        [SerializeField] private Color highlightValidColor = new Color(0.35f, 0.65f, 0.35f, 1f);

        private float currentCellSize = 0.58f;
        private float currentCellSpacing = 0.046f;
        private float stepX = 0.626f;
        private float stepY = 0.626f;
        private Vector2 calculatedGridCenter;
        private Vector2 cachedGridOrigin;
        private readonly GridCell[,] cells = new GridCell[Width, Height];

        // Bộ đệm tái sử dụng khi kiểm tra ăn hàng/cột để tránh cấp phát GC mỗi lượt
        private readonly List<int> fullRowsBuffer = new List<int>(Height);
        private readonly List<int> fullColsBuffer = new List<int>(Width);

        // Bộ đệm tối ưu hiệu năng Preview: Chỉ cập nhật khi thay đổi ô và chỉ reset các ô đang highlight
        private readonly List<GridCell> highlightedCells = new List<GridCell>(9);
        private Vector2Int lastHighlightAnchor = new Vector2Int(-999, -999);
        private bool lastHighlightValid = false;

        public float CellSize => currentCellSize;
        public float StepSize => currentCellSize + currentCellSpacing;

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

            InitializeGrid();
        }

        private void Start()
        {
            UpdateMetricsFromSceneCells();
        }

        [ContextMenu("Bind Existing Children")]
        public void BindExistingChildren()
        {
            if (gridContainer == null) return;

            gridCells = new GridCell[Width * Height];
            int index = 0;
            for (int i = 0; i < gridContainer.childCount && index < Width * Height; i++)
            {
                GridCell cell = gridContainer.GetChild(i).GetComponent<GridCell>();
                if (cell != null)
                {
                    gridCells[index++] = cell;
                }
            }
        }

        private void InitializeGrid()
        {
            if ((gridCells == null || gridCells.Length != Width * Height || gridCells[0] == null) && gridContainer != null)
            {
                BindExistingChildren();
            }

            emptyCellColor.a = 1f;
            highlightValidColor.a = 1f;

            for (int i = 0; i < Width * Height && i < gridCells.Length; i++)
            {
                GridCell cell = gridCells[i];
                if (cell == null) continue;

                int x = i % Width;
                int y = (Height - 1) - (i / Width);

                cell.Init(x, y, cellBackgroundSprite, emptyCellColor);
                cells[x, y] = cell;
            }

            UpdateMetricsFromSceneCells();
        }

        public void ResetGrid()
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
        }

        public void ClearCenterArea(int areaWidth = 4, int areaHeight = 4)
        {
            ClearAllHighlights();
            int startX = Mathf.Max(0, (Width - areaWidth) / 2);
            int startY = Mathf.Max(0, (Height - areaHeight) / 2);
            int endX = Mathf.Min(Width, startX + areaWidth);
            int endY = Mathf.Min(Height, startY + areaHeight);

            for (int x = startX; x < endX; x++)
            {
                for (int y = startY; y < endY; y++)
                {
                    if (cells[x, y] != null)
                    {
                        cells[x, y].Clear();
                    }
                }
            }
        }

        public string[] ExportGridColorsHex()
        {
            string[] hexes = new string[Width * Height];
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int idx = y * Width + x;
                    if (cells[x, y] != null && cells[x, y].IsOccupied)
                    {
                        hexes[idx] = ColorUtility.ToHtmlStringRGB(cells[x, y].OccupiedColor);
                    }
                    else
                    {
                        hexes[idx] = string.Empty;
                    }
                }
            }
            return hexes;
        }

        public void RestoreGridFromColorsHex(string[] colorHexes, Sprite blockSprite)
        {
            ClearAllHighlights();
            if (colorHexes == null || colorHexes.Length < Width * Height)
            {
                return;
            }

            Sprite activeSprite = blockSprite != null ? blockSprite : cellBackgroundSprite;

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (cells[x, y] == null) continue;

                    int idx = y * Width + x;
                    string hex = colorHexes[idx];
                    if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString("#" + hex, out Color restoredColor))
                    {
                        cells[x, y].SetOccupied(activeSprite, restoredColor);
                    }
                    else
                    {
                        cells[x, y].Clear();
                    }
                }
            }
        }

        private void UpdateMetricsFromSceneCells()
        {
            if (gridContainer == null) return;

            GridLayoutGroup gridLayout = gridContainer.GetComponent<GridLayoutGroup>();
            if (gridLayout != null)
            {
                currentCellSize = gridLayout.cellSize.x;
                currentCellSpacing = gridLayout.spacing.x;
            }

            if (gridContainer is RectTransform containerRect)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(containerRect);
            }

            if (cells[0, 0] == null || cells[Width - 1, 0] == null || cells[0, Height - 1] == null)
            {
                return;
            }

            if (gridLayout == null && cells[0, 0].transform is RectTransform cellRect00 && cells[Width - 1, 0].transform is RectTransform cellRect70)
            {
                if (cellRect00.rect.width > 0.01f)
                {
                    currentCellSize = cellRect00.rect.width;
                }
                float localStepX = Mathf.Abs(cellRect70.anchoredPosition.x - cellRect00.anchoredPosition.x) / (Width - 1);
                if (localStepX > 0.01f)
                {
                    currentCellSpacing = Mathf.Max(0f, localStepX - currentCellSize);
                }
            }

            RefreshWorldGridMetrics();
        }

        private void RefreshWorldGridMetrics()
        {
            if (cells[0, 0] == null || cells[Width - 1, 0] == null || cells[0, Height - 1] == null)
            {
                return;
            }

            Vector3 bottomLeft = cells[0, 0].transform.position;
            Vector3 bottomRight = cells[Width - 1, 0].transform.position;
            Vector3 topLeft = cells[0, Height - 1].transform.position;

            cachedGridOrigin = new Vector2(bottomLeft.x, bottomLeft.y);
            stepX = (bottomRight.x - bottomLeft.x) / (Width - 1);
            stepY = (topLeft.y - bottomLeft.y) / (Height - 1);

            calculatedGridCenter = new Vector2(
                cachedGridOrigin.x + (Width - 1) * stepX * 0.5f,
                cachedGridOrigin.y + (Height - 1) * stepY * 0.5f
            );
        }

        public Vector3 GetWorldPosition(int x, int y)
        {
            if (IsValidCell(x, y) && cells[x, y] != null)
            {
                return cells[x, y].transform.position;
            }
            return new Vector3(cachedGridOrigin.x + x * stepX, cachedGridOrigin.y + y * stepY, 0f);
        }

        public Vector2Int WorldToGrid(Vector3 worldPosition)
        {
            RefreshWorldGridMetrics();

            float invStepX = Mathf.Abs(stepX) > 0.0001f ? 1f / stepX : 1f / StepSize;
            float invStepY = Mathf.Abs(stepY) > 0.0001f ? 1f / stepY : 1f / StepSize;
            float relX = (worldPosition.x - cachedGridOrigin.x) * invStepX;
            float relY = (worldPosition.y - cachedGridOrigin.y) * invStepY;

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

        public void HighlightShapePreview(Vector2Int[] offsets, int anchorX, int anchorY, bool isValid)
        {
            if (offsets == null) return;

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

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            float totalW = Width * StepSize;
            float totalH = Height * StepSize;
            Gizmos.DrawWireCube(new Vector3(calculatedGridCenter.x, calculatedGridCenter.y, 0f), new Vector3(totalW, totalH, 0.1f));
        }
    }
}
