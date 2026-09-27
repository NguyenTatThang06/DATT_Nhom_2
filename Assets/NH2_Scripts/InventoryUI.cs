using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    public event Action OnClosed;

    [Header("Inventory Panel")]
    [SerializeField]
    private GameObject inventoryPanel;

    [Header("Close Button")]
    [SerializeField]
    private Button closeButton;

    private void Awake()
    {
        if (inventoryPanel == null)
        {
            inventoryPanel = gameObject;
        }

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(
                CloseInventory
            );
        }

        // Ban đầu đóng
        inventoryPanel.SetActive(false);

        IsOpen = false;
    }

    private void Update()
    {
        if (!IsOpen)
            return;

        if (Keyboard.current == null)
            return;

        // ESC để đóng
        if (Keyboard.current.escapeKey
            .wasPressedThisFrame)
        {
            CloseInventory();
        }
    }

    // ============================================================
    // OPEN
    // ============================================================

    public void OpenInventory()
    {
        if (inventoryPanel == null)
            return;

        inventoryPanel.SetActive(true);

        IsOpen = true;

        Debug.Log(
            "Inventory Opened."
        );
    }

    // ============================================================
    // CLOSE
    // ============================================================

    public void CloseInventory()
    {
        if (!IsOpen)
            return;

        if (inventoryPanel != null)
        {
            inventoryPanel.SetActive(false);
        }

        IsOpen = false;

        Debug.Log(
            "Inventory Closed."
        );

        OnClosed?.Invoke();
    }

    // ============================================================
    // CLEANUP
    // ============================================================

    private void OnDestroy()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(
                CloseInventory
            );
        }

        if (IsOpen)
        {
            IsOpen = false;
        }
    }
}