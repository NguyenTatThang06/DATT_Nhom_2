
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Collider2D))]
public class WorldObjectScenePortal : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string sceneName = "RhythmGameScene";

    [Header("Interaction Settings")]
    [SerializeField] private Camera interactionCamera;
    [SerializeField] private bool onlyWhenNoToolSelected = true;
    [SerializeField] private bool ignoreClickOverUI = true;

    [SerializeField] private LayerMask clickableLayers =
        Physics2D.DefaultRaycastLayers;

    private bool isLoading;

    private void Awake()
    {
        if (interactionCamera == null)
        {
            interactionCamera = Camera.main;
        }
    }

    private void Update()
    {
        // Chỉ xử lý khi người chơi nhấn chuột trái.
        if (isLoading || Mouse.current == null)
            return;

        if (!Mouse.current.leftButton.wasPressedThisFrame)
            return;

        // Chỉ cho phép tương tác khi đang ở trạng thái Cancel/None.
        if (onlyWhenNoToolSelected)
        {
            if (ToolManager.Instance == null)
            {
                Debug.LogWarning(
                    "Không tìm thấy ToolManager trong Scene."
                );
                return;
            }

            if (ToolManager.Instance.CurrentTool != ToolType.None)
                return;
        }

        // Không mở Scene khi người chơi đang nhấn vào UI.
        if (ignoreClickOverUI &&
            EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        if (interactionCamera == null)
        {
            Debug.LogError(
                "WorldObjectScenePortal: Chưa có Camera."
            );
            return;
        }

        // Tạo tia từ vị trí chuột để tìm Collider2D được nhấn.
        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        Ray ray = interactionCamera.ScreenPointToRay(mousePosition);

        RaycastHit2D hit = Physics2D.GetRayIntersection(
            ray,
            Mathf.Infinity,
            clickableLayers.value
        );

        if (hit.collider == null)
            return;

        // Cho phép Collider nằm trên GameObject con.
        WorldObjectScenePortal clickedPortal =
            hit.collider.GetComponentInParent<WorldObjectScenePortal>();

        // Chỉ mở Scene nếu đúng vật thể đang gắn script này.
        if (clickedPortal != this)
            return;

        OpenMinigame();
    }

    private void OpenMinigame()
{
    if (isLoading)
        return;

    if (string.IsNullOrWhiteSpace(sceneName))
    {
        Debug.LogError("Chưa nhập tên Scene đích.");
        return;
    }

    // Kiểm tra LoadingScene đã được đưa vào Build Profiles.
    if (!Application.CanStreamedLevelBeLoaded("LoadingScene"))
    {
        Debug.LogError(
            "Không tìm thấy LoadingScene. " +
            "Hãy kiểm tra Build Profiles > Scene List."
        );
        return;
    }

    // Kiểm tra Scene đích.
    if (!Application.CanStreamedLevelBeLoaded(sceneName))
    {
        Debug.LogError(
            $"Không tìm thấy Scene '{sceneName}'. " +
            "Hãy kiểm tra tên Scene và Build Profiles."
        );
        return;
    }

    isLoading = true;

    Debug.Log(
        $"Mở LoadingScene trước khi chuyển đến: {sceneName}"
    );

    // Mở LoadingScene trước, sau đó LoadingSceneController
    // sẽ tải và kích hoạt Scene đích.
    isLoading = true;

// Tạm dừng ngày/đêm và dự báo mưa trước khi rời nông trại.
FarmWeatherController.PauseWeatherClock();

// Giữ nguyên cách chuyển Scene đang hoạt động của bạn.
SceneLoader.LoadSceneByName(sceneName);

    SceneLoader.LoadSceneByName(sceneName);
}
}
