using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CircleNote : MonoBehaviour
{
    [SerializeField] private RectTransform targetCircle;

    [SerializeField] private float moveTime = 2f;
    [SerializeField] private float glowTime = 1f;

    [SerializeField] private ObjectManager objectManager;
    [SerializeField] private Image glowImage;
    
    [SerializeField] private AudioClip harvestSound;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private GameObject hitEffectPrefab;
    [SerializeField] private RectTransform effectParent;    

    [Header("APPLE TYPE")]
    [SerializeField] private bool isRottenApple = false;
    [SerializeField] private bool isUnripeApple = false;
    private bool canActivateChain = false;

    public float MoveTime => moveTime;
    
    // public float GlowTime => glowTime;

    // public bool IsRottenApple => isRottenApple;

    // public bool IsUnripeApple => isUnripeApple;

    // public RectTransform TargetCircle => targetCircle;

    private Vector3 glowStartScale;

    private RectTransform rectTransform;
    private Image circleImage;
    private Vector2 startPosition;
    private Vector2 targetPosition;
    private Vector2 fallDirection;

    private Button button;

    private float timer;
    private float glowTimer;
    private bool hasHit;
    private bool canHit;
    private bool canGood;
    private bool resultShown;

    private Color normalColor;
    private Color glowColor;

    public void Initialize(RectTransform target, ObjectManager manager, bool rotten, bool unripe = false, bool activateChain = false, RectTransform effects = null)
    {
        targetCircle = target;
        objectManager = manager;
        sfxSource = manager.GetComponent<AudioSource>();
        isRottenApple = rotten;
        isUnripeApple = unripe;
        canActivateChain = activateChain;
        effectParent = effects;

    }

    private void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        circleImage = GetComponent<Image>();

        startPosition = rectTransform.anchoredPosition;
        targetPosition = targetCircle.anchoredPosition;
        fallDirection = (targetPosition - startPosition).normalized;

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

        if (isRottenApple && progress >= 1f)
        {
            rectTransform.anchoredPosition += Vector2.down * 500f * Time.deltaTime;

            if (Mathf.Abs(rectTransform.anchoredPosition.y) > 2000f)
            {
                gameObject.SetActive(false);
                objectManager.NoteFinished();
                return;
            }
        }
        else
        {
            rectTransform.anchoredPosition = Vector2.Lerp(startPosition, targetPosition, progress);
        }

        canGood = false;

        if (!hasHit && progress < 1f)
        {
            Vector2 movingCenter =
                RectTransformUtility.WorldToScreenPoint(
                    null, rectTransform.position);

            Vector2 targetCenter =
                RectTransformUtility.WorldToScreenPoint(
                    null, targetCircle.position);

            float movingRadius = GetScreenRadius(rectTransform);
            float targetRadius = GetScreenRadius(targetCircle);

            float distance =
                Vector2.Distance(movingCenter, targetCenter);

            canGood = distance <= movingRadius + targetRadius;
        }

        if (progress >= 1f && !hasHit)
        {
            if (isRottenApple)
            {
                hasHit = true;
                canHit = false;
                canGood = false;
            }
            else
            {
                hasHit = true;
                circleImage.color = glowColor;
                glowImage.enabled = true;
                glowImage.transform.localScale = glowStartScale;
                canHit = true;
                canGood = false;
            }
        }

        if (hasHit && !isRottenApple)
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

                if (!resultShown)
                {
                    resultShown = true;
                    if(!isUnripeApple && !isRottenApple)
                    {
                        objectManager.NoteMiss();
                    }
                    
                }

                gameObject.SetActive(false);
                objectManager.NoteFinished();
            }
        }
    }

    private float GetScreenRadius(RectTransform rect)
    {
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);

        Vector2 left = RectTransformUtility.WorldToScreenPoint(
            null, corners[0]);

        Vector2 right = RectTransformUtility.WorldToScreenPoint(
            null, corners[3]);

        return Vector2.Distance(left, right) / 2f;
    }

    public void OnClick()
    {
        

        if (resultShown)
            return;

        

        resultShown = true;

        // if (!isRottenApple && harvestSound != null && sfxSource != null)
        // {
        //     //Debug.Log("CLICK: " + Time.realtimeSinceStartup);
        //     sfxSource.PlayOneShot(harvestSound);
        //     SpawnHitEffect();
        // }

        if (!isRottenApple)
        {
            if (harvestSound != null && sfxSource != null)
                sfxSource.PlayOneShot(harvestSound);

            //SpawnHitEffect();
        }

        if (isRottenApple)
        {
            objectManager.RottenAppleClicked();
        }
        else if (isUnripeApple)
        {
            if (canHit)
            {
                if (canActivateChain)
                {
                    objectManager.UnripeAppleActivated();
                }
                else
                {
                    objectManager.NoteGood();
                }
            }
            else
            {
                objectManager.NoteMiss();
            }
        }
        else if (canHit)
        {
            SpawnHitEffect();
            objectManager.NoteHit();
        }
        else if (canGood)
        {
            objectManager.NoteGood();
        }
        else
        {
            objectManager.NoteMiss();
        }

        gameObject.SetActive(false);
        objectManager.NoteFinished();
    }

    private void SpawnHitEffect()
    {
        if (hitEffectPrefab == null || effectParent == null)
            return;

        GameObject effect = Instantiate(
            hitEffectPrefab,
            effectParent
        );

        RectTransform effectRect = effect.GetComponent<RectTransform>();

        effectRect.position = rectTransform.position;
        effectRect.rotation = Quaternion.identity;
        //effectRect.localScale = Vector3.one;
    }
}