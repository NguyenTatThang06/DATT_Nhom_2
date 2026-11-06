using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class ScaleButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private Vector3 hoverScale = new Vector3(1.1f, 1.1f, 1f);
    [SerializeField] private Vector3 pressedScale = new Vector3(0.92f, 0.92f, 1f);
    [SerializeField, Min(0f)] private float transitionDuration = 0.1f;

    private RectTransform buttonRectTransform;
    private Vector3 initialScale;
    private Coroutine scaleCoroutine;
    private bool isPointerOver;

    private void Awake()
    {
        buttonRectTransform = GetComponent<RectTransform>();
        if (buttonRectTransform == null)
        {
            Debug.LogError($"{name}: ScaleButton cần RectTransform.", this);
            enabled = false;
            return;
        }

        initialScale = buttonRectTransform.localScale;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isPointerOver = true;
        AnimateScale(Vector3.Scale(initialScale, hoverScale));
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isPointerOver = false;
        AnimateScale(initialScale);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        AnimateScale(Vector3.Scale(initialScale, pressedScale));
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        AnimateScale(isPointerOver ? Vector3.Scale(initialScale, hoverScale) : initialScale);
    }

    private void AnimateScale(Vector3 targetScale)
    {
        if (scaleCoroutine != null)
        {
            StopCoroutine(scaleCoroutine);
        }

        scaleCoroutine = StartCoroutine(ScaleTo(targetScale));
    }

    private IEnumerator ScaleTo(Vector3 targetScale)
    {
        Vector3 startScale = buttonRectTransform.localScale;
        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / transitionDuration);
            progress = progress * progress * (3f - 2f * progress);
            buttonRectTransform.localScale = Vector3.LerpUnclamped(startScale, targetScale, progress);
            yield return null;
        }

        buttonRectTransform.localScale = targetScale;
        scaleCoroutine = null;
    }

    private void OnDisable()
    {
        if (scaleCoroutine != null)
        {
            StopCoroutine(scaleCoroutine);
            scaleCoroutine = null;
        }

        isPointerOver = false;
        if (buttonRectTransform != null)
        {
            buttonRectTransform.localScale = initialScale;
        }
    }
}
