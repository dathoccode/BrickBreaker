using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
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
        [SerializeField] private float returnSpeed = 18f;

        private static DraggableShape activeDraggingShape;

        private ShapeDefinition shapeDef;
        private Vector3 slotPosition;
        private bool isDragging;
        private bool isReturningToSlot;
        private Vector2 shapeCenterOffset;
        private Vector2 touchHitboxHalfSize;
        private BoxCollider2D boxCollider;
        private readonly List<SpriteRenderer> blockRenderers = new List<SpriteRenderer>(9);
        private Camera mainCamera;
        private float activeShelfScale = 0.55f;
        private Vector3 targetScaleVector;

        public int SlotIndex { get; private set; }
        public ShapeDefinition Definition => shapeDef;

        public event Action<DraggableShape> OnShapePlaced;

        public void Init(ShapeDefinition definition, int slotIndex, Vector3 slotPos, Sprite defaultSprite, Vector2 slotHitboxSize = default)
        {
            shapeDef = definition;
            SlotIndex = slotIndex;
            slotPosition = slotPos;
            transform.position = slotPos;
            isDragging = false;
            isReturningToSlot = false;
            if (activeDraggingShape == this)
            {
                activeDraggingShape = null;
            }

            activeShelfScale = shelfScale;

            if (boxCollider == null)
            {
                boxCollider = GetComponent<BoxCollider2D>();
                // Tắt BoxCollider2D để tránh chi phí đồng bộ Physics2D mỗi FixedUpdate; dùng kiểm tra tọa độ toán học trực tiếp
                if (boxCollider != null) boxCollider.enabled = false;
            }

            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            Sprite activeSprite = definition.blockSprite != null ? definition.blockSprite : defaultSprite;
            BuildShapeVisuals(activeSprite, slotHitboxSize);
            targetScaleVector = Vector3.one * activeShelfScale;
            transform.localScale = targetScaleVector;
        }

        private void OnEnable()
        {
            Application.onBeforeRender += OnBeforeRenderUpdate;
        }

        private void OnDisable()
        {
            Application.onBeforeRender -= OnBeforeRenderUpdate;
            if (activeDraggingShape == this)
            {
                activeDraggingShape = null;
            }
            isDragging = false;
            isReturningToSlot = false;
        }

        private void BuildShapeVisuals(Sprite sprite, Vector2 slotHitboxSize)
        {
            if (shapeDef == null || shapeDef.offsets == null) return;

            float stepSize = GridManager.Instance != null ? GridManager.Instance.StepSize : 0.62f;
            float cellSize = GridManager.Instance != null ? GridManager.Instance.CellSize : 0.58f;

            // Tính toán tâm hình học của khối để căn giữa điểm chạm
            int minX = int.MaxValue, maxX = int.MinValue;
            int minY = int.MaxValue, maxY = int.MinValue;

            var offsets = shapeDef.offsets;
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector2Int offset = offsets[i];
                if (offset.x < minX) minX = offset.x;
                if (offset.x > maxX) maxX = offset.x;
                if (offset.y < minY) minY = offset.y;
                if (offset.y > maxY) maxY = offset.y;
            }

            int spanX = maxX - minX + 1;
            int spanY = maxY - minY + 1;
            int maxSpan = Mathf.Max(spanX, spanY);

            // Tự động thu gọn tỉ lệ hiển thị trên khay đối với khối 4-5 ô để không tràn sang khay bên cạnh
            if (maxSpan >= 5)
            {
                activeShelfScale = shelfScale * 0.68f;
            }
            else if (maxSpan == 4)
            {
                activeShelfScale = shelfScale * 0.82f;
            }
            else
            {
                activeShelfScale = shelfScale;
            }

            shapeCenterOffset = new Vector2(
                (minX + maxX) * 0.5f * stepSize,
                (minY + maxY) * 0.5f * stepSize
            );

            float spriteWidth = (sprite != null && sprite.bounds.size.x > 0f) ? sprite.bounds.size.x : 1f;
            Vector3 blockScaleVec = Vector3.one * (cellSize / spriteWidth);

            // Tái sử dụng (Object Pooling) các SpriteRenderer con thay vì tạo mới GameObject mỗi lượt
            while (blockRenderers.Count < offsets.Length)
            {
                int idx = blockRenderers.Count;
                GameObject blockObj = new GameObject($"Block_{idx}");
                blockObj.transform.SetParent(transform, false);
                SpriteRenderer sr = blockObj.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 10; // Luôn nổi lên trên bàn cờ khi kéo
                blockRenderers.Add(sr);
            }

            for (int i = 0; i < blockRenderers.Count; i++)
            {
                SpriteRenderer sr = blockRenderers[i];
                if (i < offsets.Length)
                {
                    Vector2Int offset = offsets[i];
                    Transform tr = sr.transform;
                    tr.localPosition = new Vector3(
                        offset.x * stepSize - shapeCenterOffset.x,
                        offset.y * stepSize - shapeCenterOffset.y,
                        0f
                    );
                    tr.localScale = blockScaleVec;

                    sr.sprite = sprite;
                    sr.color = shapeDef.blockColor;
                    sr.enabled = true;
                }
                else
                {
                    sr.enabled = false;
                }
            }

            // Thiết lập vùng chạm toán học (World-space AABB) cực nhạy, không phụ thuộc Physics2D
            if (slotHitboxSize.x > 0f && slotHitboxSize.y > 0f)
            {
                touchHitboxHalfSize = slotHitboxSize * 0.5f;
            }
            else
            {
                float totalW = spanX * stepSize * activeShelfScale;
                float totalH = spanY * stepSize * activeShelfScale;
                touchHitboxHalfSize = new Vector2(totalW * 0.5f, totalH * 0.5f);
            }
        }

        private void Update()
        {
            HandlePointerInput();

            if (!isDragging && isReturningToSlot)
            {
                float t = Mathf.Clamp01(Time.deltaTime * returnSpeed);
                transform.position = Vector3.Lerp(transform.position, slotPosition, t);
                transform.localScale = Vector3.Lerp(transform.localScale, targetScaleVector, t);

                if ((transform.position - slotPosition).sqrMagnitude < 0.0001f)
                {
                    transform.position = slotPosition;
                    transform.localScale = targetScaleVector;
                    isReturningToSlot = false;
                }
            }
        }

        private void OnBeforeRenderUpdate()
        {
            // Lấy mẫu vị trí cảm ứng lần cuối ngay trước khi GPU vẽ khung hình để giảm tối đa độ trễ kéo thả
            if (!isDragging || Time.timeScale == 0f) return;

            if (TryReadPointerPosition(out Vector2 screenPos) && TryScreenToWorld(screenPos, out Vector3 worldPos))
            {
                transform.position = new Vector3(worldPos.x, worldPos.y + dragYOffset, 0f);
            }
        }

        private void HandlePointerInput()
        {
            if (Time.timeScale == 0f) return;

            if (BlockClash.UI.UIManager.Instance != null && BlockClash.UI.UIManager.Instance.IsBlockingGameplayInput)
            {
                if (isDragging)
                {
                    CancelDrag();
                }
                return;
            }

            // Nếu một khối khác đang được kéo thì bỏ qua ngay, không tốn chi phí tính toán
            if (activeDraggingShape != null && activeDraggingShape != this)
            {
                return;
            }

            if (!TryGetPointerState(out Vector2 screenPos, out bool wasPressed, out bool isPressed, out bool wasReleased))
            {
                return;
            }

            if (!wasPressed && !isDragging)
            {
                return;
            }

            if (!TryScreenToWorld(screenPos, out Vector3 worldPos))
            {
                return;
            }

            if (wasPressed && !isDragging)
            {
                if (IsPointOverSlot(worldPos))
                {
                    StartDrag(worldPos);
                }
            }
            else if (isDragging)
            {
                if (wasReleased || !isPressed)
                {
                    ContinueDrag(worldPos);
                    EndDrag();
                }
                else
                {
                    ContinueDrag(worldPos);
                }
            }
        }

        private static bool TryGetPointerState(out Vector2 screenPos, out bool wasPressed, out bool isPressed, out bool wasReleased)
        {
            // Ưu tiên đọc trực tiếp từ Touchscreen trên điện thoại để bỏ qua lớp trung gian Pointer ảo
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                TouchControl touch = touchscreen.primaryTouch;
                wasPressed = touch.press.wasPressedThisFrame;
                isPressed = touch.press.isPressed;
                wasReleased = touch.press.wasReleasedThisFrame;

                if (wasPressed || isPressed || wasReleased)
                {
                    screenPos = touch.position.ReadValue();
                    return true;
                }
            }

            Pointer pointer = Pointer.current;
            if (pointer != null)
            {
                wasPressed = pointer.press.wasPressedThisFrame;
                isPressed = pointer.press.isPressed;
                wasReleased = pointer.press.wasReleasedThisFrame;
                screenPos = pointer.position.ReadValue();
                return true;
            }

            screenPos = default;
            wasPressed = false;
            isPressed = false;
            wasReleased = false;
            return false;
        }

        private static bool TryReadPointerPosition(out Vector2 screenPos)
        {
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen != null && touchscreen.primaryTouch.press.isPressed)
            {
                screenPos = touchscreen.primaryTouch.position.ReadValue();
                return true;
            }

            Pointer pointer = Pointer.current;
            if (pointer != null && pointer.press.isPressed)
            {
                screenPos = pointer.position.ReadValue();
                return true;
            }

            screenPos = default;
            return false;
        }

        private bool TryScreenToWorld(Vector2 screenPos, out Vector3 worldPos)
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null)
            {
                worldPos = default;
                return false;
            }

            worldPos = mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -mainCamera.transform.position.z));
            worldPos.z = 0f;
            return true;
        }

        private bool IsPointOverSlot(Vector3 worldPos)
        {
            // Kiểm tra đồng thời quanh vị trí khay gốc và vị trí hiện tại của khối (nếu đang bay về khay)
            if (Mathf.Abs(worldPos.x - slotPosition.x) <= touchHitboxHalfSize.x &&
                Mathf.Abs(worldPos.y - slotPosition.y) <= touchHitboxHalfSize.y)
            {
                return true;
            }

            Vector3 currentPos = transform.position;
            return Mathf.Abs(worldPos.x - currentPos.x) <= touchHitboxHalfSize.x &&
                   Mathf.Abs(worldPos.y - currentPos.y) <= touchHitboxHalfSize.y;
        }

        private void StartDrag(Vector3 touchWorldPos)
        {
            isDragging = true;
            isReturningToSlot = false;
            activeDraggingShape = this;
            transform.localScale = Vector3.one;

            // Cập nhật vị trí và highlight ngay trong frame đầu tiên chạm tay (0-frame delay)
            ContinueDrag(touchWorldPos);

            if (BlockClash.Audio.AudioManager.Instance != null)
            {
                BlockClash.Audio.AudioManager.Instance.PlayPickup();
            }
        }

        private void ContinueDrag(Vector3 touchWorldPos)
        {
            transform.position = new Vector3(touchWorldPos.x, touchWorldPos.y + dragYOffset, 0f);

            GridManager grid = GridManager.Instance;
            if (grid == null) return;

            // Tính vị trí gốc (0,0) của khối trên lưới bàn cờ
            Vector3 anchorWorldPos = new Vector3(
                transform.position.x - shapeCenterOffset.x,
                transform.position.y - shapeCenterOffset.y,
                0f
            );
            Vector2Int gridPos = grid.WorldToGrid(anchorWorldPos);

            bool canPlace = grid.CanPlaceShape(shapeDef.offsets, gridPos.x, gridPos.y);
            grid.HighlightShapePreview(shapeDef.offsets, gridPos.x, gridPos.y, canPlace);
        }

        private void EndDrag()
        {
            isDragging = false;
            if (activeDraggingShape == this)
            {
                activeDraggingShape = null;
            }

            GridManager grid = GridManager.Instance;
            if (grid != null)
            {
                grid.ClearAllHighlights();

                Vector3 anchorWorldPos = new Vector3(
                    transform.position.x - shapeCenterOffset.x,
                    transform.position.y - shapeCenterOffset.y,
                    0f
                );
                Vector2Int gridPos = grid.WorldToGrid(anchorWorldPos);

                Sprite activeSprite = blockRenderers.Count > 0 ? blockRenderers[0].sprite : null;

                if (grid.PlaceShape(shapeDef.offsets, gridPos.x, gridPos.y, activeSprite, shapeDef.blockColor))
                {
                    gameObject.SetActive(false);
                    OnShapePlaced?.Invoke(this);
                    return;
                }
            }

            // Nếu không đặt được, kích hoạt trạng thái bay mượt về khay
            isReturningToSlot = true;
        }

        private void CancelDrag()
        {
            isDragging = false;
            isReturningToSlot = true;
            if (activeDraggingShape == this)
            {
                activeDraggingShape = null;
            }
            if (GridManager.Instance != null)
            {
                GridManager.Instance.ClearAllHighlights();
            }
        }
    }
}
