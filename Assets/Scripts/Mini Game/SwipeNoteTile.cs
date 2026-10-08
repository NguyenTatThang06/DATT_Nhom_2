using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI; 

public class SwipeNoteTile : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("Cấu hình di chuyển")]
    public float fallSpeed = 600f; 
    public int laneIndex;          
    public float interactableY = -300f; // Chống bấm sớm
    
    [Header("Cấu hình Vuốt & Màu sắc")]
    public float swipeDistanceThreshold = 80f; // Quãng đường vuốt (ngắn thôi cho dễ)
    public float maxSwipeTime = 0.3f;          // Thời gian tối đa (Vuốt chậm quá không tính)
    public Color targetColor = new Color(1f, 0.5f, 0f, 1f); // Màu khi vuốt xong (Cam)

    private bool isProcessed = false;
    private bool isValidTouch = false; 
    private Vector2 startTouchPos;
    private float startTouchTime; 
    private Image noteImage;
    private Color originalColor; // Lưu màu gốc

    void Awake()
    {
        noteImage = GetComponent<Image>();
        if (noteImage != null) originalColor = noteImage.color;
    }

    void Update()
    {
        transform.Translate(Vector3.down * fallSpeed * Time.deltaTime);

        if (transform.localPosition.y < -600f && !isProcessed)
        {
            isProcessed = true;
            Destroy(gameObject);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (isProcessed || transform.localPosition.y > interactableY) return;

        isValidTouch = true;
        startTouchPos = eventData.position; 
        startTouchTime = Time.time; 
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (isProcessed || !isValidTouch) return; 

        float swipeDistance = Vector2.Distance(startTouchPos, eventData.position);
        float timeElapsed = Time.time - startTouchTime; 

        // --- TRẢ LẠI MÀU CHO BRO: Vuốt tới đâu đổi màu tới đó ---
        float progress = Mathf.Clamp01(swipeDistance / swipeDistanceThreshold);
        if (noteImage != null)
        {
            noteImage.color = Color.Lerp(originalColor, targetColor, progress);
        }

        // --- NẾU KÉO ĐỦ ĐỘ DÀI ---
        if (swipeDistance >= swipeDistanceThreshold)
        {
            if (timeElapsed <= maxSwipeTime) // Vuốt nhanh 
            {
                isProcessed = true;
                Destroy(gameObject); // Nổ nốt
            }
            else // Vuốt lề mề
            {
                isValidTouch = false; 
                if (noteImage != null) noteImage.color = originalColor; // Trả lại màu gốc báo xịt
            }
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        // Nhấc tay sớm thì trả lại màu cũ
        if (!isProcessed && noteImage != null && isValidTouch)
        {
            noteImage.color = originalColor;
            isValidTouch = false; 
        }
    }
}