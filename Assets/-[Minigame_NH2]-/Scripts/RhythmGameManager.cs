using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

[RequireComponent(typeof(AudioSource))]
public class RhythmGameManager : MonoBehaviour
{
    

    [Header("Return To Farm")]
[SerializeField] private string farmSceneName = "NH2";
[SerializeField, Min(0f)] private float returnToFarmDelay = 2f;

private bool returnToFarmStarted = false;

    private const int LaneCount = 4;
    private const int MaxLives = 3;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private RhythmBeatmap beatmap;

    [Header("Note Hit Sounds")]
    [Tooltip("AudioSource riêng để phát tiếng nốt khi người chơi thu thập Note. Không dùng AudioSource nhạc nền.")]
    [SerializeField] private AudioSource noteAudioSource;
    [Tooltip("Âm thanh dự phòng nếu chưa gán âm thanh riêng cho từng làn.")]
    [SerializeField] private AudioClip defaultNoteHitClip;
    [Tooltip("Âm thanh cho từng làn: Element 0 = Lane 0, Element 1 = Lane 1, Element 2 = Lane 2, Element 3 = Lane 3. Có thể để trống và dùng Default Note Hit Clip.")]
    [SerializeField] private AudioClip[] laneNoteHitClips = new AudioClip[LaneCount];
    [Tooltip("Âm thanh Piano theo cao độ MIDI. Mỗi phần tử gồm MIDI Note Number và AudioClip tương ứng. Nếu không có clip đúng cao độ, game sẽ dùng âm thanh theo Lane hoặc Default Note Hit Clip.")]
    [SerializeField] private MidiNoteHitClip[] midiNoteHitClips = new MidiNoteHitClip[0];
    [SerializeField, Range(0f, 1f)] private float noteHitVolume = 0.8f;
    [SerializeField] private bool playNoteHitSounds = true;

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

    [Header("Song Progress")]
    [Tooltip("Không bắt buộc: Image nền/rãnh của thanh tiến độ. Có thể gán ảnh trắng hoặc sprite trang trí.")]
    [SerializeField] private Image songProgressBackgroundImage;
    [Tooltip("Image phần màu chạy theo tiến độ. Trong code sẽ tự đặt Image Type = Filled, Method = Horizontal, Origin = Left.")]
    [SerializeField] private Image songProgressFillImage;
    [Tooltip("Không bắt buộc: Text hiển thị phần trăm bài nhạc đã phát.")]
    [SerializeField] private TMP_Text songProgressText;

    [Header("Start Prompt & Countdown")]
    [Tooltip("Button phủ toàn màn hình, bấm vào để bắt đầu countdown.")]
    [SerializeField] private Button startPromptButton;
    [Tooltip("Text bên trong Start Prompt Button: Nhấn vào màn hình để tiếp tục.")]
    [SerializeField] private TMP_Text startPromptText;
    [Tooltip("Text hiển thị Ready, 3, 2, 1, GO!.")]
    [SerializeField] private TMP_Text countdownText;
    [SerializeField, Min(0.1f)] private float readyDuration = 0.5f;
    [SerializeField, Min(0.1f)] private float countdownNumberDuration = 1f;
    [SerializeField, Min(0.1f)] private float goDisplayDuration = 0.3f;
    [Tooltip("Cho phép di chuyển làn trong lúc đếm ngược để chuẩn bị cho những note đầu tiên.")]
    [SerializeField] private bool allowMovementDuringCountdown = true;

    [Header("Lives UI")]
    [Tooltip("Gán 3 Image theo thứ tự từ trái sang phải: Heart 1, Heart 2, Heart 3.")]
    [SerializeField] private Image[] heartImages = new Image[3];
    [SerializeField] private Color activeHeartColor = new Color(1f, 0.18f, 0.28f, 1f);
    [SerializeField] private Color lostHeartColor = new Color(0.35f, 0.35f, 0.35f, 0.45f);

    [Header("Gameplay")]
    [Tooltip("Thời gian tham chiếu để tính tốc độ rơi. Note sẽ bắt đầu ngoài mép trên rồi rơi vào vùng chơi.")]
    [SerializeField, Min(0.1f)] private float noteFallDuration = 1.5f;
    [SerializeField, Min(0f)] private float noteTopPadding = 80f;
    [Tooltip("Khoảng cách phía trên mép Lane Area mà note bắt đầu rơi. Giá trị lớn hơn làm note xuất hiện sớm hơn nhưng nằm ngoài màn hình lâu hơn.")]
    [SerializeField, Min(0f)] private float noteSpawnPaddingAboveTop = 24f;
    [SerializeField, Range(0, 3)] private int startingLane = 1;
    [SerializeField, Min(1)] private int pointsPerHit = 100;

    [Header("Player Marker Movement")]
    [Tooltip("Thời gian làm mượt khi PlayerMarker chuyển sang lane mới. Giá trị nhỏ sẽ phản hồi nhanh hơn.")]
    [SerializeField, Min(0.01f)] private float playerMarkerSmoothTime = 0.08f;
    [Tooltip("Tốc độ di chuyển tối đa của PlayerMarker theo đơn vị UI mỗi giây.")]
    [SerializeField, Min(1f)] private float playerMarkerMaxSpeed = 3000f;

    [Header("Player Pickup")]
    [Tooltip("Đặt PlayerMarker cao hơn HitLine để bắt note trước khi note tới vạch. Đơn vị UI.")]
    [SerializeField, Min(0f)] private float playerMarkerOffsetAboveHitLine = 30f;
    [Tooltip("Nới rộng vùng bắt note quanh PlayerMarker theo pixel màn hình (X/Y). Tăng nhẹ để dễ chơi hơn.")]
    [SerializeField] private Vector2 playerPickupPadding = new Vector2(8f, 8f);

    [Header("Note Hit Effect")]
    [Tooltip("Gán component NoteBreakEffectUI để tạo hiệu ứng mảnh vuông khi bắt đúng note.")]
    [SerializeField] private NoteBreakEffectUI noteBreakEffect;

    [Header("Long Notes")]
    [Tooltip("Thời lượng mặc định dùng nếu một long note không có duration hợp lệ trong JSON.")]
    [SerializeField, Min(0.1f)] private float longNoteDefaultDuration = 1.25f;
    [Tooltip("Cứ mỗi khoảng thời gian này, long note cộng thêm một lần điểm ngẫu nhiên.")]
    [SerializeField, Min(0.05f)] private float longNoteScoreInterval = 0.25f;
    [SerializeField, Min(0)] private int longNoteMinPointsPerTick = 30;
    [SerializeField, Min(0)] private int longNoteMaxPointsPerTick = 55;
    [Tooltip("Khoảng thời gian giữa các đợt hiệu ứng mảnh vuông khi đang ăn long note.")]
    [SerializeField, Min(0.03f)] private float longNoteEffectInterval = 0.12f;
    [Tooltip("Màu giúp phân biệt long note với note thường.")]
    [SerializeField] private Color longNoteColor = new Color(0.35f, 0.9f, 1f, 1f);
    [Header("Random Lane Pattern")]
    [Tooltip("Bật để giữ cách random làn như trước. Tắt nếu lane trong Beatmap JSON đã được sắp theo cao độ/giai điệu và cần giữ nguyên.")]
    [SerializeField] private bool randomizeNoteLanesEachRound = false;
    [Tooltip("Không thay đổi hitTime trong JSON; chỉ xáo trộn làn mỗi lượt khi Randomize Note Lanes Each Round được bật.")]
    [SerializeField, Min(1)] private int maxSameLaneInRow = 2;
    [Tooltip("0 = mẫu mới ngẫu nhiên mỗi lượt. Số khác 0 = chuỗi có thể tái tạo để kiểm thử.")]
    [SerializeField] private int randomSeed = 0;
    [Tooltip("Nếu hai nốt cách nhau không quá khoảng này, làn tiếp theo chỉ lệch tối đa số làn cho phép.")]
    [SerializeField, Min(0f)] private float closeNoteGapThreshold = 0.55f;
    [SerializeField, Range(1, 3)] private int maxLaneJumpForCloseNotes = 1;

    [System.Serializable]
    private class MidiNoteHitClip
    {
        [Range(0, 127)] public int midiNote = 60;
        public AudioClip audioClip;
    }

    private class ActiveNote
    {
        public RectTransform rect;
        public int lane;
        public int midiNote;
        public string noteName;
        public float hitTime;
        public bool isLongNote;
        public float duration;
        public float spawnTime;
        public float spawnY;
        public float fallDuration;
        public bool isCollected;
        public float collectionStartTime;
        public float collectionEndTime;
        public float collectionContactY;
        public float collectionStartHeight;
        public float nextScoreTickTime;
        public float nextEffectTime;
    }

    private readonly List<ActiveNote> activeNotes = new List<ActiveNote>();
    private List<RhythmNoteData> orderedNotes = new List<RhythmNoteData>();

    // Reused corner arrays avoid allocating new arrays every frame during overlap checks.
    private readonly Vector3[] noteBoundsCorners = new Vector3[4];
    private readonly Vector3[] playerBoundsCorners = new Vector3[4];

    private int currentLane;
    private Vector2 playerMarkerTargetPosition;
    private Vector2 playerMarkerVelocity;
    private bool playerMarkerInitialized;
    private int score;
    private int combo;
    private int lives = MaxLives;
    private int nextNoteIndex;
    private int randomGenerationCount;

    private double songStartDspTime;
    private bool gameStarted;
    private bool gameEnded;
    private bool startMessageShown;
    private bool countdownRunning;
    private bool waitingForStartTap;
    private Coroutine countdownCoroutine;

    // Runtime fallback sprite keeps the Image Fill visible even before a custom sprite is assigned.
    // You can replace the sprite later in the Inspector without changing the progress logic.
    private Sprite runtimeProgressFallbackSprite;

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (noteBreakEffect == null)
            noteBreakEffect = GetComponent<NoteBreakEffectUI>();

        // Tạo AudioSource riêng cho tiếng Note nếu Inspector chưa gán.
        // AudioSource này không thay thế hoặc chỉnh sửa AudioSource nhạc nền.
        if (noteAudioSource == null)
            noteAudioSource = gameObject.AddComponent<AudioSource>();

        if (noteAudioSource != null)
        {
            noteAudioSource.playOnAwake = false;
            noteAudioSource.loop = false;
            noteAudioSource.spatialBlend = 0f;
            noteAudioSource.dopplerLevel = 0f;
            noteAudioSource.volume = 1f;
        }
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

        InitializeSongProgressImages();
        UpdateSongProgressText(0f);

        leftButton.onClick.AddListener(MoveLeft);
        rightButton.onClick.AddListener(MoveRight);
        restartButton.onClick.AddListener(RestartGame);
        startPromptButton.onClick.AddListener(OnStartPromptClicked);

        BeginRound();
    }

    private void InitializeSongProgressImages()
    {
        if (songProgressBackgroundImage != null)
            songProgressBackgroundImage.raycastTarget = false;

        if (songProgressFillImage == null)
        {
            Debug.LogWarning(
                "RhythmGameManager: Chưa gán Song Progress Fill Image. " +
                "Hãy kéo component Image của SongProgressFill vào Inspector."
            );
            return;
        }

        // Keep the Image active; Fill Amount = 0 hides only the filled portion.
        songProgressFillImage.gameObject.SetActive(true);
        songProgressFillImage.enabled = true;
        songProgressFillImage.raycastTarget = false;

        // Image.Type.Filled needs a Sprite. If none is assigned yet, use a plain white
        // runtime sprite so the bar is visible now; replace it with your artwork later.
        if (songProgressFillImage.sprite == null)
        {
            Texture2D whiteTexture = Texture2D.whiteTexture;
            runtimeProgressFallbackSprite = Sprite.Create(
                whiteTexture,
                new Rect(0f, 0f, whiteTexture.width, whiteTexture.height),
                new Vector2(0.5f, 0.5f),
                100f
            );
            runtimeProgressFallbackSprite.name = "Runtime_SongProgressFill_White";
            songProgressFillImage.sprite = runtimeProgressFallbackSprite;
        }

        songProgressFillImage.type = Image.Type.Filled;
        songProgressFillImage.fillMethod = Image.FillMethod.Horizontal;
        songProgressFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        songProgressFillImage.fillClockwise = true;
        songProgressFillImage.fillAmount = 0f;

        // An alpha of zero would make the Image invisible even if Fill Amount updates.
        Color fillColor = songProgressFillImage.color;
        if (fillColor.a <= 0.001f)
        {
            fillColor.a = 1f;
            songProgressFillImage.color = fillColor;
        }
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

        if (startPromptButton == null || startPromptText == null || countdownText == null)
        {
            Debug.LogError("RhythmGameManager: Hãy gán Start Prompt Button, Start Prompt Text và Countdown Text.");
            return false;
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
                lane = Mathf.Clamp(sourceNote.lane, 0, LaneCount - 1),
                midiNote = Mathf.Clamp(sourceNote.midiNote, 0, 127),
                noteName = sourceNote.noteName,
                isLongNote = sourceNote.isLongNote,
                duration = sourceNote.duration > 0f
                    ? sourceNote.duration
                    : longNoteDefaultDuration
            });
        }

        loadedNotes.Sort((a, b) => a.hitTime.CompareTo(b.hitTime));
        orderedNotes = loadedNotes;

        Debug.Log($"RhythmGameManager: Đã nạp {orderedNotes.Count} nốt (có dữ liệu cao độ MIDI) cho bài nhạc dài {beatmap.musicClip.length:0.00} giây.");
        return true;
    }

    private void BeginRound()
    {
        if (countdownCoroutine != null)
        {
            StopCoroutine(countdownCoroutine);
            countdownCoroutine = null;
        }

        audioSource.Stop();
        if (noteAudioSource != null)
            noteAudioSource.Stop();
        ClearActiveNotes();
        audioSource.clip = beatmap.musicClip;

        countdownRunning = false;
        waitingForStartTap = true;
        gameStarted = false;
        gameEnded = false;

        // Reload the original chart each round, then randomize only the lanes.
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

        // Giữ nguyên hành vi random làn hiện tại nếu tùy chọn được bật.
        // Khi muốn các làn đại diện cho cao độ cố định trong giai điệu, tắt tùy chọn này.
        if (randomizeNoteLanesEachRound)
            RandomizeNoteLanes();

        currentLane = Mathf.Clamp(startingLane, 0, LaneCount - 1);
        score = 0;
        combo = 0;
        lives = MaxLives;
        nextNoteIndex = 0;
        startMessageShown = false;
        SetSongProgress(0f);

        UpdatePlayerPosition(true);
        UpdateScoreUI();
        UpdateLivesUI();
        SetMovementButtonsInteractable(false);

        if (messageText != null)
            messageText.text = string.Empty;

        if (restartButton != null)
            restartButton.gameObject.SetActive(false);

        // Initial state: wait for a tap/click. No music has been scheduled yet.
        startPromptButton.gameObject.SetActive(true);
        startPromptButton.interactable = true;
        startPromptText.text = "Nhấn vào màn hình để tiếp tục";

        countdownText.text = string.Empty;
        countdownText.gameObject.SetActive(false);
    }

    private void OnStartPromptClicked()
    {
        if (!waitingForStartTap)
            return;

        if (countdownRunning || gameStarted || gameEnded)
            return;

        waitingForStartTap = false;
        startPromptButton.interactable = false;
        startPromptButton.gameObject.SetActive(false);
        countdownCoroutine = StartCoroutine(StartCountdownRoutine());
    }

    private IEnumerator StartCountdownRoutine()
    {
        countdownRunning = true;
        SetMovementButtonsInteractable(allowMovementDuringCountdown);

        if (countdownText != null)
        {
            countdownText.gameObject.SetActive(true);
            countdownText.text = "Ready";
        }

        // Schedule the song against DSP time so the chart stays synchronized.
        // Notes can begin falling behind the countdown when their hitTime requires a lead-in.
        double now = AudioSettings.dspTime;
        double readyEnd = now + readyDuration;
        double threeEnd = readyEnd + countdownNumberDuration;
        double twoEnd = threeEnd + countdownNumberDuration;
        double oneEnd = twoEnd + countdownNumberDuration;
        songStartDspTime = oneEnd + goDisplayDuration;

        audioSource.Stop();
        audioSource.time = 0f;
        audioSource.PlayScheduled(songStartDspTime);

        while (AudioSettings.dspTime < readyEnd)
            yield return null;

        countdownText.text = "3";
        while (AudioSettings.dspTime < threeEnd)
            yield return null;

        countdownText.text = "2";
        while (AudioSettings.dspTime < twoEnd)
            yield return null;

        countdownText.text = "1";
        while (AudioSettings.dspTime < oneEnd)
            yield return null;

        countdownText.text = "GO!";
        while (AudioSettings.dspTime < songStartDspTime)
            yield return null;

        countdownText.gameObject.SetActive(false);
        countdownRunning = false;
        gameStarted = true;
        SetMovementButtonsInteractable(true);
        countdownCoroutine = null;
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
        if ((!gameStarted && !countdownRunning) || gameEnded)
            return;

        UpdatePlayerMarkerMovement();

        // Let the player prepare the lane during countdown if that option is enabled.
        bool canMoveNow = gameStarted || (countdownRunning && allowMovementDuringCountdown);
        if (canMoveNow && Keyboard.current != null)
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

        // If UpdateActiveNotes caused a loss, return before changing progress.
        // This makes the progress bar freeze at the exact value from the last live frame.
        if (gameEnded)
            return;

        if (gameStarted)
            UpdateSongProgress(songTime);

        // Continue until the full audio clip ends, even after the last note.
        if (songTime >= beatmap.musicClip.length &&
    nextNoteIndex >= orderedNotes.Count &&
    activeNotes.Count == 0)
{
    gameEnded = true;

    if (messageText != null)
    {
        messageText.text = "Cầu nắng thành công!";
    }

    StartCoroutine(ReturnToFarmAfterWin());
}
    }

    private void SpawnDueNotes(float songTime)
    {
        while (nextNoteIndex < orderedNotes.Count)
        {
            RhythmNoteData data = orderedNotes[nextNoteIndex];
            int lane = Mathf.Clamp(data.lane, 0, LaneCount - 1);
            bool isLongNote = data.isLongNote;
            float duration = Mathf.Max(0.1f, data.duration > 0f
                ? data.duration
                : longNoteDefaultDuration);

            // Keep the same visual fall speed as the previous setup, but calculate
            // each note's spawn point above the playfield and its true travel time.
            float fallSpeed = GetNoteFallSpeed();
            float laneTopY = laneArea.rect.height * 0.5f;

            // Compute the spawn schedule before instantiating, so the first not-yet-due
            // note does not create/destroy a temporary GameObject every frame.
            float normalNoteHalfHeight = notePrefab.rect.height * 0.5f;
            float spawnY = isLongNote
                ? laneTopY + noteSpawnPaddingAboveTop
                : laneTopY + noteSpawnPaddingAboveTop + normalNoteHalfHeight;

            float travelDistance = Mathf.Max(0.1f, spawnY - hitLine.anchoredPosition.y);
            float travelDuration = travelDistance / fallSpeed;
            float spawnTime = data.hitTime - travelDuration;

            if (songTime < spawnTime)
                break;

            RectTransform noteRect = Instantiate(notePrefab, laneArea, false);
            noteRect.anchorMin = new Vector2(0.5f, 0.5f);
            noteRect.anchorMax = new Vector2(0.5f, 0.5f);
            noteRect.pivot = isLongNote
                ? new Vector2(0.5f, 0f)  // Long-note head is the lower/leading edge.
                : new Vector2(0.5f, 0.5f);
            noteRect.localScale = Vector3.one;
            noteRect.sizeDelta = notePrefab.sizeDelta;

            if (isLongNote)
            {
                // The long-note body length equals the distance travelled during its hold duration.
                float bodyHeight = Mathf.Max(20f, fallSpeed * duration);
                noteRect.sizeDelta = new Vector2(noteRect.sizeDelta.x, bodyHeight);

                Image noteImage = noteRect.GetComponent<Image>();
                if (noteImage == null)
                    noteImage = noteRect.GetComponentInChildren<Image>();
                if (noteImage != null)
                    noteImage.color = longNoteColor;
            }

            // Lane Area's RectMask2D clips the note above the playfield as it enters.
            noteRect.anchoredPosition = new Vector2(GetLaneX(lane), spawnY);
            noteRect.SetAsLastSibling();

            activeNotes.Add(new ActiveNote
            {
                rect = noteRect,
                lane = lane,
                midiNote = data.midiNote,
                noteName = data.noteName,
                hitTime = data.hitTime,
                isLongNote = isLongNote,
                duration = duration,
                spawnTime = spawnTime,
                spawnY = spawnY,
                fallDuration = travelDuration,
                isCollected = false,
                collectionStartTime = 0f,
                collectionEndTime = 0f,
                collectionContactY = 0f,
                collectionStartHeight = 0f,
                nextScoreTickTime = 0f,
                nextEffectTime = 0f
            });

            nextNoteIndex++;
        }
    }

    private float GetNoteFallSpeed()
    {
        // noteFallDuration remains the reference duration from the old inset spawn point.
        // The actual travel takes longer because notes now start above the visible playfield.
        float referenceDistance = Mathf.Abs(GetSpawnY() - hitLine.anchoredPosition.y);
        return Mathf.Max(1f, referenceDistance / Mathf.Max(0.1f, noteFallDuration));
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

            // Once collected, keep the leading/lower edge fixed at the exact contact point
            // on PlayerMarker. Shrinking the RectTransform height then moves only the trailing
            // top edge toward PlayerMarker, so the hold note stays visibly attached until empty.
            if (note.isCollected)
            {
                // A long note must be held in its original lane until fully consumed.
                // If the player changes lanes before completion, count it as a miss:
                // remove one life, reset combo, stop score/effect ticks, and destroy the note.
                // If the hold had already finished this frame, do not penalize the player.
                if (currentLane != note.lane &&
                    songTime < note.collectionEndTime)
                {
                    lives = Mathf.Max(0, lives - 1);
                    combo = 0;
                    UpdateLivesUI();
                    UpdateScoreUI();

                    if (noteBreakEffect != null)
                        noteBreakEffect.PlayLongNoteTick(
                            note.rect,
                            GetLongNoteEffectPosition(note)
                        );

                    if (lives <= 0)
                    {
                        LoseGame(note);
                        return;
                    }

                    if (messageText != null)
                        messageText.text = $"MISS! Rời lane khi đang giữ note dài. Còn {lives} tim.";

                    Destroy(note.rect.gameObject);
                    activeNotes.RemoveAt(i);
                    continue;
                }

                float duration = Mathf.Max(0.1f, note.duration);
                float elapsed = Mathf.Clamp(songTime - note.collectionStartTime, 0f, duration);
                float remainingProgress = 1f - Mathf.Clamp01(elapsed / duration);

                float remainingHeight = note.collectionStartHeight * remainingProgress;

                // Long-note RectTransform uses pivot (0.5, 0), so anchoredPosition.y
                // is its lower/leading edge. Freeze that edge at the actual pickup point
                // and shrink the height. This keeps the note touching PlayerMarker during
                // the whole hold instead of letting the lower edge retreat into its center.
                note.rect.anchoredPosition = new Vector2(
                    GetLaneX(note.lane),
                    note.collectionContactY
                );
                note.rect.sizeDelta = new Vector2(
                    note.rect.sizeDelta.x,
                    remainingHeight
                );

                if (songTime >= note.collectionEndTime)
                {
                    // Final small burst at the pickup point, then remove the note.
                    if (noteBreakEffect != null)
                        noteBreakEffect.PlayLongNoteTick(note.rect, GetLongNoteEffectPosition(note));

                    Destroy(note.rect.gameObject);
                    activeNotes.RemoveAt(i);
                    continue;
                }

                bool scoreChanged = false;
                float scoreInterval = Mathf.Max(0.05f, longNoteScoreInterval);
                int minPoints = Mathf.Min(longNoteMinPointsPerTick, longNoteMaxPointsPerTick);
                int maxPointsExclusive = Mathf.Max(longNoteMinPointsPerTick, longNoteMaxPointsPerTick) + 1;

                // Score is awarded in variable ticks for the duration of the hold.
                while (songTime >= note.nextScoreTickTime &&
                       note.nextScoreTickTime < note.collectionEndTime)
                {
                    int earned = Random.Range(minPoints, maxPointsExclusive);
                    score += earned;
                    scoreChanged = true;
                    if (messageText != null)
                        messageText.text = $"LONG NOTE! +{earned}";

                    note.nextScoreTickTime += scoreInterval;
                }

                if (scoreChanged)
                    UpdateScoreUI();

                // Repeated small bursts follow the moving consume edge of the long note.
                if (noteBreakEffect != null && songTime >= note.nextEffectTime)
                {
                    noteBreakEffect.PlayLongNoteTick(note.rect, GetLongNoteEffectPosition(note));
                    note.nextEffectTime = songTime + Mathf.Max(0.03f, longNoteEffectInterval);
                }

                continue;
            }

            // Fall smoothly from above the lane area's top edge to the HitLine.
            // Long-note head uses its lower pivot edge; normal notes use their center.
            float progress = Mathf.Clamp01(
                (songTime - note.spawnTime) / Mathf.Max(0.01f, note.fallDuration)
            );
            float yPosition = Mathf.Lerp(note.spawnY, hitLine.anchoredPosition.y, progress);
            note.rect.anchoredPosition = new Vector2(GetLaneX(note.lane), yPosition);

            // Normal notes can be picked up by rectangle overlap. For long notes,
            // only the leading/head edge can start pickup; the body passing through
            // PlayerMarker must not trigger early collection.
            bool touchingPlayer = note.isLongNote
                ? IsLongNoteHeadTouchingPlayer(note.rect)
                : IsNoteTouchingPlayer(note.rect);

            if (touchingPlayer)
            {
                if (note.isLongNote)
                {
                    // Phát một nốt âm thanh khi người chơi bắt đầu giữ Long Note.
                    PlayNoteHitSound(note.midiNote, note.lane);

                    note.isCollected = true;
                    note.collectionStartTime = songTime;
                    note.collectionEndTime = songTime + note.duration;
                    note.collectionStartHeight = note.rect.sizeDelta.y;

                    // Store the actual lower-edge contact point from the frame in which
                    // the long-note head first touched PlayerMarker. The long-note pivot is
                    // (0.5, 0), so anchoredPosition.y is that leading edge. Keep it fixed
                    // during collection; do not use PlayerMarker's center or note's top edge.
                    note.collectionContactY = note.rect.anchoredPosition.y;
                    note.rect.anchoredPosition = new Vector2(
                        GetLaneX(note.lane),
                        note.collectionContactY
                    );

                    note.nextScoreTickTime = songTime; // First variable score tick happens on pickup.
                    note.nextEffectTime = songTime;
                    combo++;
                    UpdateLongNoteScoreTick(note, songTime);
                    UpdateScoreUI();

                    if (messageText != null)
                        messageText.text = "LONG NOTE! Tiếp tục ăn note...";

                    continue;
                }

                // Chỉ phát âm thanh khi Note được thu thập thành công.
                PlayNoteHitSound(note.midiNote, note.lane);

                if (noteBreakEffect != null)
                    noteBreakEffect.Play(note.rect);

                score += pointsPerHit;
                combo++;
                UpdateScoreUI();

                if (messageText != null)
                    messageText.text = $"HIT! +{pointsPerHit}";

                Destroy(note.rect.gameObject);
                activeNotes.RemoveAt(i);
                continue;
            }

            // If its leading edge reaches the HitLine without pickup, it is missed.
            if (songTime < note.hitTime)
                continue;

            lives = Mathf.Max(0, lives - 1);
            combo = 0;
            UpdateLivesUI();
            UpdateScoreUI();

            if (lives <= 0)
            {
                LoseGame(note);
                return;
            }

            if (messageText != null)
                messageText.text = $"MISS! Còn {lives} tim.";

            Destroy(note.rect.gameObject);
            activeNotes.RemoveAt(i);
        }
    }

    private void PlayNoteHitSound(int midiNote, int lane)
    {
        if (!playNoteHitSounds || noteAudioSource == null)
            return;

        AudioClip clipToPlay = null;

        // Ưu tiên cao nhất: âm thanh đúng cao độ MIDI của Note.
        if (midiNoteHitClips != null)
        {
            for (int i = 0; i < midiNoteHitClips.Length; i++)
            {
                MidiNoteHitClip entry = midiNoteHitClips[i];
                if (entry != null && entry.audioClip != null && entry.midiNote == midiNote)
                {
                    clipToPlay = entry.audioClip;
                    break;
                }
            }
        }

        // Nếu chưa có clip đúng cao độ, dùng âm thanh riêng của Lane như hệ thống cũ.
        if (clipToPlay == null &&
            laneNoteHitClips != null &&
            lane >= 0 &&
            lane < laneNoteHitClips.Length)
        {
            clipToPlay = laneNoteHitClips[lane];
        }

        // Cuối cùng mới dùng âm thanh dự phòng.
        if (clipToPlay == null)
            clipToPlay = defaultNoteHitClip;

        if (clipToPlay == null)
            return;

        noteAudioSource.PlayOneShot(
            clipToPlay,
            Mathf.Clamp01(noteHitVolume)
        );
    }

    private void UpdateLongNoteScoreTick(ActiveNote note, float songTime)
    {
        int minPoints = Mathf.Min(longNoteMinPointsPerTick, longNoteMaxPointsPerTick);
        int maxPointsExclusive = Mathf.Max(longNoteMinPointsPerTick, longNoteMaxPointsPerTick) + 1;
        int earned = Random.Range(minPoints, maxPointsExclusive);
        score += earned;
        note.nextScoreTickTime = songTime + Mathf.Max(0.05f, longNoteScoreInterval);

        if (noteBreakEffect != null)
            noteBreakEffect.PlayLongNoteTick(note.rect, GetLongNoteEffectPosition(note));

        note.nextEffectTime = songTime + Mathf.Max(0.03f, longNoteEffectInterval);

        if (messageText != null)
            messageText.text = $"LONG NOTE! +{earned}";
    }

    private Vector2 GetLongNoteEffectPosition(ActiveNote note)
    {
        // The long-note RectTransform's pivot is at its lower edge. That edge is fixed
        // at the original PlayerMarker contact point throughout the hold, so continuous
        // bursts stay at the point where the player is consuming the note.
        if (note != null && note.rect != null)
        {
            return new Vector2(GetLaneX(note.lane), note.rect.anchoredPosition.y);
        }

        return new Vector2(
            note != null ? GetLaneX(note.lane) : 0f,
            playerMarker != null
                ? playerMarker.anchoredPosition.y
                : hitLine.anchoredPosition.y + playerMarkerOffsetAboveHitLine
        );
    }

    /// <summary>
    /// For a long note, only its leading/lower edge can initiate collection.
    /// Because long-note RectTransforms use pivot (0.5, 0), the lower-center point
    /// is the head that arrives at PlayerMarker first. Checking the whole rectangle
    /// would start collection as soon as the long body overlaps the marker.
    /// </summary>
    private bool IsLongNoteHeadTouchingPlayer(RectTransform noteRect)
    {
        if (noteRect == null || playerMarker == null)
            return false;

        Rect playerBounds = GetScreenBounds(playerMarker, playerBoundsCorners);
        playerBounds.xMin -= Mathf.Max(0f, playerPickupPadding.x);
        playerBounds.xMax += Mathf.Max(0f, playerPickupPadding.x);
        playerBounds.yMin -= Mathf.Max(0f, playerPickupPadding.y);
        playerBounds.yMax += Mathf.Max(0f, playerPickupPadding.y);

        noteRect.GetWorldCorners(noteBoundsCorners);
        Vector3 headWorld = (noteBoundsCorners[0] + noteBoundsCorners[3]) * 0.5f;

        Canvas canvas = noteRect.GetComponentInParent<Canvas>();
        Camera uiCamera = null;
        if (canvas != null)
        {
            Canvas rootCanvas = canvas.rootCanvas;
            if (rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                uiCamera = rootCanvas.worldCamera != null
                    ? rootCanvas.worldCamera
                    : Camera.main;
            }
        }
        else
        {
            uiCamera = Camera.main;
        }

        Vector2 headScreen = RectTransformUtility.WorldToScreenPoint(uiCamera, headWorld);

        // Only trigger when the head itself enters the PlayerMarker's bounds.
        // It must be inside the vertical bounds, not merely the body overlap.
        return headScreen.x >= playerBounds.xMin &&
               headScreen.x <= playerBounds.xMax &&
               headScreen.y >= playerBounds.yMin &&
               headScreen.y <= playerBounds.yMax;
    }

    /// <summary>
    /// Returns true when the note's on-screen rectangle overlaps PlayerMarker's pickup area.
    /// Padding is applied around PlayerMarker to make collection a little more forgiving.
    /// </summary>
    private bool IsNoteTouchingPlayer(RectTransform noteRect)
    {
        if (noteRect == null || playerMarker == null)
            return false;

        Rect noteBounds = GetScreenBounds(noteRect, noteBoundsCorners);
        Rect playerBounds = GetScreenBounds(playerMarker, playerBoundsCorners);

        playerBounds.xMin -= Mathf.Max(0f, playerPickupPadding.x);
        playerBounds.xMax += Mathf.Max(0f, playerPickupPadding.x);
        playerBounds.yMin -= Mathf.Max(0f, playerPickupPadding.y);
        playerBounds.yMax += Mathf.Max(0f, playerPickupPadding.y);

        return playerBounds.Overlaps(noteBounds, true);
    }

    private Rect GetScreenBounds(RectTransform rectTransform, Vector3[] corners)
    {
        rectTransform.GetWorldCorners(corners);

        Canvas canvas = rectTransform.GetComponentInParent<Canvas>();
        Camera uiCamera = null;

        if (canvas != null)
        {
            Canvas rootCanvas = canvas.rootCanvas;
            if (rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                uiCamera = rootCanvas.worldCamera != null
                    ? rootCanvas.worldCamera
                    : Camera.main;
        }
        else
        {
            uiCamera = Camera.main;
        }

        Vector2 first = RectTransformUtility.WorldToScreenPoint(uiCamera, corners[0]);
        float minX = first.x;
        float maxX = first.x;
        float minY = first.y;
        float maxY = first.y;

        for (int i = 1; i < corners.Length; i++)
        {
            Vector2 point = RectTransformUtility.WorldToScreenPoint(uiCamera, corners[i]);
            minX = Mathf.Min(minX, point.x);
            maxX = Mathf.Max(maxX, point.x);
            minY = Mathf.Min(minY, point.y);
            maxY = Mathf.Max(maxY, point.y);
        }

        return Rect.MinMaxRect(minX, minY, maxX, maxY);
    }

    public void MoveLeft()
    {
        if ((!gameStarted && !(countdownRunning && allowMovementDuringCountdown)) || gameEnded)
            return;

        currentLane = Mathf.Max(0, currentLane - 1);
        UpdatePlayerPosition();
    }

    public void MoveRight()
    {
        if ((!gameStarted && !(countdownRunning && allowMovementDuringCountdown)) || gameEnded)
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

    private void UpdatePlayerPosition(bool snapImmediately = false)
    {
        if (playerMarker == null || laneArea == null || hitLine == null)
            return;

        playerMarkerTargetPosition = new Vector2(
            GetLaneX(currentLane),
            hitLine.anchoredPosition.y + playerMarkerOffsetAboveHitLine
        );

        // Place the marker immediately on the starting lane when a round begins.
        if (snapImmediately || !playerMarkerInitialized)
        {
            playerMarker.anchoredPosition = playerMarkerTargetPosition;
            playerMarkerVelocity = Vector2.zero;
            playerMarkerInitialized = true;
        }
    }

    private void UpdatePlayerMarkerMovement()
    {
        if (playerMarker == null || !playerMarkerInitialized)
            return;

        playerMarker.anchoredPosition = Vector2.SmoothDamp(
            playerMarker.anchoredPosition,
            playerMarkerTargetPosition,
            ref playerMarkerVelocity,
            playerMarkerSmoothTime,
            playerMarkerMaxSpeed,
            Time.unscaledDeltaTime
        );

        // Snap to the exact target when the remaining distance is negligible.
        if ((playerMarker.anchoredPosition - playerMarkerTargetPosition).sqrMagnitude < 0.01f)
        {
            playerMarker.anchoredPosition = playerMarkerTargetPosition;
            playerMarkerVelocity = Vector2.zero;
        }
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

    private void UpdateSongProgress(float songTime)
    {
        if (beatmap == null || beatmap.musicClip == null)
            return;

        float clipLength = beatmap.musicClip.length;
        float progress = clipLength > 0f
            ? Mathf.Clamp01(songTime / clipLength)
            : 0f;

        SetSongProgress(progress);
    }

    private void SetSongProgress(float progress)
    {
        progress = Mathf.Clamp01(progress);

        if (songProgressFillImage != null)
        {
            // Reassert Filled settings in case the Image was changed in the Inspector at runtime.
            if (songProgressFillImage.type != Image.Type.Filled)
                songProgressFillImage.type = Image.Type.Filled;
            if (songProgressFillImage.fillMethod != Image.FillMethod.Horizontal)
                songProgressFillImage.fillMethod = Image.FillMethod.Horizontal;
            if (songProgressFillImage.fillOrigin != (int)Image.OriginHorizontal.Left)
                songProgressFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;

            songProgressFillImage.fillAmount = progress;
        }

        UpdateSongProgressText(progress);
    }

    private void UpdateSongProgressText(float progress)
    {
        if (songProgressText != null)
            songProgressText.text = $"{Mathf.RoundToInt(Mathf.Clamp01(progress) * 100f)}%";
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
        countdownRunning = false;
        audioSource.Stop();
        if (noteAudioSource != null)
            noteAudioSource.Stop();
        if (countdownText != null)
            countdownText.gameObject.SetActive(false);
        if (startPromptButton != null)
            startPromptButton.gameObject.SetActive(false);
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
        countdownRunning = false;
        SetSongProgress(1f);
        if (countdownText != null)
            countdownText.gameObject.SetActive(false);
        if (startPromptButton != null)
            startPromptButton.gameObject.SetActive(false);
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

        if (startPromptButton != null)
            startPromptButton.onClick.RemoveListener(OnStartPromptClicked);

        if (countdownCoroutine != null)
            StopCoroutine(countdownCoroutine);

        if (runtimeProgressFallbackSprite != null)
            Destroy(runtimeProgressFallbackSprite);
    }

    private IEnumerator ReturnToFarmAfterWin()
{
    if (returnToFarmStarted)
        yield break;

    returnToFarmStarted = true;

    // Báo cho hệ thống thời tiết rằng khi quay về,
    // nông trại phải trở lại trạng thái trời quang.
    FarmWeatherController.SetSessionRain(false);

    if (messageText != null)
    {
        messageText.text = "Cầu nắng thành công! Trời sắp quang đãng...";
    }

    // Giữ thông báo trên màn hình trong 2 giây.
    yield return new WaitForSecondsRealtime(returnToFarmDelay);

    // Chuyển qua LoadingScene rồi tải Scene nông trại.
    SceneLoader.LoadSceneByName(farmSceneName);
}

}
