using UnityEngine;
using UnityEngine.UI;

public class SeedSlotUI : MonoBehaviour
{
    [Header("UI Components")]
    public Image seedIcon;
    public TMPro.TextMeshProUGUI quantityText; 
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

        // GÁN HÌNH VÀ TỰ ĐỘNG BÓP SCALE CHO 3 ICON TO (CÁCH 2)
        if (crop.seedSprite != null && seedIcon != null)
        {
            seedIcon.sprite = crop.seedSprite;

            // Kiểm tra kích thước khung cắt: Nếu rộng/cao > 500px (3 icon to) -> Tự thu nhỏ 72%
            if (crop.seedSprite.rect.width > 500f || crop.seedSprite.rect.height > 500f)
            {
                seedIcon.transform.localScale = new Vector3(0.77f, 0.77f, 1f);
            }
            else
            {
                seedIcon.transform.localScale = Vector3.one; // 12 icon chuẩn (340px) giữ nguyên 100%
            }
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