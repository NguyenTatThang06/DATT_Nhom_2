using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController2D : MonoBehaviour
{
    [Header("Camera Drag")]
    [SerializeField] private float dragSensitivity = 1f;

    [Header("Camera Zoom")]
    [SerializeField] private float minZoom = 4f;
    [SerializeField] private float maxZoom = 10f;
    [SerializeField] private float zoomStep = 1f;
    [SerializeField] private float zoomSmoothTime = 0.08f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLog = false;

    private Camera cam;

    private Vector2 previousMousePosition;
    private float targetZoom;
    private float zoomVelocity;

    private bool isDragging;
    private bool isZooming;
    private float lastAppliedZoom;

    private bool HasActiveTouch()
    {
        if (Touchscreen.current == null) return false;
        foreach (var touch in Touchscreen.current.touches)
            if (touch.press.isPressed) return true;
        return false;
    }

    private void OnEnable()
    {
        isDragging = false;
        isZooming = false;
        zoomVelocity = 0f;
    }

    private void Awake()
    {
        cam = GetComponent<Camera>();

        if (cam == null)
        {
            Debug.LogError(
                "CameraController2D phải được gắn vào GameObject có Camera."
            );

            return;
        }

        if (!cam.orthographic)
        {
            Debug.LogWarning(
                "Camera hiện tại không phải Orthographic."
            );
        }

        targetZoom = Mathf.Clamp(
            cam.orthographicSize,
            minZoom,
            maxZoom
        );

        cam.orthographicSize = targetZoom;
    }

    private void Update()
    {
        if (cam == null) return;

        // Touch, bounds and scripted zoom own the camera until the next mouse scroll.
        if (HasActiveTouch())
        {
            isDragging = false;
            isZooming = false;
            zoomVelocity = 0f;
            return;
        }
        if (isZooming && !Mathf.Approximately(cam.orthographicSize, lastAppliedZoom))
        {
            isZooming = false;
            zoomVelocity = 0f;
        }
        HandleCameraDrag();
        HandleCameraZoom();
    }

    private void LateUpdate()
    {
        HandleSmoothZoom();
    }

    // ============================================================
    // CAMERA DRAG
    // ============================================================

    private void HandleCameraDrag()
    {
        if (Mouse.current == null)
            return;

        Vector2 currentMousePosition =
            Mouse.current.position.ReadValue();

        // Bắt đầu kéo
        if (Mouse.current.middleButton.wasPressedThisFrame)
        {
            isDragging = true;
            previousMousePosition = currentMousePosition;

            if (showDebugLog)
            {
                Debug.Log("Camera Drag Started");
            }
        }

        // Đang kéo
        if (isDragging && Mouse.current.middleButton.isPressed)
        {
            Vector3 previousWorldPosition =
                cam.ScreenToWorldPoint(
                    new Vector3(
                        previousMousePosition.x,
                        previousMousePosition.y,
                        -cam.transform.position.z
                    )
                );

            Vector3 currentWorldPosition =
                cam.ScreenToWorldPoint(
                    new Vector3(
                        currentMousePosition.x,
                        currentMousePosition.y,
                        -cam.transform.position.z
                    )
                );

            Vector3 worldDelta =
                previousWorldPosition - currentWorldPosition;

            transform.position +=
                worldDelta * dragSensitivity;

            previousMousePosition = currentMousePosition;
        }

        // Thả chuột
        if (Mouse.current.middleButton.wasReleasedThisFrame)
        {
            isDragging = false;

            if (showDebugLog)
            {
                Debug.Log("Camera Drag Ended");
            }
        }
    }

    // ============================================================
    // CAMERA ZOOM
    // ============================================================

    private void HandleCameraZoom()
    {
        if (Mouse.current == null)
            return;

        Vector2 scroll =
            Mouse.current.scroll.ReadValue();

        if (Mathf.Abs(scroll.y) < 0.01f)
            return;

        float zoomAmount =
            scroll.y / 120f * zoomStep;

        // Scroll lên = zoom gần
        // Scroll xuống = zoom xa
        if (!isZooming)
            targetZoom = cam.orthographicSize;
        isZooming = true;
        targetZoom -= zoomAmount;

        targetZoom = Mathf.Clamp(
            targetZoom,
            minZoom,
            maxZoom
        );

        if (showDebugLog)
        {
            Debug.Log(
                $"Target Zoom: {targetZoom}"
            );
        }
    }

    // ============================================================
    // SMOOTH ZOOM
    // ============================================================

    private void HandleSmoothZoom()
    {
        if (cam == null || !isZooming || HasActiveTouch())
            return;

        cam.orthographicSize = Mathf.SmoothDamp(
            cam.orthographicSize,
            targetZoom,
            ref zoomVelocity,
            zoomSmoothTime
        );
        lastAppliedZoom = cam.orthographicSize;
        if (Mathf.Abs(lastAppliedZoom - targetZoom) < 0.001f)
        {
            cam.orthographicSize = targetZoom;
            isZooming = false;
            zoomVelocity = 0f;
        }
    }
}