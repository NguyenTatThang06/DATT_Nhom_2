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
    [SerializeField] private TextMeshProUGUI capacityText; 

    private List<SlotUI> slotUIs = new List<SlotUI>();
    private ItemType? currentFilterType = null; 
    private Coroutine hideNotificationRoutine;

    // Biến lưu trữ ô đang được click (MỚI)
    private SlotUI currentlySelectedSlot = null;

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

    public void FilterAll() { currentFilterType = null; UpdateInventoryUI(); }
    public void FilterSeed() { currentFilterType = ItemType.Seed; UpdateInventoryUI(); }
    public void FilterCrop() { currentFilterType = ItemType.Crop; UpdateInventoryUI(); }
    public void FilterAnimalProduct() { currentFilterType = ItemType.AnimalProduct; UpdateInventoryUI(); }
    public void FilterCD() { currentFilterType = ItemType.CD; UpdateInventoryUI(); }

    public void UpdateInventoryUI()
    {
        if (InventoryManager.Instance == null || contentContainer == null || slotPrefab == null) 
            return;

        List<InventorySlot> serverSlots = InventoryManager.Instance.slots;
        List<InventorySlot> validSlots = new List<InventorySlot>();
        int totalUsedSlotsInWholeInventory = 0; 

        // Lọc item theo Tab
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

        // Cập nhật text Sức chứa
        if (capacityText != null)
        {
            int maxCapacity = InventoryManager.Instance.capacity; 
            capacityText.text = currentFilterType == null ? 
                $"{totalUsedSlotsInWholeInventory}/{maxCapacity}" : $"{validSlots.Count}/{maxCapacity}";
        }

        // Xóa các ô slot cũ
        foreach (Transform child in contentContainer)
        {
            Destroy(child.gameObject);
        }
        slotUIs.Clear();
        currentlySelectedSlot = null;

        // Spawn ô mới
        foreach (var slot in validSlots)
        {
            GameObject newSlotObj = Instantiate(slotPrefab, contentContainer);
            SlotUI slotUI = newSlotObj.GetComponent<SlotUI>();
            if (slotUI != null)
            {
                slotUI.SetSlotData(slot);
                
                // (MỚI) Thêm sự kiện click
                Button btn = slotUI.GetComponent<Button>();
                if (btn != null)
                {
                    SlotUI currentUI = slotUI;
                    ItemData currentItem = slot.itemData;
                    btn.onClick.AddListener(() => OnSlotClicked(currentUI, currentItem));
                }
                
                slotUIs.Add(slotUI);
            }
        }

        // (MỚI) UX - Tự động hiển thị chi tiết Item đầu tiên
        if (slotUIs.Count > 0)
        {
            OnSlotClicked(slotUIs[0], validSlots[0].itemData);
        }
        else
        {
            // Nếu rỗng, gọi hàm Clear từ script Detail
            if (InventoryDetailUI.Instance != null)
            {
                InventoryDetailUI.Instance.ClearDetail();
            }
        }
    }

    // (MỚI) Logic xử lý khi click vào 1 ô đồ
    private void OnSlotClicked(SlotUI clickedSlot, ItemData item)
    {
        // 1. Tắt highlight ô cũ
        if (currentlySelectedSlot != null)
        {
            currentlySelectedSlot.SetHighlight(false); 
        }

        // 2. Bật highlight ô mới
        currentlySelectedSlot = clickedSlot;
        currentlySelectedSlot.SetHighlight(true);

        // 3. Gửi data sang Panel bên phải
        if (InventoryDetailUI.Instance != null)
        {
            InventoryDetailUI.Instance.ShowDetail(item);
        }
    }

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