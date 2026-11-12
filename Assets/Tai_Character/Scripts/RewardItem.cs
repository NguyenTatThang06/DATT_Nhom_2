
using UnityEngine;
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
        if (target == null)
        {
            GameObject targetObject = GameObject.Find("RewardTarget");

            if (targetObject != null)
                target = targetObject.transform;
        }
    }

    private void OnMouseDown()
    {
        if (isCollected) return;

        isCollected = true;
        StartCoroutine(FlyToTarget());
    }

    private IEnumerator FlyToTarget()
    {
        if (target == null)
        {
            Debug.LogWarning("Chưa gán RewardTarget!");
            isCollected = false;
            yield break;
        }

        Vector3 startPosition = transform.position;
        Vector3 endPosition = target.position;
        Vector3 startScale = transform.localScale;
        float time = 0f;

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        while (time < flyDuration)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / flyDuration);

            Vector3 position = Vector3.Lerp(startPosition, endPosition, t);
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
