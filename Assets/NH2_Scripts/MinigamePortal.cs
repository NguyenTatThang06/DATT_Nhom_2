
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[System.Serializable]
public class MinigameGuidePageData
{
    [Header("Page Title")]
    [TextArea(1, 2)]
    public string pageTitle;

    [Header("Page Image")]
    public Sprite pageImage;

    [Header("Page Description")]
    [TextArea(4, 15)]
    public string pageDescription;
}

[RequireComponent(typeof(Collider2D))]
public class MinigamePortal : MonoBehaviour
{
    [Header("INTERACTION")]
    [SerializeField] private Camera interactionCamera;

    [SerializeField] private LayerMask portalLayers = ~0;

    [SerializeField] private MinigameGuideUI guideUI;

    [Header("MINIGAME INFORMATION")]
    [SerializeField] private string minigameDisplayName;

    [SerializeField] private string minigameSceneName;

    [Header("SCENE LOADER")]
    [SerializeField] private SceneLoader sceneLoader;

    [Header("GUIDE PAGES")]
    [SerializeField]
    private List<MinigameGuidePageData> guidePages =
        new List<MinigameGuidePageData>();

    private bool isLoading;
    // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
    // Portal gắn trên icon Stress chỉ giữ dữ liệu hướng dẫn; StressIconClick sở hữu luồng START.
    private bool usesPenInteraction;

    public string MinigameDisplayName
    {
        get { return minigameDisplayName; }
    }

    public List<MinigameGuidePageData> GuidePages
    {
        get { return guidePages; }
    }

    private void Awake()
    {
        // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
        // Nhận diện portal chuồng ngay từ Awake, trước khi hai đường input có thể chạy.
        usesPenInteraction = GetComponent<StressIconClick>() != null;
        if (interactionCamera == null)
        {
            interactionCamera = Camera.main;
        }
    }

    private void Update()
    {
        // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
        // Không ghi đè callback START có snapshot bằng callback portal chung.
        if (usesPenInteraction) return;
        // Nhấn chuột trái trên PC
        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            TryInteract(
                Mouse.current.position.ReadValue(),
                false,
                -1
            );
        }

        // Chạm màn hình điện thoại
        if (Touchscreen.current != null)
        {
            foreach (var touch in Touchscreen.current.touches)
            {
                if (!touch.press.wasPressedThisFrame)
                    continue;

                int pointerId = touch.touchId.ReadValue();

                TryInteract(
                    touch.position.ReadValue(),
                    true,
                    pointerId
                );
            }
        }
    }

    private void TryInteract(
        Vector2 screenPosition,
        bool isTouch,
        int pointerId)
    {
        // Không cho mở cổng khi có cửa sổ thông tin đang mở
        if (ModalUIBlocker.IsModalOpen)
            return;

        // Không nhận click khi người chơi đang nhấn vào UI
        if (EventSystem.current != null)
        {
            bool pointerOverUI;

            if (isTouch)
            {
                pointerOverUI =
                    EventSystem.current.IsPointerOverGameObject(pointerId);
            }
            else
            {
                pointerOverUI =
                    EventSystem.current.IsPointerOverGameObject();
            }

            if (pointerOverUI)
                return;
        }

        if (interactionCamera == null)
            return;

        // Tạo tia từ camera tới vị trí người chơi nhấn
        Ray ray = interactionCamera.ScreenPointToRay(
            new Vector3(
                screenPosition.x,
                screenPosition.y,
                0f
            )
        );

        RaycastHit2D hit = Physics2D.GetRayIntersection(
            ray,
            Mathf.Infinity,
            portalLayers
        );

        if (hit.collider == null)
            return;

        // Tìm MinigamePortal trên vật thể được nhấn
        MinigamePortal clickedPortal =
            hit.collider.GetComponentInParent<MinigamePortal>();

        // Chỉ vật thể thực sự được nhấn mới mở hướng dẫn
        if (clickedPortal != this)
            return;

        if (guideUI == null)
        {
            Debug.LogError(
                "MinigamePortal: Chưa gán MinigameGuideUI.",
                this
            );

            return;
        }

        guideUI.Open(this);
    }

    public bool StartMinigame()
    {
        // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
        // Chặn lối tắt bỏ qua CapturePen, kể cả lời gọi trực tiếp.
        if (usesPenInteraction) return false;
        if (isLoading)
            return false;

        if (string.IsNullOrWhiteSpace(minigameSceneName))
        {
            Debug.LogError(
                "MinigamePortal: Chưa nhập tên Scene minigame.",
                this
            );

            return false;
        }

        if (sceneLoader == null)
        {
            Debug.LogError(
                "MinigamePortal: Chưa gán SceneLoader.",
                this
            );

            return false;
        }

        isLoading = true;

        sceneLoader.LoadScene(minigameSceneName);

        return true;
    }
}
