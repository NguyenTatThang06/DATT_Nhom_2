using UnityEngine;

public class TreeInteract : MonoBehaviour
{
    [SerializeField] private GameObject chopButton;
    [SerializeField] private TreeCameraZoom cameraZoom;

    // Cây đã bị chặt chưa?
    private bool treeCutDown = false;
    public bool isChopping = false;
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("PLAYER ĐÃ VÀO VÙNG CHẶT CÂY");

            Debug.Log("CHECK BUTTON: treeCutDown = " + treeCutDown + " | isChopping = " + isChopping);

            if (!treeCutDown && !isChopping)
            {
                Debug.Log("🟢 TREE INTERACT: BẬT NÚT CHẶT");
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
                Debug.Log("🔴 TREE INTERACT: TẮT NÚT - PLAYER RA KHỎI VÙNG");
                chopButton.SetActive(false);
            }
        }
    }

    // Gọi hàm này khi cây chặt xong
    public void TreeIsCutDown()
    {
        treeCutDown = true;
        isChopping = false;

        if (chopButton != null)
        {
            Debug.Log("🔴 TREE INTERACT: TẮT NÚT - CÂY ĐÃ CHẶT XONG");
            chopButton.SetActive(false);
        }

        Debug.Log("🌳 CÂY ĐÃ BỊ CHẶT - ĐÃ TẮT NÚT CHẶT");
    }

    public void StartChopping()
    {
        isChopping = true;

        // Tắt nút ngay khi bấm
        if (chopButton != null)
        {
            Debug.Log("🔴 TREE INTERACT: TẮT NÚT - BẮT ĐẦU CHẶT");
            chopButton.SetActive(false);
        }

        // Zoom camera
        if (cameraZoom != null)
        {
            cameraZoom.ZoomIn();
        }
    }
}