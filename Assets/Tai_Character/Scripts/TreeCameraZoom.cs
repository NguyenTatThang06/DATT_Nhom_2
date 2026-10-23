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

    private void Start()
    {
        normalPosition = mainCamera.transform.position;
        normalSize = mainCamera.orthographicSize;
    }

    private void Update()
    {
        if (Keyboard.current.zKey.wasPressedThisFrame)
        {
            ZoomIn();
        }

        if (Keyboard.current.xKey.wasPressedThisFrame)
        {
            ZoomOut();
        }
    }

    public void ZoomIn()
    {
        if (zoomCoroutine != null)
            StopCoroutine(zoomCoroutine);

        zoomCoroutine = StartCoroutine(MoveCamera(
            zoomPoint.position,
            zoomSize
        ));
    }

    public void ZoomOut()
    {
        if (zoomCoroutine != null)
            StopCoroutine(zoomCoroutine);

        zoomCoroutine = StartCoroutine(MoveCamera(
            normalPosition,
            normalSize
        ));
    }

    private IEnumerator MoveCamera(Vector3 targetPosition, float targetSize)
    {
        Vector3 startPosition = mainCamera.transform.position;
        float startSize = mainCamera.orthographicSize;

        targetPosition.z = startPosition.z;

        float time = 0f;

        while (time < zoomDuration)
        {
            time += Time.deltaTime;

            float t = time / zoomDuration;
            t = Mathf.SmoothStep(0f, 1f, t);

            mainCamera.transform.position =
                Vector3.Lerp(startPosition, targetPosition, t);

            mainCamera.orthographicSize =
                Mathf.Lerp(startSize, targetSize, t);

            yield return null;
        }

        mainCamera.transform.position = targetPosition;
        mainCamera.orthographicSize = targetSize;
    }
}