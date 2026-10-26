using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class Shop : MonoBehaviour
{
    public static FishingRodData EquippedRodData { get; private set; }
    public static ItemData EquippedRodItem { get; private set; }
    public static event Action<FishingRodData, ItemData> EquippedRodChanged;

    [Serializable]
    private class PurchaseOption
    {
        public Button button;
        public ItemData itemData;
        public FishingRodData rodData;
        public TMP_Text priceText;
        public TMP_Text stateText;

        [NonSerialized] public UnityAction clickHandler;
    }

    [SerializeField] private GameObject shopPanel;
    [SerializeField] private PurchaseOption[] purchaseOptions;

    private Button button;
    private ItemData equippedItem;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetEquippedRod()
    {
        EquippedRodData = null;
        EquippedRodItem = null;
        EquippedRodChanged = null;
    }

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(OpenShop);

        if (purchaseOptions == null)
        {
            return;
        }

        foreach (PurchaseOption option in purchaseOptions)
        {
            if (option == null || option.button == null)
            {
                continue;
            }

            PurchaseOption currentOption = option;
            option.clickHandler = () => HandlePurchaseButton(currentOption);
            option.button.onClick.AddListener(option.clickHandler);
        }
    }

    private void Start()
    {
        if (InventoryManager.Instance == null)
        {
            Debug.LogError($"{name}: Không tìm thấy InventoryManager trong scene.", this);
            return;
        }

        if (purchaseOptions != null)
        {
            if (EquippedRodItem != null && HasItem(InventoryManager.Instance, EquippedRodItem))
            {
                equippedItem = EquippedRodItem;
            }

            foreach (PurchaseOption option in purchaseOptions)
            {
                if (option != null && GetItemData(option) != null &&
                    HasItem(InventoryManager.Instance, GetItemData(option)))
                {
                    ItemData itemData = GetItemData(option);
                    if (equippedItem == null)
                    {
                        equippedItem = itemData;
                    }

                    if (equippedItem == itemData)
                    {
                        SetEquippedRod(option.rodData, equippedItem);
                        break;
                    }
                }
            }
        }

        RefreshPurchaseOptions();
    }

    private void OpenShop()
    {
        if (shopPanel == null)
        {
            Debug.LogError($"{name}: Chưa gán shopPanel trong Inspector.", this);
            return;
        }

        shopPanel.SetActive(true);
    }

    private void HandlePurchaseButton(PurchaseOption option)
    {
        ItemData itemData = GetItemData(option);
        if (itemData == null)
        {
            Debug.LogError($"{name}: Chưa gán Rod Data hoặc Item Data cho một nút mua.", this);
            return;
        }

        if (option.stateText == null)
        {
            Debug.LogError($"{name}: Chưa gán State Text cho item '{itemData.itemName}'.", this);
            return;
        }

        if (InventoryManager.Instance == null)
        {
            Debug.LogError($"{name}: Không tìm thấy InventoryManager trong scene.", this);
            return;
        }

        if (HasItem(InventoryManager.Instance, itemData))
        {
            equippedItem = equippedItem == itemData ? null : itemData;
            SetEquippedRod(equippedItem == null ? null : option.rodData, equippedItem);
            RefreshPurchaseOptions();
            return;
        }

        if (!TryGetPrice(option.priceText, out int price))
        {
            Debug.LogError($"{name}: Giá của '{itemData.itemName}' không hợp lệ.", this);
            return;
        }

        if (CoinManager.Instance == null)
        {
            Debug.LogError($"{name}: Không tìm thấy CoinManager trong scene.", this);
            return;
        }

        if (!CoinManager.Instance.TrySpendCoins(price))
        {
            Debug.LogWarning($"{name}: Không đủ tiền để mua '{itemData.itemName}'.", this);
            return;
        }

        if (!InventoryManager.Instance.AddItem(itemData, 1))
        {
            CoinManager.Instance.AddCoins(price);
            Debug.LogWarning($"{name}: Không thể thêm '{itemData.itemName}' vào kho; đã hoàn lại tiền.", this);
            return;
        }

        equippedItem = itemData;
        SetEquippedRod(option.rodData, itemData);
        RefreshPurchaseOptions();
    }

    private bool TryGetPrice(TMP_Text priceText, out int price)
    {
        price = 0;
        if (priceText == null)
        {
            return false;
        }

        StringBuilder digits = new StringBuilder();
        foreach (char character in priceText.text)
        {
            if (character >= '0' && character <= '9')
            {
                digits.Append(character);
            }
        }

        return int.TryParse(digits.ToString(), out price) && price > 0;
    }

    private void RefreshPurchaseOptions()
    {
        if (purchaseOptions == null || InventoryManager.Instance == null)
        {
            return;
        }

        foreach (PurchaseOption option in purchaseOptions)
        {
            if (option == null || GetItemData(option) == null || option.stateText == null)
            {
                continue;
            }

            ItemData itemData = GetItemData(option);
            bool isOwned = HasItem(InventoryManager.Instance, itemData);
            if (!isOwned)
            {
                option.stateText.text = "Buy";
                continue;
            }

            option.stateText.text = equippedItem == itemData ? "Unuse" : "Use";
        }
    }

    private static ItemData GetItemData(PurchaseOption option)
    {
        return option.rodData != null ? option.rodData.ItemData : option.itemData;
    }

    private static void SetEquippedRod(FishingRodData rodData, ItemData itemData)
    {
        if (rodData != null && itemData != null &&
            rodData.ItemData != itemData &&
            (rodData.ItemData == null || string.IsNullOrEmpty(itemData.itemId) ||
             rodData.ItemData.itemId != itemData.itemId))
        {
            Debug.LogError(
                $"FishingRodData '{rodData.name}' không liên kết với ItemData '{itemData.itemName}'.",
                rodData);
            rodData = null;
        }

        EquippedRodData = rodData;
        EquippedRodItem = itemData;

        if (itemData != null && rodData == null)
        {
            Debug.LogWarning(
                $"Cần câu '{itemData.itemName}' đã được chọn nhưng chưa gán FishingRodData vào ô Rod Data trong Shop.",
                itemData);
        }

        EquippedRodChanged?.Invoke(EquippedRodData, EquippedRodItem);
    }

    private static bool HasItem(InventoryManager inventory, ItemData item)
    {
        foreach (InventorySlot slot in inventory.slots)
        {
            if (!slot.IsEmpty &&
                (slot.itemData == item ||
                 (!string.IsNullOrEmpty(item.itemId) && slot.itemData.itemId == item.itemId)))
            {
                return true;
            }
        }

        return false;
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(OpenShop);
        }

        if (purchaseOptions != null)
        {
            foreach (PurchaseOption option in purchaseOptions)
            {
                if (option != null && option.button != null && option.clickHandler != null)
                {
                    option.button.onClick.RemoveListener(option.clickHandler);
                }
            }
        }
    }
}
