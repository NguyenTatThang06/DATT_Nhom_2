
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

public class StressIconClick : MonoBehaviour
{
    [Header("Animal Pen")]
    public AnimalPenManager parentPen;

    [Header("Minigame Guide")]
    [SerializeField] private MinigameGuideUI guideUI;
    [SerializeField] private MinigamePortal guidePortal;

    [Header("Interaction")]
    [SerializeField] private Camera interactionCamera;
    [SerializeField] private Collider2D interactionCollider;

    [SerializeField, Min(1f)]
    private float maxTapMovement = 45f;

    private const string MinigameSceneName = "Mini Game 6";

    private bool isLoading;

    // Mobile touch state
    private int trackedTouchId = -1;
    private Vector2 touchStartPosition;
    private bool touchCandidate;
    private bool gestureBlocked;

    private readonly List<RaycastResult> uiRaycastResults =
        new List<RaycastResult>();

    private void Awake()
    {
        if (parentPen == null)
        {
            parentPen =
                GetComponentInParent<AnimalPenManager>();
        }

        if (interactionCamera == null)
            interactionCamera = Camera.main;

        if (interactionCollider == null)
            interactionCollider = GetComponent<Collider2D>();

        if (interactionCollider == null)
        {
            interactionCollider =
                GetComponentInChildren<Collider2D>();
        }

        if (guideUI == null)
        {
            guideUI =
                FindFirstObjectByType<MinigameGuideUI>();
        }
    }

    // ============================================================
    // PC INPUT
    // ============================================================

    private void OnMouseDown()
    {
        // Android sử dụng đường xử lý Touch riêng.
        if (Application.isMobilePlatform &&
            Touchscreen.current != null)
        {
            return;
        }

        if (Mouse.current != null)
        {
            Vector2 position =
                Mouse.current.position.ReadValue();

            if (IsScreenPointOverUI(position))
                return;
        }

        OpenGuide();
    }

    // ============================================================
    // MOBILE INPUT
    // ============================================================

    private void Update()
    {
        if (!Application.isMobilePlatform ||
            Touchscreen.current == null)
        {
            return;
        }

        HandleMobileTouch();
    }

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

        // Không mở Guide khi pinch zoom.
        if (pressedCount > 1)
        {
            gestureBlocked = true;
            touchCandidate = false;
            return;
        }

        // Một ngón đang chạm.
        if (pressedCount == 1)
        {
            if (gestureBlocked)
                return;

            Vector2 position =
                activeTouch.position.ReadValue();

            int touchId =
                activeTouch.touchId.ReadValue();

            if (trackedTouchId == -1 &&
                activeTouch.press.wasPressedThisFrame)
            {
                trackedTouchId = touchId;
                touchStartPosition = position;

                touchCandidate =
                    IsOverStressIcon(position) &&
                    !IsScreenPointOverUI(position) &&
                    CanOpenGuide();
            }
            else if (trackedTouchId == touchId)
            {
                float movedDistance =
                    Vector2.Distance(
                        touchStartPosition,
                        position
                    );

                // Kéo Camera không tính là tap.
                if (movedDistance > maxTapMovement)
                    touchCandidate = false;
            }
            else if (trackedTouchId != -1)
            {
                gestureBlocked = true;
                touchCandidate = false;
            }

            return;
        }

        // Kiểm tra khi nhấc ngón tay.
        if (pressedCount == 0)
        {
            bool shouldOpen = false;

            if (touchCandidate && !gestureBlocked)
            {
                for (int i = 0; i < touches.Count; i++)
                {
                    var touch = touches[i];

                    if (!touch.press.wasReleasedThisFrame)
                        continue;

                    if (touch.touchId.ReadValue() !=
                        trackedTouchId)
                    {
                        continue;
                    }

                    if (touch.phase.ReadValue() !=
                        UnityEngine.InputSystem.TouchPhase.Ended)
                    {
                        continue;
                    }

                    Vector2 endPosition =
                        touch.position.ReadValue();

                    float movedDistance =
                        Vector2.Distance(
                            touchStartPosition,
                            endPosition
                        );

                    shouldOpen =
                        movedDistance <= maxTapMovement &&
                        IsOverStressIcon(endPosition) &&
                        !IsScreenPointOverUI(endPosition);

                    break;
                }
            }

            ResetTouchState();

            if (shouldOpen)
                OpenGuide();
        }
    }

    private void ResetTouchState()
    {
        trackedTouchId = -1;
        touchStartPosition = Vector2.zero;

        touchCandidate = false;
        gestureBlocked = false;
    }

    // ============================================================
    // COLLIDER CHECK
    // ============================================================

    private bool IsOverStressIcon(Vector2 screenPosition)
    {
        if (interactionCamera == null ||
            interactionCollider == null)
        {
            return false;
        }

        if (!interactionCollider.enabled ||
            !interactionCollider.gameObject.activeInHierarchy)
        {
            return false;
        }

        float distance = Vector3.Dot(
            interactionCollider.transform.position -
            interactionCamera.transform.position,
            interactionCamera.transform.forward
        );

        Vector3 worldPosition =
            interactionCamera.ScreenToWorldPoint(
                new Vector3(
                    screenPosition.x,
                    screenPosition.y,
                    distance
                )
            );

        return interactionCollider.OverlapPoint(
            worldPosition
        );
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

        foreach (var result in uiRaycastResults)
        {
            if (result.module is GraphicRaycaster)
                return true;
        }

        return false;
    }

    // ============================================================
    // GUIDE VALIDATION
    // ============================================================

    private bool CanOpenGuide()
    {
        if (isLoading)
            return false;

        if (parentPen == null ||
            !parentPen.CanStartMinigame())
        {
            return false;
        }

        if (ModalUIBlocker.IsModalOpen)
            return false;

        if (guideUI != null && guideUI.IsGuideOpen)
            return false;

        return true;
    }

    // ============================================================
    // OPEN GUIDE
    // ============================================================

    public void OpenGuide()
    {
        if (!CanOpenGuide())
            return;

        if (guideUI == null || guidePortal == null)
        {
            Debug.LogWarning(
                "[Minigame6] Chưa cấu hình Guide UI hoặc Guide Portal."
            );
            return;
        }

        Debug.Log(
            $"[Minigame6] Mở hướng dẫn cho chuồng {parentPen.penID}"
        );

        // Chưa CapturePen ở đây.
        // Đồng hồ chuồng vẫn tiếp tục chạy.
        guideUI.Open(
            guidePortal,
            TryStartMinigame6
        );
    }

    // ============================================================
    // START MINIGAME 6
    // ============================================================

    private bool TryStartMinigame6()
    {
        // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
        // Không mở lượt mới nếu Farm còn kết quả chuồng chưa xử lý.
        if (isLoading || Minigame6Bridge.isReturningFromGame6)
            return false;

        // Kiểm tra lại vì Stress có thể đã hết hạn
        // trong lúc người chơi đọc hướng dẫn.
        if (parentPen == null ||
            !parentPen.CanStartMinigame())
        {
            Debug.LogWarning(
                "[Minigame6] Chuồng không còn đủ điều kiện giải cứu."
            );

            return false;
        }

        if (!Application.CanStreamedLevelBeLoaded(
            MinigameSceneName))
        {
            Debug.LogError(
                "[Minigame6] Không tìm thấy Scene Mini Game 6."
            );

            return false;
        }

        isLoading = true;

        // Lưu ID chuồng và tiến độ ngay khi nhấn START.
        Minigame6Bridge.CapturePen(parentPen);

        // Lưu trạng thái chuồng vào FarmData.
        if (AnimalManager.Instance != null)
        {
            AnimalManager.Instance.SavePensToCloud();
        }

        Debug.Log(
            $"[Minigame6] Bắt đầu chuồng {parentPen.penID}, " +
            $"Timer = {parentPen.currentTimer:0.00}s"
        );

        SceneManager.LoadScene(MinigameSceneName);

        return true;
    }

    private void OnDisable()
    {
        ResetTouchState();
    }
}
