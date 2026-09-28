using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SlotUI : MonoBehaviour
{
    [Header("Thành phần hiển thị trong 1 ô")]
    public Image iconImage;           // Kéo Image con 'Icon' vào đây
    public TextMeshProUGUI quantityText; // Kéo TextMeshPro con 'Txt_Quantity' vào đây

    public void SetSlotData(InventorySlot slot)
    {
        if (slot.IsEmpty)
        {
            ClearSlotUI();
        }
        else
        {
            // Hiển thị hình ảnh Item
            if (iconImage != null && slot.itemData.itemIcon != null)
            {
                iconImage.sprite = slot.itemData.itemIcon;
                iconImage.gameObject.SetActive(true);
            }

            // Hiển thị số lượng (nếu lớn hơn 1 thì hiện số, bằng 1 thì có thể ẩn hoặc hiện tùy ý)
            if (quantityText != null)
            {
                quantityText.text = slot.quantity > 1 ? slot.quantity.ToString() : "";
            }
        }
    }

    public void ClearSlotUI()
    {
        if (iconImage != null)
        {
            iconImage.sprite = null;
            iconImage.gameObject.SetActive(false);
        }

        if (quantityText != null)
        {
            quantityText.text = "";
        }
    }
}