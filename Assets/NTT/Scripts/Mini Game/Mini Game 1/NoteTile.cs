using UnityEngine;
using UnityEngine.UI;

public class NoteTile : MonoBehaviour
{
    [Header("Cấu hình di chuyển")]
    public float fallSpeed = 600f; 
    public int laneIndex;          

    [Header("Tâm Timing Zone (Thay đổi tùy UI của bro)")]
    public float judgmentLineY = -300f; 

    [Header("Khoảng cách phán xét")]
    public float perfectDistance = 30f;  
    public float greatDistance = 80f;    
    public float coolDistance = 150f;    

    [Header("Hình ảnh ngẫu nhiên (Kéo thả icon vào đây)")]
    public Sprite[] randomIcons; 

    private bool isProcessed = false;
    private RectTransform rectTransform;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        Image img = GetComponent<Image>();
        
        if (img != null) 
        {
            img.raycastTarget = false;

            if (randomIcons != null && randomIcons.Length > 0)
            {
                int randomIndex = Random.Range(0, randomIcons.Length);
                img.sprite = randomIcons[randomIndex];
                img.preserveAspect = true; 
            }
        }
    }

    void Update()
    {
        if (isProcessed) return;

        transform.Translate(Vector3.down * fallSpeed * Time.deltaTime);

        if (transform.localPosition.y < judgmentLineY - coolDistance - 50f && !isProcessed)
        {
            MissNote();
        }
    }

    public bool IsInHitZone()
    {
        float distance = Mathf.Abs(transform.localPosition.y - judgmentLineY);
        return distance <= coolDistance;
    }

    public void HitNote()
    {
        if (isProcessed) return;
        isProcessed = true;

        float distance = Mathf.Abs(transform.localPosition.y - judgmentLineY);
        string judgmentResult = "";

        if (distance <= perfectDistance)
        {
            judgmentResult = "Perfect";
        }
        else if (distance <= greatDistance)
        {
            judgmentResult = "Great";
        }
        else if (distance <= coolDistance)
        {
            judgmentResult = "Cool";
        }
        else
        {
            judgmentResult = "Miss";
        }

        // 1. Gọi UI hiển thị chữ
        if (JudgmentUIManager.Instance != null)
        {
            JudgmentUIManager.Instance.ShowJudgment(judgmentResult);
        }

        // 2. Ghi nhận Combo & Score vào RhythmInputManager
        if (RhythmInputManager.Instance != null)
        {
            RhythmInputManager.Instance.RegisterHit(judgmentResult);
        }

        Debug.Log($"[{judgmentResult}] Ấn nốt ngắn - Làn {laneIndex}");
        gameObject.SetActive(false);
    }

    private void MissNote()
    {
        if (isProcessed) return;
        isProcessed = true;

        if (JudgmentUIManager.Instance != null)
        {
            JudgmentUIManager.Instance.ShowJudgment("Miss");
        }

        if (RhythmInputManager.Instance != null)
        {
            RhythmInputManager.Instance.RegisterHit("Miss");
        }

        Debug.Log($"[MISS] Trượt nốt ngắn - Làn {laneIndex}");
        gameObject.SetActive(false);
    }

    // HÀM NÀY NHẬN MẢNG ICON TỪ BÊN NGOÀI VÀ RANDOM HIỂN THỊ
    public void SetupIcon(Sprite[] cropIcons)
    {
        if (cropIcons != null && cropIcons.Length > 0)
        {
            Image img = GetComponent<Image>();
            if (img != null)
            {
                int randomIndex = Random.Range(0, cropIcons.Length);
                img.sprite = cropIcons[randomIndex];
                img.preserveAspect = true; 
            }
        }
    }
}