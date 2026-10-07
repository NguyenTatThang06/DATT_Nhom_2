using UnityEngine;
using UnityEngine.UI;

public class NoteTile : MonoBehaviour
{
    [Header("Cấu hình di chuyển")]
    public float fallSpeed = 600f; // Tốc độ rơi của nốt từ trên xuống
    public int laneIndex;          // Làn số mấy (0, 1, 2, 3)
    
    private Button noteButton;
    private bool isProcessed = false;

    void Awake()
    {
        // Lấy component Button có sẵn trên Prefab này
        noteButton = GetComponent<Button>();
        
        if (noteButton != null)
        {
            // Đăng ký sự kiện lắng nghe khi người chơi bấm vào nút này
            noteButton.onClick.AddListener(HandleNoteClicked);
        }
        else
        {
            Debug.LogError("Cảnh báo: Prefab NoteTile chưa có component Button!");
        }
    }

    void Update()
    {
        // Nốt trượt xuống dưới theo trục Y
        transform.Translate(Vector3.down * fallSpeed * Time.deltaTime);

        // Nếu rơi qua vạch đáy màn hình (ví dụ Y < -600) mà chưa bấm -> Tính là Miss
        if (transform.localPosition.y < -600f && !isProcessed)
        {
            isProcessed = true;
            OnNoteMissed();
        }
    }

    /// <summary>
    /// Xử lý khi người chơi ấn trúng nốt nhạc
    /// </summary>
    private void HandleNoteClicked()
    {
        if (isProcessed) return;
        isProcessed = true;

        // TODO: Gọi âm thanh nốt nhạc, cộng điểm, hiển thị hiệu ứng Perfect/Good tại đây
        Debug.Log($"[SUCCESS] Đã ấn trúng nốt ở làn: {laneIndex}");

        // Hủy nốt nhạc sau khi ấn thành công
        Destroy(gameObject);
    }

    /// <summary>
    /// Xử lý khi để lỡ nốt (Miss)
    /// </summary>
    private void OnNoteMissed()
    {
        // TODO: Trừ điểm, ngắt chuỗi Combo tại đây
        Debug.Log($"[MISS] Tuột mất nốt ở làn: {laneIndex}");

        // Hủy nốt nhạc
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        // Dọn dẹp sự kiện để tránh rò rỉ bộ nhớ
        if (noteButton != null)
        {
            noteButton.onClick.RemoveListener(HandleNoteClicked);
        }
    }
}