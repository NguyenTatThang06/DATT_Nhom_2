using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class AnimationDNDK : MonoBehaviour
{
    [SerializeField] private RectTransform revealMask;
    [SerializeField] private RectTransform contentRoot;
    [SerializeField] private CanvasGroup contentGroup;
    [SerializeField] private GameObject[] hideWhenOpen;
    [SerializeField] private GameObject[] showWhenClosed;
    [SerializeField, Range(0.01f, 0.99f)] private float initialVisiblePercent = 0.1f;
    [SerializeField] private float animationDuration = 0.45f;

    private Button button;
    private Coroutine animationCoroutine;
    private float fullHeight;
    private float contentFullHeight;
    private float topPosition;
    private bool isOpen;

    private void Awake()
    {
        button = GetComponent<Button>();

        if (button == null || revealMask == null)
        {
            Debug.LogError($"{gameObject.name}: Cần Button và Reveal Mask.", this);
            enabled = false;
            return;
        }

        if (contentRoot == null)
        {
            contentRoot = revealMask;
        }

        if (contentGroup == null)
        {
            contentGroup = contentRoot.GetComponent<CanvasGroup>();
            if (contentGroup == null)
            {
                contentGroup = contentRoot.gameObject.AddComponent<CanvasGroup>();
            }
        }

        if (revealMask.GetComponent<RectMask2D>() == null)
        {
            revealMask.gameObject.AddComponent<RectMask2D>();
        }

        Canvas.ForceUpdateCanvases();
        fullHeight = revealMask.rect.height;
        contentFullHeight = contentRoot.rect.height;

        if (fullHeight <= 0f || contentFullHeight <= 0f)
        {
            Debug.LogError("Reveal Mask và Content Root cần có chiều cao lớn hơn 0.", revealMask);
            enabled = false;
            return;
        }

        topPosition = revealMask.anchoredPosition.y + (1f - revealMask.pivot.y) * fullHeight;
        SetPanelState(0f, 0f, 0f);
        UpdateCompanionObjects();
        revealMask.gameObject.SetActive(false);
        button.onClick.AddListener(TogglePanel);
    }

    private void TogglePanel()
    {
        isOpen = !isOpen;

        if (isOpen)
        {
            revealMask.gameObject.SetActive(true);
            SetPanelState(fullHeight * initialVisiblePercent, contentFullHeight * initialVisiblePercent, 0.3f);
        }

        UpdateCompanionObjects();

        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }

        animationCoroutine = StartCoroutine(AnimatePanel());
    }

    private IEnumerator AnimatePanel()
    {
        float startMaskHeight = revealMask.rect.height;
        float startContentHeight = contentRoot.rect.height;
        float startAlpha = contentGroup.alpha;

        float targetMaskHeight = isOpen ? fullHeight : 0f;
        float targetContentHeight = isOpen ? contentFullHeight : 0f;
        float targetAlpha = isOpen ? 1f : 0f;
        float elapsed = 0f;

        while (elapsed < animationDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / animationDuration);
            float easedProgress = progress * progress * (3f - 2f * progress);

            float maskHeight = Mathf.Lerp(startMaskHeight, targetMaskHeight, easedProgress);
            float contentHeight = Mathf.Lerp(startContentHeight, targetContentHeight, easedProgress);
            float alpha = Mathf.Lerp(startAlpha, targetAlpha, easedProgress);

            SetPanelState(maskHeight, contentHeight, alpha);
            yield return null;
        }

        SetPanelState(targetMaskHeight, targetContentHeight, targetAlpha);

        if (!isOpen)
        {
            revealMask.gameObject.SetActive(false);
        }

        animationCoroutine = null;
    }

    private void SetPanelState(float maskHeight, float contentHeight, float alpha)
    {
        revealMask.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, maskHeight);
        Vector2 position = revealMask.anchoredPosition;
        position.y = topPosition - (1f - revealMask.pivot.y) * maskHeight;
        revealMask.anchoredPosition = position;

        if (contentRoot != null)
        {
            contentRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentHeight);
        }

        if (contentGroup != null)
        {
            contentGroup.alpha = alpha;
        }
    }

    private void UpdateCompanionObjects()
    {
        if (hideWhenOpen != null)
        {
            foreach (GameObject go in hideWhenOpen)
            {
                if (go != null)
                {
                    go.SetActive(!isOpen);
                }
            }
        }

        if (showWhenClosed != null)
        {
            foreach (GameObject go in showWhenClosed)
            {
                if (go != null)
                {
                    go.SetActive(!isOpen);
                }
            }
        }
    }

    private void OnDestroy()
    {
        if (button != null)
        {
            button.onClick.RemoveListener(TogglePanel);
        }
    }
}