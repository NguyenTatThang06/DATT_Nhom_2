using UnityEngine;
using UnityEngine.EventSystems;

public class MobileJoystick : MonoBehaviour,
    IPointerDownHandler,
    IDragHandler,
    IPointerUpHandler
{
    [SerializeField] private RectTransform background;
    [SerializeField] private RectTransform handle;

    private float handleLimit;

    public Vector2 Direction { get; private set; }

    private void Start()
    {
        handleLimit = background.sizeDelta.x / 2f;
        Direction = Vector2.zero;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            background,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 localPoint
        );

        Vector2 direction = localPoint / handleLimit;

        Direction = Vector2.ClampMagnitude(direction, 1f);

        handle.anchoredPosition = Direction * handleLimit;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Direction = Vector2.zero;

        handle.anchoredPosition = Vector2.zero;
    }
}