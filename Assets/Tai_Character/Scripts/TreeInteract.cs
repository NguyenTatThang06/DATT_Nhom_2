using UnityEngine;

public class TreeInteract : MonoBehaviour
{
    [SerializeField] private GameObject chopButton;
    [SerializeField] private TreeCameraZoom cameraZoom;

    // Cây đã bị chặt chưa?
    private bool treeCutDown = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("PLAYER ĐÃ VÀO VÙNG CHẶT CÂY");

            // Nếu cây chưa đổ thì hiện nút Chặt
            if (!treeCutDown)
            {
                chopButton.SetActive(true);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("PLAYER ĐÃ RA KHỎI VÙNG CHẶT CÂY");

            if (chopButton != null)
            {
                chopButton.SetActive(false);
            }
        }
    }

    // Gọi hàm này khi cây chặt xong
    public void TreeIsCutDown()
    {
        treeCutDown = true;

        if (chopButton != null)
        {
            chopButton.SetActive(false);
        }

        Debug.Log("🌳 CÂY ĐÃ BỊ CHẶT - ĐÃ TẮT NÚT CHẶT");
    }

    public void StartChopping()
    {
        // Tắt nút ngay khi bấm
        if (chopButton != null)
        {
            chopButton.SetActive(false);
        }

        // Zoom camera
        if (cameraZoom != null)
        {
            cameraZoom.ZoomIn();
        }
    }
}