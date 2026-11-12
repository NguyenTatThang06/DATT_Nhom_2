using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SlotUI : MonoBehaviour
{
    [Header("Thành phần hiển thị trong 1 ô")]
    public Image iconImage;           // Kéo Image con 'Icon' vào đây
    public TextMeshProUGUI quantityText; // Kéo TextMeshPro con 'Txt_Quantity' vào đây
    
    private InventorySlot currentSlotData;
    private Button slotButton; // Biến để nhận diện nút bấm

    private void Awake()
    {
        // Tự động tìm component Button trên cái Slot này và gắn sự kiện click
        slotButton = GetComponent<Button>();
        if (slotButton != null)
        {
            slotButton.onClick.AddListener(OnSlotClicked);
        }
    }

    public void SetSlotData(InventorySlot slot)
    {
        // QUAN TRỌNG: Phải gán data vào biến này để lúc click còn biết đang bấm vào món gì
        currentSlotData = slot; 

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

    // Hàm này sẽ tự động chạy khi bro bấm ngón tay vào cái Slot
    private void OnSlotClicked()
    {
        // Kiểm tra xem ô này có đồ hay không, có thì mới hiện chi tiết
        if (currentSlotData != null && !currentSlotData.IsEmpty)
        {
            // Gọi sang bảng Panel đen bên phải (Detail UI) để nhồi thông tin vào
            if (InventoryDetailUI.Instance != null)
            {
                InventoryDetailUI.Instance.ShowDetail(currentSlotData.itemData);
            }
        }
    }

    public Image highlightImage; // Kéo viền chọn vào đây trong Inspector

public void SetHighlight(bool isSelected)
{
    if (highlightImage != null) highlightImage.gameObject.SetActive(isSelected);
}
}