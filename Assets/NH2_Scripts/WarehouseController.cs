
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

[DefaultExecutionOrder(-100)]
public class WarehouseController : MonoBehaviour
{
    public static bool IsPointerOverWarehouse { get; private set; }

    [Header("Camera")]
    [SerializeField] private Camera mainCamera;

    [Header("Interaction")]
    [SerializeField] private PolygonCollider2D interactionCollider;

    [Header("Mobile Touch")]
    [SerializeField, Min(1f)]
    private float maxTapMovement = 55f;

    [Header("Doors")]
    [SerializeField] private Transform leftDoor;
    [SerializeField] private Transform rightDoor;

    [Header("Door Open Offset")]
    [SerializeField] private Vector3 leftOpenOffset =
        new Vector3(-0.8f, 0f, 0f);

    [SerializeField] private Vector3 rightOpenOffset =
        new Vector3(0.8f, 0f, 0f);

    [Header("Door Animation")]
    [SerializeField] private float doorMoveDuration = 0.25f;

    [Header("Inventory")]
    [SerializeField] private InventoryUI inventoryUI;

    private Vector3 leftClosedPosition;
    private Vector3 rightClosedPosition;

    private Coroutine leftDoorCoroutine;
    private Coroutine rightDoorCoroutine;

    private bool isPointerOverWarehouse;
    private bool doorsAreOpen;

    // Mobile touch state
    private int trackedTouchId = -1;
    private Vector2 touchStartPosition;
    private bool touchCandidate;
    private bool touchGestureBlocked;

    private readonly List<RaycastResult> uiRaycastResults =
        new List<RaycastResult>();

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (inventoryUI == null)
            inventoryUI = FindFirstObjectByType<InventoryUI>();

        if (leftDoor != null)
            leftClosedPosition = leftDoor.localPosition;

        if (rightDoor != null)
            rightClosedPosition = rightDoor.localPosition;
    }

    private void Start()
    {
        CloseDoorsInstant();

        if (inventoryUI != null)
            inventoryUI.OnClosed += OnInventoryClosed;
    }

    private void Update()
    {
        if (mainCamera == null || interactionCollider == null)
        {
            SetPointerState(false);
            return;
        }

        // Mobile: ưu tiên cảm ứng thực, không dùng chuột giả lập.
        if (Application.isMobilePlatform &&
            Touchscreen.current != null)
        {
            HandleMobileTouch();
            return;
        }

        // PC: giữ nguyên hover và click bằng chuột.
        HandleMouseInput();
    }

    // ============================================================
    // PC MOUSE INPUT
    // ============================================================

    private void HandleMouseInput()
    {
        if (Mouse.current == null)
        {
            SetPointerState(false);
            return;
        }

        Vector2 screenPosition =
            Mouse.current.position.ReadValue();

        bool inside = IsOverWarehouse(screenPosition);

        SetPointerState(inside);

        if (inside)
        {
            SetDoorsOpen(true);

            if (!InventoryUI.IsOpen &&
                Mouse.current.leftButton.wasPressedThisFrame &&
                !IsScreenPointOverUI(screenPosition))
            {
                OpenInventory();
            }
        }
        else if (!InventoryUI.IsOpen)
        {
            SetDoorsOpen(false);
        }
    }

    // ============================================================
    // MOBILE TOUCH INPUT
    // ============================================================

    private void HandleMobileTouch()
    {
        var touches = Touchscreen.current.touches;

        int pressedCount = 0;
        TouchControl activeTouch = null;

        for (int i = 0; i < touches.Count; i++)
        {
            if (!touches[i].press.isPressed)
                continue;

            pressedCount++;
            activeTouch = touches[i];

            if (pressedCount > 1)
                break;
        }

        // Hai ngón trở lên: nhường quyền cho Camera.
        if (pressedCount > 1)
        {
            touchGestureBlocked = true;
            touchCandidate = false;

            SetPointerState(false);

            if (!InventoryUI.IsOpen)
                SetDoorsOpen(false);

            return;
        }

        // Một ngón đang chạm màn hình.
        if (pressedCount == 1)
        {
            Vector2 screenPosition =
                activeTouch.position.ReadValue();

            int touchId = activeTouch.touchId.ReadValue();

            bool inside = IsOverWarehouse(screenPosition);

            SetPointerState(inside && !touchGestureBlocked);

            if (activeTouch.press.wasPressedThisFrame &&
                !touchGestureBlocked)
            {
                trackedTouchId = touchId;
                touchStartPosition = screenPosition;

                touchCandidate =
                    inside &&
                    !InventoryUI.IsOpen &&
                    !IsScreenPointOverUI(screenPosition);
            }
            else if (trackedTouchId == touchId)
            {
                float movedDistance = Vector2.Distance(
                    touchStartPosition,
                    screenPosition
                );

                // Nếu kéo quá xa, không tính là tap.
                if (movedDistance > maxTapMovement)
                    touchCandidate = false;
            }

            if (!InventoryUI.IsOpen)
            {
                SetDoorsOpen(
                    inside && !touchGestureBlocked
                );
            }

            return;
        }

        // Không còn ngón tay đang nhấn.
        // Kiểm tra tap khi ngón tay được nhấc lên.
        if (pressedCount == 0)
        {
            TouchControl releasedTouch = null;

            for (int i = 0; i < touches.Count; i++)
            {
                if (!touches[i].press.wasReleasedThisFrame)
                    continue;

                if (touches[i].touchId.ReadValue() ==
                    trackedTouchId)
                {
                    releasedTouch = touches[i];
                    break;
                }
            }

            if (releasedTouch != null &&
                touchCandidate &&
                !touchGestureBlocked &&
                !InventoryUI.IsOpen)
            {
                Vector2 endPosition =
                    releasedTouch.position.ReadValue();

                float distance = Vector2.Distance(
                    touchStartPosition,
                    endPosition
                );

                if (distance <= maxTapMovement &&
                    IsOverWarehouse(endPosition))
                {
                    OpenInventory();
                }
            }

            ResetTouchState();
            SetPointerState(false);

            if (!InventoryUI.IsOpen)
                SetDoorsOpen(false);
        }
    }

    private void ResetTouchState()
    {
        trackedTouchId = -1;
        touchCandidate = false;
        touchGestureBlocked = false;
        touchStartPosition = Vector2.zero;
    }

    // ============================================================
    // WORLD POSITION & COLLIDER CHECK
    // ============================================================

    private bool IsOverWarehouse(Vector2 screenPosition)
    {
        if (mainCamera == null || interactionCollider == null)
            return false;

        float distance = Mathf.Abs(
            mainCamera.transform.position.z -
            transform.position.z
        );

        Vector3 worldPosition =
            mainCamera.ScreenToWorldPoint(
                new Vector3(
                    screenPosition.x,
                    screenPosition.y,
                    distance
                )
            );

        return interactionCollider.OverlapPoint(worldPosition);
    }

    private void SetPointerState(bool inside)
    {
        isPointerOverWarehouse = inside;
        IsPointerOverWarehouse = inside;
    }

    // ============================================================
    // UI PROTECTION
    // ============================================================

    private bool IsScreenPointOverUI(Vector2 screenPosition)
    {
        if (EventSystem.current == null)
            return false;

        PointerEventData eventData =
            new PointerEventData(EventSystem.current)
            {
                position = screenPosition
            };

        uiRaycastResults.Clear();

        EventSystem.current.RaycastAll(
            eventData,
            uiRaycastResults
        );

        return uiRaycastResults.Count > 0;
    }

    // ============================================================
    // OPEN INVENTORY
    // ============================================================

    private void OpenInventory()
    {
        if (InventoryUI.IsOpen)
            return;

        SetDoorsOpen(true);

        if (inventoryUI == null)
        {
            Debug.LogWarning(
                "[Warehouse] Chưa gán InventoryUI."
            );
            return;
        }

        inventoryUI.OpenInventory();

        Debug.Log("[Warehouse] Đã mở Inventory.");
    }

    // ============================================================
    // INVENTORY CLOSED
    // ============================================================

    private void OnInventoryClosed()
    {
        SetDoorsOpen(isPointerOverWarehouse);
    }

    // ============================================================
    // DOOR ANIMATION
    // ============================================================

    private void SetDoorsOpen(bool open)
    {
        if (doorsAreOpen == open)
            return;

        doorsAreOpen = open;

        if (leftDoor != null)
        {
            if (leftDoorCoroutine != null)
                StopCoroutine(leftDoorCoroutine);

            Vector3 target = open
                ? leftClosedPosition + leftOpenOffset
                : leftClosedPosition;

            leftDoorCoroutine =
                StartCoroutine(MoveDoor(leftDoor, target));
        }

        if (rightDoor != null)
        {
            if (rightDoorCoroutine != null)
                StopCoroutine(rightDoorCoroutine);

            Vector3 target = open
                ? rightClosedPosition + rightOpenOffset
                : rightClosedPosition;

            rightDoorCoroutine =
                StartCoroutine(MoveDoor(rightDoor, target));
        }
    }

    private IEnumerator MoveDoor(
        Transform door,
        Vector3 targetPosition)
    {
        Vector3 startPosition = door.localPosition;

        if (doorMoveDuration <= 0f)
        {
            door.localPosition = targetPosition;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < doorMoveDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsed / doorMoveDuration
            );

            progress = Mathf.SmoothStep(
                0f,
                1f,
                progress
            );

            door.localPosition = Vector3.Lerp(
                startPosition,
                targetPosition,
                progress
            );

            yield return null;
        }

        door.localPosition = targetPosition;
    }

    // ============================================================
    // CLOSE DOORS INSTANT
    // ============================================================

    private void CloseDoorsInstant()
    {
        doorsAreOpen = false;

        if (leftDoor != null)
            leftDoor.localPosition = leftClosedPosition;

        if (rightDoor != null)
            rightDoor.localPosition = rightClosedPosition;
    }

    // ============================================================
    // CLEANUP
    // ============================================================

    private void OnDisable()
    {
        ResetTouchState();
        SetPointerState(false);
    }

    private void OnDestroy()
    {
        if (inventoryUI != null)
            inventoryUI.OnClosed -= OnInventoryClosed;

        SetPointerState(false);
    }
}
