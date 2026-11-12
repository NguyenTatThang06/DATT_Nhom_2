using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InventoryDetailUI : MonoBehaviour
{
    public static InventoryDetailUI Instance { get; private set; }

    [Header("UI Components (Panel Chi Tiết Bên Phải)")]
    public Image itemIconImage;                 
    public TextMeshProUGUI itemNameText;        
    public TextMeshProUGUI itemDescriptionText; 
    public Button actionButton;                 
    public TextMeshProUGUI actionButtonText;    

    private ItemData currentSelectedItem;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void ShowDetail(ItemData item)
    {
        if (item == null) return;
        currentSelectedItem = item;

        // 1. Hiển thị Icon
        if (itemIconImage != null && item.itemIcon != null)
        {
            itemIconImage.sprite = item.itemIcon;
            itemIconImage.gameObject.SetActive(true);
        }

        // 2. Hiển thị Tên & Mô tả
        if (itemNameText != null) itemNameText.text = item.itemName;
        if (itemDescriptionText != null) 
            itemDescriptionText.text = string.IsNullOrEmpty(item.description) ? "Không có mô tả." : item.description;

        // 3. Nút bấm
        if (actionButton != null)
        {
            actionButton.gameObject.SetActive(true);
            actionButton.onClick.RemoveAllListeners();

            if (item.itemType == ItemType.Seed)
            {
                if (actionButtonText != null) actionButtonText.text = "Trồng Cây";
                actionButton.onClick.AddListener(OnPlantButtonClicked);
            }
            else
            {
                if (actionButtonText != null) actionButtonText.text = "Sử Dụng";
                actionButton.onClick.AddListener(OnUseButtonClicked);
            }
        }
    }

    // (MỚI) Hàm dọn dẹp UI khi kho rỗng hoặc vừa đổi Tab
    public void ClearDetail()
    {
        currentSelectedItem = null;
        
        if (itemIconImage != null) 
        {
            itemIconImage.sprite = null;
            itemIconImage.gameObject.SetActive(false); 
        }

        if (itemNameText != null) itemNameText.text = "Túi rỗng";
        if (itemDescriptionText != null) itemDescriptionText.text = "Chưa có vật phẩm nào.";
        
        if (actionButton != null) actionButton.gameObject.SetActive(false); 
    }

    private void OnPlantButtonClicked()
    {
        if (currentSelectedItem == null) return;
        Debug.Log($"[Detail] Chuẩn bị gieo hạt: {currentSelectedItem.itemName}");
    }

    private void OnUseButtonClicked()
    {
        if (currentSelectedItem == null) return;
        Debug.Log($"[Detail] Sử dụng item: {currentSelectedItem.itemName}");
    }
}