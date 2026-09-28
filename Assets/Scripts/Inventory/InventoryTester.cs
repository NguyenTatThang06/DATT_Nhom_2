using UnityEngine;
using UnityEngine.InputSystem;

public class InventoryTester : MonoBehaviour
{
    public ItemData testItemToAddToInventory; // Kéo thả một file ItemData bất kỳ vào đây trên Inspector

    private void Update()
    {
        if (Keyboard.current == null) return;

        // Nhấn phím 'I' để giả lập nhặt được 3 đơn vị item vào kho
        if (Keyboard.current.iKey.wasPressedThisFrame)
        {
            if (InventoryManager.Instance != null && testItemToAddToInventory != null)
            {
                InventoryManager.Instance.AddItem(testItemToAddToInventory, 3);
            }
            else
            {
                Debug.LogWarning("Chưa gán Test Item vào InventoryTester trên Inspector!");
            }
        }
    }
}