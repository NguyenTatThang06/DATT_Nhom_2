using System.Collections.Generic;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance;

    [Header("Cấu hình Kho")]
    public int capacity = 20; 
    public List<InventorySlot> slots = new List<InventorySlot>();

    public delegate void InventoryChangedHandler();
    public event InventoryChangedHandler OnInventoryChanged;

    // Sự kiện bắn ra khi kho đầy hoặc chạm trần không thể nhận thêm item
    public delegate void InventoryFullHandler(string message);
    public event InventoryFullHandler OnInventoryFull;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        InitializeInventory();
    }

    private void InitializeInventory()
    {
        slots.Clear();
        for (int i = 0; i < capacity; i++)
        {
            slots.Add(new InventorySlot());
        }
    }

    public bool AddItem(ItemData itemToAdd, int amount)
    {
        if (itemToAdd == null || amount <= 0) return false;

        // 1. Xử lý riêng cho Item sưu tầm (CD) - Không giới hạn số lượng và không giới hạn ô
        if (itemToAdd.itemType == ItemType.CD)
        {
            foreach (var slot in slots)
            {
                if (!slot.IsEmpty && slot.itemData.itemId == itemToAdd.itemId)
                {
                    slot.quantity += amount;
                    OnInventoryChanged?.Invoke();
                    return true;
                }
            }
            slots.Add(new InventorySlot { itemData = itemToAdd, quantity = amount });
            OnInventoryChanged?.Invoke();
            return true;
        }

        // --- 2. KIỂM TRA GIỚI HẠN TỔNG CỦA ITEM NÔNG TRẠI TRONG KHO ---
        // Tính tổng số lượng hiện có của chính loại item này trong toàn bộ kho
        int currentTotalExisting = 0;
        foreach (var slot in slots)
        {
            if (!slot.IsEmpty && slot.itemData.itemId == itemToAdd.itemId)
            {
                currentTotalExisting += slot.quantity;
            }
        }

        // Nếu tổng số lượng hiện tại đã đạt hoặc vượt quá giới hạn tối đa (maxStackSize)
        if (currentTotalExisting >= itemToAdd.maxStackSize)
        {
            string warningMsg = $"Vật phẩm {itemToAdd.itemName} đã đạt giới hạn tối đa ({itemToAdd.maxStackSize}) trong kho!";
            Debug.LogWarning($"[Inventory] {warningMsg}");
            OnInventoryFull?.Invoke(warningMsg);
            return false;
        }

        // Nếu số lượng cộng thêm vượt quá mức trần cho phép, chỉ cho phép nhận phần còn thiếu cho đủ trần
        int allowedAddAmount = itemToAdd.maxStackSize - currentTotalExisting;
        int actualAmountToAdd = Mathf.Min(amount, allowedAddAmount);

        int remainingAmount = actualAmountToAdd;

        // Bước A: Ưu tiên cộng dồn vào các ô đang có sẵn item này
        foreach (var slot in slots)
        {
            if (remainingAmount <= 0) break;

            if (!slot.IsEmpty && slot.itemData.itemId == itemToAdd.itemId)
            {
                slot.quantity += remainingAmount;
                remainingAmount = 0;
            }
        }

        // Bước B: Nếu vẫn còn thừa và cần tạo ô mới (chỉ khi kho còn ô trống và chưa chạm trần tổng)
        if (remainingAmount > 0)
        {
            InventorySlot emptySlot = slots.Find(s => s.IsEmpty);
            if (emptySlot != null)
            {
                emptySlot.itemData = itemToAdd;
                emptySlot.quantity = remainingAmount;
                remainingAmount = 0;
            }
            else
            {
                // Trường hợp kho hết sạch ô trống
                string warningMsg = "Kho chứa đã hết ô trống!";
                Debug.LogWarning($"[Inventory] {warningMsg}");
                OnInventoryFull?.Invoke(warningMsg);
                return false;
            }
        }

        OnInventoryChanged?.Invoke();
        return true;
    }
}