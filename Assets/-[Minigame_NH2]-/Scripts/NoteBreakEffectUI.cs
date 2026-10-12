using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Creates a short burst of square UI fragments when a note is hit.
/// Add this component to the same GameObject as RhythmGameManager,
/// then assign a small square UI Image prefab in the Inspector.
/// </summary>
public class NoteBreakEffectUI : MonoBehaviour
{
    [Header("Fragment Prefab")]
    [SerializeField] private RectTransform squareFragmentPrefab;

    [Header("Burst Shape")]
    [SerializeField, Range(4, 32)] private int fragmentCount = 12;
    [SerializeField] private Vector2 minFragmentSize = new Vector2(5f, 5f);
    [SerializeField] private Vector2 maxFragmentSize = new Vector2(11f, 11f);

    [Header("Movement")]
    [Tooltip("UI units per second.")]
    [SerializeField, Min(0f)] private float minBurstSpeed = 150f;
    [Tooltip("UI units per second.")]
    [SerializeField, Min(0f)] private float maxBurstSpeed = 360f;
    [SerializeField, Min(0f)] private float gravity = 420f;
    [SerializeField, Min(0.05f)] private float fragmentLifetime = 0.42f;
    [SerializeField] private float minRotationSpeed = -720f;
    [SerializeField] private float maxRotationSpeed = 720f;

    private class Fragment
    {
        public RectTransform rect;
        public Image image;
        public Vector2 velocity;
        public float rotationSpeed;
        public float age;
        public float lifetime;
        public Color startColor;
    }

    private readonly List<Fragment> activeFragments = new List<Fragment>();

    /// <summary>Call before destroying the note RectTransform.</summary>
    public void Play(RectTransform noteRect)
    {
        if (noteRect == null || squareFragmentPrefab == null)
            return;

        Transform parent = noteRect.parent;
        if (parent == null)
            return;

        Image noteImage = noteRect.GetComponent<Image>();
        if (noteImage == null)
            noteImage = noteRect.GetComponentInChildren<Image>();

        Color burstColor = noteImage != null ? noteImage.color : Color.white;

        int safeCount = Mathf.Clamp(fragmentCount, 4, 32);
        for (int i = 0; i < safeCount; i++)
        {
            RectTransform piece = Instantiate(squareFragmentPrefab, parent, false);
            piece.anchorMin = noteRect.anchorMin;
            piece.anchorMax = noteRect.anchorMax;
            piece.pivot = new Vector2(0.5f, 0.5f);
            piece.anchoredPosition = noteRect.anchoredPosition;
            piece.localScale = Vector3.one;
            piece.sizeDelta = new Vector2(
                Random.Range(Mathf.Min(minFragmentSize.x, maxFragmentSize.x), Mathf.Max(minFragmentSize.x, maxFragmentSize.x)),
                Random.Range(Mathf.Min(minFragmentSize.y, maxFragmentSize.y), Mathf.Max(minFragmentSize.y, maxFragmentSize.y))
            );
            piece.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            piece.SetAsLastSibling();

            Image pieceImage = piece.GetComponent<Image>();
            if (pieceImage != null)
            {
                pieceImage.color = burstColor;
                pieceImage.raycastTarget = false;
            }

            Vector2 direction = Random.insideUnitCircle;
            if (direction.sqrMagnitude < 0.001f)
                direction = Vector2.up;
            direction.Normalize();

            float speed = Random.Range(
                Mathf.Min(minBurstSpeed, maxBurstSpeed),
                Mathf.Max(minBurstSpeed, maxBurstSpeed)
            );

            activeFragments.Add(new Fragment
            {
                rect = piece,
                image = pieceImage,
                velocity = direction * speed,
                rotationSpeed = Random.Range(minRotationSpeed, maxRotationSpeed),
                age = 0f,
                lifetime = fragmentLifetime * Random.Range(0.8f, 1.2f),
                startColor = burstColor
            });
        }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        for (int i = activeFragments.Count - 1; i >= 0; i--)
        {
            Fragment fragment = activeFragments[i];
            if (fragment.rect == null)
            {
                activeFragments.RemoveAt(i);
                continue;
            }

            fragment.age += dt;
            if (fragment.age >= fragment.lifetime)
            {
                Destroy(fragment.rect.gameObject);
                activeFragments.RemoveAt(i);
                continue;
            }

            fragment.velocity.y -= gravity * dt;
            fragment.rect.anchoredPosition += fragment.velocity * dt;

            Vector3 euler = fragment.rect.localEulerAngles;
            euler.z += fragment.rotationSpeed * dt;
            fragment.rect.localEulerAngles = euler;

            if (fragment.image != null)
            {
                Color c = fragment.startColor;
                c.a = fragment.startColor.a * (1f - fragment.age / fragment.lifetime);
                fragment.image.color = c;
            }
        }
    }
}
