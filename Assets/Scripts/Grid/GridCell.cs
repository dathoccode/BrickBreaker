using UnityEngine;
using UnityEngine.UI;

namespace BlockClash.Core
{
    public class GridCell : MonoBehaviour
    {
        public int X { get; private set; }
        public int Y { get; private set; }
        public bool IsOccupied { get; private set; }
        public Color OccupiedColor { get; private set; }

        [Header("Cell Visuals")]
        [SerializeField] private Image cellImage;

        private Sprite defaultSprite;
        private Color defaultBgColor;

        public void Init(int x, int y, Sprite bgSprite, Color bgColor)
        {
            X = x;
            Y = y;
            IsOccupied = false;
            defaultBgColor = bgColor;

            if (cellImage == null)
            {
                cellImage = GetComponent<Image>();
            }

            if (cellImage != null)
            {
                if (bgSprite != null)
                {
                    cellImage.sprite = bgSprite;
                }
                defaultSprite = cellImage.sprite;
                cellImage.color = defaultBgColor;
                return;
            }
        }

        public void SetOccupied(Sprite blockSprite, Color color)
        {
            IsOccupied = true;
            OccupiedColor = color;

            if (cellImage != null)
            {
                if (blockSprite != null)
                {
                    cellImage.sprite = blockSprite;
                }
                cellImage.color = color;
                return;
            }
        }

        public void Clear()
        {
            IsOccupied = false;
            OccupiedColor = defaultBgColor;

            if (cellImage != null)
            {
                cellImage.sprite = defaultSprite;
                cellImage.color = defaultBgColor;
                return;
            }
        }

        public void SetHighlight(Color highlightColor)
        {
            if (IsOccupied) return;

            if (cellImage != null)
            {
                cellImage.color = highlightColor;
                return;
            }
        }

        public void ResetHighlight()
        {
            if (IsOccupied) return;

            if (cellImage != null)
            {
                cellImage.color = defaultBgColor;
                return;
            }
        }
    }
}
