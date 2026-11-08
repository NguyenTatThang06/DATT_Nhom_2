
using System;
using System.Collections.Generic;
using UnityEngine;

public class ModalUIBlocker : MonoBehaviour
{
    // Lưu các cửa sổ hiện đang mở
    private static readonly HashSet<int> activeModalPanels =
        new HashSet<int>();

    // Kiểm tra hiện có cửa sổ nào đang mở không
    public static bool IsModalOpen
    {
        get { return activeModalPanels.Count > 0; }
    }

    // Thông báo khi trạng thái cửa sổ thay đổi
    public static event Action<bool> ModalStateChanged;

    private bool isRegistered = false;

    // Đặt lại trạng thái khi bắt đầu phiên chạy mới
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        activeModalPanels.Clear();
        ModalStateChanged = null;
    }

    private void OnEnable()
    {
        bool wasAlreadyOpen = IsModalOpen;

        activeModalPanels.Add(GetInstanceID());

        isRegistered = true;

        // Chỉ thông báo khi chuyển từ không có cửa sổ
        // sang có ít nhất một cửa sổ đang mở
        if (!wasAlreadyOpen && IsModalOpen)
        {
            ModalStateChanged?.Invoke(true);
        }
    }

    private void OnDisable()
    {
        if (!isRegistered)
            return;

        activeModalPanels.Remove(GetInstanceID());

        isRegistered = false;

        // Chỉ mở khóa khi tất cả cửa sổ đã đóng
        if (!IsModalOpen)
        {
            ModalStateChanged?.Invoke(false);
        }
    }
}
