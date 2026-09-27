using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-100)]
public class WarehouseController : MonoBehaviour
{
    public static bool IsPointerOverWarehouse { get; private set; }

    [Header("Camera")]
    [SerializeField]
    private Camera mainCamera;

    [Header("Interaction")]
    [SerializeField]
    private PolygonCollider2D interactionCollider;

    [Header("Doors")]
    [SerializeField]
    private Transform leftDoor;

    [SerializeField]
    private Transform rightDoor;

    [Header("Door Open Offset")]
    [Tooltip("Khoảng cách cửa trái di chuyển khi mở.")]
    [SerializeField]
    private Vector3 leftOpenOffset =
        new Vector3(-0.8f, 0f, 0f);

    [Tooltip("Khoảng cách cửa phải di chuyển khi mở.")]
    [SerializeField]
    private Vector3 rightOpenOffset =
        new Vector3(0.8f, 0f, 0f);

    [Header("Door Animation")]
    [SerializeField]
    private float doorMoveDuration = 0.25f;

    [Header("Inventory")]
    [SerializeField]
    private InventoryUI inventoryUI;

    // Vị trí cửa khi đóng
    private Vector3 leftClosedPosition;
    private Vector3 rightClosedPosition;

    private Coroutine leftDoorCoroutine;
    private Coroutine rightDoorCoroutine;

    private bool isPointerOverWarehouse;
    private bool doorsAreOpen;

    private void Awake()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        // Tự tìm InventoryUI nếu chưa kéo vào Inspector
        if (inventoryUI == null)
        {
            inventoryUI =
                FindFirstObjectByType<InventoryUI>();
        }

        // Lưu vị trí đóng ban đầu
        if (leftDoor != null)
        {
            leftClosedPosition =
                leftDoor.localPosition;
        }

        if (rightDoor != null)
        {
            rightClosedPosition =
                rightDoor.localPosition;
        }
    }

    private void Start()
    {
        // Đảm bảo cửa bắt đầu đóng
        CloseDoorsInstant();

        if (inventoryUI != null)
        {
            inventoryUI.OnClosed +=
                OnInventoryClosed;
        }
    }

    private void Update()
    {
        if (mainCamera == null ||
            interactionCollider == null ||
            Mouse.current == null)
        {
            return;
        }

        Vector3 mouseWorldPosition =
            GetMouseWorldPosition();

        bool pointerInside =
            interactionCollider.OverlapPoint(
                mouseWorldPosition
            );

        isPointerOverWarehouse =
            pointerInside;

        IsPointerOverWarehouse =
            pointerInside;

        // ========================================================
        // MOUSE ĐANG Ở NHÀ KHO
        // ========================================================

        if (pointerInside)
        {
            SetDoorsOpen(true);

            // Click vào kho
            if (!InventoryUI.IsOpen &&
                Mouse.current.leftButton
                    .wasPressedThisFrame)
            {
                // Không xử lý nếu pointer đang trên UI
                if (IsPointerOverUI())
                    return;

                OpenInventory();
            }
        }

        // ========================================================
        // MOUSE RA KHỎI NHÀ KHO
        // ========================================================

        else
        {
            // Nếu Inventory đang mở:
            // cửa vẫn giữ nguyên trạng thái
            if (!InventoryUI.IsOpen)
            {
                SetDoorsOpen(false);
            }
        }
    }

    // ============================================================
    // MOUSE WORLD POSITION
    // ============================================================

    private Vector3 GetMouseWorldPosition()
    {
        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        float distance =
            Mathf.Abs(
                mainCamera.transform.position.z -
                transform.position.z
            );

        Vector3 screenPosition =
            new Vector3(
                mousePosition.x,
                mousePosition.y,
                distance
            );

        return mainCamera.ScreenToWorldPoint(
            screenPosition
        );
    }

    // ============================================================
    // OPEN INVENTORY
    // ============================================================

    private void OpenInventory()
    {
        SetDoorsOpen(true);

        if (inventoryUI == null)
        {
            Debug.LogWarning(
                "WarehouseController chưa có InventoryUI."
            );

            return;
        }

        inventoryUI.OpenInventory();

        Debug.Log(
            "Đã mở Inventory Nhà Kho."
        );
    }

    // ============================================================
    // INVENTORY CLOSED
    // ============================================================

    private void OnInventoryClosed()
    {
        // Nếu chuột vẫn ở trên kho
        // thì cửa tiếp tục mở
        if (isPointerOverWarehouse)
        {
            SetDoorsOpen(true);
        }
        else
        {
            SetDoorsOpen(false);
        }
    }

    // ============================================================
    // DOOR CONTROL
    // ============================================================

    private void SetDoorsOpen(bool open)
    {
        if (doorsAreOpen == open)
            return;

        doorsAreOpen = open;

        if (leftDoor != null)
        {
            if (leftDoorCoroutine != null)
            {
                StopCoroutine(
                    leftDoorCoroutine
                );
            }

            Vector3 target =
                open
                    ? leftClosedPosition
                      + leftOpenOffset
                    : leftClosedPosition;

            leftDoorCoroutine =
                StartCoroutine(
                    MoveDoor(
                        leftDoor,
                        target
                    )
                );
        }

        if (rightDoor != null)
        {
            if (rightDoorCoroutine != null)
            {
                StopCoroutine(
                    rightDoorCoroutine
                );
            }

            Vector3 target =
                open
                    ? rightClosedPosition
                      + rightOpenOffset
                    : rightClosedPosition;

            rightDoorCoroutine =
                StartCoroutine(
                    MoveDoor(
                        rightDoor,
                        target
                    )
                );
        }
    }

    private IEnumerator MoveDoor(
        Transform door,
        Vector3 targetPosition)
    {
        Vector3 startPosition =
            door.localPosition;

        if (doorMoveDuration <= 0f)
        {
            door.localPosition =
                targetPosition;

            yield break;
        }

        float elapsed = 0f;

        while (elapsed < doorMoveDuration)
        {
            elapsed += Time.deltaTime;

            float progress =
                Mathf.Clamp01(
                    elapsed /
                    doorMoveDuration
                );

            // Smooth animation
            progress =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    progress
                );

            door.localPosition =
                Vector3.Lerp(
                    startPosition,
                    targetPosition,
                    progress
                );

            yield return null;
        }

        door.localPosition =
            targetPosition;
    }

    // ============================================================
    // CLOSE DOORS INSTANT
    // ============================================================

    private void CloseDoorsInstant()
    {
        doorsAreOpen = false;

        if (leftDoor != null)
        {
            leftDoor.localPosition =
                leftClosedPosition;
        }

        if (rightDoor != null)
        {
            rightDoor.localPosition =
                rightClosedPosition;
        }
    }

    // ============================================================
    // UI CHECK
    // ============================================================

    private bool IsPointerOverUI()
    {
        if (EventSystem.current == null)
            return false;

        return EventSystem.current
            .IsPointerOverGameObject();
    }

    // ============================================================
    // CLEANUP
    // ============================================================

    private void OnDestroy()
    {
        if (inventoryUI != null)
        {
            inventoryUI.OnClosed -=
                OnInventoryClosed;
        }

        if (IsPointerOverWarehouse)
        {
            IsPointerOverWarehouse = false;
        }
    }
}