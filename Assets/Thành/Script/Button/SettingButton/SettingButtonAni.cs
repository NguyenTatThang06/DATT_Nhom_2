using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SettingButtonAni : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Button animation")]
    [SerializeField] private Vector3 hoverScale = new Vector3(1.1f, 1.1f, 1f);
    [SerializeField] private Vector3 pressedScale = new Vector3(0.92f, 0.92f, 1f);
    [SerializeField, Min(0.01f)] private float buttonTransitionDuration = 0.1f;

    [Header("Settings panel")]
    [SerializeField] private RectTransform settingsPanel;
    [SerializeField, Min(0.01f)] private float panelAnimationDuration = 0.45f;
    [SerializeField, Range(0f, 30f)] private float panelDistortionAngle = 10f;

    private RectTransform buttonRectTransform;
    private Button button;
    private Vector3 buttonStartScale;
    private Vector3 panelStartPosition;
    private Vector3 panelStartScale;
    private Quaternion panelStartRotation;
    private Coroutine buttonScaleCoroutine;
    private Coroutine panelAnimationCoroutine;
    private bool isPointerOver;
    private bool isPanelOpen;

    private void Awake()
    {
        buttonRectTransform = GetComponent<RectTransform>();
        button = GetComponent<Button>();

        if (buttonRectTransform == null || button == null || settingsPanel == null)
        {
            Debug.LogError(
                $"{gameObject.name}: SettingButtonAni cần Button, RectTransform và Settings Panel.",
                this
            );
            enabled = false;
            return;
        }

        buttonStartScale = buttonRectTransform.localScale;
        panelStartPosition = settingsPanel.position;
        panelStartScale = settingsPanel.localScale;
        panelStartRotation = settingsPanel.localRotation;
        settingsPanel.gameObject.SetActive(false);

        button.onClick.AddListener(ToggleSettingsPanel);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isPointerOver = true;
        AnimateButtonScale(ScaleFrom(buttonStartScale, hoverScale));
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isPointerOver = false;
        AnimateButtonScale(buttonStartScale);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        AnimateButtonScale(ScaleFrom(buttonStartScale, pressedScale));
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        AnimateButtonScale(isPointerOver ? ScaleFrom(buttonStartScale, hoverScale) : buttonStartScale);
    }

    private void ToggleSettingsPanel()
    {
        isPanelOpen = !isPanelOpen;

        if (isPanelOpen)
        {
            settingsPanel.gameObject.SetActive(true);
            settingsPanel.position = buttonRectTransform.position;
            settingsPanel.localScale = ScalePanel(0f);
            settingsPanel.localRotation = panelStartRotation * Quaternion.Euler(0f, 0f, panelDistortionAngle);
        }

        if (panelAnimationCoroutine != null)
        {
            StopCoroutine(panelAnimationCoroutine);
        }

        panelAnimationCoroutine = StartCoroutine(AnimateSettingsPanel());
    }

    private IEnumerator AnimateSettingsPanel()
    {
        Vector3 startPosition = settingsPanel.position;
        Vector3 targetPosition = isPanelOpen ? panelStartPosition : buttonRectTransform.position;
        Vector3 startScale = settingsPanel.localScale;
        Quaternion startRotation = settingsPanel.localRotation;
        float elapsed = 0f;

        while (elapsed < panelAnimationDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / panelAnimationDuration);
            float easedProgress = SmoothStep(progress);
            float scaleProgress = isPanelOpen ? easedProgress : 1f - easedProgress;

            settingsPanel.position = Vector3.LerpUnclamped(startPosition, targetPosition, easedProgress);
            settingsPanel.localScale = isPanelOpen
                ? ScalePanel(scaleProgress)
                : Vector3.LerpUnclamped(startScale, ScalePanel(scaleProgress), easedProgress);
            settingsPanel.localRotation = Quaternion.SlerpUnclamped(
                startRotation,
                panelStartRotation * Quaternion.Euler(0f, 0f, panelDistortionAngle * (1f - scaleProgress)),
                easedProgress
            );
            yield return null;
        }

        settingsPanel.position = targetPosition;
        settingsPanel.localScale = isPanelOpen ? panelStartScale : ScalePanel(0f);
        settingsPanel.localRotation = isPanelOpen
            ? panelStartRotation
            : panelStartRotation * Quaternion.Euler(0f, 0f, panelDistortionAngle);

        if (!isPanelOpen)
        {
            settingsPanel.gameObject.SetActive(false);
        }

        panelAnimationCoroutine = null;
    }

    private Vector3 ScalePanel(float progress)
    {
        const float collapsedScale = 0.08f;
        const float backOvershoot = 1.70158f;
        float backEase = 1f + (backOvershoot + 1f) * Mathf.Pow(progress - 1f, 3f)
            + backOvershoot * Mathf.Pow(progress - 1f, 2f);
        float stretch = Mathf.Sin(progress * Mathf.PI);
        float scaleX = Mathf.Lerp(collapsedScale, 1f, backEase);
        float scaleY = Mathf.Lerp(collapsedScale, 1f, SmoothStep(progress)) + stretch * 0.12f;

        return Vector3.Scale(panelStartScale, new Vector3(scaleX, scaleY, 1f));
    }

    private void AnimateButtonScale(Vector3 targetScale)
    {
        if (buttonScaleCoroutine != null)
        {
            StopCoroutine(buttonScaleCoroutine);
        }

        buttonScaleCoroutine = StartCoroutine(ScaleButtonTo(targetScale));
    }

    private IEnumerator ScaleButtonTo(Vector3 targetScale)
    {
        Vector3 startScale = buttonRectTransform.localScale;
        float elapsed = 0f;

        while (elapsed < buttonTransitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            buttonRectTransform.localScale = Vector3.LerpUnclamped(
                startScale,
                targetScale,
                SmoothStep(Mathf.Clamp01(elapsed / buttonTransitionDuration))
            );
            yield return null;
        }

        buttonRectTransform.localScale = targetScale;
        buttonScaleCoroutine = null;
    }

    private void OnDisable()
    {
        if (buttonScaleCoroutine != null)
        {
            StopCoroutine(buttonScaleCoroutine);
            buttonScaleCoroutine = null;
        }

        if (panelAnimationCoroutine != null)
        {
            StopCoroutine(panelAnimationCoroutine);
            panelAnimationCoroutine = null;
        }

        isPointerOver = false;
        if (buttonRectTransform != null)
        {
            buttonRectTransform.localScale = buttonStartScale;
        }
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(ToggleSettingsPanel);
        }
    }

    private static Vector3 ScaleFrom(Vector3 scale, Vector3 multiplier)
    {
        return Vector3.Scale(scale, multiplier);
    }

    private static float SmoothStep(float progress)
    {
        return progress * progress * (3f - 2f * progress);
    }
}
