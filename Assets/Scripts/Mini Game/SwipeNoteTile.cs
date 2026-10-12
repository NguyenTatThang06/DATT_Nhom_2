using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SwipeNoteTile : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [Header("Cấu hình di chuyển")]
    public float fallSpeed = 600f; 
    public int laneIndex;          
    
    [Header("Cấu hình màu sắc chuẩn")]
    public Color normalColor = Color.white;                   // Màu trắng khi nốt đang rơi
    public Color holdColor = new Color(0.65f, 0.15f, 0.95f, 1f); // Màu tím khi đè giữ

    private bool isProcessed = false;
    private bool isHolding = false;
    
    private float noteDuration; 
    private float holdTime = 0f; 
    private RectTransform rectTransform;
    private Image noteImage;
    private float initialHeight;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        noteImage = GetComponent<Image>();
        
        noteDuration = rectTransform.rect.height / fallSpeed;
        initialHeight = rectTransform.rect.height;

        // BẮT BUỘC: Khi vừa sinh ra (rơi xuống), ép nó về màu Trắng tinh khôi
        if (noteImage != null)
        {
            noteImage.color = normalColor;
            noteImage.raycastTarget = true; 
        }
    }

    void Update()
    {
        // Nốt rớt xuống đều đặn
        transform.Translate(Vector3.down * fallSpeed * Time.deltaTime);

        // Rớt qua đáy màn hình mà không giữ -> Miss
        if (transform.localPosition.y < -600f && !isProcessed)
        {
            isProcessed = true;
            Destroy(gameObject);
        }

        // Khi đang đè giữ chuột/tay
        if (isHolding && !isProcessed)
        {
            holdTime += Time.deltaTime;

            float requiredHoldTime = noteDuration * 0.85f;
            float progress = Mathf.Clamp01(holdTime / requiredHoldTime);

            // Thu ngắn chiều cao nốt dần đều từ dưới lên (tạo hiệu ứng nuốt dần nốt)
            float currentH = Mathf.Lerp(initialHeight, 0f, progress);
            rectTransform.sizeDelta = new Vector2(rectTransform.sizeDelta.x, currentH);

            // Giữ đủ thời gian -> Hoàn thành nốt, tự biến mất
            if (progress >= 1f)
            {
                isProcessed = true;
                Destroy(gameObject);
            }
        }
    }

    // NGƯỜI CHƠI ẤN XUỐNG
    public void OnPointerDown(PointerEventData eventData)
    {
        if (isProcessed) return;
        
        isHolding = true; 
        holdTime = 0f;

        // Vừa bấm vào là chuyển sang MÀU TÍM ngay lập tức
        if (noteImage != null)
        {
            noteImage.color = holdColor;
        }
    }

    // NGƯỜI CHƠI NHẢ TAY SỚM
    public void OnPointerUp(PointerEventData eventData)
    {
        if (isHolding && !isProcessed)
        {
            isHolding = false;
            isProcessed = true;
            Destroy(gameObject); // Thả sớm coi như hụt nốt
        }
    }
}