using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class HideQuest : MonoBehaviour
{
    [SerializeField] private RectTransform questPanel;
    [SerializeField] private RectTransform arrowIcon;
    [SerializeField, Min(0f)] private float animationDuration = 0.3f;
    [SerializeField] private bool startHidden;

    private Button toggleButton;
    private RectTransform arrowRect;
    private Quaternion arrowIconClosedRotation;
    private RectTransform arrowParent;
    private RectTransform canvasRect;
    private RectTransform panelParent;
    private Vector2 openPosition;
    private Vector2 hiddenPosition;
    private Vector3 panelOpenWorldPosition;
    private Vector3 arrowOpenWorldPosition;
    private readonly Vector3[] panelCorners = new Vector3[4];
    private Coroutine slideCoroutine;
    private bool isOpen;

    private void Awake()
    {
        toggleButton = GetComponent<Button>();
        arrowRect = transform as RectTransform;
        if (arrowIcon == null)
        {
            arrowIcon = arrowRect;
        }

        arrowIconClosedRotation = arrowIcon.localRotation;
        toggleButton.onClick.AddListener(ToggleQuest);
    }

    private void Start()
    {
        if (questPanel == null)
        {
            Debug.LogError($"{name}: Chưa gán questPanel trong Inspector.", this);
            enabled = false;
            return;
        }

        if (transform == questPanel || transform.IsChildOf(questPanel))
        {
            Debug.LogError($"{name}: Nút mũi tên phải nằm ngoài questPanel để luôn bấm được.", this);
            enabled = false;
            return;
        }

        panelParent = questPanel.parent as RectTransform;
        arrowParent = arrowRect.parent as RectTransform;
        Canvas canvas = GetComponentInParent<Canvas>();
        canvasRect = canvas != null ? canvas.rootCanvas.transform as RectTransform : null;
        if (panelParent == null || arrowParent == null || canvasRect == null)
        {
            Debug.LogError($"{name}: questPanel, nút mũi tên và Canvas cần có RectTransform hợp lệ.", this);
            enabled = false;
            return;
        }

        Canvas.ForceUpdateCanvases();
        if (questPanel.rect.width <= 0f)
        {
            Debug.LogError($"{name}: questPanel cần có chiều rộng lớn hơn 0.", this);
            enabled = false;
            return;
        }

        openPosition = questPanel.anchoredPosition;
        panelOpenWorldPosition = questPanel.position;
        arrowOpenWorldPosition = arrowRect.position;
        questPanel.GetWorldCorners(panelCorners);
        float panelLeft = float.PositiveInfinity;
        foreach (Vector3 corner in panelCorners)
        {
            panelLeft = Mathf.Min(panelLeft, panelParent.InverseTransformPoint(corner).x);
        }

        float slideDistance = panelParent.rect.xMax - panelLeft + 1f;
        hiddenPosition = openPosition + Vector2.right * slideDistance;
        isOpen = !startHidden;
        UpdateArrowDirection();

        if (startHidden)
        {
            questPanel.anchoredPosition = hiddenPosition;
        }

        FollowQuestPanel();
    }

    private void ToggleQuest()
    {
        if (questPanel == null || !enabled)
        {
            return;
        }

        isOpen = !isOpen;
        UpdateArrowDirection();
        if (slideCoroutine != null)
        {
            StopCoroutine(slideCoroutine);
        }

        slideCoroutine = StartCoroutine(SlideQuest(isOpen ? openPosition : hiddenPosition));
    }

    private void UpdateArrowDirection()
    {
        arrowIcon.localRotation = arrowIconClosedRotation *
                                  Quaternion.Euler(0f, 0f, isOpen ? 180f : 0f);
    }

    private IEnumerator SlideQuest(Vector2 targetPosition)
    {
        Vector2 startPosition = questPanel.anchoredPosition;
        if (animationDuration <= 0f)
        {
            questPanel.anchoredPosition = targetPosition;
            FollowQuestPanel();
            slideCoroutine = null;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < animationDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / animationDuration);
            float easedProgress = progress * progress * (3f - 2f * progress);
            questPanel.anchoredPosition = Vector2.LerpUnclamped(startPosition, targetPosition, easedProgress);
            FollowQuestPanel();
            yield return null;
        }

        questPanel.anchoredPosition = targetPosition;
        FollowQuestPanel();
        slideCoroutine = null;
    }

    private void FollowQuestPanel()
    {
        arrowRect.position = arrowOpenWorldPosition + questPanel.position - panelOpenWorldPosition;

        canvasRect.GetWorldCorners(panelCorners);
        float screenLeft = float.PositiveInfinity;
        float screenRight = float.NegativeInfinity;
        foreach (Vector3 corner in panelCorners)
        {
            float cornerX = arrowParent.InverseTransformPoint(corner).x;
            screenLeft = Mathf.Min(screenLeft, cornerX);
            screenRight = Mathf.Max(screenRight, cornerX);
        }

        arrowRect.GetWorldCorners(panelCorners);
        float arrowLeft = float.PositiveInfinity;
        float arrowRight = float.NegativeInfinity;
        foreach (Vector3 corner in panelCorners)
        {
            float cornerX = arrowParent.InverseTransformPoint(corner).x;
            arrowLeft = Mathf.Min(arrowLeft, cornerX);
            arrowRight = Mathf.Max(arrowRight, cornerX);
        }

        float correction = 0f;
        if (arrowLeft < screenLeft)
        {
            correction = screenLeft - arrowLeft;
        }
        else if (arrowRight > screenRight)
        {
            correction = screenRight - arrowRight;
        }

        if (correction != 0f)
        {
            Vector3 position = arrowRect.localPosition;
            position.x += correction;
            arrowRect.localPosition = position;
        }
    }

    private void OnDestroy()
    {
        if (toggleButton != null)
        {
            toggleButton.onClick.RemoveListener(ToggleQuest);
        }
    }
}
