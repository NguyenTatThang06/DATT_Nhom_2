
using UnityEngine;

public class MissionMarkerScreenFollower : MonoBehaviour
{
    [Header("NPC Reference")]
    [SerializeField] private Transform target;
    [SerializeField] private Camera worldCamera;

    [Header("UI Reference")]
    [SerializeField] private RectTransform markerRect;

    [Header("Position")]
    [SerializeField] private Vector3 worldOffset =
        new Vector3(0f, 1.5f, 0f);

    private RectTransform canvasRect;

    private void Awake()
    {
        if (worldCamera == null)
        {
            worldCamera = Camera.main;
        }

        if (markerRect == null)
        {
            markerRect = transform as RectTransform;
        }

        Canvas parentCanvas = GetComponentInParent<Canvas>();

        if (parentCanvas != null)
        {
            canvasRect = parentCanvas.GetComponent<RectTransform>();
        }

        if (worldCamera == null)
        {
            Debug.LogError(
                "MissionMarkerScreenFollower: Không tìm thấy Camera.",
                this
            );

            enabled = false;
            return;
        }

        if (target == null)
        {
            Debug.LogError(
                "MissionMarkerScreenFollower: Chưa gán NPC Target.",
                this
            );

            enabled = false;
            return;
        }

        if (markerRect == null || canvasRect == null)
        {
            Debug.LogError(
                "MissionMarkerScreenFollower: Chưa gán Marker Rect " +
                "hoặc Canvas hợp lệ.",
                this
            );

            enabled = false;
            return;
        }

        if (parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            Debug.LogError(
                "MissionMarkerScreenFollower: Canvas phải là " +
                "Screen Space - Overlay.",
                this
            );

            enabled = false;
            return;
        }

        // Căn marker theo hệ tọa độ của Canvas.
        markerRect.anchorMin = new Vector2(0.5f, 0.5f);
        markerRect.anchorMax = new Vector2(0.5f, 0.5f);
        markerRect.pivot = new Vector2(0.5f, 0.5f);
    }

    private void LateUpdate()
    {
        if (target == null ||
            worldCamera == null ||
            markerRect == null ||
            canvasRect == null)
        {
            return;
        }

        // Lấy vị trí NPC trong thế giới game rồi đổi sang màn hình.
        Vector3 screenPosition = worldCamera.WorldToScreenPoint(
            target.position + worldOffset
        );

        // Không cập nhật khi điểm nằm phía sau camera.
        if (screenPosition.z <= 0f)
        {
            return;
        }

        // Chuyển tọa độ màn hình sang tọa độ bên trong Canvas.
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPosition,
            null,
            out Vector2 localPosition))
        {
            markerRect.anchoredPosition = localPosition;
        }
    }
}
