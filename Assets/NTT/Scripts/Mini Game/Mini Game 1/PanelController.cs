using UnityEngine;

public class PanelController : MonoBehaviour
{
    [Header("Kéo thả Panel cần đóng/mở vào đây")]
    public GameObject targetPanel;

    // Hàm gọi để MỞ Panel
    public void OpenPanel()
    {
        if (targetPanel != null)
        {
            targetPanel.SetActive(true);
        }
    }

    // Hàm gọi để ĐÓNG Panel
    public void ClosePanel()
    {
        if (targetPanel != null)
        {
            targetPanel.SetActive(false);
        }
    }

    // Hàm gọi để BẬT/TẮT (Nếu đang mở thì đóng, đang đóng thì mở)
    public void TogglePanel()
    {
        if (targetPanel != null)
        {
            targetPanel.SetActive(!targetPanel.activeSelf);
        }
    }
}