
using UnityEngine;

public class ModalBackdropController : MonoBehaviour
{
    [Header("Modal Backdrop")]
    [SerializeField] private GameObject backdrop;

    private void OnEnable()
    {
        // Đăng ký nhận thông báo khi cửa sổ mở hoặc đóng
        ModalUIBlocker.ModalStateChanged += HandleModalStateChanged;

        // Cập nhật trạng thái ngay khi script được kích hoạt
        HandleModalStateChanged(ModalUIBlocker.IsModalOpen);
    }

    private void OnDisable()
    {
        // Gỡ đăng ký để tránh đăng ký sự kiện trùng lặp
        ModalUIBlocker.ModalStateChanged -= HandleModalStateChanged;
    }

    private void HandleModalStateChanged(bool isOpen)
    {
        if (backdrop == null)
            return;

        if (backdrop.activeSelf != isOpen)
        {
            backdrop.SetActive(isOpen);
        }
    }
}
