using UnityEngine;

namespace BlockClash.Core
{
    public class GridCell : MonoBehaviour
    {
        public int X { get; private set; }
        public int Y { get; private set; }
        public bool IsOccupied { get; private set; }

        [Header("Renderers")]
        [SerializeField] private SpriteRenderer backgroundRenderer;
        [SerializeField] private SpriteRenderer blockRenderer;

        private Color defaultBgColor;

        public void Init(int x, int y, Sprite bgSprite, Color bgColor)
        {
            X = x;
            Y = y;
            IsOccupied = false;
            defaultBgColor = bgColor;

            if (backgroundRenderer == null)
            {
                backgroundRenderer = GetComponent<SpriteRenderer>();
                if (backgroundRenderer == null)
                {
                    backgroundRenderer = gameObject.AddComponent<SpriteRenderer>();
                }
            }

            backgroundRenderer.sprite = bgSprite;
            backgroundRenderer.color = bgColor;
            backgroundRenderer.sortingOrder = 0;

            if (blockRenderer == null)
            {
                GameObject blockObj = new GameObject("BlockView");
                blockObj.transform.SetParent(transform);
                blockObj.transform.localPosition = Vector3.zero;
                blockObj.transform.localScale = Vector3.one;

                blockRenderer = blockObj.AddComponent<SpriteRenderer>();
                blockRenderer.sortingOrder = 2;
            }

            blockRenderer.sprite = null;
            blockRenderer.enabled = false;
        }

        public void SetOccupied(Sprite blockSprite, Color color)
        {
            IsOccupied = true;
            if (blockRenderer != null)
            {
                blockRenderer.sprite = blockSprite;
                blockRenderer.color = color;
                blockRenderer.enabled = true;

                // Căn chỉnh tỉ lệ để khối gạch vừa vặn 100% với ô nền
                if (backgroundRenderer != null && backgroundRenderer.sprite != null && blockSprite != null)
                {
                    float bgSize = backgroundRenderer.sprite.bounds.size.x;
                    float blockSize = blockSprite.bounds.size.x;
                    if (blockSize > 0f)
                    {
                        float scaleFactor = bgSize / blockSize;
                        blockRenderer.transform.localScale = Vector3.one * scaleFactor;
                    }
                }
            }
        }

        public void Clear()
        {
            IsOccupied = false;
            if (blockRenderer != null)
            {
                blockRenderer.sprite = null;
                blockRenderer.enabled = false;
            }
            ResetHighlight();
        }

        public void SetHighlight(Color highlightColor)
        {
            if (backgroundRenderer != null && !IsOccupied)
            {
                backgroundRenderer.color = highlightColor;
            }
        }

        public void ResetHighlight()
        {
            if (backgroundRenderer != null)
            {
                backgroundRenderer.color = defaultBgColor;
            }
        }
    }
}
