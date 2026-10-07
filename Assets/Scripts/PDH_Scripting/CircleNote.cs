using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CircleNote : MonoBehaviour
{
    [SerializeField] private RectTransform targetCircle;

    [SerializeField] private float moveTime = 2f;
    [SerializeField] private float glowTime = 1f;
    [SerializeField] private TMP_Text pointsText;
    private Vector3 glowStartScale;

    [SerializeField] private Image glowImage;

    private RectTransform rectTransform;
    private Image circleImage;
    private Vector2 startPosition;
    private Vector2 targetPosition;

    private Button button;

    private float timer;
    private float glowTimer;
    private bool hasHit;
    private bool canHit;

    private Color normalColor;
    private Color glowColor;

    private void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        circleImage = GetComponent<Image>();

        startPosition = rectTransform.anchoredPosition;
        targetPosition = targetCircle.anchoredPosition;

        normalColor = circleImage.color;
        glowColor = Color.green;
        glowImage.enabled = false;
        glowStartScale = glowImage.transform.localScale;

        button = GetComponent<Button>();
        button.onClick.AddListener(OnClick);
    }

    private void Update()
    {
        timer += Time.deltaTime;

        float progress = timer / moveTime;

        progress = Mathf.Clamp01(progress);

        rectTransform.anchoredPosition =
            Vector2.Lerp(startPosition, targetPosition, progress);

        if (progress >= 1f && !hasHit)
        {
            hasHit = true;
            circleImage.color = glowColor;
            glowImage.enabled = true;
            glowImage.transform.localScale = glowStartScale;

            canHit = true;
        }

        if (hasHit)
        {
            glowTimer += Time.deltaTime;

            float glowProgress = glowTimer / glowTime;
            glowProgress = Mathf.Clamp01(glowProgress);

            glowImage.transform.localScale =
                Vector3.Lerp(
                    glowStartScale,
                    glowStartScale * 1.5f,
                    glowProgress
                );

            if (glowTimer >= glowTime)
            {
                glowImage.enabled = false;
                circleImage.color = normalColor;

                canHit = false;
            }
        }
    }

    public void OnClick()
    {
        if (!canHit)
            return;

        pointsText.gameObject.SetActive(true);
        pointsText.text = "+1 PTS";

        gameObject.SetActive(false);
    }
}