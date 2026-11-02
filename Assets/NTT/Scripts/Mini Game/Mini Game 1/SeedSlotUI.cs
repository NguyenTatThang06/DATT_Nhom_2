using UnityEngine;
using UnityEngine.UI;

public class SeedSlotUI : MonoBehaviour
{
    [Header("UI Components")]
    public Image seedIcon;
    public TMPro.TextMeshProUGUI quantityText; // Nếu dùng TextMeshPro, đổi thành TMPro.TextMeshProUGUI
    public Button slotButton;

    private CropData assignedCrop;
    private SeedMenuUI menuUI;

    // Hàm này được gọi bởi Manager để nhồi data vào nút
    public void SetupSlot(CropData crop, int quantity, SeedMenuUI menu)
    {
        assignedCrop = crop;
        menuUI = menu;

        // Bật/tắt dựa trên số lượng
        if (quantity > 0)
        {
            slotButton.interactable = true;
            quantityText.text = quantity.ToString();
        }
        else
        {
            slotButton.interactable = false; // Hết hạt thì mờ đi không cho bấm
            quantityText.text = "0";
        }

        // Lấy hình ảnh (Giả sử trong CropData của bro có khai báo biến seedSprite hoặc lấy hình gốc rạ/cây con tạm)
        // Nếu CropData chưa có seedSprite, bro cần mở CropData.cs thêm vào: public Sprite seedSprite;
        if (crop.seedSprite != null)
        {
            seedIcon.sprite = crop.seedSprite;
        }

        // Gắn sự kiện click
        slotButton.onClick.RemoveAllListeners();
        slotButton.onClick.AddListener(OnClicked);
    }

    private void OnClicked()
    {
        if (menuUI != null && assignedCrop != null)
        {
            menuUI.OnSeedSelected(assignedCrop);
        }
    }
}