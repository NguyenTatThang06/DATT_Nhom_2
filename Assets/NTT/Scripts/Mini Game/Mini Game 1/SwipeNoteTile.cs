using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class SwipeNoteTile : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [Header("Cấu hình di chuyển")]
    public float fallSpeed = 600f; 
    public int laneIndex;          
    
    [Header("UI Components")]
    public Image trailImage;    // Thân nốt (dải mờ)
    public Image bugIconImage;  // Đầu nốt (chứa ảnh con sâu 200x200)

    [Header("Màu sắc thân nốt")]
    public Color normalColor = new Color(1f, 1f, 1f, 0.6f);
    public Color holdColor = new Color(0.65f, 0.15f, 0.95f, 0.9f); 

    [Header("Tâm Timing Zone")]
    public float judgmentLineY = -300f; 
    public float hitDistance = 150f; 
    public float tailForgiveness = 30f; 

    private bool isProcessed = false;
    public bool isHolding { get; private set; } = false; 
    private RectTransform rectTransform;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>(); 
        if (trailImage == null) trailImage = GetComponent<Image>();
    }

    void OnEnable()
    {
        isProcessed = false;
        isHolding = false;
        if (trailImage != null) trailImage.color = normalColor;
    }

    public void Setup(Sprite noteSprite)
{
    // Spawner gọi hàm này thì BẢN CHẤT CHỈ THAY ẢNH CON SÂU ở đầu nốt
    if (bugIconImage != null && noteSprite != null)
    {
        bugIconImage.sprite = noteSprite; 
        
        // Ép icon con sâu lật ngược đầu hướng xuống dưới đất
        bugIconImage.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
    }
}

    void Update()
    {
        if (isProcessed) return;

        transform.Translate(Vector3.down * fallSpeed * Time.deltaTime);

        float headY = transform.localPosition.y - (rectTransform.rect.height * rectTransform.pivot.y);
        float tailY = transform.localPosition.y + (rectTransform.rect.height * (1f - rectTransform.pivot.y));

        if (!isHolding)
        {
            if (tailY < judgmentLineY - hitDistance) MissNote(); 
        }
        else
        {
            if (tailY <= judgmentLineY + tailForgiveness) CompleteNote();
        }
    }

    // 1. Dành cho Bấm/Cảm ứng trực tiếp vào UI
    public void OnPointerDown(PointerEventData eventData) => StartHolding();
    public void OnPointerUp(PointerEventData eventData) => StopHolding();

    // 2. Dành cho Input Manager (Phím A S K L hoặc vuốt Lane)
    public bool IsInHitZone()
    {
        float headY = transform.localPosition.y - (rectTransform.rect.height * rectTransform.pivot.y);
        return Mathf.Abs(headY - judgmentLineY) <= hitDistance;
    }

    public void StartHolding()
    {
        if (isProcessed || isHolding) return;
        isHolding = true;
        if (trailImage != null) trailImage.color = holdColor;
        if (JudgmentUIManager.Instance != null) JudgmentUIManager.Instance.ShowJudgment("Perfect");
    }

    public void StopHolding()
    {
        if (!isHolding || isProcessed) return;
        float tailY = transform.localPosition.y + (rectTransform.rect.height * (1f - rectTransform.pivot.y));
        if (tailY > judgmentLineY + tailForgiveness)
        {
            isHolding = false;
            MissNote();
        }
    }

    private void CompleteNote()
    {
        isProcessed = true;
        if (JudgmentUIManager.Instance != null) JudgmentUIManager.Instance.ShowJudgment("Perfect");
        if (RhythmInputManager.Instance != null) RhythmInputManager.Instance.RegisterHit("Perfect");
        gameObject.SetActive(false);
    }

    private void MissNote()
    {
        isProcessed = true;
        if (JudgmentUIManager.Instance != null) JudgmentUIManager.Instance.ShowJudgment("Miss");
        if (RhythmInputManager.Instance != null) RhythmInputManager.Instance.RegisterHit("Miss");
        gameObject.SetActive(false);
    }
}