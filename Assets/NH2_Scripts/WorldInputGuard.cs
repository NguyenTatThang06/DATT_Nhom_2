
using UnityEngine.EventSystems;

public static class WorldInputGuard
{
    // Kiểm tra thao tác chuột trên PC
    public static bool IsBlockedForMouse()
    {
        // Nếu đang có cửa sổ thông tin mở
        // thì không cho tương tác với thế giới game
        if (ModalUIBlocker.IsModalOpen)
        {
            return true;
        }

        // Nếu con trỏ đang nằm trên bất kỳ UI nào
        // thì không cho tương tác với thế giới game
        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
        {
            return true;
        }

        return false;
    }

    // Kiểm tra thao tác chạm trên điện thoại
    public static bool IsBlockedForTouch(int pointerId)
    {
        if (ModalUIBlocker.IsModalOpen)
        {
            return true;
        }

        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject(pointerId))
        {
            return true;
        }

        return false;
    }

    // Kiểm tra riêng trạng thái cửa sổ
    // Dùng cho các sự kiện vật lý như OnTriggerEnter2D
    public static bool IsBlockedByModal()
    {
        return ModalUIBlocker.IsModalOpen;
    }
}
