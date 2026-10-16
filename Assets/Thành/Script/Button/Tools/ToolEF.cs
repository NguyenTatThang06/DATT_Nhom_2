using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ToolEF : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button parentButton;
    [SerializeField] private Button[] childButtons;

    [Header("Scale effect")]
    [SerializeField] private Vector3 hoverScale = new Vector3(1.1f, 1.1f, 1f);
    [SerializeField] private Vector3 pressedScale = new Vector3(0.92f, 0.92f, 1f);
    [SerializeField, Min(0.01f)] private float scaleSpeed = 14f;

    [Header("Child buttons animation")]
    [SerializeField, Min(0.01f)] private float riseDuration = 0.3f;
    [SerializeField, Min(0f)] private float staggerDelay = 0.05f;

    private RectTransform[] childRects;
    private Vector3[] childTargetOffsets;
    private Vector3[] childStartPositions;
    private Coroutine childAnimation;
    private bool childrenVisible;

    private void Awake()
    {
        if (parentButton == null)
        {
            parentButton = GetComponent<Button>();
        }

        if (parentButton == null)
        {
            Debug.LogError("ToolEF requires a Button component on this GameObject.", this);
            enabled = false;
            return;
        }

        ConfigureScaleEffect(parentButton);
        CacheChildButtons();
        parentButton.onClick.AddListener(ToggleChildButtons);
    }

    private void OnDestroy()
    {
        if (parentButton != null)
        {
            parentButton.onClick.RemoveListener(ToggleChildButtons);
        }
    }

    private void ConfigureScaleEffect(Button button)
    {
        ToolEFButtonScale effect = button.GetComponent<ToolEFButtonScale>();
        if (effect == null)
        {
            effect = button.gameObject.AddComponent<ToolEFButtonScale>();
        }

        effect.Setup(hoverScale, pressedScale, scaleSpeed);
    }

    private void CacheChildButtons()
    {
        int count = childButtons == null ? 0 : childButtons.Length;
        childRects = new RectTransform[count];
        childTargetOffsets = new Vector3[count];
        childStartPositions = new Vector3[count];

        for (int i = 0; i < count; i++)
        {
            Button child = childButtons[i];
            if (child == null)
            {
                Debug.LogWarning("ToolEF has an empty child button reference.", this);
                continue;
            }

            RectTransform rect = child.transform as RectTransform;
            if (rect == null)
            {
                Debug.LogWarning("A child button must have a RectTransform.", child);
                continue;
            }

            childRects[i] = rect;
            childTargetOffsets[i] = parentButton.transform.InverseTransformPoint(rect.position);
            ConfigureScaleEffect(child);
            child.gameObject.SetActive(false);
        }
    }

    private void ToggleChildButtons()
    {
        childrenVisible = !childrenVisible;

        if (childAnimation != null)
        {
            StopCoroutine(childAnimation);
        }

        childAnimation = StartCoroutine(AnimateChildButtons(childrenVisible));
    }

    private IEnumerator AnimateChildButtons(bool show)
    {
        Transform parentTransform = parentButton.transform;

        if (show)
        {
            for (int i = 0; i < childRects.Length; i++)
            {
                if (childRects[i] != null)
                {
                    childRects[i].gameObject.SetActive(true);
                    childStartPositions[i] = Vector3.zero;
                    childRects[i].position = parentTransform.position;
                }
            }
        }
        else
        {
            for (int i = 0; i < childRects.Length; i++)
            {
                if (childRects[i] != null)
                {
                    childStartPositions[i] = parentTransform.InverseTransformPoint(childRects[i].position);
                }
            }
        }

        float elapsed = 0f;
        float totalDuration = riseDuration + Mathf.Max(0, childRects.Length - 1) * staggerDelay;

        while (elapsed < totalDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            for (int i = 0; i < childRects.Length; i++)
            {
                RectTransform rect = childRects[i];
                if (rect == null)
                {
                    continue;
                }

                float progress = Mathf.Clamp01((elapsed - i * staggerDelay) / riseDuration);
                Vector3 targetOffset = show ? childTargetOffsets[i] : Vector3.zero;
                Vector3 offset = Vector3.Lerp(
                    childStartPositions[i],
                    targetOffset,
                    Mathf.SmoothStep(0f, 1f, progress));

                rect.position = parentTransform.TransformPoint(offset);
            }

            yield return null;
        }

        for (int i = 0; i < childRects.Length; i++)
        {
            if (childRects[i] == null)
            {
                continue;
            }

            childRects[i].position = parentTransform.TransformPoint(
                show ? childTargetOffsets[i] : Vector3.zero);

            if (!show)
            {
                childRects[i].gameObject.SetActive(false);
            }
        }

        childAnimation = null;
    }
}

public class ToolEFButtonScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private RectTransform rectTransform;
    private Vector3 defaultScale;
    private Vector3 hoverScale;
    private Vector3 pressedScale;
    private float scaleSpeed;
    private bool isHovering;
    private Coroutine scaleAnimation;

    private void Awake()
    {
        rectTransform = transform as RectTransform;
        if (rectTransform != null)
        {
            defaultScale = rectTransform.localScale;
        }
    }

    public void Setup(Vector3 hover, Vector3 pressed, float speed)
    {
        rectTransform = transform as RectTransform;
        if (rectTransform != null)
        {
            defaultScale = rectTransform.localScale;
        }

        hoverScale = hover;
        pressedScale = pressed;
        scaleSpeed = speed;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovering = true;
        ScaleTo(Multiply(defaultScale, hoverScale));
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
        ScaleTo(defaultScale);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        ScaleTo(Multiply(defaultScale, pressedScale));
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        ScaleTo(isHovering ? Multiply(defaultScale, hoverScale) : defaultScale);
    }

    private static Vector3 Multiply(Vector3 left, Vector3 right)
    {
        return new Vector3(left.x * right.x, left.y * right.y, left.z * right.z);
    }

    private void ScaleTo(Vector3 target)
    {
        if (rectTransform == null)
        {
            return;
        }

        if (scaleAnimation != null)
        {
            StopCoroutine(scaleAnimation);
        }

        scaleAnimation = StartCoroutine(ScaleRoutine(target));
    }

    private IEnumerator ScaleRoutine(Vector3 target)
    {
        while (Vector3.Distance(rectTransform.localScale, target) > 0.001f)
        {
            rectTransform.localScale = Vector3.Lerp(
                rectTransform.localScale,
                target,
                Time.unscaledDeltaTime * scaleSpeed);
            yield return null;
        }

        rectTransform.localScale = target;
        scaleAnimation = null;
    }
}
