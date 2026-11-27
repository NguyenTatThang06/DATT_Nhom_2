using System.Collections.Generic;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance;

    [Header("Cấu hình Kho")]
    public int capacity = 20; 
    public List<InventorySlot> slots = new List<InventorySlot>();

    [Header("Database Vật Phẩm (Tự động nạp từ Resources)")]
    public List<ItemData> itemDatabase = new List<ItemData>();

    public delegate void InventoryChangedHandler();
    public event InventoryChangedHandler OnInventoryChanged;

    public delegate void InventoryFullHandler(string message);
    public event InventoryFullHandler OnInventoryFull;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            // transform.SetParent(null); // Tự tách khỏi Object cha để loại bỏ warning DontDestroyOnLoad
            DontDestroyOnLoad(gameObject);

            // TỰ ĐỘNG NẠP DATABASE ITEM TỪ RESOURCES/INVENTORY ITEMS
            LoadItemDatabaseAuto();
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        InitializeInventory();
    }

    private void Start()
    {
        // Kiểm tra ngay khi vào Scene: Nếu kho chưa có đồ thì tự bơm hạt giống test ngay
        CheckAndAddCheatSeeds();
    }

    private void LoadItemDatabaseAuto()
    {
        // Quét tự động toàn bộ file ItemData trong Assets/NTT/Resources/Inventory Items
        ItemData[] loadedItems = Resources.LoadAll<ItemData>("Inventory Items");
        
        itemDatabase = new List<ItemData>(loadedItems);
        
        Debug.Log($"[Inventory] Đã TỰ ĐỘNG nạp thành công {itemDatabase.Count} vật phẩm từ Resources/Inventory Items!");
    }

    private void InitializeInventory()
    {
        slots.Clear();
        for (int i = 0; i < capacity; i++)
        {
            slots.Add(new InventorySlot());
        }
    }

    // Tìm file ItemData thực tế dựa trên itemId dạng chuỗi
    public ItemData GetItemDataById(string id)
    {
        return itemDatabase.Find(item => item != null && item.itemId == id);
    }

    // Kiểm tra nếu kho trống thì tự cấp hạt giống
    public void CheckAndAddCheatSeeds()
    {
        bool isEmpty = slots.TrueForAll(s => s.IsEmpty);
        if (isEmpty)
        {
            Debug.Log("[Inventory] Kho đang trống! Tự động cấp hạt giống test...");
            CheatAddAllSeeds(10);
        }
    }

    // ============================================================
    // LƯU & TẢI DỮ LIỆU VỚI PLAYFAB (HỆ THỐNG MÂY)
    // ============================================================

    public void SaveToCloud()
    {
        if (FarmDataManager.Instance == null) return;

        FarmDataManager.Instance.Data.inventory.Clear();

        foreach (var slot in slots)
        {
            if (!slot.IsEmpty)
            {
                FarmDataManager.Instance.Data.inventory.Add(new InventoryItemSaveData
                {
                    itemId = slot.itemData.itemId,
                    quantity = slot.quantity
                });
            }
        }

        // Đẩy lên server PlayFab
        FarmDataManager.Instance.SaveFarmData();
    }

    public void LoadFromCloud()
    {
        if (FarmDataManager.Instance == null) return;

        InitializeInventory(); // Reset kho sạch sẽ trước khi nạp

        var cloudInventory = FarmDataManager.Instance.Data.inventory;

        if (cloudInventory != null && cloudInventory.Count > 0)
        {
            foreach (var saveData in cloudInventory)
            {
                ItemData data = GetItemDataById(saveData.itemId);
                if (data != null)
                {
                    RawAddItem(data, saveData.quantity);
                }
                else
                {
                    Debug.LogWarning($"[Inventory] Không tìm thấy ItemData có ID: {saveData.itemId} trong ItemDatabase!");
                }
            }
        }

        // Nếu tài khoản mới chưa có hạt giống trên PlayFab -> Tự cấp hạt test
        CheckAndAddCheatSeeds();

        OnInventoryChanged?.Invoke();
        Debug.Log("[Inventory] Đã nạp thành công dữ liệu Kho đồ!");
    }
    
    // Hàm phụ trợ thêm item khi Load từ mây hoặc Cheat
    private void RawAddItem(ItemData itemToAdd, int amount)
    {
        int remaining = amount;
        foreach (var slot in slots)
        {
            if (remaining <= 0) break;
            if (!slot.IsEmpty && slot.itemData.itemId == itemToAdd.itemId)
            {
                slot.quantity += remaining;
                remaining = 0;
            }
        }
        if (remaining > 0)
        {
            InventorySlot emptySlot = slots.Find(s => s.IsEmpty);
            if (emptySlot != null)
            {
                emptySlot.itemData = itemToAdd;
                emptySlot.quantity = remaining;
            }
        }
    }

    // ============================================================
    // THÊM & XÓA ITEM THƯỜNG NGÀY
    // ============================================================

    public bool AddItem(ItemData itemToAdd, int amount)
    {
        return AddItem(itemToAdd, amount, requireFullAmount: false);
    }

    // Used by production retries. A batch that does not fit leaves the inventory unchanged.
    public bool TryAddFullAmount(ItemData itemToAdd, int amount)
    {
        return AddItem(itemToAdd, amount, requireFullAmount: true);
    }

    private bool AddItem(ItemData itemToAdd, int amount, bool requireFullAmount)
    {
        if (itemToAdd == null || amount <= 0 || slots == null) return false;

        bool addedSuccessfully = false;

        // 1. Xử lý Item CD
        if (itemToAdd.itemType == ItemType.CD)
        {
            foreach (var slot in slots)
            {
                if (!slot.IsEmpty && slot.itemData.itemId == itemToAdd.itemId)
                {
                    slot.quantity += amount;
                    addedSuccessfully = true;
                    break;
                }
            }
            if (!addedSuccessfully)
            {
                slots.Add(new InventorySlot { itemData = itemToAdd, quantity = amount });
                addedSuccessfully = true;
            }
        }
        else
        {
            // 2. Xử lý Item thường
            long currentTotalExisting = 0;
            foreach (var slot in slots)
            {
                if (!slot.IsEmpty && slot.itemData.itemId == itemToAdd.itemId)
                {
                    currentTotalExisting += slot.quantity;
                }
            }

            long availableAmount = itemToAdd.maxStackSize - currentTotalExisting;
            if (requireFullAmount && amount > availableAmount)
                return false;

            if (availableAmount <= 0)
            {
                string warningMsg = $"Vật phẩm {itemToAdd.itemName} đã đạt giới hạn tối đa!";
                Debug.LogWarning($"[Inventory] {warningMsg}");
                OnInventoryFull?.Invoke(warningMsg);
                return false;
            }

            int remainingAmount = (int)System.Math.Min(amount, availableAmount);

            foreach (var slot in slots)
            {
                if (remainingAmount <= 0) break;
                if (!slot.IsEmpty && slot.itemData.itemId == itemToAdd.itemId)
                {
                    slot.quantity += remainingAmount;
                    remainingAmount = 0;
                }
            }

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
                    if (requireFullAmount) return false;
                    string warningMsg = "Kho chứa đã hết ô trống!";
                    Debug.LogWarning($"[Inventory] {warningMsg}");
                    OnInventoryFull?.Invoke(warningMsg);
                    return false;
                }
            }
            addedSuccessfully = true;
        }

        if (addedSuccessfully)
        {
            OnInventoryChanged?.Invoke();
            SaveToCloud(); // TỰ ĐỘNG LƯU LÊN PLAYFAB MỖI KHI NHẶT/NHẬN THÊM ĐỒ
        }

        return addedSuccessfully;
    }

    // Hàm dùng/trừ item (Phục vụ cho việc gieo hạt trồng cây)
    public bool RemoveItem(string itemId, int amount = 1)
    {
        int remainingToRemove = amount;

        for (int i = slots.Count - 1; i >= 0; i--)
        {
            var slot = slots[i];
            if (!slot.IsEmpty && slot.itemData.itemId == itemId)
            {
                if (slot.quantity > remainingToRemove)
                {
                    slot.quantity -= remainingToRemove;
                    remainingToRemove = 0;
                    break;
                }
                else
                {
                    remainingToRemove -= slot.quantity;
                    slot.Clear();
                }
            }
        }

        if (remainingToRemove < amount)
        {
            OnInventoryChanged?.Invoke();
            SaveToCloud(); // TỰ ĐỘNG LƯU LÊN PLAYFAB MỖI KHI TRỪ ĐỒ
            return true;
        }

        return false;
    }

    // Hàm Cheat: Quét toàn bộ item dạng Seed trong Resources rồi thêm 10 hạt mỗi loại vào kho
    public void CheatAddAllSeeds(int amount = 10)
    {
        if (itemDatabase == null || itemDatabase.Count == 0)
        {
            LoadItemDatabaseAuto();
        }

        int count = 0;
        foreach (var item in itemDatabase)
        {
            if (item != null && item.itemType == ItemType.Seed)
            {
                RawAddItem(item, amount);
                count++;
            }
        }

        OnInventoryChanged?.Invoke();
        SaveToCloud();
        Debug.Log($"[Cheat] Đã thêm tự động {amount} hạt giống cho {count} loại cây vào kho!");
    }
}