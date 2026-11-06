
using UnityEngine;
using UnityEngine.InputSystem;

public class DoubleTapTree : MonoBehaviour
{
    [SerializeField] private TreeMinigame treeMinigame;
    [SerializeField] private TreeInteract treeInteract;
    [SerializeField] private float doubleTapTime = 0.35f;

    private Collider2D treeCollider;
    private float lastTapTime = -1f;

    private void Awake()
    {
        treeCollider = GetComponent<Collider2D>();
    }

    private void Update()
    {
        Vector2 screenPosition;
        bool tapped = false;

        // Cảm ứng điện thoại
        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            screenPosition =
                Touchscreen.current.primaryTouch.position.ReadValue();

            tapped = true;
        }
        // Chuột khi test trong Unity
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

        Vector3 worldPosition =
            Camera.main.ScreenToWorldPoint(screenPosition);

        Collider2D hit = Physics2D.OverlapPoint(worldPosition);

        if (hit != treeCollider)
        {
            lastTapTime = -1f;
            return;
        }

        // Không cho chặt lại cây đã hoàn thành
        if (treeInteract != null && treeInteract.TreeCutDown)
        {
            lastTapTime = -1f;
            return;
        }

        if (Time.time - lastTapTime <= doubleTapTime &&
            lastTapTime >= 0f)
        {
            lastTapTime = -1f;

            if (treeMinigame != null)
            {
                treeMinigame.OpenMinigame();
            }
        }
        else
        {
            lastTapTime = Time.time;
        }
    }
}
