using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Creates square UI fragments for normal hits and repeated small bursts for long notes.
/// Add to the same GameObject as RhythmGameManager and assign a square UI Image prefab.
/// </summary>
public class NoteBreakEffectUI : MonoBehaviour
{
    [Header("Fragment Prefab")]
    [SerializeField] private RectTransform squareFragmentPrefab;

    [Header("Normal Note Burst")]
    [SerializeField, Range(4, 32)] private int fragmentCount = 12;
    [SerializeField] private Vector2 minFragmentSize = new Vector2(5f, 5f);
    [SerializeField] private Vector2 maxFragmentSize = new Vector2(11f, 11f);
    [SerializeField, Min(0f)] private float minBurstSpeed = 150f;
    [SerializeField, Min(0f)] private float maxBurstSpeed = 360f;
    [SerializeField, Min(0f)] private float gravity = 420f;
    [SerializeField, Min(0.05f)] private float fragmentLifetime = 0.42f;
    [SerializeField] private float minRotationSpeed = -720f;
    [SerializeField] private float maxRotationSpeed = 720f;

    [Header("Long Note Continuous Burst")]
    [Tooltip("Ít mảnh hơn mỗi đợt để hiệu ứng liên tục không tạo quá nhiều object.")]
    [SerializeField, Range(1, 12)] private int longNoteFragmentCount = 4;
    [SerializeField] private Vector2 longNoteMinFragmentSize = new Vector2(3f, 3f);
    [SerializeField] private Vector2 longNoteMaxFragmentSize = new Vector2(7f, 7f);
    [SerializeField, Min(0f)] private float longNoteMinBurstSpeed = 80f;
    [SerializeField, Min(0f)] private float longNoteMaxBurstSpeed = 220f;
    [SerializeField, Min(0.05f)] private float longNoteFragmentLifetime = 0.3f;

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

    /// <summary>One larger burst for a normal note.</summary>
    public void Play(RectTransform noteRect)
    {
        if (noteRect == null)
            return;

        SpawnBurst(
            noteRect,
            noteRect.anchoredPosition,
            fragmentCount,
            minFragmentSize,
            maxFragmentSize,
            minBurstSpeed,
            maxBurstSpeed,
            fragmentLifetime
        );
    }

    /// <summary>
    /// Small burst for a long note tick. localPosition is in the note's parent coordinates,
    /// typically the PlayerMarker's Y coordinate in the note's lane.
    /// </summary>
    public void PlayLongNoteTick(RectTransform noteRect, Vector2 localPosition)
    {
        if (noteRect == null)
            return;

        SpawnBurst(
            noteRect,
            localPosition,
            longNoteFragmentCount,
            longNoteMinFragmentSize,
            longNoteMaxFragmentSize,
            longNoteMinBurstSpeed,
            longNoteMaxBurstSpeed,
            longNoteFragmentLifetime
        );
    }

    private void SpawnBurst(
        RectTransform sourceRect,
        Vector2 localPosition,
        int count,
        Vector2 minSize,
        Vector2 maxSize,
        float minSpeed,
        float maxSpeed,
        float lifetime
    )
    {
        if (sourceRect == null || squareFragmentPrefab == null || sourceRect.parent == null)
            return;

        Transform parent = sourceRect.parent;
        Image sourceImage = sourceRect.GetComponent<Image>();
        if (sourceImage == null)
            sourceImage = sourceRect.GetComponentInChildren<Image>();

        Color burstColor = sourceImage != null ? sourceImage.color : Color.white;
        int safeCount = Mathf.Max(1, count);

        for (int i = 0; i < safeCount; i++)
        {
            RectTransform piece = Instantiate(squareFragmentPrefab, parent, false);
            piece.anchorMin = sourceRect.anchorMin;
            piece.anchorMax = sourceRect.anchorMax;
            piece.pivot = new Vector2(0.5f, 0.5f);
            piece.anchoredPosition = localPosition;
            piece.localScale = Vector3.one;
            piece.sizeDelta = new Vector2(
                Random.Range(Mathf.Min(minSize.x, maxSize.x), Mathf.Max(minSize.x, maxSize.x)),
                Random.Range(Mathf.Min(minSize.y, maxSize.y), Mathf.Max(minSize.y, maxSize.y))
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

            float speed = Random.Range(Mathf.Min(minSpeed, maxSpeed), Mathf.Max(minSpeed, maxSpeed));

            activeFragments.Add(new Fragment
            {
                rect = piece,
                image = pieceImage,
                velocity = direction * speed,
                rotationSpeed = Random.Range(minRotationSpeed, maxRotationSpeed),
                age = 0f,
                lifetime = Mathf.Max(0.05f, lifetime) * Random.Range(0.8f, 1.2f),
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
                Color color = fragment.startColor;
                color.a = fragment.startColor.a * (1f - fragment.age / fragment.lifetime);
                fragment.image.color = color;
            }
        }
    }
}
