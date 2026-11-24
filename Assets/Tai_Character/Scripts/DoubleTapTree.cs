
using UnityEngine;
using UnityEngine.InputSystem;

public class DoubleTapTree : MonoBehaviour
{
    [SerializeField] private TreeInteract treeInteract;
    [SerializeField] private float doubleTapTime = 0.35f;
    [SerializeField] private TreeMinigameGuideUI guideUI;

    private MinigamePortal minigamePortal;
    private Collider2D treeCollider;
    private float lastTapTime = -1f;

    private void Awake()
    {
        treeCollider = GetComponent<Collider2D>();
        minigamePortal = GetComponentInParent<MinigamePortal>();
    }

    private void Update()
    {
        Vector2 screenPosition;
        bool tapped = false;

        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            screenPosition = Touchscreen.current.primaryTouch.position.ReadValue();
            tapped = true;
        }
        else if (Mouse.current != null &&
                 Mouse.current.leftButton.wasPressedThisFrame)
        {
            screenPosition = Mouse.current.position.ReadValue();
            tapped = true;
        }
        else
        {
            return;
        }

        if (Camera.main == null || treeCollider == null)
            return;

        Ray ray = Camera.main.ScreenPointToRay(screenPosition);

        RaycastHit2D hitInfo = Physics2D.GetRayIntersection(ray);
        Collider2D hit = hitInfo.collider;

        Debug.Log("ĐÃ CLICK - Hit: " + (hit != null ? hit.name : "NULL"));
        Debug.Log("Tree Collider: " + treeCollider.name);

        if (hit != treeCollider)
        {
            lastTapTime = -1f;
            return;
        }

        if (treeInteract == null || treeInteract.TreeCutDown)
        {
            lastTapTime = -1f;
            return;
        }

        if (Time.time - lastTapTime <= doubleTapTime &&
            lastTapTime >= 0f)
        {
            lastTapTime = -1f;

            if (guideUI == null || minigamePortal == null)
            {
                Debug.LogError("DoubleTapTree: Chưa gán Guide UI hoặc Minigame Portal!");
                return;
            }

            guideUI.Open(minigamePortal, treeInteract);
        }
        else
        {
            lastTapTime = Time.time;
        }
    }
}
