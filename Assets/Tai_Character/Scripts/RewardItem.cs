
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class RewardItem : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Fly Settings")]
    [SerializeField] private float flyDuration = 0.6f;
    [SerializeField] private float arcHeight = 2f;
    [SerializeField] private float endScale = 0.2f;

    private bool isCollected = false;

    private void Awake()
    {
        FindRewardTarget();
    }

    private void FindRewardTarget()
    {
        if (target != null) return;

        GameObject targetObject = GameObject.Find("RewardTarget");

        if (targetObject != null)
            target = targetObject.transform;
    }

    private void Update()
    {
        if (isCollected) return;

        Vector2 screenPosition;
        bool tapped = false;

        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            screenPosition =
                Touchscreen.current.primaryTouch.position.ReadValue();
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

        Camera cam = Camera.main;

        if (cam == null)
        {
            return;
        }

        Vector3 worldPosition = cam.ScreenToWorldPoint(
            new Vector3(
                screenPosition.x,
                screenPosition.y,
                -cam.transform.position.z
            )
        );

        Collider2D[] hits = Physics2D.OverlapPointAll(worldPosition);

        foreach (Collider2D hit in hits)
        {
            RewardItem item = hit.GetComponentInParent<RewardItem>();

            if (item == this)
            {
                Collect();
                return;
            }
        }
    }

    private void Collect()
    {
        if (isCollected) return;

        FindRewardTarget();

        if (target == null)
        {
            return;
        }

        isCollected = true;

        StartCoroutine(FlyToTarget());
    }

    private IEnumerator FlyToTarget()
    {
        Vector3 startPosition = transform.position;
        Vector3 endPosition = target.position;
        Vector3 startScale = transform.localScale;

        Collider2D[] colliders = GetComponentsInChildren<Collider2D>();

        foreach (Collider2D col in colliders)
            col.enabled = false;

        Rigidbody2D rb = GetComponent<Rigidbody2D>();

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        float time = 0f;

        while (time < flyDuration)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / flyDuration);

            Vector3 position =
                Vector3.Lerp(startPosition, endPosition, t);

            position.y += Mathf.Sin(t * Mathf.PI) * arcHeight;

            transform.position = position;

            transform.localScale = Vector3.Lerp(
                startScale,
                startScale * endScale,
                t
            );

            yield return null;
        }

        Destroy(gameObject);
    }
}
