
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

    private float speedMultiplier = 0.8f;

    public void SetSpeedMultiplier(float multiplier)
    {
        speedMultiplier = multiplier;
    }

    private Vector3 normalPosition;
    private float normalSize;

    private Coroutine zoomCoroutine;
    private CameraController2D cameraController;

    private void Start()
    {
        if (mainCamera == null) return;

        cameraController = mainCamera.GetComponent<CameraController2D>();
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
        normalPosition = mainCamera.transform.position;
        normalSize = mainCamera.orthographicSize;

        // Tạm khóa camera chính
        if (cameraController != null)
            cameraController.enabled = false;

        if (zoomCoroutine != null)
            StopCoroutine(zoomCoroutine);

        zoomCoroutine = StartCoroutine(
            MoveCamera(zoomPoint.position, zoomSize, false)
        );
    }

    public void ZoomOut()
    {
        if (mainCamera == null) return;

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

        float adjustedDuration = zoomDuration / speedMultiplier;

        while (time < adjustedDuration)
        {
            time += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f, 1f, Mathf.Clamp01(time / adjustedDuration)
            );

            mainCamera.transform.position =
                Vector3.Lerp(startPosition, targetPosition, t);

            mainCamera.orthographicSize =
                Mathf.Lerp(startSize, targetSize, t);

            yield return null;
        }

        mainCamera.transform.position = targetPosition;
        mainCamera.orthographicSize = targetSize;

        if (restoreController && cameraController != null)
        {
            cameraController.enabled = true;
        }

        zoomCoroutine = null;
    }
}
