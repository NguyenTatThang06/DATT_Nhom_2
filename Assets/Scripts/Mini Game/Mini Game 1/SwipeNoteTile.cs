using UnityEngine;
using UnityEngine.UI;

public class SwipeNoteTile : MonoBehaviour
{
    [Header("Cấu hình di chuyển")]
    public float fallSpeed = 600f; 
    public int laneIndex;          
    
    [Header("Màu sắc")]
    public Color normalColor = Color.white;
    public Color holdColor = new Color(0.65f, 0.15f, 0.95f, 1f); 

    [Header("Vùng Phán Xét")]
    public float hitZoneTop = -150f;
    public float hitZoneBottom = -450f;
    
    [Tooltip("Vạch chuẩn để tính điểm (Nằm giữa Hit Zone)")]
    public float judgmentLineY = -300f; 

    [Header("Tỉ lệ hoàn thành (0.85 = Đuôi nốt chạy qua 85% là mất)")]
    [Range(0.5f, 1f)]
    public float completionThreshold = 0.85f; 

    private bool isProcessed = false;
    public bool isHolding { get; private set; } = false; 
    
    private RectTransform rectTransform;
    private Image noteImage;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>(); 
        noteImage = GetComponent<Image>();
        
        if (noteImage != null)
        {
            noteImage.color = normalColor;
            noteImage.raycastTarget = false; 
        }
    }

    void Update()
    {
        if (isProcessed) return;

        // Cho nốt rớt xuống đều đặn
        transform.Translate(Vector3.down * fallSpeed * Time.deltaTime);

        // Lấy tọa độ Đuôi nốt (mép trên cùng đang trôi xuống)
        float topEdgeY = transform.localPosition.y + (rectTransform.rect.height * (1f - rectTransform.pivot.y));

        // NẾU BRO ĐANG ĐÈ PHÍM
        if (isHolding)
        {
            // Tính mốc 85%: Khi đuôi nốt chỉ còn cách vạch chuẩn 15% chiều dài nốt
            float targetY = judgmentLineY + (rectTransform.rect.height * (1f - completionThreshold));

            // Đuôi nốt vừa lọt qua mốc 85% -> LẬP TỨC NỔ SUCCESS!
            if (topEdgeY <= targetY)
            {
                CompleteNote();
                return;
            }
        }

        // --- ĐOẠN CHECK TRƯỢT ---
        // Nếu đuôi nốt trôi qua hẳn xuống tít dưới mà bro không đè phím -> Miss
        if (topEdgeY < hitZoneBottom - 200f)
        {
             MissNote(); 
        }
    }

    public bool IsInHitZone()
    {
        // Tính mép dưới cùng (đầu nốt) lọt vào khoảng -150 đến -450 thì cho bấm
        float bottomEdgeY = transform.localPosition.y - (rectTransform.rect.height * rectTransform.pivot.y);
        return bottomEdgeY <= hitZoneTop && bottomEdgeY >= hitZoneBottom;
    }

    public void StartHolding()
    {
        if (isProcessed) return;
        isHolding = true;
        if (noteImage != null) noteImage.color = holdColor;
    }

    public void StopHolding()
    {
        if (isHolding && !isProcessed)
        {
            isHolding = false;
            
            // Bro lỡ nhả tay giữa chừng TRƯỚC KHI nốt chạy đủ 85% -> Chém Miss luôn
            MissNote(); 
        }
    }

    private void CompleteNote()
    {
        isProcessed = true;
        Debug.Log($"[SUCCESS] Đã giữ qua 85% nốt dài - Làn {laneIndex}");
        Destroy(gameObject);
    }

    private void MissNote()
    {
        isProcessed = true;
        Debug.Log($"[MISS] Trượt nốt dài - Làn {laneIndex}");
        Destroy(gameObject);
    }
}