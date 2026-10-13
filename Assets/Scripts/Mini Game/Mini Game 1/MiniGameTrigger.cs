using UnityEngine;
using UnityEngine.InputSystem; // Bắt buộc để nhận phím Esc mà không bị lỗi ban nãy

public class MiniGameTrigger : MonoBehaviour
{
    [Header("Panel cần Bật/Tắt")]
    public GameObject targetPanel;

    // 1. Khi dùng chuột CLICK thẳng vào vật phẩm -> BẬT
    void OnMouseDown()
    {
        if (targetPanel != null)
        {
            targetPanel.SetActive(true);
        }
    }

    void Update()
    {
        // 2. Khi ấn phím ESC trên bàn phím -> TẮT
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (targetPanel != null && targetPanel.activeSelf)
            {
                targetPanel.SetActive(false);
            }
        }
    }
}