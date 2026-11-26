using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using BlockClash.Manager;

namespace BlockClash.Shapes
{
    [RequireComponent(typeof(RectTransform))]
    public class DraggableShape : MonoBehaviour
    {
        [Header("Drag Feel Settings")]
        [SerializeField] private float shelfScale = 0.55f;
        [SerializeField] private float dragYOffset = 220f;
        [SerializeField] private float returnSpeed = 18f;

        private static DraggableShape activeDraggingShape;

        private ShapeDefinition shapeDef;
        private RectTransform rectTransform;
        private RectTransform slotRect;
        private Canvas parentCanvas;
        private bool isDragging;
        private bool isReturningToSlot;
        private Vector2 shapeCenterOffset;
        private readonly List<Image> blockImages = new List<Image>(9);
        private float activeShelfScale = 0.55f;
        private Vector3 targetScaleVector;

        public int SlotIndex { get; private set; }
        public ShapeDefinition Definition => shapeDef;

        public event Action<DraggableShape> OnShapePlaced;

        public void Init(ShapeDefinition definition, int slotIndex, RectTransform slotTransform, Sprite defaultSprite)
        {
            shapeDef = definition;
            SlotIndex = slotIndex;
            slotRect = slotTransform;

            if (rectTransform == null)
            {
                rectTransform = GetComponent<RectTransform>();
            }

            if (parentCanvas == null)
            {
                parentCanvas = GetComponentInParent<Canvas>();
            }

            rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = Vector2.zero;

            isDragging = false;
            isReturningToSlot = false;
            if (activeDraggingShape == this)
            {
                activeDraggingShape = null;
            }

            activeShelfScale = shelfScale;

            Sprite activeSprite = definition.blockSprite != null ? definition.blockSprite : defaultSprite;
            BuildShapeVisuals(activeSprite);
            targetScaleVector = Vector3.one * activeShelfScale;
            rectTransform.localScale = targetScaleVector;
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

        private void BuildShapeVisuals(Sprite sprite)
        {
            if (shapeDef == null || shapeDef.offsets == null) return;

            float stepSize = GridManager.Instance != null ? GridManager.Instance.StepSize : 125f;
            float cellSize = GridManager.Instance != null ? GridManager.Instance.CellSize : 125f;

            // Tính toán tâm hình học của khối để căn giữa điểm chạm và căn giữa trong Slot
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

            // Tự động thu gọn tỉ lệ hiển thị trên Slot đối với khối 4-5 ô để không tràn sang Slot bên cạnh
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

            if (slotRect != null && slotRect.rect.width > 10f && slotRect.rect.height > 10f)
            {
                float maxFitW = (slotRect.rect.width * 0.88f) / (spanX * stepSize);
                float maxFitH = (slotRect.rect.height * 0.88f) / (spanY * stepSize);
                activeShelfScale = Mathf.Min(activeShelfScale, maxFitW, maxFitH);
            }

            shapeCenterOffset = new Vector2(
                (minX + maxX) * 0.5f * stepSize,
                (minY + maxY) * 0.5f * stepSize
            );

            rectTransform.sizeDelta = new Vector2(spanX * stepSize, spanY * stepSize);

            // Tái sử dụng (Object Pooling) các UI Image con thay vì tạo mới GameObject mỗi lượt
            while (blockImages.Count < offsets.Length)
            {
                int idx = blockImages.Count;
                GameObject blockObj = new GameObject($"Block_{idx}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                blockObj.transform.SetParent(rectTransform, false);
                Image img = blockObj.GetComponent<Image>();
                img.raycastTarget = false;
                blockImages.Add(img);
            }

            Vector2 blockSizeVec = new Vector2(cellSize, cellSize);

            for (int i = 0; i < blockImages.Count; i++)
            {
                Image img = blockImages[i];
                if (i < offsets.Length)
                {
                    Vector2Int offset = offsets[i];
                    RectTransform blockRect = img.rectTransform;
                    blockRect.anchorMin = new Vector2(0.5f, 0.5f);
                    blockRect.anchorMax = new Vector2(0.5f, 0.5f);
                    blockRect.pivot = new Vector2(0.5f, 0.5f);
                    blockRect.sizeDelta = blockSizeVec;
                    blockRect.anchoredPosition = new Vector2(
                        offset.x * stepSize - shapeCenterOffset.x,
                        offset.y * stepSize - shapeCenterOffset.y
                    );
                    blockRect.localScale = Vector3.one;

                    img.sprite = sprite;
                    img.color = shapeDef.blockColor;
                    img.enabled = true;
                }
                else
                {
                    img.enabled = false;
                }
            }
        }

        private void Update()
        {
            HandlePointerInput();

            if (!isDragging && isReturningToSlot)
            {
                float t = Mathf.Clamp01(Time.deltaTime * returnSpeed);
                rectTransform.anchoredPosition = Vector2.Lerp(rectTransform.anchoredPosition, Vector2.zero, t);
                rectTransform.localScale = Vector3.Lerp(rectTransform.localScale, targetScaleVector, t);

                if (rectTransform.anchoredPosition.sqrMagnitude < 0.25f)
                {
                    rectTransform.anchoredPosition = Vector2.zero;
                    rectTransform.localScale = targetScaleVector;
                    isReturningToSlot = false;
                }
            }
        }

        private void OnBeforeRenderUpdate()
        {
            // Lấy mẫu vị trí cảm ứng lần cuối ngay trước khi GPU vẽ khung hình để giảm tối đa độ trễ kéo thả
            if (!isDragging || Time.timeScale == 0f) return;

            if (TryReadPointerPosition(out Vector2 screenPos))
            {
                UpdateDraggedAnchoredPosition(screenPos);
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

            if (wasPressed && !isDragging)
            {
                if (IsPointOverSlot(screenPos))
                {
                    StartDrag(screenPos);
                }
            }
            else if (isDragging)
            {
                if (wasReleased || !isPressed)
                {
                    ContinueDrag(screenPos);
                    EndDrag();
                }
                else
                {
                    ContinueDrag(screenPos);
                }
            }
        }

        private static bool TryGetPointerState(out Vector2 screenPos, out bool wasPressed, out bool isPressed, out bool wasReleased)
        {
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

        private Camera GetCanvasCamera()
        {
            if (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                if (parentCanvas.worldCamera == null)
                {
                    Debug.LogWarning($"[{nameof(DraggableShape)}] Canvas '{parentCanvas.name}' không ở chế độ ScreenSpaceOverlay nhưng chưa gán reference 'worldCamera'!", parentCanvas);
                }
                return parentCanvas.worldCamera;
            }

            return null;
        }

        private bool IsPointOverSlot(Vector2 screenPos)
        {
            Camera uiCam = GetCanvasCamera();
            if (slotRect != null && slotRect.rect.width > 1f && slotRect.rect.height > 1f)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(slotRect, screenPos, uiCam))
                {
                    return true;
                }
            }

            return RectTransformUtility.RectangleContainsScreenPoint(rectTransform, screenPos, uiCam);
        }

        private float GetEffectiveDragYOffset()
        {
            if (dragYOffset > 0f && dragYOffset < 10f)
            {
                float cellSize = GridManager.Instance != null ? GridManager.Instance.CellSize : 125f;
                return dragYOffset * cellSize * 1.4f;
            }
            return dragYOffset;
        }

        private void UpdateDraggedAnchoredPosition(Vector2 screenPos)
        {
            if (slotRect == null) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(slotRect, screenPos, GetCanvasCamera(), out Vector2 localPoint))
            {
                rectTransform.anchoredPosition = new Vector2(localPoint.x, localPoint.y + GetEffectiveDragYOffset());
            }
        }

        private Vector3 GetAnchorBlockWorldPosition()
        {
            return rectTransform.TransformPoint(new Vector3(-shapeCenterOffset.x, -shapeCenterOffset.y, 0f));
        }

        private void StartDrag(Vector2 screenPos)
        {
            isDragging = true;
            isReturningToSlot = false;
            activeDraggingShape = this;
            rectTransform.localScale = Vector3.one;

            ContinueDrag(screenPos);

            if (BlockClash.Audio.AudioManager.Instance != null)
            {
                BlockClash.Audio.AudioManager.Instance.PlayPickup();
            }
        }

        private void ContinueDrag(Vector2 screenPos)
        {
            UpdateDraggedAnchoredPosition(screenPos);

            GridManager grid = GridManager.Instance;
            if (grid == null) return;

            Vector3 anchorWorldPos = GetAnchorBlockWorldPosition();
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

                Vector3 anchorWorldPos = GetAnchorBlockWorldPosition();
                Vector2Int gridPos = grid.WorldToGrid(anchorWorldPos);

                Sprite activeSprite = blockImages.Count > 0 ? blockImages[0].sprite : null;

                if (grid.PlaceShape(shapeDef.offsets, gridPos.x, gridPos.y, activeSprite, shapeDef.blockColor))
                {
                    gameObject.SetActive(false);
                    OnShapePlaced?.Invoke(this);
                    return;
                }
            }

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
