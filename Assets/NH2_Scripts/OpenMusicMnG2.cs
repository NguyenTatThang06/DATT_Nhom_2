using UnityEngine;
using UnityEngine.InputSystem;

public class OpenMusicMnG2 : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private SceneLoader sceneLoader;
    [SerializeField] private string targetSceneName = "MusicMnG2";

    private Camera mainCamera;

    private void Awake()
    {
        mainCamera = Camera.main;
    }

    private void Update()
    {
        // Click chuột trên PC
        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            CheckTreeClick(Mouse.current.position.ReadValue());
        }

        // Chạm màn hình trên Android
        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            CheckTreeClick(
                Touchscreen.current.primaryTouch.position.ReadValue()
            );
        }
    }

    private void CheckTreeClick(Vector2 screenPosition)
    {
        if (mainCamera == null)
            return;

        Vector3 worldPosition =
            mainCamera.ScreenToWorldPoint(screenPosition);

        Vector2 point = new Vector2(
            worldPosition.x,
            worldPosition.y
        );

        Collider2D hit = Physics2D.OverlapPoint(point);

        if (hit == null)
            return;

        // Chỉ xử lý những Collider thuộc cây con của Parent này
        if (!hit.transform.IsChildOf(transform))
            return;

        if (sceneLoader == null)
        {
            Debug.LogError("Chưa gán SceneLoader!", this);
            return;
        }

        sceneLoader.LoadScene(targetSceneName);
    }
}
