using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class InventoryUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    public event Action OnClosed;

    [Header("Inventory Window Panel")]
    [SerializeField] private GameObject inventoryPanel; 

    [Header("Scroll View Config")]
    [SerializeField] private Transform contentContainer;    
    [SerializeField] private GameObject slotPrefab;         

    [Header("Close Button")]
    [SerializeField] private Button closeButton;

    [Header("Notification UI")]
    [SerializeField] private TextMeshProUGUI notificationText; 
    [SerializeField] private float notificationDuration = 2f;    

    [Header("Capacity Display (Sức chứa)")]
    [SerializeField] private TextMeshProUGUI capacityText; // Kéo Text "Total 9999/9999" vào đây

    private List<SlotUI> slotUIs = new List<SlotUI>();
    private ItemType? currentFilterType = null; 
    private Coroutine hideNotificationRoutine;

    private void Awake()
    {
        if (inventoryPanel == null)
        {
            inventoryPanel = gameObject;
        }

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(CloseInventory);
        }

        inventoryPanel.SetActive(false);
        IsOpen = false;

        if (notificationText != null)
        {
            notificationText.gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged += UpdateInventoryUI;
            InventoryManager.Instance.OnInventoryFull += ShowNotification;
        }

        UpdateInventoryUI();
    }

    private void Update()
    {
        if (!IsOpen || Keyboard.current == null) return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseInventory();
        }
    }

    // ============================================================
    // HỆ THỐNG LỌC THEO TAB 
    // ============================================================

    public void FilterAll() { currentFilterType = null; UpdateInventoryUI(); }
    public void FilterSeed() { currentFilterType = ItemType.Seed; UpdateInventoryUI(); }
    public void FilterCrop() { currentFilterType = ItemType.Crop; UpdateInventoryUI(); }
    public void FilterAnimalProduct() { currentFilterType = ItemType.AnimalProduct; UpdateInventoryUI(); }
    public void FilterCD() { currentFilterType = ItemType.CD; UpdateInventoryUI(); }

    // ============================================================
    // CẬP NHẬT GIAO DIỆN KHO & TEXT SỨC CHỨA
    // ============================================================

    public void UpdateInventoryUI()
    {
        if (InventoryManager.Instance == null || contentContainer == null || slotPrefab == null) 
            return;

        List<InventorySlot> serverSlots = InventoryManager.Instance.slots;
        List<InventorySlot> validSlots = new List<InventorySlot>();
        int totalUsedSlotsInWholeInventory = 0; // Đếm tổng ô đã dùng trong toàn bộ kho

        // Bước 1: Lọc item theo Tab
        foreach (var slot in serverSlots)
        {
            if (!slot.IsEmpty)
            {
                totalUsedSlotsInWholeInventory++;
                
                if (currentFilterType == null || slot.itemData.itemType == currentFilterType.Value)
                {
                    validSlots.Add(slot);
                }
            }
        }

        // Bước 2: Cập nhật dòng chữ Total 9999/9999
        if (capacityText != null)
        {
            int maxCapacity = InventoryManager.Instance.capacity; // Mặc định là 20

            if (currentFilterType == null)
            {
                // Nếu ở Tab "Tất cả": Hiển thị Tổng số ô đã dùng / Tổng sức chứa
                capacityText.text = $"Total {totalUsedSlotsInWholeInventory}/{maxCapacity}";
            }
            else
            {
                // Nếu ở các Tab phân loại (Seed, Crop...): Hiển thị Số ô của loại đó / Tổng sức chứa
                capacityText.text = $"Total {validSlots.Count}/{maxCapacity}";
            }
        }

        // Bước 3: Xóa hết các ô slot cũ
        foreach (Transform child in contentContainer)
        {
            Destroy(child.gameObject);
        }
        slotUIs.Clear();

        // Bước 4: Spawn ô mới
        foreach (var slot in validSlots)
        {
            GameObject newSlotObj = Instantiate(slotPrefab, contentContainer);
            SlotUI slotUI = newSlotObj.GetComponent<SlotUI>();
            if (slotUI != null)
            {
                slotUI.SetSlotData(slot);
                slotUIs.Add(slotUI);
            }
        }
    }

    // ============================================================
    // HỆ THỐNG THÔNG BÁO & OPEN/CLOSE
    // ============================================================

    private void ShowNotification(string message)
    {
        if (notificationText == null) return;
        notificationText.text = message;
        notificationText.gameObject.SetActive(true);

        if (hideNotificationRoutine != null) StopCoroutine(hideNotificationRoutine);
        hideNotificationRoutine = StartCoroutine(HideNotificationAfterSeconds(notificationDuration));
    }

    private System.Collections.IEnumerator HideNotificationAfterSeconds(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (notificationText != null) notificationText.gameObject.SetActive(false);
    }

    public void OpenInventory()
    {
        if (inventoryPanel == null) return;
        inventoryPanel.SetActive(true);
        IsOpen = true;

        currentFilterType = null;
        UpdateInventoryUI();
    }

    public void CloseInventory()
    {
        if (!IsOpen || inventoryPanel == null) return;
        inventoryPanel.SetActive(false);
        IsOpen = false;
        OnClosed?.Invoke();
    }

    private void OnDestroy()
    {
        if (closeButton != null) closeButton.onClick.RemoveListener(CloseInventory);
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged -= UpdateInventoryUI;
            InventoryManager.Instance.OnInventoryFull -= ShowNotification;
        }
    }
}