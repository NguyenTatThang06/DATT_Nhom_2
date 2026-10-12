using UnityEngine;
using UnityEngine.UI;

public class NoteTile : MonoBehaviour
{
    [Header("Cấu hình di chuyển")]
    public float fallSpeed = 600f; 
    public int laneIndex;          

    [Header("Vùng Phán Xét")]
    public float hitZoneTop = -150f;
    public float hitZoneBottom = -450f;

    private bool isProcessed = false;
    private RectTransform rectTransform; // Thêm dòng này

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>(); // Lấy Rect để tính mép dưới
        Image img = GetComponent<Image>();
        if (img != null) img.raycastTarget = false;
    }

    void Update()
    {
        if (isProcessed) return;

        transform.Translate(Vector3.down * fallSpeed * Time.deltaTime);

        // Chờ Tâm nốt rớt hẳn qua đáy màn hình mới hủy (để chắc chắn nốt đã bay qua)
        if (transform.localPosition.y < hitZoneBottom - 100f && !isProcessed)
        {
            MissNote();
        }
    }

    // ĐÃ SỬA: Tính toán dựa vào Mép Dưới của nốt
    public bool IsInHitZone()
    {
        // Lấy tọa độ Y trừ đi một nửa chiều cao -> Ra điểm dưới cùng của nốt
        float bottomEdgeY = transform.localPosition.y - (rectTransform.rect.height * rectTransform.pivot.y);
        
        return bottomEdgeY <= hitZoneTop && bottomEdgeY >= hitZoneBottom;
    }

    public void HitNote()
    {
        if (isProcessed) return;
        isProcessed = true;
        Debug.Log($"[SUCCESS] Ấn nốt ngắn - Làn {laneIndex}");
        Destroy(gameObject);
    }

    private void MissNote()
    {
        isProcessed = true;
        Debug.Log($"[MISS] Trượt nốt ngắn - Làn {laneIndex}");
        Destroy(gameObject);
    }
}