using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using BlockClash.Manager;

namespace BlockClash.Shapes
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class DraggableShape : MonoBehaviour
    {
        [Header("Drag Feel Settings")]
        [Tooltip("Tỷ lệ thu nhỏ khi nằm ở khay chứa phía dưới")]
        [SerializeField] private float shelfScale = 0.55f;
        [Tooltip("Độ lệch Y khi kéo (để ngón tay không che mất khối gạch)")]
        [SerializeField] private float dragYOffset = 1.3f;
        [Tooltip("Tốc độ quay về khay khi thả trượt vị trí")]
        [SerializeField] private float returnSpeed = 15f;

        private ShapeDefinition shapeDef;
        private Vector3 slotPosition;
        private bool isDragging;
        private Vector3 dragOffset;
        private Vector2 shapeCenterOffset;
        private BoxCollider2D boxCollider;
        private List<SpriteRenderer> blockRenderers = new List<SpriteRenderer>();

        public int SlotIndex { get; private set; }
        public ShapeDefinition Definition => shapeDef;

        public event Action<DraggableShape> OnShapePlaced;

        public void Init(ShapeDefinition definition, int slotIndex, Vector3 slotPos, Sprite defaultSprite)
        {
            shapeDef = definition;
            SlotIndex = slotIndex;
            slotPosition = slotPos;
            transform.position = slotPos;
            transform.localScale = Vector3.one * shelfScale;

            boxCollider = GetComponent<BoxCollider2D>();

            Sprite activeSprite = definition.blockSprite != null ? definition.blockSprite : defaultSprite;
            BuildShapeVisuals(activeSprite);
        }

        private void BuildShapeVisuals(Sprite sprite)
        {
            if (shapeDef == null || shapeDef.offsets == null) return;

            float stepSize = GridManager.Instance != null ? GridManager.Instance.StepSize : 0.62f;
            float cellSize = GridManager.Instance != null ? GridManager.Instance.CellSize : 0.58f;

            // Tính toán tâm hình học của khối để căn giữa điểm chạm
            int minX = int.MaxValue, maxX = int.MinValue;
            int minY = int.MaxValue, maxY = int.MinValue;

            foreach (var offset in shapeDef.offsets)
            {
                if (offset.x < minX) minX = offset.x;
                if (offset.x > maxX) maxX = offset.x;
                if (offset.y < minY) minY = offset.y;
                if (offset.y > maxY) maxY = offset.y;
            }

            shapeCenterOffset = new Vector2(
                (minX + maxX) * 0.5f * stepSize,
                (minY + maxY) * 0.5f * stepSize
            );

            float spriteWidth = (sprite != null && sprite.bounds.size.x > 0f) ? sprite.bounds.size.x : 1f;
            float blockScale = cellSize / spriteWidth;

            foreach (var offset in shapeDef.offsets)
            {
                GameObject blockObj = new GameObject($"Block_{offset.x}_{offset.y}");
                blockObj.transform.SetParent(transform);
                blockObj.transform.localPosition = new Vector3(
                    offset.x * stepSize - shapeCenterOffset.x,
                    offset.y * stepSize - shapeCenterOffset.y,
                    0f
                );
                blockObj.transform.localScale = Vector3.one * blockScale;

                SpriteRenderer sr = blockObj.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = shapeDef.blockColor;
                sr.sortingOrder = 10; // Luôn nổi lên trên bàn cờ khi kéo
                blockRenderers.Add(sr);
            }

            // Thiết lập Collider bao quanh toàn bộ khối để dễ chạm ngón tay
            float totalW = (maxX - minX + 1) * stepSize;
            float totalH = (maxY - minY + 1) * stepSize;
            boxCollider.size = new Vector2(totalW, totalH);
            boxCollider.offset = Vector2.zero;
        }

        private void Update()
        {
            HandlePointerInput();

            if (!isDragging && transform.position != slotPosition)
            {
                // Animate mượt mà trở lại vị trí khay ban đầu
                transform.position = Vector3.Lerp(transform.position, slotPosition, Time.deltaTime * returnSpeed);
                transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * shelfScale, Time.deltaTime * returnSpeed);
            }
        }

        private void HandlePointerInput()
        {
            if (Pointer.current == null) return;

            Vector2 screenPos = Pointer.current.position.ReadValue();
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 worldPos = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -cam.transform.position.z));
            worldPos.z = 0f;

            if (Pointer.current.press.wasPressedThisFrame)
            {
                // Kiểm tra xem vị trí chạm có trúng khối này không
                if (boxCollider.OverlapPoint(worldPos))
                {
                    StartDrag(worldPos);
                }
            }
            else if (Pointer.current.press.isPressed && isDragging)
            {
                ContinueDrag(worldPos);
            }
            else if (Pointer.current.press.wasReleasedThisFrame && isDragging)
            {
                EndDrag();
            }
        }

        private void StartDrag(Vector3 touchWorldPos)
        {
            isDragging = true;
            // Tính độ lệch kéo kèm khoảng nâng Y để ngón tay không che khối
            dragOffset = transform.position - touchWorldPos + new Vector3(0f, dragYOffset, 0f);
            transform.localScale = Vector3.one; // Phóng to 100% bằng kích thước ô bàn cờ
        }

        private void ContinueDrag(Vector3 touchWorldPos)
        {
            transform.position = touchWorldPos + dragOffset;

            if (GridManager.Instance == null) return;

            // Tính vị trí gốc (0,0) của khối trên lưới bàn cờ
            Vector3 anchorWorldPos = transform.position - (Vector3)shapeCenterOffset;
            Vector2Int gridPos = GridManager.Instance.WorldToGrid(anchorWorldPos);

            bool canPlace = GridManager.Instance.CanPlaceShape(shapeDef.offsets, gridPos.x, gridPos.y);
            GridManager.Instance.HighlightShapePreview(shapeDef.offsets, gridPos.x, gridPos.y, canPlace);
        }

        private void EndDrag()
        {
            isDragging = false;

            if (GridManager.Instance != null)
            {
                GridManager.Instance.ClearAllHighlights();

                Vector3 anchorWorldPos = transform.position - (Vector3)shapeCenterOffset;
                Vector2Int gridPos = GridManager.Instance.WorldToGrid(anchorWorldPos);

                Sprite activeSprite = blockRenderers.Count > 0 ? blockRenderers[0].sprite : null;

                if (GridManager.Instance.PlaceShape(shapeDef.offsets, gridPos.x, gridPos.y, activeSprite, shapeDef.blockColor))
                {
                    OnShapePlaced?.Invoke(this);
                    Destroy(gameObject);
                    return;
                }
            }

            // Nếu không đặt được, khối sẽ tự chạy về khay qua lerp ở Update()
        }
    }
}
