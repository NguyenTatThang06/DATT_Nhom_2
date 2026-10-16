using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MoveButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField, Min(0f)] private float holdDuration = 2f;

    private RectTransform rectTransform;
    private RectTransform parentRectTransform;
    private bool isPointerHeld;
    private bool isDragging;
    private int activePointerId;
    private float holdStartedAt;
    private Vector2 pointerPosition;
    private Vector2 pointerOffset;
    private float localPositionZ;
    private Camera eventCamera;
    private Image holdProgressImage;
    private Image.Type originalImageType;
    private Image.FillMethod originalFillMethod;
    private int originalFillOrigin;
    private bool originalFillClockwise;
    private float originalFillAmount;
    private bool holdFeedbackActive;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        parentRectTransform = transform.parent as RectTransform;
        holdProgressImage = GetComponent<Image>();
        if (holdProgressImage == null && TryGetComponent(out Button button))
        {
            holdProgressImage = button.targetGraphic as Image;
        }

        if (rectTransform == null || parentRectTransform == null)
        {
            Debug.LogError($"{gameObject.name}: MoveButton cần nằm trên UI object có RectTransform và có parent RectTransform.", this);
            enabled = false;
            return;
        }

        if (holdProgressImage == null)
        {
            Debug.LogWarning($"{gameObject.name}: MoveButton không tìm thấy Image để hiển thị tiến trình nhấn giữ.", this);
        }
    }

    private void Update()
    {
        if (!isPointerHeld)
        {
            return;
        }

        float heldDuration = Time.unscaledTime - holdStartedAt;
        if (holdProgressImage != null)
        {
            holdProgressImage.fillAmount = holdDuration <= 0f
                ? 1f
                : Mathf.Clamp01(heldDuration / holdDuration);
        }

        if (!isDragging && heldDuration >= holdDuration)
        {
            isDragging = true;
            MoveToPointer();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (isPointerHeld)
        {
            return;
        }

        isPointerHeld = true;
        isDragging = false;
        activePointerId = eventData.pointerId;
        holdStartedAt = Time.unscaledTime;
        pointerPosition = eventData.position;
        eventCamera = eventData.pressEventCamera;
        localPositionZ = rectTransform.localPosition.z;
        StartHoldFeedback();

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRectTransform,
                pointerPosition,
                eventCamera,
                out Vector2 pointerLocalPosition))
        {
            Vector3 objectLocalPosition = rectTransform.localPosition;
            pointerOffset = pointerLocalPosition - new Vector2(objectLocalPosition.x, objectLocalPosition.y);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        UpdatePointerPosition(eventData);
        if (isDragging)
        {
            MoveToPointer();
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        UpdatePointerPosition(eventData);
        if (isDragging)
        {
            MoveToPointer();
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        UpdatePointerPosition(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointerId)
        {
            return;
        }

        UpdatePointerPosition(eventData);
        isPointerHeld = false;
        isDragging = false;
        StopHoldFeedback();
    }

    private void OnDisable()
    {
        isPointerHeld = false;
        isDragging = false;
        StopHoldFeedback();
    }

    private void StartHoldFeedback()
    {
        if (holdProgressImage == null || holdFeedbackActive)
        {
            return;
        }

        holdFeedbackActive = true;
        originalImageType = holdProgressImage.type;
        originalFillMethod = holdProgressImage.fillMethod;
        originalFillOrigin = holdProgressImage.fillOrigin;
        originalFillClockwise = holdProgressImage.fillClockwise;
        originalFillAmount = holdProgressImage.fillAmount;

        holdProgressImage.type = Image.Type.Filled;
        holdProgressImage.fillMethod = Image.FillMethod.Horizontal;
        holdProgressImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        holdProgressImage.fillAmount = 0f;
    }

    private void StopHoldFeedback()
    {
        if (holdProgressImage == null || !holdFeedbackActive)
        {
            return;
        }

        holdProgressImage.type = originalImageType;
        holdProgressImage.fillMethod = originalFillMethod;
        holdProgressImage.fillOrigin = originalFillOrigin;
        holdProgressImage.fillClockwise = originalFillClockwise;
        holdProgressImage.fillAmount = originalFillAmount;
        holdFeedbackActive = false;
    }

    private void UpdatePointerPosition(PointerEventData eventData)
    {
        if (eventData.pointerId == activePointerId)
        {
            pointerPosition = eventData.position;
        }
    }

    private void MoveToPointer()
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRectTransform,
                pointerPosition,
                eventCamera,
                out Vector2 pointerLocalPosition))
        {
            return;
        }

        rectTransform.localPosition = new Vector3(
            pointerLocalPosition.x - pointerOffset.x,
            pointerLocalPosition.y - pointerOffset.y,
            localPositionZ
        );
    }
}
