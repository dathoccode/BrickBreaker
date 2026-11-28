using UnityEngine;
using UnityEngine.UI;

namespace BlockClash.Multiplayer
{
    public class OpponentMiniBoard : MonoBehaviour
    {
        public static OpponentMiniBoard Instance { get; private set; }

        public const int Width = 8;
        public const int Height = 8;

        [Header("Pre-built Scene Objects")]
        [Tooltip("Khung UI chứa 64 ô trên Canvas")]
        [SerializeField] private RectTransform boardContainer;
        [Tooltip("Danh sách 64 ô Image cố định trong Scene")]
        [SerializeField] private Image[] cellImages = new Image[Width * Height];

        [Header("Visual Colors")]
        [SerializeField] private Color emptyCellColor = new Color(0.22f, 0.25f, 0.35f, 1f);
        [SerializeField] private Color occupiedBlockColor = new Color(0.95f, 0.35f, 0.35f, 1f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            ValidateReferences();
            ClearMiniBoard();
        }

        private void ValidateReferences()
        {
            if (boardContainer == null)
            {
                Debug.LogWarning($"[{nameof(OpponentMiniBoard)}] Thiếu reference 'boardContainer' trên {name}!", this);
            }

            if (cellImages == null || cellImages.Length != Width * Height)
            {
                Debug.LogWarning($"[{nameof(OpponentMiniBoard)}] Mảng 'cellImages' trên {name} chưa được gán đủ {Width * Height} ô!", this);
                return;
            }

            for (int i = 0; i < cellImages.Length; i++)
            {
                if (cellImages[i] == null)
                {
                    Debug.LogWarning($"[{nameof(OpponentMiniBoard)}] Thiếu reference tại 'cellImages[{i}]' trên {name}!", this);
                    break;
                }
            }
        }

        public void UpdateFromBitmask(ulong bitmask)
        {
            if (cellImages == null) return;

            int totalCells = Width * Height;
            int count = Mathf.Min(cellImages.Length, totalCells);
            for (int i = 0; i < count; i++)
            {
                Image cell = cellImages[i];
                if (cell != null)
                {
                    // Lấy đúng thứ tự ô trong GridLayoutGroup (0 = Top-Left .. 63 = Bottom-Right)
                    // kể cả khi kéo thả mảng 64 ô từ dưới lên trên trong Hierarchy
                    int siblingIndex = cell.transform.GetSiblingIndex();
                    int bitIndex = (siblingIndex >= 0 && siblingIndex < totalCells) ? siblingIndex : i;
                    bool isOccupied = ((bitmask >> bitIndex) & 1UL) == 1UL;
                    cell.color = isOccupied ? occupiedBlockColor : emptyCellColor;
                }
            }
        }

        public void ClearMiniBoard()
        {
            UpdateFromBitmask(0UL);
        }

        public void SetVisible(bool visible)
        {
            if (boardContainer == null)
            {
                Debug.LogWarning($"[{nameof(OpponentMiniBoard)}] Không thể đổi trạng thái hiển thị vì thiếu reference 'boardContainer' trên {name}!", this);
                return;
            }

            boardContainer.gameObject.SetActive(visible);
            if (visible)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(boardContainer);
            }
        }
    }
}
