using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// Touch-only camera gestures for a 2D orthographic farm camera.
/// - One finger: pan the camera (drag the world).
/// - Two fingers: pinch to zoom, keeping the world point under the pinch center stable.
///
/// This component intentionally does not read mouse input. Keep the existing mouse-drag
/// and mouse-wheel camera controller enabled for Editor/PC use.
/// </summary>
[DefaultExecutionOrder(1000)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class FarmCameraTouchController : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Camera targetCamera;

    [Header("Touch Pan")]
    [SerializeField] private bool enableOneFingerPan = true;
    [Tooltip("Multiplier for one-finger drag. 1 = natural world-following drag.")]
    [SerializeField, Min(0f)] private float panSensitivity = 1f;
    [Tooltip("World Z plane occupied by the 2D farm. Usually 0.")]
    [SerializeField] private float worldPlaneZ = 0f;

    [Header("Pinch Zoom")]
    [SerializeField] private bool enablePinchZoom = true;
    [Tooltip("Copy the same minimum Orthographic Size used by your existing camera controller.")]
    [SerializeField, Min(0.01f)] private float minOrthographicSize = 3f;
    [Tooltip("Copy the same maximum Orthographic Size used by your existing camera controller.")]
    [SerializeField, Min(0.01f)] private float maxOrthographicSize = 12f;
    [Tooltip("Zoom response scaled by screen height. Higher values zoom faster.")]
    [SerializeField, Min(0.01f)] private float pinchZoomStrength = 8f;
    [Tooltip("Keep the world point under the midpoint of the two fingers stationary while zooming.")]
    [SerializeField] private bool zoomTowardsPinchCenter = true;

    [Header("UI Protection")]
    [Tooltip("If any finger in the current gesture started over UI, do not pan or zoom until all fingers are lifted.")]
    [SerializeField] private bool ignoreGestureStartedOverUI = true;

    [Header("Farm Bounds")]
    [SerializeField] private BoxCollider2D farmBounds;

    private sealed class FingerState
    {
        public int touchId;
        public Vector2 previousPosition;
        public Vector2 currentPosition;
        public bool startedOverUI;
    }

    private readonly Dictionary<int, FingerState> fingers =
        new Dictionary<int, FingerState>();

    private readonly List<FingerState> orderedFingers =
        new List<FingerState>(5);

    private readonly List<RaycastResult> uiRaycastResults =
        new List<RaycastResult>(8);

    private PointerEventData pointerEventData;
    private EventSystem pointerEventSystem;
    private bool pinchWasActive;
    private bool pinchDistanceInitialized;
    private float previousPinchDistance;

    private void Awake()
    {
        if (targetCamera == null)
            targetCamera = GetComponent<Camera>();

        if (targetCamera == null)
        {
            Debug.LogError("FarmCameraTouchController: Không tìm thấy Camera.", this);
            enabled = false;
            return;
        }

        if (!targetCamera.orthographic)
        {
            Debug.LogError(
                "FarmCameraTouchController chỉ dành cho Camera 2D Orthographic. " +
                "Hãy kiểm tra Projection của Main Camera.", this);
            enabled = false;
            return;
        }

        if (maxOrthographicSize < minOrthographicSize)
        {
            float temp = minOrthographicSize;
            minOrthographicSize = maxOrthographicSize;
            maxOrthographicSize = temp;
        }

    }

    private void Update()
    {
        if (targetCamera == null || !targetCamera.orthographic)
            return;

        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen == null)
        {
            ResetGestureState();
            return;
        }

        UpdateFingerStates(touchscreen);
        BuildOrderedFingerList();

        if (orderedFingers.Count == 0)
        {
            ResetGestureState();
            return;
        }

        if (ignoreGestureStartedOverUI && AnyFingerStartedOverUI())
        {
            // Do not let camera gestures steal taps/drags from buttons, panels or tool UI.
            pinchWasActive = false;
            pinchDistanceInitialized = false;
            return;
        }

        if (orderedFingers.Count >= 2)
        {
            HandlePinch(orderedFingers[0], orderedFingers[1]);
            pinchWasActive = true;
            return;
        }

        // After a pinch ends, wait until every finger is released before allowing a one-finger
        // pan. This prevents a sudden camera jump when one of the two fingers lifts first.
        if (pinchWasActive)
            return;

        if (enableOneFingerPan)
            HandleOneFingerPan(orderedFingers[0]);
    }

    private void UpdateFingerStates(Touchscreen touchscreen)
    {
        foreach (TouchControl touch in touchscreen.touches)
        {
            int touchId = touch.touchId.ReadValue();

            if (touch.press.wasReleasedThisFrame)
            {
                fingers.Remove(touchId);
                continue;
            }

            if (touch.press.wasPressedThisFrame)
            {
                Vector2 position = touch.position.ReadValue();
                fingers[touchId] = new FingerState
                {
                    touchId = touchId,
                    previousPosition = position,
                    currentPosition = position,
                    startedOverUI = IsScreenPointOverUI(position)
                };
                continue;
            }

            if (touch.press.isPressed)
            {
                Vector2 position = touch.position.ReadValue();

                if (!fingers.TryGetValue(touchId, out FingerState state))
                {
                    // Defensive fallback in case this component becomes enabled while a finger
                    // is already touching the screen.
                    fingers[touchId] = new FingerState
                    {
                        touchId = touchId,
                        previousPosition = position,
                        currentPosition = position,
                        startedOverUI = IsScreenPointOverUI(position)
                    };
                }
                else
                {
                    state.previousPosition = state.currentPosition;
                    state.currentPosition = position;
                }
            }
        }
    }

    private void BuildOrderedFingerList()
    {
        orderedFingers.Clear();

        foreach (KeyValuePair<int, FingerState> pair in fingers)
            orderedFingers.Add(pair.Value);

        // Keep the same pair ordering for pinch calculations from frame to frame.
        orderedFingers.Sort((a, b) => a.touchId.CompareTo(b.touchId));
    }

    private bool AnyFingerStartedOverUI()
    {
        for (int i = 0; i < orderedFingers.Count; i++)
        {
            if (orderedFingers[i].startedOverUI)
                return true;
        }

        return false;
    }

    private bool IsScreenPointOverUI(Vector2 screenPosition)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
            return false;

        // PointerEventData does not expose its EventSystem as a public property.
        // Keep our own reference so the cached data is rebuilt if the active
        // EventSystem changes after a scene transition.
        if (pointerEventData == null || pointerEventSystem != eventSystem)
        {
            pointerEventSystem = eventSystem;
            pointerEventData = new PointerEventData(eventSystem);
        }

        pointerEventData.position = screenPosition;
        uiRaycastResults.Clear();
        eventSystem.RaycastAll(pointerEventData, uiRaycastResults);
        return uiRaycastResults.Count > 0;
    }

    private void HandleOneFingerPan(FingerState finger)
    {
        Vector2 delta = finger.currentPosition - finger.previousPosition;
        if (delta.sqrMagnitude < 0.01f)
            return;

        Vector3 previousWorld = ScreenPointToWorldOnFarmPlane(finger.previousPosition);
        Vector3 currentWorld = ScreenPointToWorldOnFarmPlane(finger.currentPosition);

        // Move the camera opposite to the finger movement so the world follows the finger.
        Vector3 movement = (previousWorld - currentWorld) * panSensitivity;
        movement.z = 0f;
        targetCamera.transform.position += movement;
    }

    private void HandlePinch(FingerState first, FingerState second)
    {
        if (!enablePinchZoom)
            return;

        float currentDistance = Vector2.Distance(
            first.currentPosition,
            second.currentPosition);

        Vector2 currentMidpoint =
            (first.currentPosition + second.currentPosition) * 0.5f;

        if (!pinchDistanceInitialized)
        {
            previousPinchDistance = currentDistance;
            pinchDistanceInitialized = true;
            return;
        }

        float distanceDelta = currentDistance - previousPinchDistance;
        previousPinchDistance = currentDistance;

        if (Mathf.Abs(distanceDelta) < 0.1f || Screen.height <= 0)
            return;

        Vector3 worldPointBeforeZoom = Vector3.zero;
        if (zoomTowardsPinchCenter)
            worldPointBeforeZoom = ScreenPointToWorldOnFarmPlane(currentMidpoint);

        // Fingers moving apart (positive delta) zoom in, so Orthographic Size decreases.
        float normalizedDelta = distanceDelta / Screen.height;
        float newSize = targetCamera.orthographicSize
                        - normalizedDelta * pinchZoomStrength;

        GetZoomLimits(out float minSize, out float maxSize);
        targetCamera.orthographicSize = Mathf.Clamp(newSize, minSize, maxSize);

        if (zoomTowardsPinchCenter)
        {
            Vector3 worldPointAfterZoom = ScreenPointToWorldOnFarmPlane(currentMidpoint);
            Vector3 correction = worldPointBeforeZoom - worldPointAfterZoom;
            correction.z = 0f;
            targetCamera.transform.position += correction;
        }
    }

    private Vector3 ScreenPointToWorldOnFarmPlane(Vector2 screenPosition)
    {
        Ray ray = targetCamera.ScreenPointToRay(screenPosition);
        Plane farmPlane = new Plane(
            Vector3.forward,
            new Vector3(0f, 0f, worldPlaneZ));

        if (farmPlane.Raycast(ray, out float distance))
            return ray.GetPoint(distance);

        // Fallback for a standard 2D camera looking straight along Z.
        float cameraToPlane = Mathf.Abs(targetCamera.transform.position.z - worldPlaneZ);
        return targetCamera.ScreenToWorldPoint(
            new Vector3(screenPosition.x, screenPosition.y, cameraToPlane));
    }

    private void ResetGestureState()
    {
        fingers.Clear();
        orderedFingers.Clear();
        pinchWasActive = false;
        pinchDistanceInitialized = false;
        previousPinchDistance = 0f;
    }

    private void OnDisable()
    {
        fingers.Clear();
        orderedFingers.Clear();
        pinchWasActive = false;
        pinchDistanceInitialized = false;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        minOrthographicSize = Mathf.Max(0.01f, minOrthographicSize);
        maxOrthographicSize = Mathf.Max(0.01f, maxOrthographicSize);
        if (maxOrthographicSize < minOrthographicSize)
            maxOrthographicSize = minOrthographicSize;
        panSensitivity = Mathf.Max(0f, panSensitivity);
        pinchZoomStrength = Mathf.Max(0.01f, pinchZoomStrength);
    }
#endif

    private void GetZoomLimits(out float minSize, out float maxSize)
    {
        minSize = minOrthographicSize;
        maxSize = maxOrthographicSize;
        if (farmBounds == null || targetCamera == null) return;

        Bounds bounds = farmBounds.bounds;
        if (bounds.size.x <= 0f || bounds.size.y <= 0f) return;

        float maxFitSize = Mathf.Min(bounds.extents.y,
            bounds.extents.x / Mathf.Max(0.01f, targetCamera.aspect));
        maxSize = Mathf.Min(maxSize, maxFitSize);
        // A small map must still contain the viewport, even below the configured minimum.
        minSize = Mathf.Min(minSize, maxSize);
    }

    private void LateUpdate()
    {
        if (targetCamera == null || farmBounds == null)
            return;

        Bounds bounds = farmBounds.bounds;

        if (bounds.size.x <= 0f || bounds.size.y <= 0f)
            return;

        float aspect = Mathf.Max(0.01f, targetCamera.aspect);

        GetZoomLimits(out float minSize, out float maxSize);

        targetCamera.orthographicSize = Mathf.Clamp(
            targetCamera.orthographicSize,
            minSize,
            maxSize
        );

        float halfHeight = targetCamera.orthographicSize;
        float halfWidth = halfHeight * aspect;

        Vector3 position = targetCamera.transform.position;

        float minX = bounds.min.x + halfWidth;
        float maxX = bounds.max.x - halfWidth;
        float minY = bounds.min.y + halfHeight;
        float maxY = bounds.max.y - halfHeight;

        position.x = minX <= maxX
            ? Mathf.Clamp(position.x, minX, maxX)
            : bounds.center.x;

        position.y = minY <= maxY
            ? Mathf.Clamp(position.y, minY, maxY)
            : bounds.center.y;

        targetCamera.transform.position = position;
    }
}
