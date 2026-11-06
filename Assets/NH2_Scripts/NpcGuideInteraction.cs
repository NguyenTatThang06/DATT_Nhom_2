
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class NpcGuideInteraction : MonoBehaviour
{
    [Header("NPC References")]
    [SerializeField] private Camera interactionCamera;
    [SerializeField] private SpriteRenderer npcSpriteRenderer;
    [SerializeField] private SpriteRenderer outlineRenderer;

    [Header("Outline Settings")]
    [SerializeField] private Color outlineColor =
        new Color(1f, 0.78f, 0.15f, 1f);

    [SerializeField, Min(1f)]
    private float outlineScale = 1.08f;

    [Header("Guide Panel")]
    [SerializeField] private GameObject guidePanel;
    [SerializeField] private Button closeButton;

    [Header("Interaction Settings")]
    [SerializeField] private bool onlyWhenNoToolSelected = true;

    [SerializeField]
    private LayerMask clickableLayers =
        Physics2D.DefaultRaycastLayers;

    private bool pressStartedOnNpc;
    private bool guidePanelIsOpen;

    private void Awake()
    {
        if (interactionCamera == null)
        {
            interactionCamera = Camera.main;
        }

        if (npcSpriteRenderer == null)
        {
            npcSpriteRenderer =
                GetComponentInChildren<SpriteRenderer>();
        }

        if (outlineRenderer == null)
        {
            Debug.LogError(
                "NpcGuideInteraction: Chưa gán NPC Outline SpriteRenderer.",
                this
            );
        }
        else
        {
            outlineRenderer.gameObject.SetActive(false);
            outlineRenderer.color = outlineColor;
        }

        if (guidePanel != null)
        {
            guidePanel.SetActive(false);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseGuidePanel);
            closeButton.onClick.AddListener(CloseGuidePanel);
        }

        if (interactionCamera == null)
        {
            Debug.LogError(
                "NpcGuideInteraction: Không tìm thấy Camera.",
                this
            );
        }

        if (npcSpriteRenderer == null)
        {
            Debug.LogError(
                "NpcGuideInteraction: Không tìm thấy SpriteRenderer của NPC.",
                this
            );
        }

        if (guidePanel == null)
        {
            Debug.LogError(
                "NpcGuideInteraction: Chưa gán GuidePanel.",
                this
            );
        }
    }

    private void Update()
    {
        if (guidePanelIsOpen)
            return;

        // Ưu tiên cảm ứng nếu đang có thao tác touch.
        if (TryHandleTouch())
            return;

        // Nếu không có thao tác touch, xử lý chuột PC.
        HandleMouse();
    }

    private bool TryHandleTouch()
    {
        if (Touchscreen.current == null)
            return false;

        var touch = Touchscreen.current.primaryTouch;

        bool touchActive =
            touch.press.isPressed ||
            touch.press.wasPressedThisFrame ||
            touch.press.wasReleasedThisFrame;

        if (!touchActive)
            return false;

        Vector2 screenPosition = touch.position.ReadValue();
        int touchId = touch.touchId.ReadValue();

        if (touch.press.wasPressedThisFrame)
        {
            BeginPress(screenPosition, true, touchId);
        }

        if (touch.press.isPressed && pressStartedOnNpc)
        {
            UpdateHeld(screenPosition, true, touchId);
        }

        if (touch.press.wasReleasedThisFrame)
        {
            EndPress(screenPosition, true, touchId);
        }

        return true;
    }

    private void HandleMouse()
    {
        if (Mouse.current == null)
            return;

        Vector2 screenPosition =
            Mouse.current.position.ReadValue();

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            BeginPress(screenPosition, false, -1);
        }

        if (Mouse.current.leftButton.isPressed &&
            pressStartedOnNpc)
        {
            UpdateHeld(screenPosition, false, -1);
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            EndPress(screenPosition, false, -1);
        }
    }

    private void BeginPress(
        Vector2 screenPosition,
        bool isTouch,
        int pointerId)
    {
        pressStartedOnNpc = false;
        SetOutlineVisible(false);

        if (!CanInteract())
            return;

        if (IsPointerOverUI(screenPosition, isTouch, pointerId))
            return;

        if (!IsPointerOnThisNpc(screenPosition))
            return;

        pressStartedOnNpc = true;
        SetOutlineVisible(true);
    }

    private void UpdateHeld(
        Vector2 screenPosition,
        bool isTouch,
        int pointerId)
    {
        if (!CanInteract())
        {
            SetOutlineVisible(false);
            return;
        }

        bool isOverNpc =
            IsPointerOnThisNpc(screenPosition);

        // Viền chỉ sáng khi người chơi đang giữ và
        // con trỏ/ngón tay vẫn nằm trên NPC.
        SetOutlineVisible(isOverNpc);
    }

    private void EndPress(
        Vector2 screenPosition,
        bool isTouch,
        int pointerId)
    {
        bool shouldOpenPanel =
            pressStartedOnNpc &&
            CanInteract() &&
            !IsPointerOverUI(screenPosition, isTouch, pointerId) &&
            IsPointerOnThisNpc(screenPosition);

        pressStartedOnNpc = false;
        SetOutlineVisible(false);

        if (shouldOpenPanel)
        {
            OpenGuidePanel();
        }
    }

    private bool CanInteract()
    {
        if (!onlyWhenNoToolSelected)
            return true;

        if (ToolManager.Instance == null)
            return false;

        return ToolManager.Instance.CurrentTool == ToolType.None;
    }

    private bool IsPointerOverUI(
        Vector2 screenPosition,
        bool isTouch,
        int pointerId)
    {
        if (EventSystem.current == null)
            return false;

        if (isTouch)
        {
            return EventSystem.current
                .IsPointerOverGameObject(pointerId);
        }

        return EventSystem.current
            .IsPointerOverGameObject();
    }

    private bool IsPointerOnThisNpc(Vector2 screenPosition)
    {
        if (interactionCamera == null)
            return false;

        Ray ray =
            interactionCamera.ScreenPointToRay(screenPosition);

        RaycastHit2D hit = Physics2D.GetRayIntersection(
            ray,
            Mathf.Infinity,
            clickableLayers.value
        );

        if (hit.collider == null)
            return false;

        // Cho phép Collider2D nằm trên GameObject con của NPC.
        NpcGuideInteraction foundNpc =
            hit.collider.GetComponentInParent<NpcGuideInteraction>();

        return foundNpc == this;
    }

    private void SetOutlineVisible(bool visible)
    {
        if (outlineRenderer == null)
            return;

        outlineRenderer.gameObject.SetActive(visible);
    }

    private void OpenGuidePanel()
    {
        if (guidePanel == null)
            return;

        guidePanelIsOpen = true;
        guidePanel.SetActive(true);
    }

    public void CloseGuidePanel()
    {
        if (guidePanel != null)
        {
            guidePanel.SetActive(false);
        }

        guidePanelIsOpen = false;
        pressStartedOnNpc = false;
        SetOutlineVisible(false);
    }

    private void LateUpdate()
    {
        // Đồng bộ viền theo sprite NPC.
        if (npcSpriteRenderer == null ||
            outlineRenderer == null)
        {
            return;
        }

        outlineRenderer.sprite = npcSpriteRenderer.sprite;
        outlineRenderer.flipX = npcSpriteRenderer.flipX;
        outlineRenderer.flipY = npcSpriteRenderer.flipY;

        outlineRenderer.sortingLayerID =
            npcSpriteRenderer.sortingLayerID;

        outlineRenderer.sortingOrder =
            npcSpriteRenderer.sortingOrder - 1;

        outlineRenderer.transform.localPosition = Vector3.zero;
        outlineRenderer.transform.localRotation = Quaternion.identity;

        outlineRenderer.transform.localScale =
            Vector3.one * outlineScale;

        outlineRenderer.color = outlineColor;
    }

    private void OnDestroy()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseGuidePanel);
        }
    }
}
