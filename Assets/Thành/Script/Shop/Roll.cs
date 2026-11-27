using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(ScrollRect))]
public class Roll : MonoBehaviour
{
    [SerializeField] private RectTransform viewport;
    [SerializeField] private RectTransform content;
    [SerializeField, Min(0f)] private float scrollSensitivity = 30f;
    [SerializeField, Min(0f)] private float decelerationRate = 0.135f;
    [SerializeField, Min(0f)] private float elasticity = 0.1f;

    private ScrollRect scrollRect;

    private void OnEnable()
    {
        if (content != null && !content.gameObject.activeSelf)
        {
            Debug.LogWarning($"{name}: Content đang bị tắt khi mở panel; đang bật lại.", content);
            content.gameObject.SetActive(true);
        }
    }

    private void Awake()
    {
        scrollRect = GetComponent<ScrollRect>();

        if (content == null)
        {
            Debug.LogError($"{name}: Gán RectTransform Content chứa các item trong Inspector.", this);
            enabled = false;
            return;
        }

        if (viewport == null)
        {
            viewport = scrollRect.viewport != null ? scrollRect.viewport : transform as RectTransform;
        }

        if (viewport == null)
        {
            Debug.LogError($"{name}: Gán RectTransform Viewport trong Inspector.", this);
            enabled = false;
            return;
        }

        if (!content.IsChildOf(viewport))
        {
            Debug.LogError($"{name}: Content phải nằm bên trong Viewport trong Hierarchy.", this);
            enabled = false;
            return;
        }

        if (viewport.GetComponent<RectMask2D>() == null && viewport.GetComponent<Mask>() == null)
        {
            viewport.gameObject.AddComponent<RectMask2D>();
        }

        scrollRect.content = content;
        scrollRect.viewport = viewport;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Elastic;
        scrollRect.elasticity = elasticity;
        scrollRect.inertia = true;
        scrollRect.decelerationRate = decelerationRate;
        scrollRect.scrollSensitivity = scrollSensitivity;
    }
}
