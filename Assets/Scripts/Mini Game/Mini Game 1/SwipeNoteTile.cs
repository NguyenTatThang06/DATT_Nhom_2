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

    [Header("Tâm Timing Zone (Thay đổi tùy UI của bro)")]
    public float judgmentLineY = -300f; // Vạch chuẩn

    [Header("Khoảng cách phán xét (Dùng lúc BẮT ĐẦU bấm)")]
    public float perfectDistance = 30f;  
    public float greatDistance = 80f;    
    public float coolDistance = 150f;    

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

        transform.Translate(Vector3.down * fallSpeed * Time.deltaTime);

        float topEdgeY = transform.localPosition.y + (rectTransform.rect.height * (1f - rectTransform.pivot.y));

        if (isHolding)
        {
            float targetY = judgmentLineY + (rectTransform.rect.height * (1f - completionThreshold));

            if (topEdgeY <= targetY)
            {
                CompleteNote();
                return;
            }
        }

        // Trượt
        if (topEdgeY < judgmentLineY - coolDistance - 100f)
        {
             MissNote(); 
        }
    }

    // InputManager kiểm tra Mép Dưới lọt vào vùng Cool chưa
    public bool IsInHitZone()
    {
        float bottomEdgeY = transform.localPosition.y - (rectTransform.rect.height * rectTransform.pivot.y);
        float distance = Mathf.Abs(bottomEdgeY - judgmentLineY);
        return distance <= coolDistance;
    }

    public void StartHolding()
    {
        if (isProcessed) return;
        isHolding = true;
        if (noteImage != null) noteImage.color = holdColor;

        // Tính điểm Mép Dưới của nốt để phán xét
        float bottomEdgeY = transform.localPosition.y - (rectTransform.rect.height * rectTransform.pivot.y);
        float distance = Mathf.Abs(bottomEdgeY - judgmentLineY);
        string judgmentResult = "";

        if (distance <= perfectDistance) judgmentResult = "Perfect";
        else if (distance <= greatDistance) judgmentResult = "Great";
        else if (distance <= coolDistance) judgmentResult = "Cool";
        else judgmentResult = "Miss"; // Bấm hụt

        // Gọi UI
        if (JudgmentUIManager.Instance != null && judgmentResult != "Miss")
        {
            JudgmentUIManager.Instance.ShowJudgment(judgmentResult);
        }
        else if(JudgmentUIManager.Instance != null && judgmentResult == "Miss")
        {
            // Bấm sai lúc đầu -> Trượt luôn
             MissNote();
             return;
        }

        Debug.Log($"[{judgmentResult}] Bắt đầu nốt dài - Làn {laneIndex}");
    }

    public void StopHolding()
    {
        if (isHolding && !isProcessed)
        {
            isHolding = false;
            MissNote(); 
        }
    }

    private void CompleteNote()
    {
        isProcessed = true;
        // Có thể hiện thêm text Perfect/Great khi hoàn thành nốt dài nếu muốn
        Debug.Log($"[HOÀN THÀNH] Nốt dài - Làn {laneIndex}");
        Destroy(gameObject);
    }

    private void MissNote()
    {
        isProcessed = true;
        if (JudgmentUIManager.Instance != null)
        {
            JudgmentUIManager.Instance.ShowJudgment("Miss");
        }
        Debug.Log($"[MISS] Trượt nốt dài - Làn {laneIndex}");
        Destroy(gameObject);
    }
}