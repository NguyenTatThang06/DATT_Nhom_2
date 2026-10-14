using UnityEngine;
using UnityEngine.UI;

public class NoteTile : MonoBehaviour
{
    [Header("Cấu hình di chuyển")]
    public float fallSpeed = 600f; 
    public int laneIndex;          

    [Header("Tâm Timing Zone (Thay đổi tùy UI của bro)")]
    public float judgmentLineY = -300f; // Tọa độ Y của vạch chuẩn

    // Khoảng cách sai số cho phép tính từ tâm vạch chuẩn (judgmentLineY)
    [Header("Khoảng cách phán xét")]
    public float perfectDistance = 30f;  // Gần tâm nhất
    public float greatDistance = 80f;    // Xa hơn chút
    public float coolDistance = 150f;    // Ngoài rìa

    private bool isProcessed = false;
    private RectTransform rectTransform;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        Image img = GetComponent<Image>();
        if (img != null) img.raycastTarget = false;
    }

    void Update()
    {
        if (isProcessed) return;

        transform.Translate(Vector3.down * fallSpeed * Time.deltaTime);

        // Trôi qua hẳn vùng Cool mà chưa ai bấm -> Mới tính là Miss
        if (transform.localPosition.y < judgmentLineY - coolDistance - 50f && !isProcessed)
        {
            MissNote();
        }
    }

    // Kiểm tra xem nốt có nằm trong vùng Cool trở lên không để InputManager bắt
    public bool IsInHitZone()
    {
        float distance = Mathf.Abs(transform.localPosition.y - judgmentLineY);
        return distance <= coolDistance;
    }

    public void HitNote()
    {
        if (isProcessed) return;
        isProcessed = true;

        // Tính khoảng cách từ tâm nốt đến vạch chuẩn
        float distance = Mathf.Abs(transform.localPosition.y - judgmentLineY);
        string judgmentResult = "";

        // So sánh khoảng cách để đưa ra kết quả
        if (distance <= perfectDistance)
        {
            judgmentResult = "Perfect";
        }
        else if (distance <= greatDistance)
        {
            judgmentResult = "Great";
        }
        else if (distance <= coolDistance)
        {
            judgmentResult = "Cool";
        }
        else
        {
            judgmentResult = "Miss"; // Đề phòng bấm sai
        }

        // Gọi UI hiển thị chữ
        if (JudgmentUIManager.Instance != null && judgmentResult != "Miss")
        {
            JudgmentUIManager.Instance.ShowJudgment(judgmentResult);
        }
        else if(JudgmentUIManager.Instance != null && judgmentResult == "Miss")
        {
             JudgmentUIManager.Instance.ShowJudgment("Miss");
        }


        Debug.Log($"[{judgmentResult}] Ấn nốt ngắn - Làn {laneIndex}");
        Destroy(gameObject);
    }

    private void MissNote()
    {
        isProcessed = true;
        if (JudgmentUIManager.Instance != null)
        {
            JudgmentUIManager.Instance.ShowJudgment("Miss");
        }
        Debug.Log($"[MISS] Trượt nốt ngắn - Làn {laneIndex}");
        Destroy(gameObject);
    }
}