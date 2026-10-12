using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

[RequireComponent(typeof(AudioSource))]
public class RhythmGameManager : MonoBehaviour
{
    private const int LaneCount = 4;
    private const int MaxLives = 3;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private RhythmBeatmap beatmap;
    [SerializeField, Min(0.1f)] private float startDelay = 1.5f;

    [Header("UI References")]
    [SerializeField] private RectTransform laneArea;
    [SerializeField] private RectTransform notePrefab;
    [SerializeField] private RectTransform playerMarker;
    [SerializeField] private RectTransform hitLine;
    [SerializeField] private Button leftButton;
    [SerializeField] private Button rightButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text comboText;
    [SerializeField] private TMP_Text messageText;

    [Header("Lives UI")]
    [Tooltip("Gán 3 Image theo thứ tự từ trái sang phải: Heart 1, Heart 2, Heart 3.")]
    [SerializeField] private Image[] heartImages = new Image[3];
    [SerializeField] private Color activeHeartColor = new Color(1f, 0.18f, 0.28f, 1f);
    [SerializeField] private Color lostHeartColor = new Color(0.35f, 0.35f, 0.35f, 0.45f);

    [Header("Gameplay")]
    [SerializeField, Min(0.1f)] private float noteFallDuration = 1.5f;
    [SerializeField, Min(0f)] private float noteTopPadding = 80f;
    [SerializeField, Range(0, 3)] private int startingLane = 1;
    [SerializeField, Min(1)] private int pointsPerHit = 100;

    [Header("Note Hit Effect")]
    [Tooltip("Gán component NoteBreakEffectUI để tạo hiệu ứng mảnh vuông khi bắt đúng note.")]
    [SerializeField] private NoteBreakEffectUI noteBreakEffect;

    [Header("Random Lane Pattern")]
    [Tooltip("Không thay đổi hitTime trong JSON; chỉ xáo trộn làn mỗi lượt.")]
    [SerializeField, Min(1)] private int maxSameLaneInRow = 2;
    [Tooltip("0 = mẫu mới ngẫu nhiên mỗi lượt. Số khác 0 = chuỗi có thể tái tạo để kiểm thử.")]
    [SerializeField] private int randomSeed = 0;
    [Tooltip("Nếu hai nốt cách nhau không quá khoảng này, làn tiếp theo chỉ lệch tối đa số làn cho phép.")]
    [SerializeField, Min(0f)] private float closeNoteGapThreshold = 0.55f;
    [SerializeField, Range(1, 3)] private int maxLaneJumpForCloseNotes = 1;

    private class ActiveNote
    {
        public RectTransform rect;
        public int lane;
        public float hitTime;
    }

    private readonly List<ActiveNote> activeNotes = new List<ActiveNote>();
    private List<RhythmNoteData> orderedNotes = new List<RhythmNoteData>();

    private int currentLane;
    private int score;
    private int combo;
    private int lives = MaxLives;
    private int nextNoteIndex;
    private int randomGenerationCount;

    private double songStartDspTime;
    private bool gameStarted;
    private bool gameEnded;
    private bool startMessageShown;

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (noteBreakEffect == null)
            noteBreakEffect = GetComponent<NoteBreakEffectUI>();
    }

    private void Start()
    {
        if (!ValidateReferences())
        {
            enabled = false;
            return;
        }

        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        audioSource.mute = false;
        audioSource.volume = Mathf.Clamp01(audioSource.volume);

        leftButton.onClick.AddListener(MoveLeft);
        rightButton.onClick.AddListener(MoveRight);
        restartButton.onClick.AddListener(RestartGame);

        BeginRound();
    }

    private bool ValidateReferences()
    {
        if (audioSource == null)
        {
            Debug.LogError("RhythmGameManager: Không tìm thấy AudioSource.");
            return false;
        }

        if (beatmap == null || beatmap.musicClip == null)
        {
            Debug.LogError("RhythmGameManager: Hãy gán Beatmap và Music Clip.");
            return false;
        }

        if (laneArea == null || notePrefab == null || playerMarker == null || hitLine == null)
        {
            Debug.LogError("RhythmGameManager: Chưa gán Lane Area, Note Prefab, Player Marker hoặc Hit Line.");
            return false;
        }

        if (leftButton == null || rightButton == null || restartButton == null)
        {
            Debug.LogError("RhythmGameManager: Hãy gán Left Button, Right Button và Restart Button.");
            return false;
        }

        if (heartImages == null || heartImages.Length < MaxLives)
        {
            Debug.LogError("RhythmGameManager: Heart Images phải có Size = 3 và gán đủ 3 tim.");
            return false;
        }

        for (int i = 0; i < MaxLives; i++)
        {
            if (heartImages[i] == null)
            {
                Debug.LogError($"RhythmGameManager: Chưa gán Heart Images Element {i}.");
                return false;
            }
        }

        if (noteFallDuration <= 0f)
        {
            Debug.LogError("RhythmGameManager: Note Fall Duration phải lớn hơn 0.");
            return false;
        }

        return true;
    }

    private bool LoadNotes()
    {
        List<RhythmNoteData> sourceNotes;

        if (beatmap.noteChartJson != null && !string.IsNullOrWhiteSpace(beatmap.noteChartJson.text))
        {
            RhythmBeatmapJsonData jsonData = JsonUtility.FromJson<RhythmBeatmapJsonData>(beatmap.noteChartJson.text);
            if (jsonData == null || jsonData.notes == null)
            {
                Debug.LogError("RhythmGameManager: Không đọc được JSON Beatmap. Kiểm tra file JSON có mảng 'notes'.");
                return false;
            }

            sourceNotes = jsonData.notes;
        }
        else
        {
            sourceNotes = beatmap.notes;
        }

        if (sourceNotes == null || sourceNotes.Count == 0)
        {
            Debug.LogError("RhythmGameManager: Beatmap không có nốt nào. Hãy gán JSON chart hoặc thêm Notes thủ công.");
            return false;
        }

        // Tạo bản sao để việc random lane không sửa dữ liệu gốc trong Beatmap.
        List<RhythmNoteData> loadedNotes = new List<RhythmNoteData>(sourceNotes.Count);

        for (int i = 0; i < sourceNotes.Count; i++)
        {
            RhythmNoteData sourceNote = sourceNotes[i];

            if (sourceNote == null)
            {
                Debug.LogError($"RhythmGameManager: Note tại vị trí {i} bị null.");
                return false;
            }

            if (sourceNote.hitTime < 0f || sourceNote.hitTime > beatmap.musicClip.length)
            {
                Debug.LogError($"RhythmGameManager: Hit Time của note {i} phải nằm trong khoảng 0 đến {beatmap.musicClip.length:0.000} giây.");
                return false;
            }

            loadedNotes.Add(new RhythmNoteData
            {
                hitTime = sourceNote.hitTime,
                lane = Mathf.Clamp(sourceNote.lane, 0, LaneCount - 1)
            });
        }

        loadedNotes.Sort((a, b) => a.hitTime.CompareTo(b.hitTime));
        orderedNotes = loadedNotes;

        Debug.Log($"RhythmGameManager: Đã nạp {orderedNotes.Count} nốt cho bài nhạc dài {beatmap.musicClip.length:0.00} giây.");
        return true;
    }

    private void BeginRound()
    {
        audioSource.Stop();
        ClearActiveNotes();
        audioSource.clip = beatmap.musicClip;

        // Nạp lại chart ở mỗi lượt để giữ nguyên thời gian hitTime gốc,
        // sau đó chỉ random làn. Điều này cũng tạo chuỗi mới khi chơi lại.
        if (!LoadNotes())
        {
            gameStarted = false;
            gameEnded = true;
            SetMovementButtonsInteractable(false);
            ShowRestartButton();

            if (messageText != null)
                messageText.text = "Không thể tải dữ liệu nốt. Kiểm tra Console.";

            return;
        }

        RandomizeNoteLanes();

        currentLane = Mathf.Clamp(startingLane, 0, LaneCount - 1);
        score = 0;
        combo = 0;
        lives = MaxLives;
        nextNoteIndex = 0;
        startMessageShown = false;
        gameEnded = false;

        UpdatePlayerPosition();
        UpdateScoreUI();
        UpdateLivesUI();
        SetMovementButtonsInteractable(true);

        if (messageText != null)
            messageText.text = "Chuẩn bị...";

        if (restartButton != null)
            restartButton.gameObject.SetActive(false);

        songStartDspTime = AudioSettings.dspTime + Mathf.Max(0.1f, startDelay);
        audioSource.PlayScheduled(songStartDspTime);
        gameStarted = true;
    }

    private void RandomizeNoteLanes()
    {
        if (orderedNotes == null || orderedNotes.Count == 0)
            return;

        int roundNumber = ++randomGenerationCount;
        int seed = randomSeed == 0
            ? unchecked(System.Environment.TickCount ^ GetInstanceID() ^ (roundNumber * 7919))
            : unchecked(randomSeed + roundNumber * 7919);

        System.Random rng = new System.Random(seed);
        int previousLane = -1;
        int sameLaneCount = 0;
        float previousHitTime = 0f;

        for (int i = 0; i < orderedNotes.Count; i++)
        {
            RhythmNoteData note = orderedNotes[i];
            List<int> candidates = new List<int>(LaneCount);
            bool closeToPrevious = i > 0 &&
                note.hitTime - previousHitTime <= closeNoteGapThreshold;

            for (int lane = 0; lane < LaneCount; lane++)
            {
                bool repeatedTooMuch = lane == previousLane &&
                    sameLaneCount >= Mathf.Max(1, maxSameLaneInRow);

                bool jumpTooFar = closeToPrevious && previousLane >= 0 &&
                    Mathf.Abs(lane - previousLane) > maxLaneJumpForCloseNotes;

                if (!repeatedTooMuch && !jumpTooFar)
                    candidates.Add(lane);
            }

            // Safety fallback in case Inspector settings leave no valid lane.
            if (candidates.Count == 0)
            {
                for (int lane = 0; lane < LaneCount; lane++)
                {
                    if (lane != previousLane || sameLaneCount < Mathf.Max(1, maxSameLaneInRow))
                        candidates.Add(lane);
                }
            }

            int chosenLane = candidates[rng.Next(candidates.Count)];
            note.lane = chosenLane;

            if (chosenLane == previousLane)
                sameLaneCount++;
            else
                sameLaneCount = 1;

            previousLane = chosenLane;
            previousHitTime = note.hitTime;
        }

        Debug.Log($"RhythmGameManager: Đã random làn cho {orderedNotes.Count} nốt ở lượt {roundNumber}.");
    }

    private void Update()
    {
        if (!gameStarted || gameEnded)
            return;

        // Supports Unity Input System (New), including PC arrow keys.
        if (Keyboard.current != null)
        {
            if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
                MoveLeft();

            if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
                MoveRight();
        }

        float songTime = (float)(AudioSettings.dspTime - songStartDspTime);

        if (songTime >= 0f && !startMessageShown)
        {
            startMessageShown = true;
            if (messageText != null)
                messageText.text = "Bắt đầu!";
        }

        SpawnDueNotes(songTime);
        UpdateActiveNotes(songTime);

        if (gameEnded)
            return;

        // Continue until the full audio clip ends, even after the last note.
        if (songTime >= beatmap.musicClip.length &&
            nextNoteIndex >= orderedNotes.Count &&
            activeNotes.Count == 0)
        {
            WinGame();
        }
    }

    private void SpawnDueNotes(float songTime)
    {
        while (nextNoteIndex < orderedNotes.Count)
        {
            RhythmNoteData data = orderedNotes[nextNoteIndex];
            float spawnTime = data.hitTime - noteFallDuration;

            if (songTime < spawnTime)
                break;

            int lane = Mathf.Clamp(data.lane, 0, LaneCount - 1);
            RectTransform noteRect = Instantiate(notePrefab, laneArea, false);

            noteRect.anchorMin = new Vector2(0.5f, 0.5f);
            noteRect.anchorMax = new Vector2(0.5f, 0.5f);
            noteRect.pivot = new Vector2(0.5f, 0.5f);
            noteRect.localScale = Vector3.one;
            noteRect.anchoredPosition = new Vector2(GetLaneX(lane), GetSpawnY());
            noteRect.SetAsLastSibling();

            activeNotes.Add(new ActiveNote
            {
                rect = noteRect,
                lane = lane,
                hitTime = data.hitTime
            });

            nextNoteIndex++;
        }
    }

    private void UpdateActiveNotes(float songTime)
    {
        for (int i = activeNotes.Count - 1; i >= 0; i--)
        {
            ActiveNote note = activeNotes[i];

            if (note.rect == null)
            {
                activeNotes.RemoveAt(i);
                continue;
            }

            float spawnTime = note.hitTime - noteFallDuration;
            float progress = Mathf.Clamp01((songTime - spawnTime) / noteFallDuration);
            float yPosition = Mathf.Lerp(GetSpawnY(), hitLine.anchoredPosition.y, progress);
            note.rect.anchoredPosition = new Vector2(GetLaneX(note.lane), yPosition);

            if (songTime < note.hitTime)
                continue;

            if (currentLane == note.lane)
            {
                // Spawn square fragments before the note is destroyed.
                if (noteBreakEffect != null)
                    noteBreakEffect.Play(note.rect);

                score += pointsPerHit;
                combo++;
                if (messageText != null)
                    messageText.text = $"HIT! +{pointsPerHit}";
            }
            else
            {
                lives = Mathf.Max(0, lives - 1);
                combo = 0;
                UpdateLivesUI();

                if (lives <= 0)
                {
                    LoseGame(note);
                    return;
                }

                if (messageText != null)
                    messageText.text = $"MISS! Còn {lives} tim.";
            }

            UpdateScoreUI();
            Destroy(note.rect.gameObject);
            activeNotes.RemoveAt(i);
        }
    }

    public void MoveLeft()
    {
        if (!gameStarted || gameEnded)
            return;

        currentLane = Mathf.Max(0, currentLane - 1);
        UpdatePlayerPosition();
    }

    public void MoveRight()
    {
        if (!gameStarted || gameEnded)
            return;

        currentLane = Mathf.Min(LaneCount - 1, currentLane + 1);
        UpdatePlayerPosition();
    }

    public void RestartGame()
    {
        if (!isActiveAndEnabled)
            return;

        BeginRound();
    }

    private void UpdatePlayerPosition()
    {
        if (playerMarker == null || laneArea == null || hitLine == null)
            return;

        playerMarker.anchoredPosition = new Vector2(GetLaneX(currentLane), hitLine.anchoredPosition.y);
    }

    private float GetLaneX(int lane)
    {
        float laneWidth = laneArea.rect.width / LaneCount;
        return -laneArea.rect.width / 2f + laneWidth * (lane + 0.5f);
    }

    private float GetSpawnY()
    {
        return laneArea.rect.height / 2f - noteTopPadding;
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null)
            scoreText.text = $"Score: {score}";

        if (comboText != null)
            comboText.text = $"Combo: {combo}";
    }

    private void UpdateLivesUI()
    {
        if (heartImages == null)
            return;

        for (int i = 0; i < heartImages.Length; i++)
        {
            if (heartImages[i] == null)
                continue;

            heartImages[i].color = i < lives ? activeHeartColor : lostHeartColor;
        }
    }

    private void LoseGame(ActiveNote missedNote)
    {
        gameEnded = true;
        gameStarted = false;
        audioSource.Stop();
        combo = 0;
        UpdateScoreUI();
        UpdateLivesUI();
        SetMovementButtonsInteractable(false);
        ShowRestartButton();

        if (messageText != null)
            messageText.text = $"THUA! Bạn đã hết 3 tim. Nốt trượt ở làn {missedNote.lane + 1}.";

        ClearActiveNotes();
        Debug.Log($"RhythmGameManager: THUA ở nốt tại {missedNote.hitTime:0.000}s, làn {missedNote.lane + 1}. Hết 3 tim.");
    }

    private void WinGame()
    {
        gameEnded = true;
        gameStarted = false;
        SetMovementButtonsInteractable(false);
        ShowRestartButton();

        if (messageText != null)
            messageText.text = $"CHIẾN THẮNG! Hoàn thành bài nhạc. Điểm: {score}";

        Debug.Log($"RhythmGameManager: CHIẾN THẮNG! Tổng điểm: {score}.");
    }

    private void SetMovementButtonsInteractable(bool value)
    {
        if (leftButton != null)
            leftButton.interactable = value;
        if (rightButton != null)
            rightButton.interactable = value;
    }

    private void ShowRestartButton()
    {
        if (restartButton == null)
            return;

        restartButton.gameObject.SetActive(true);
        restartButton.interactable = true;
    }

    private void ClearActiveNotes()
    {
        for (int i = 0; i < activeNotes.Count; i++)
        {
            if (activeNotes[i] != null && activeNotes[i].rect != null)
                Destroy(activeNotes[i].rect.gameObject);
        }

        activeNotes.Clear();
    }

    private void OnDestroy()
    {
        if (leftButton != null)
            leftButton.onClick.RemoveListener(MoveLeft);

        if (rightButton != null)
            rightButton.onClick.RemoveListener(MoveRight);

        if (restartButton != null)
            restartButton.onClick.RemoveListener(RestartGame);
    }
}
