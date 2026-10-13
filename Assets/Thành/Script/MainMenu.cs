using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [Header("Sound")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip clickSound;
    [SerializeField, Range(0f, 1f)] private float volume = 1f;

    [Header("Button animation")]
    [SerializeField] private Vector3 hoverScale = new Vector3(1.08f, 1.08f, 1f);
    [SerializeField] private Vector3 pressedScale = new Vector3(0.96f, 0.96f, 1f);
    [SerializeField] private float scaleSpeed = 12f;

    [Header("Panels")]
    [SerializeField] private GameObject[] panelsToToggle;

    private void Awake()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
    }

    private void Start()
    {
        Button[] buttons = GetComponentsInChildren<Button>(true);

        foreach (Button button in buttons)
        {
            if (button == null)
            {
                continue;
            }

            button.onClick.AddListener(PlayClickSound);

            if (button.GetComponent<ButtonScaleEffect>() == null)
            {
                button.gameObject.AddComponent<ButtonScaleEffect>();
            }

            button.GetComponent<ButtonScaleEffect>().Setup(hoverScale, pressedScale, scaleSpeed);
        }

        CloseAllPanels();
    }

    public void OpenOnly(GameObject panelToOpen)
    {
        if (panelsToToggle == null)
        {
            return;
        }

        foreach (GameObject panel in panelsToToggle)
        {
            if (panel == null)
            {
                continue;
            }

            panel.SetActive(panel == panelToOpen);
        }
    }

    public void CloseAllPanels()
    {
        if (panelsToToggle == null)
        {
            return;
        }

        foreach (GameObject panel in panelsToToggle)
        {
            if (panel != null)
            {
                panel.SetActive(false);
            }
        }
    }

    public void PlayClickSound()
    {
        if (clickSound == null)
        {
            return;
        }

        if (audioSource != null)
        {
            audioSource.PlayOneShot(clickSound, volume);
        }
    }

    private class ButtonScaleEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private RectTransform rectTransform;
        private Vector3 hoverScale;
        private Vector3 pressedScale;
        private float scaleSpeed;
        private bool isHovering;
        private Vector3 defaultScale;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            if (rectTransform == null)
            {
                rectTransform = gameObject.AddComponent<RectTransform>();
            }
        }

        public void Setup(Vector3 hover, Vector3 pressed, float speed)
        {
            hoverScale = hover;
            pressedScale = pressed;
            scaleSpeed = speed;
            rectTransform ??= GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                defaultScale = rectTransform.localScale;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            isHovering = true;
            ScaleTo(new Vector3(defaultScale.x * hoverScale.x, defaultScale.y * hoverScale.y, defaultScale.z * hoverScale.z));
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isHovering = false;
            ScaleTo(defaultScale);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            ScaleTo(new Vector3(defaultScale.x * pressedScale.x, defaultScale.y * pressedScale.y, defaultScale.z * pressedScale.z));
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ScaleTo(isHovering ? new Vector3(defaultScale.x * hoverScale.x, defaultScale.y * hoverScale.y, defaultScale.z * hoverScale.z) : defaultScale);
        }

        private void ScaleTo(Vector3 target)
        {
            if (rectTransform == null)
            {
                return;
            }

            StopAllCoroutines();
            StartCoroutine(ScaleRoutine(target));
        }

        private System.Collections.IEnumerator ScaleRoutine(Vector3 target)
        {
            while (Vector3.Distance(rectTransform.localScale, target) > 0.001f)
            {
                rectTransform.localScale = Vector3.Lerp(rectTransform.localScale, target, Time.unscaledDeltaTime * scaleSpeed);
                yield return null;
            }

            rectTransform.localScale = target;
        }
    }
}
