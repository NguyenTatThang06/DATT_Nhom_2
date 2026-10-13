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
    [SerializeField] private GameObject inventoryPanel; // Panel tổng bật/tắt toàn bộ kho

    [Header("Scroll View Config")]
    [SerializeField] private Transform contentContainer;    // Kéo đối tượng 'Content' bên trong ScrollView vào đây
    [SerializeField] private GameObject slotPrefab;         // Kéo file Prefab SlotPrefab vào đây

    [Header("Close Button")]
    [SerializeField] private Button closeButton;

    [Header("Notification UI")]
    [SerializeField] private TextMeshProUGUI notificationText; // Kéo Txt_Notification vào đây để hiện thông báo
    [SerializeField] private float notificationDuration = 2f;    // Thời gian hiển thị thông báo (giây)

    private List<SlotUI> slotUIs = new List<SlotUI>();
    private ItemType? currentFilterType = null; // Bộ lọc danh mục hiện tại (null = Tất cả)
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

        // Ban đầu đóng kho
        inventoryPanel.SetActive(false);
        IsOpen = false;

        // Ẩn thông báo lúc đầu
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
        if (!IsOpen)
            return;

        if (Keyboard.current == null)
            return;

        // Nhấn ESC để đóng kho
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseInventory();
        }
    }

    // ============================================================
    // HỆ THỐNG LỌC THEO TAB (GẮN VÀO NÚT BẤM TAB TRÊN UI)
    // ============================================================

    public void FilterAll()
    {
        currentFilterType = null;
        UpdateInventoryUI();
    }

    public void FilterSeed()
    {
        currentFilterType = ItemType.Seed;
        UpdateInventoryUI();
    }

    public void FilterCrop()
    {
        currentFilterType = ItemType.Crop;
        UpdateInventoryUI();
    }

    public void FilterAnimalProduct()
    {
        currentFilterType = ItemType.AnimalProduct;
        UpdateInventoryUI();
    }

    public void FilterCD()
    {
        currentFilterType = ItemType.CD;
        UpdateInventoryUI();
    }

    // ============================================================
    // CẬP NHẬT GIAO DIỆN KHO (DYNAMIC SPAWN TRONG SCROLL VIEW)
    // ============================================================

    public void UpdateInventoryUI()
    {
        if (InventoryManager.Instance == null || contentContainer == null || slotPrefab == null) 
            return;

        List<InventorySlot> serverSlots = InventoryManager.Instance.slots;

        // Bước 1: Lọc các ô thỏa mãn điều kiện Tab và KHÔNG TRỐNG (!slot.IsEmpty)
        List<InventorySlot> validSlots = new List<InventorySlot>();

        foreach (var slot in serverSlots)
        {
            if (!slot.IsEmpty)
            {
                if (currentFilterType == null || slot.itemData.itemType == currentFilterType.Value)
                {
                    validSlots.Add(slot);
                }
            }
        }

        // Bước 2: Xóa hết các ô slot cũ đang hiển thị trong Content
        foreach (Transform child in contentContainer)
        {
            Destroy(child.gameObject);
        }
        slotUIs.Clear();

        // Bước 3: CHỈ SPAWN (sinh ra) các ô Prefab tương ứng với số lượng item thực tế có sẵn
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
    // HỆ THỐNG THÔNG BẢO (NOTIFICATION)
    // ============================================================

    private void ShowNotification(string message)
    {
        if (notificationText == null) return;

        notificationText.text = message;
        notificationText.gameObject.SetActive(true);

        if (hideNotificationRoutine != null)
        {
            StopCoroutine(hideNotificationRoutine);
        }

        hideNotificationRoutine = StartCoroutine(HideNotificationAfterSeconds(notificationDuration));
    }

    private System.Collections.IEnumerator HideNotificationAfterSeconds(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (notificationText != null)
        {
            notificationText.gameObject.SetActive(false);
        }
    }

    // ============================================================
    // OPEN / CLOSE
    // ============================================================

    public void OpenInventory()
    {
        if (inventoryPanel == null)
            return;

        inventoryPanel.SetActive(true);
        IsOpen = true;

        // Reset về tab Tất cả mỗi khi mở kho
        currentFilterType = null;
        UpdateInventoryUI();

        Debug.Log("Inventory Opened.");
    }

    public void CloseInventory()
    {
        if (!IsOpen)
            return;

        if (inventoryPanel != null)
        {
            inventoryPanel.SetActive(false);
        }

        IsOpen = false;
        Debug.Log("Inventory Closed.");
        OnClosed?.Invoke();
    }

    private void OnDestroy()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseInventory);
        }

        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged -= UpdateInventoryUI;
            InventoryManager.Instance.OnInventoryFull -= ShowNotification;
        }

        if (IsOpen)
        {
            IsOpen = false;
        }
    }
}