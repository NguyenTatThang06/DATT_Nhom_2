using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch; 
using TMPro;
using System.Collections;

public class RhythmInputManager : MonoBehaviour
{
    public static RhythmInputManager Instance { get; private set; }

    [Header("== CẤU HÌNH INPUT ==")]
    [Header("Vùng Cảm Ứng (Kéo thả 4 vùng UI của 4 làn vào đây)")]
    [Tooltip("Tạo 4 UI Image trong suốt ở đáy các làn để làm vùng bấm")]
    public RectTransform[] laneTouchZones = new RectTransform[4]; 

    [Header("Phím tắt cho PC")]
    public Key lane0Key = Key.A;
    public Key lane1Key = Key.S;
    public Key lane2Key = Key.K;
    public Key lane3Key = Key.L;

    [Header("Camera UI (Chỉ điền nếu Canvas là Screen Space - Camera)")]
    public Camera uiCamera; 

    [Header("== UI HIỂN THỊ ĐIỂM & COMBO ==")]
    public TextMeshProUGUI comboText;
    public TextMeshProUGUI scoreText;

    [Header("== CẤU HÌNH ĐIỂM SỐ ==")]
    public int perfectScore = 100;
    public int greatScore = 80;
    public int coolScore = 50;

    [Header("== ĐIỀU KIỆN BUFF NÔNG TRẠI ==")]
    [Tooltip("Độ chính xác (%) tối thiểu để nhận Buff Vàng (Cao nhất)")]
    public float goldBuffAccuracy = 90f; 
    
    [Tooltip("Độ chính xác (%) tối thiểu để nhận Buff Bạc (Trung bình)")]
    public float silverBuffAccuracy = 70f; 

    // Các biến trạng thái Score & Combo
    public int currentCombo { get; private set; } = 0;
    public int maxCombo { get; private set; } = 0;
    public int currentScore { get; private set; } = 0;

    private int totalNotesPlayed = 0;
    private int successfulHits = 0;

    public enum BuffType { None, Silver, Gold }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void OnEnable()
    {
        EnhancedTouchSupport.Enable();
        ResetScore();
    }

    void OnDisable()
    {
        EnhancedTouchSupport.Disable();
    }

    // --- QUẢN LÝ ĐIỂM & COMBO ---

    public void ResetScore()
    {
        currentCombo = 0;
        maxCombo = 0;
        currentScore = 0;
        totalNotesPlayed = 0;
        successfulHits = 0;

        UpdateScoreUI();
    }

    public void RegisterHit(string judgment)
    {
        totalNotesPlayed++;

        switch (judgment)
        {
            case "Perfect":
                currentCombo++;
                currentScore += perfectScore + (currentCombo * 2); // Thưởng điểm theo Combo
                successfulHits++;
                break;

            case "Great":
                currentCombo++;
                currentScore += greatScore + currentCombo;
                successfulHits++;
                break;

            case "Cool":
                currentCombo++;
                currentScore += coolScore;
                successfulHits++;
                break;

            case "Miss":
                currentCombo = 0; // Trượt nốt -> Reset Combo
                break;
        }

        if (currentCombo > maxCombo)
        {
            maxCombo = currentCombo;
        }

        UpdateScoreUI();
    }

    private void UpdateScoreUI()
    {
        if (comboText != null)
        {
            if (currentCombo > 1)
            {
                comboText.gameObject.SetActive(true);
                comboText.text = $"{currentCombo} COMBO!";
                StopAllCoroutines();
                StartCoroutine(PunchComboTextRoutine());
            }
            else
            {
                comboText.gameObject.SetActive(false);
            }
        }

        if (scoreText != null)
        {
            scoreText.text = $"Score: {currentScore}";
        }
    }

    IEnumerator PunchComboTextRoutine()
    {
        if (comboText == null) yield break;
        comboText.transform.localScale = Vector3.one * 1.3f;
        float elapsed = 0f;
        while (elapsed < 0.1f)
        {
            elapsed += Time.deltaTime;
            comboText.transform.localScale = Vector3.Lerp(Vector3.one * 1.3f, Vector3.one, elapsed / 0.1f);
            yield return null;
        }
    }

    // --- KẾT THÚC VÀ TRAO BUFF ---

    public void EvaluateAndApplyBuff()
    {
        if (totalNotesPlayed == 0) return;

        float accuracy = ((float)successfulHits / totalNotesPlayed) * 100f;
        Debug.Log($"[KẾT THÚC MINIGAME] Score: {currentScore} | Max Combo: {maxCombo} | Accuracy: {accuracy:F1}%");

        if (accuracy >= goldBuffAccuracy)
        {
            ApplyFarmBuff(BuffType.Gold);
        }
        else if (accuracy >= silverBuffAccuracy)
        {
            ApplyFarmBuff(BuffType.Silver);
        }
        else
        {
            ApplyFarmBuff(BuffType.None);
        }
    }

    private void ApplyFarmBuff(BuffType buff)
    {
        switch (buff)
        {
            case BuffType.Gold:
                Debug.Log("🔥 [BUFF VÀNG] Tăng 50% tốc độ lớn cho cây + X2 sản lượng thu hoạch!");
                // Liên kết với hệ thống cây trồng của bro ở đây:
                // FarmManager.Instance.ApplyCropGrowthSpeedBuff(0.5f);
                break;

            case BuffType.Silver:
                Debug.Log("⚡ [BUFF BẠC] Tăng 25% tốc độ lớn cho cây!");
                // FarmManager.Instance.ApplyCropGrowthSpeedBuff(0.25f);
                break;

            case BuffType.None:
                Debug.Log("❌ [KHÔNG BUFF] Độ chính xác quá thấp, không nhận được hiệu ứng.");
                break;
        }
    }

    // --- XỬ LÝ INPUT & CHẠM MÀN HÌNH ---

    void Update()
    {
        // 1. NHẬN DIỆN PHÍM BẤM TRÊN PC
        if (Keyboard.current != null)
        {
            HandleKeyboardInput(0, lane0Key);
            HandleKeyboardInput(1, lane1Key);
            HandleKeyboardInput(2, lane2Key);
            HandleKeyboardInput(3, lane3Key);
        }

        // 2. NHẬN DIỆN CHẠM CẢM ỨNG ĐA ĐIỂM DỰA VÀO VÙNG UI
        if (Touch.activeTouches.Count > 0)
        {
            foreach (var touch in Touch.activeTouches)
            {
                int laneIndex = GetLaneFromTouchPosition(touch.screenPosition);
                
                if (laneIndex == -1) continue;

                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
                {
                    ProcessLaneDown(laneIndex);
                }
                else if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended || touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    ProcessLaneUp(laneIndex);
                }
            }
        }
    }

    private void HandleKeyboardInput(int laneIndex, Key key)
    {
        if (Keyboard.current[key].wasPressedThisFrame)
        {
            ProcessLaneDown(laneIndex);
        }

        if (Keyboard.current[key].wasReleasedThisFrame)
        {
            ProcessLaneUp(laneIndex);
        }
    }

    private int GetLaneFromTouchPosition(Vector2 touchPos)
    {
        for (int i = 0; i < laneTouchZones.Length; i++)
        {
            if (laneTouchZones[i] != null)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(laneTouchZones[i], touchPos, uiCamera))
                {
                    return i;
                }
            }
        }
        return -1;
    }

    public void ProcessLaneDown(int laneIndex)
    {
        NoteTile shortNote = FindLowestHittableShortNote(laneIndex);
        if (shortNote != null)
        {
            shortNote.HitNote();
            return;
        }

        SwipeNoteTile longNote = FindLowestHittableLongNote(laneIndex);
        if (longNote != null)
        {
            longNote.StartHolding();
        }
    }

    public void ProcessLaneUp(int laneIndex)
    {
        SwipeNoteTile holdingNote = FindHoldingLongNoteInLane(laneIndex);
        if (holdingNote != null)
        {
            holdingNote.StopHolding();
        }
    }

    private NoteTile FindLowestHittableShortNote(int laneIndex)
    {
        NoteTile[] allNotes = FindObjectsByType<NoteTile>(FindObjectsSortMode.None);
        NoteTile lowestNote = null;
        float minY = float.MaxValue;

        foreach (NoteTile note in allNotes)
        {
            if (note.laneIndex == laneIndex && note.IsInHitZone())
            {
                if (note.transform.localPosition.y < minY)
                {
                    minY = note.transform.localPosition.y;
                    lowestNote = note;
                }
            }
        }
        return lowestNote;
    }

    private SwipeNoteTile FindLowestHittableLongNote(int laneIndex)
    {
        SwipeNoteTile[] allNotes = FindObjectsByType<SwipeNoteTile>(FindObjectsSortMode.None);
        SwipeNoteTile lowestNote = null;
        float minY = float.MaxValue;

        foreach (SwipeNoteTile note in allNotes)
        {
            if (note.laneIndex == laneIndex && note.IsInHitZone() && !note.isHolding)
            {
                if (note.transform.localPosition.y < minY)
                {
                    minY = note.transform.localPosition.y;
                    lowestNote = note;
                }
            }
        }
        return lowestNote;
    }

    private SwipeNoteTile FindHoldingLongNoteInLane(int laneIndex)
    {
        SwipeNoteTile[] allNotes = FindObjectsByType<SwipeNoteTile>(FindObjectsSortMode.None);
        foreach (SwipeNoteTile note in allNotes)
        {
            if (note.laneIndex == laneIndex && note.isHolding)
            {
                return note;
            }
        }
        return null;
    }
}