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
    public RectTransform[] laneTouchZones = new RectTransform[4]; 
    public Key lane0Key = Key.A;
    public Key lane1Key = Key.S;
    public Key lane2Key = Key.K;
    public Key lane3Key = Key.L;
    public Camera uiCamera; 

    [Header("== UI HIỂN THỊ ĐIỂM & COMBO ==")]
    public TextMeshProUGUI comboText;
    public TextMeshProUGUI scoreText;

    [Header("== CẤU HÌNH ĐIỂM SỐ ==")]
    public int perfectScore = 1000; 
    public int greatScore = 800;
    public int coolScore = 500;

    [Header("== ĐIỀU KIỆN BUFF NÔNG TRẠI ==")]
    public float goldBuffAccuracy = 80f; 
    public float silverBuffAccuracy = 50f; 

    [Header("== HỆ THỐNG TẠM DỪNG (PAUSE) ==")]
    public GameObject pausePanel;
    public NoteSpawner noteSpawner;

    // Các biến trạng thái
    public int currentCombo { get; private set; } = 0;
    public int maxCombo { get; private set; } = 0;
    public int currentScore { get; private set; } = 0;
    public bool isPaused { get; private set; } = false;

    private int totalNotesPlayed = 0;
    private int successfulHits = 0;

    public enum BuffType { None, Silver, Gold }

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (pausePanel != null) pausePanel.SetActive(false);
    }

    void OnEnable()
    {
        EnhancedTouchSupport.Enable();
        ResetScore();
        isPaused = false;
        Time.timeScale = 1f;
    }

    void OnDisable()
    {
        EnhancedTouchSupport.Disable();
        Time.timeScale = 1f; 
    }

    // ==========================================
    // HỆ THỐNG TẠM DỪNG (PAUSE / RESUME / EXIT)
    // ==========================================

    public void PauseGame()
    {
        if (isPaused) return;

        // Gọi âm thanh UI từ file AudioManager mới
        if (RhythmAudioManager.Instance != null) RhythmAudioManager.Instance.PlayClickSound();

        isPaused = true;
        Time.timeScale = 0f;

        if (noteSpawner != null && noteSpawner.audioSource != null)
            noteSpawner.audioSource.Pause();

        if (pausePanel != null)
            pausePanel.SetActive(true);
    }

    public void ResumeGame()
    {
        if (!isPaused) return;

        if (RhythmAudioManager.Instance != null) RhythmAudioManager.Instance.PlayClickSound();

        isPaused = false;
        Time.timeScale = 1f;

        if (noteSpawner != null && noteSpawner.audioSource != null)
            noteSpawner.audioSource.Play();

        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    public void ExitMinigameEarly()
    {
        if (RhythmAudioManager.Instance != null) RhythmAudioManager.Instance.PlayClickSound();

        Time.timeScale = 1f;
        isPaused = false;
        ResetScore();

        if (noteSpawner != null && noteSpawner.audioSource != null)
            noteSpawner.audioSource.Stop();

        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (noteSpawner != null)
            noteSpawner.CloseMiniGame();
        else
            gameObject.SetActive(false); 
    }

    // ==========================================
    // QUẢN LÝ ĐIỂM & COMBO
    // ==========================================

    public void ResetScore()
    {
        currentCombo = 0; maxCombo = 0; currentScore = 0;
        totalNotesPlayed = 0; successfulHits = 0;
        UpdateScoreUI();
    }

    public void RegisterHit(string judgment)
    {
        totalNotesPlayed++;

        // GỌI ÂM THANH KHI ĂN NỐT
        if (RhythmAudioManager.Instance != null) 
        {
            RhythmAudioManager.Instance.PlayHitSound(judgment);
        }

        switch (judgment)
        {
            case "Perfect":
                currentCombo++; currentScore += perfectScore + (currentCombo * 20); successfulHits++; break;
            case "Great":
                currentCombo++; currentScore += greatScore + (currentCombo * 10); successfulHits++; break;
            case "Cool":
                currentCombo++; currentScore += coolScore; successfulHits++; break;
            case "Miss":
                currentCombo = 0; break;
        }
        if (currentCombo > maxCombo) maxCombo = currentCombo;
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
                StopAllCoroutines(); StartCoroutine(PunchComboTextRoutine());
            }
            else comboText.gameObject.SetActive(false);
        }
        if (scoreText != null) scoreText.text = $"Score: {currentScore:N0}"; 
    }

    IEnumerator PunchComboTextRoutine()
    {
        if (comboText == null) yield break;
        comboText.transform.localScale = Vector3.one * 1.3f;
        float elapsed = 0f;
        while (elapsed < 0.1f)
        {
            elapsed += Time.unscaledDeltaTime; 
            comboText.transform.localScale = Vector3.Lerp(Vector3.one * 1.3f, Vector3.one, elapsed / 0.1f);
            yield return null;
        }
    }

    public void EvaluateAndApplyBuff()
    {
        if (totalNotesPlayed == 0) return;
        float accuracy = ((float)successfulHits / totalNotesPlayed) * 100f;
        if (accuracy >= goldBuffAccuracy) ApplyFarmBuff(BuffType.Gold);
        else if (accuracy >= silverBuffAccuracy) ApplyFarmBuff(BuffType.Silver);
        else ApplyFarmBuff(BuffType.None);
    }

    private void ApplyFarmBuff(BuffType buff)
    {
        switch (buff)
        {
            case BuffType.Gold: Debug.Log("🔥 [BUFF VÀNG]"); break;
            case BuffType.Silver: Debug.Log("⚡ [BUFF BẠC]"); break;
            case BuffType.None: Debug.Log("❌ [KHÔNG BUFF]"); break;
        }
    }

    // ==========================================
    // XỬ LÝ INPUT
    // ==========================================

    void Update()
    {
        if (isPaused) return; 

        if (Keyboard.current != null)
        {
            HandleKeyboardInput(0, lane0Key); HandleKeyboardInput(1, lane1Key);
            HandleKeyboardInput(2, lane2Key); HandleKeyboardInput(3, lane3Key);
        }

        if (Touch.activeTouches.Count > 0)
        {
            foreach (var touch in Touch.activeTouches)
            {
                int laneIndex = GetLaneFromTouchPosition(touch.screenPosition);
                if (laneIndex == -1) continue;
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began) ProcessLaneDown(laneIndex);
                else if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended || touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled) ProcessLaneUp(laneIndex);
            }
        }
    }

    private void HandleKeyboardInput(int laneIndex, Key key)
    {
        if (Keyboard.current[key].wasPressedThisFrame) ProcessLaneDown(laneIndex);
        if (Keyboard.current[key].wasReleasedThisFrame) ProcessLaneUp(laneIndex);
    }

    private int GetLaneFromTouchPosition(Vector2 touchPos)
    {
        for (int i = 0; i < laneTouchZones.Length; i++)
        {
            if (laneTouchZones[i] != null && RectTransformUtility.RectangleContainsScreenPoint(laneTouchZones[i], touchPos, uiCamera))
                return i;
        }
        return -1;
    }

    public void ProcessLaneDown(int laneIndex)
    {
        NoteTile shortNote = FindLowestHittableShortNote(laneIndex);
        if (shortNote != null) { shortNote.HitNote(); return; }
        SwipeNoteTile longNote = FindLowestHittableLongNote(laneIndex);
        if (longNote != null) longNote.StartHolding();
    }

    public void ProcessLaneUp(int laneIndex)
    {
        SwipeNoteTile holdingNote = FindHoldingLongNoteInLane(laneIndex);
        if (holdingNote != null) holdingNote.StopHolding();
    }

    private NoteTile FindLowestHittableShortNote(int laneIndex)
    {
        NoteTile[] allNotes = FindObjectsByType<NoteTile>(FindObjectsSortMode.None);
        NoteTile lowestNote = null; float minY = float.MaxValue;
        foreach (NoteTile note in allNotes)
        {
            if (note.laneIndex == laneIndex && note.IsInHitZone() && note.transform.localPosition.y < minY)
            {
                minY = note.transform.localPosition.y; lowestNote = note;
            }
        }
        return lowestNote;
    }

    private SwipeNoteTile FindLowestHittableLongNote(int laneIndex)
    {
        SwipeNoteTile[] allNotes = FindObjectsByType<SwipeNoteTile>(FindObjectsSortMode.None);
        SwipeNoteTile lowestNote = null; float minY = float.MaxValue;
        foreach (SwipeNoteTile note in allNotes)
        {
            if (note.laneIndex == laneIndex && note.IsInHitZone() && !note.isHolding && note.transform.localPosition.y < minY)
            {
                minY = note.transform.localPosition.y; lowestNote = note;
            }
        }
        return lowestNote;
    }

    private SwipeNoteTile FindHoldingLongNoteInLane(int laneIndex)
    {
        SwipeNoteTile[] allNotes = FindObjectsByType<SwipeNoteTile>(FindObjectsSortMode.None);
        foreach (SwipeNoteTile note in allNotes) if (note.laneIndex == laneIndex && note.isHolding) return note;
        return null;
    }

    
}