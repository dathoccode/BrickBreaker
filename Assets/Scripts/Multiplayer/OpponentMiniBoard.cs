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

            if ((cellImages == null || cellImages.Length != Width * Height || cellImages[0] == null) && boardContainer != null)
            {
                BindExistingChildren();
            }

            ClearMiniBoard();
        }

        public void UpdateFromBitmask(ulong bitmask)
        {
            if (cellImages == null) return;

            int count = Mathf.Min(cellImages.Length, Width * Height);
            for (int i = 0; i < count; i++)
            {
                if (cellImages[i] != null)
                {
                    bool isOccupied = ((bitmask >> i) & 1UL) == 1UL;
                    cellImages[i].color = isOccupied ? occupiedBlockColor : emptyCellColor;
                }
            }
        }

        public void ClearMiniBoard()
        {
            UpdateFromBitmask(0UL);
        }

        public void SetVisible(bool visible)
        {
            if (boardContainer != null)
            {
                boardContainer.gameObject.SetActive(visible);
            }
        }

        public void BindExistingChildren()
        {
            if (boardContainer == null) return;

            cellImages = new Image[Width * Height];
            int index = 0;
            for (int i = 0; i < boardContainer.childCount && index < Width * Height; i++)
            {
                Image img = boardContainer.GetChild(i).GetComponent<Image>();
                if (img != null)
                {
                    cellImages[index++] = img;
                }
            }
        }
    }
}
