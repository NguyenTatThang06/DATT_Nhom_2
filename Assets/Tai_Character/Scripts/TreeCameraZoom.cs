
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class TreeCameraZoom : MonoBehaviour
{
    [Header("Camera")]
    public Camera mainCamera;

    [Header("Zoom Point")]
    public Transform zoomPoint;

    [Header("Zoom Settings")]
    public float zoomSize = 3f;
    public float zoomDuration = 0.8f;

    private Vector3 normalPosition;
    private float normalSize;

    private Coroutine zoomCoroutine;
    private CameraController2D cameraController;
    private FarmCameraTouchController touchController;
    private bool cameraControlLocked;
    private bool restoreMouseControl;
    private bool restoreTouchControl;

    private void Start()
    {
        if (mainCamera == null) return;

        cameraController = mainCamera.GetComponent<CameraController2D>();
        touchController = mainCamera.GetComponent<FarmCameraTouchController>();
    }

    private void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.zKey.wasPressedThisFrame)
            ZoomIn();

        if (Keyboard.current.xKey.wasPressedThisFrame)
            ZoomOut();
    }

    public void ZoomIn()
    {
        if (mainCamera == null || zoomPoint == null) return;

        // Lưu vị trí và zoom hiện tại của camera chính
        if (!cameraControlLocked)
        {
            normalPosition = mainCamera.transform.position;
            normalSize = mainCamera.orthographicSize;
            restoreMouseControl = cameraController != null && cameraController.enabled;
            restoreTouchControl = touchController != null && touchController.enabled;
            cameraControlLocked = true;
        }

        // Tạm khóa camera chính
        if (cameraController != null)
            cameraController.enabled = false;
        // Preserve the tree's scripted framing; resume farm bounds on return.
        if (touchController != null)
            touchController.enabled = false;

        if (zoomCoroutine != null)
            StopCoroutine(zoomCoroutine);

        zoomCoroutine = StartCoroutine(
            MoveCamera(zoomPoint.position, zoomSize, false)
        );
    }

    public void ZoomOut()
    {
        if (mainCamera == null || !cameraControlLocked) return;

        if (zoomCoroutine != null)
            StopCoroutine(zoomCoroutine);

        zoomCoroutine = StartCoroutine(
            MoveCamera(normalPosition, normalSize, true)
        );
    }

    private IEnumerator MoveCamera(
        Vector3 targetPosition,
        float targetSize,
        bool restoreController)
    {
        Vector3 startPosition = mainCamera.transform.position;
        float startSize = mainCamera.orthographicSize;

        targetPosition.z = startPosition.z;

        float time = 0f;

        while (time < zoomDuration)
        {
            time += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f, 1f, Mathf.Clamp01(time / zoomDuration)
            );

            mainCamera.transform.position =
                Vector3.Lerp(startPosition, targetPosition, t);

            mainCamera.orthographicSize =
                Mathf.Lerp(startSize, targetSize, t);

            yield return null;
        }

        mainCamera.transform.position = targetPosition;
        mainCamera.orthographicSize = targetSize;

        if (restoreController)
        {
            if (cameraController != null)
                cameraController.enabled = restoreMouseControl;
            if (touchController != null)
                touchController.enabled = restoreTouchControl;
            cameraControlLocked = false;
        }

        zoomCoroutine = null;
    }
}
