using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MiniGame6Manager : MonoBehaviour
{
    [Header("Dữ liệu Rhythm")]
    public List<MusicSheetData> availableSheets;
    [Header("UI - Top Panel")]
    public Transform noteContainer;
    public GameObject notePrefab;
    public UnityEngine.UI.Slider timeSlider;
    public GameObject[] lifeIcons;
    public Color[] noteColors;
    [Header("UI - Summary Panel")]
    public GameObject summaryPanel;
    public TextMeshProUGUI resultText;
    [Header("Âm thanh")]
    public AudioSource musicSource;
    public AudioSource sfxSource;
    // Retained for serialization. Tuned clips now come from MusicSheetData.
    public AudioClip row1Clip;
    public AudioClip row2Clip;
    public AudioClip wrongNoteSound;
    public string farmSceneName = "Farm_Scene";

    [Header("Thất bại / Pause")]
    [SerializeField, Min(1)] private int maxMisses = 3;

    private int missCount;
    private bool failed;
    private bool manuallyPaused;
    // UI là GameObject đặt sẵn trong Scene; không tự tạo ở runtime.
    [Header("Scene UI - Menu")]
    [SerializeField] private GameObject pauseButtonObject;
    [SerializeField] private GameObject pauseOverlay;
    [SerializeField] private GameObject pauseChoicesRoot;
    [SerializeField] private GameObject restartConfirmationRoot;
    [SerializeField] private GameObject quitConfirmationRoot;

    [Header("Scene UI - Thất bại")]
    [SerializeField] private GameObject losePanel;
    [SerializeField] private TextMeshProUGUI loseText;

    public int MissCount => missCount;
    public bool Failed => failed;

    private MusicSheetData currentSheet;
    private RhythmAttempt attempt;
    private int segmentIndex;
    private bool completed, returning, suspended, initialized;
    private bool applicationPaused, applicationUnfocused;
    private AudioSource countInSource;
    private readonly List<UnityEngine.UI.Image> spawnedNotes = new List<UnityEngine.UI.Image>();
    private TextMeshProUGUI statusText, feedbackText;
    private RectTransform cursor;
    // NOTE: Minigame 6 UI only — English count-in label.
    private string transitionText = "Get ready";
    private double feedbackUntil;
    public int SegmentIndex => segmentIndex;
    public RhythmAttempt CurrentAttempt => attempt;
    public bool Completed => completed;

    private void Awake()
    {
        // targetAnimalID belongs to the caller and must survive the scene change.
        // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
        // Awake không được reset kết quả đã chốt đang trên đường về Farm.
        if (!Minigame6Bridge.isReturningFromGame6) Minigame6Bridge.lastGame6Result = false;
    }

    private void Start()
    {
        InitializeSceneMenus();
        if (summaryPanel) summaryPanel.SetActive(false);
        UpdateLifeIcons();
        var valid = new List<MusicSheetData>();
        if (availableSheets != null)
            foreach (var sheet in availableSheets)
                if (RhythmAttempt.Validate(sheet, out _)) valid.Add(sheet);
        if (valid.Count == 0 || !noteContainer || !notePrefab || !musicSource || !sfxSource)
        {
            Debug.LogError("Minigame 6: missing valid rhythm sheet or scene references.", this);
            // NOTE: Minigame 6 UI only — English setup-error copy.
            ShowSummary("Song unavailable.\nCheck the rhythm sheet setup.");
            return;
        }
        currentSheet = valid[Random.Range(0, valid.Count)];
        ConfigureSource(musicSource);
        ConfigureSource(sfxSource);
        countInSource = gameObject.AddComponent<AudioSource>();
        ConfigureSource(countInSource);
        countInSource.outputAudioMixerGroup = musicSource.outputAudioMixerGroup;
        countInSource.volume = musicSource.volume;
        var layout = noteContainer.GetComponent<UnityEngine.UI.LayoutGroup>();
        if (layout) layout.enabled = false;
        // NOTE: Minigame 6 UI only — Position runtime labels above and below the note lane.
        statusText = MakeText("RhythmStatus", noteContainer,
            new Vector2(0.5f, 0.80f), new Vector2(1450, 60), 46);

        feedbackText = MakeText("RhythmFeedback", noteContainer,
            new Vector2(0.5f, 0.20f), new Vector2(1450, 60), 40);
        cursor = new GameObject("BeatCursor", typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<RectTransform>();
        cursor.SetParent(noteContainer, false);
        cursor.sizeDelta = new Vector2(5, 100);
        var cursorImage = cursor.GetComponent<UnityEngine.UI.Image>();
        cursorImage.color = new Color(0.25f, 0.15f, 0.07f, 0.85f);
        cursorImage.raycastTarget = false;
        if (timeSlider) { timeSlider.minValue = 0; timeSlider.maxValue = 1; timeSlider.interactable = false; }
        initialized = true;
        BeginSegment();
    }

    private static void ConfigureSource(AudioSource source)
    {
        source.Stop(); source.playOnAwake = false; source.loop = false;
        source.pitch = 1; source.spatialBlend = 0; source.dopplerLevel = 0;
        source.priority = 16;
    }

    
    private void BeginSegment(
        bool keepPlaying = false,
        double continuedStartDsp = 0)
    {
        bool continuous = currentSheet.useFullSongClip && keepPlaying;

        if (!continuous)
            StopAudio();

        var segment = currentSheet.segments[segmentIndex];
        double secondsPerBeat = 60.0 / currentSheet.bpm;
        double start;

        if (continuous)
        {
            // Nhạc vẫn đang chạy, giữ nguyên đồng hồ DSP.
            start = continuedStartDsp;
        }
        else
        {
            double countStart = AudioSettings.dspTime + 0.20;
            start = countStart +
                    currentSheet.countInBeats * secondsPerBeat;

            // Chỉ phát count-in nếu clip khớp BPM.
            bool validCountIn = currentSheet.countInClip &&
                System.Math.Abs(currentSheet.countInClip.length -
                currentSheet.countInBeats * secondsPerBeat) <= 0.02;

            if (validCountIn)
            {
                countInSource.clip = currentSheet.countInClip;
                countInSource.PlayScheduled(countStart);
                countInSource.SetScheduledEndTime(start);
            }

            if (currentSheet.useFullSongClip)
            {
                AudioClip clip = currentSheet.fullSongClip;
                musicSource.clip = clip;

                double position =
                    currentSheet.songStartSeconds +
                    segment.startBeat * secondsPerBeat;

                int sample = Mathf.Clamp(
                    Mathf.RoundToInt((float)(position * clip.frequency)),
                    0, clip.samples - 1);

                musicSource.timeSamples = sample;
                musicSource.PlayScheduled(start);

                // Lên lịch kết thúc ở cuối phần nhạc đã chọn.
                var last = currentSheet.segments[
                    currentSheet.segments.Length - 1];

                double remainingBeats =
                    last.startBeat + last.lengthBeats -
                    segment.startBeat;

                musicSource.SetScheduledEndTime(
                    start + remainingBeats * secondsPerBeat);
            }
            else
            {
                musicSource.clip = segment.backingClip;
                musicSource.PlayScheduled(start);
                musicSource.SetScheduledEndTime(
                    start + segment.lengthBeats * secondsPerBeat);
            }
        }

        attempt = new RhythmAttempt(
            segment, currentSheet.bpm, start);

        // Giữ và cập nhật giao diện bản phổ.
        foreach (var note in spawnedNotes)
            if (note) Destroy(note.gameObject);

        spawnedNotes.Clear();

        foreach (var note in segment.notes)
        {
            var obj = Instantiate(notePrefab, noteContainer);
            var rect = obj.GetComponent<RectTransform>();

            rect.anchorMin = rect.anchorMax =
                new Vector2(
                    BeatX(note.beatOffset / segment.lengthBeats),
                    0.5f);

            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(96, 96);

            var img = obj.GetComponent<UnityEngine.UI.Image>();
            img.color = NoteColor(note.noteID);
            img.raycastTarget = false;
            spawnedNotes.Add(img);

            // var label = MakeText(
            //     "NoteID", obj.transform,
            //     new Vector2(0.5f, 0.5f),
            //     new Vector2(65, 50), 28);

            // label.text = note.noteID.ToString();
            // label.color = Color.black;
        }

        cursor.SetAsLastSibling();

        // NOTE: Minigame 6 UI only — Shorten instruction without changing timing windows.
        feedbackText.text = "Tap the matching color when the line reaches the note.";

        feedbackUntil = start;
        UpdateVisuals(AudioSettings.dspTime);
    }


    private static float BeatX(float fraction) => Mathf.Lerp(0.16f, 0.84f, Mathf.Clamp01(fraction));
    private Color NoteColor(int id) => noteColors != null && noteColors.Length > id ? noteColors[id] : Color.white;

    private void Update()
    {
        if (!initialized || completed || failed || returning || suspended || attempt == null) return;
        double now = AudioSettings.dspTime;
        bool wasFailed = attempt.Failed;
        var boundary = attempt.Tick(now);
        if (!wasFailed && attempt.Failed)
        {
            // NOTE: Minigame 6 UI only — English player-facing status.
            RegisterMiss("Note missed");
            if (failed) return;
        }
        
        if (boundary != RhythmAttempt.Boundary.Waiting)
        {
            if (boundary == RhythmAttempt.Boundary.Passed)
            {
                double nextStart = attempt.EndDsp;
                segmentIndex++;

                if (segmentIndex == currentSheet.segments.Length)
                {
                    CompleteSong();
                    return;
                }

                // NOTE: Minigame 6 UI only — English player-facing status.
                transitionText = "Section cleared";

                // Full Song: không dừng nhạc, không đếm nhịp lại.
                // Nhạc cũ: vẫn sử dụng cơ chế chuyển đoạn cũ.
                BeginSegment(
                    currentSheet.useFullSongClip,
                    nextStart);
            }
            else
            {
                // NOTE: Minigame 6 UI only — English player-facing status.
                transitionText = "Retry";

                // Thất bại: đếm nhịp và phát lại đoạn hiện tại.
                BeginSegment();
            }

            return;
        }

        UpdateVisuals(now);
    }

    private void UpdateVisuals(double now)
    {
        float progress = (float)((now - attempt.StartDsp) / (attempt.EndDsp - attempt.StartDsp));
        cursor.anchorMin = cursor.anchorMax = new Vector2(BeatX(progress), 0.5f);
        cursor.anchoredPosition = Vector2.zero;
        if (timeSlider) timeSlider.value = Mathf.Clamp01(progress);
        // NOTE: Minigame 6 UI only — English section, misses and count-in display.
        string prefix = $"Section {segmentIndex + 1}/{currentSheet.segments.Length}  ·  Miss {missCount}/{maxMisses}";
        if (now < attempt.StartDsp)
        {
            int remaining = Mathf.Clamp(Mathf.CeilToInt((float)((attempt.StartDsp - now) / attempt.SecondsPerBeat)), 1, currentSheet.countInBeats);
            statusText.text = $"{prefix}  ·  {transitionText}  ·  Count-in {remaining}";
        }
        else statusText.text = attempt.Failed ? $"{prefix}  ·  Retry after this section" : $"{prefix}  ·  Play!";
        if (now > feedbackUntil && !attempt.Failed) feedbackText.text = "Tap the matching color when the line reaches the note.";
    }

    public void OnInputButtonPressed(int buttonID)
    {
        if (!initialized || completed || failed || returning || suspended || attempt == null || buttonID < 0 || buttonID > 5) return;
        double now = AudioSettings.dspTime;
        int index = attempt.NextNote;
        var judgment = attempt.Hit(buttonID, now);
        if (judgment == RhythmAttempt.Judgment.Ignored) return;
        // Fixed-pitch samples: overlapping notes never retune a previous voice.
        sfxSource.PlayOneShot(currentSheet.performanceNotes[buttonID], 0.85f);
        if (judgment == RhythmAttempt.Judgment.Miss)
        {
            // NOTE: Minigame 6 UI only — English player-facing status.
            RegisterMiss("Wrong color or timing");
            return;
        }
        spawnedNotes[index].color = Color.Lerp(NoteColor(buttonID), Color.white, 0.65f);
        spawnedNotes[index].transform.localScale = Vector3.one * 0.85f;
        // NOTE: Minigame 6 UI only — Color only for existing hit feedback.
        feedbackText.text = judgment == RhythmAttempt.Judgment.Perfect ? "<color=#42852C>Perfect!</color>" : "<color=#A76B00>Good!</color>";
        feedbackUntil = now + 0.45;
    }

    // Đếm 1 lỗi cho cả đoạn thất bại, không đếm lại trong Update().
    private void RegisterMiss(string reason)
    {
        if (completed || failed) return;
        missCount++;
        UpdateLifeIcons();
        if (missCount >= maxMisses)
        {
            FailSong();
            return;
        }
        ShowMiss(reason);
    }

    private void UpdateLifeIcons()
    {
        if (lifeIcons == null) return;
        for (int i = 0; i < lifeIcons.Length; i++)
            if (lifeIcons[i]) lifeIcons[i].SetActive(i < Mathf.Max(0, maxMisses - missCount));
    }

    private void ShowMiss(string reason)
    {
        // NOTE: Minigame 6 UI only — English player-facing status.
        feedbackText.text = $"<color=#C93636>Miss</color>  ·  {reason}  ·  Retry this section";
        if (attempt != null && attempt.NextNote < spawnedNotes.Count)
            spawnedNotes[attempt.NextNote].color = Color.gray;
    }

    private void FailSong()
    {
        if (failed || completed) return;
        failed = true;
        StopAudio();
        // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
        // Giữ kết quả đã chốt nếu Farm chưa nhận.
        if (!Minigame6Bridge.isReturningFromGame6) Minigame6Bridge.lastGame6Result = false;
        if (pauseButtonObject) pauseButtonObject.SetActive(false);
        if (pauseOverlay) pauseOverlay.SetActive(false);
        // NOTE: Minigame 6 UI only — Show the existing debuff in the result copy.
        string message = $"<size=68><color=#FFFFFF>Stress Relief Failed!</color></size>\nYou reached the miss limit ({missCount}/{maxMisses}).\n\nProduction Time +20%\nProduct Yield -10%";
        if (losePanel)
        {
            if (loseText) loseText.text = message;
            losePanel.SetActive(true);
            losePanel.transform.SetAsLastSibling();
        }
        else
        {
            // Fallback nếu LosePanel chưa được gán trong Scene.
            ShowSummary(message);
        }
    }

    private void CompleteSong()
    {
        if (completed) return;
        completed = true;
        StopAudio();
        if (pauseButtonObject) pauseButtonObject.SetActive(false);
        if (pauseOverlay) pauseOverlay.SetActive(false);
        // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
        // Giữ kết quả đã chốt nếu Farm chưa nhận.
        if (!Minigame6Bridge.isReturningFromGame6) Minigame6Bridge.lastGame6Result = true;
        if (currentSheet.victoryMusic) musicSource.PlayOneShot(currentSheet.victoryMusic);
        // NOTE: Minigame 6 UI only — Show the existing buff in the result copy.
        ShowSummary("<size=68><color=#FFFFFF>Stress Relieved!</color></size>\nYour animals are relaxed again!\n\nProduction Time -20%\nProduct Yield +10%");
    }

    private void ShowSummary(string message)
    {
        if (summaryPanel) { summaryPanel.SetActive(true); summaryPanel.transform.SetAsLastSibling(); }
        if (resultText) resultText.text = message;
    }

    public void Btn_ReturnToFarm()
    {
        if (returning) return;
        returning = true;
        StopAudio();
        // Chỉ thắng mới nhận Buff. Thua / thoát giữa chừng nhận Debuff.
        // [LEVEL SYSTEM - BUG FIX - 26/11/2026]
        // Chốt kết quả cho đúng snapshot trước khi đổi scene.
        Minigame6Bridge.BeginReturn(completed && !failed);
        SceneManager.LoadScene(farmSceneName);
    }

    private void OnApplicationPause(bool paused) { applicationPaused = paused; RefreshSuspension(); }
    private void OnApplicationFocus(bool focused) { applicationUnfocused = !focused; RefreshSuspension(); }
    private void RefreshSuspension()
    {
        if (!initialized || completed || failed || returning) return;
        bool shouldSuspend = manuallyPaused || applicationPaused || applicationUnfocused;
        if (shouldSuspend == suspended) return;
        suspended = shouldSuspend;
        if (suspended) StopAudio();
        // NOTE: Minigame 6 UI only — English resume count-in label.
        else { transitionText = "Resuming"; BeginSegment(); }
    }
    private void StopAudio()
    {
        if (musicSource) musicSource.Stop();
        if (sfxSource) sfxSource.Stop();
        if (countInSource) countInSource.Stop();
    }
    private void OnDisable() { StopAudio(); }
    private void OnEnable()
    {
        if (initialized && !completed && !failed && !returning && !suspended) BeginSegment();
    }


    // ====================== SCENE UI / PAUSE / QUIT ======================
    // Các nút/Panel được dựng trước trong Scene và gán qua Inspector.
    private void InitializeSceneMenus()
    {
        if (pauseOverlay) pauseOverlay.SetActive(false);
        if (pauseChoicesRoot) pauseChoicesRoot.SetActive(true);
        if (restartConfirmationRoot) restartConfirmationRoot.SetActive(false);
        if (quitConfirmationRoot) quitConfirmationRoot.SetActive(false);
        if (losePanel) losePanel.SetActive(false);
        if (pauseButtonObject) pauseButtonObject.SetActive(true);

        if (!pauseButtonObject || !pauseOverlay || !pauseChoicesRoot ||
            !restartConfirmationRoot || !quitConfirmationRoot || !losePanel)
        {
            Debug.LogWarning(
                "Minigame 6: Thiếu tham chiếu Scene UI của Pause/Restart/Exit/Lose. " +
                "Hãy kiểm tra Inspector MiniGame6Manager.", this);
        }
    }

    public void Btn_Pause()
    {
        if (!initialized || completed || failed || returning || manuallyPaused) return;
        manuallyPaused = true;
        if (pauseChoicesRoot) pauseChoicesRoot.SetActive(true);
        if (restartConfirmationRoot) restartConfirmationRoot.SetActive(false);
        if (quitConfirmationRoot) quitConfirmationRoot.SetActive(false);
        if (pauseOverlay)
        {
            pauseOverlay.SetActive(true);
            pauseOverlay.transform.SetAsLastSibling();
        }
        RefreshSuspension();
    }

    public void Btn_Resume()
    {
        if (!manuallyPaused || completed || failed || returning) return;
        manuallyPaused = false;
        if (pauseOverlay) pauseOverlay.SetActive(false);
        // Đếm nhịp và chơi lại ĐOẠN hiện tại; giữ số lần sai toàn bài.
        RefreshSuspension();
    }

    public void Btn_RequestRestart()
    {
        if (!manuallyPaused || completed || failed || returning) return;
        if (pauseChoicesRoot) pauseChoicesRoot.SetActive(false);
        if (restartConfirmationRoot) restartConfirmationRoot.SetActive(true);
    }

    public void Btn_CancelRestart()
    {
        if (!manuallyPaused || returning) return;
        if (restartConfirmationRoot) restartConfirmationRoot.SetActive(false);
        if (pauseChoicesRoot) pauseChoicesRoot.SetActive(true);
    }

    public void Btn_ConfirmRestart()
    {
        if (!manuallyPaused || returning) return;
        Btn_RestartSong();
    }

    public void Btn_RestartSong()
    {
        if (!initialized || completed || failed || returning) return;
        manuallyPaused = false;
        if (pauseOverlay) pauseOverlay.SetActive(false);
        if (restartConfirmationRoot) restartConfirmationRoot.SetActive(false);
        if (quitConfirmationRoot) quitConfirmationRoot.SetActive(false);
        if (pauseChoicesRoot) pauseChoicesRoot.SetActive(true);
        segmentIndex = 0;
        missCount = 0;
        UpdateLifeIcons();
        StopAudio();
        // NOTE: Minigame 6 UI only — English player-facing status.
        transitionText = "Song restarted";
        suspended = applicationPaused || applicationUnfocused;
        if (!suspended) BeginSegment();
    }

    public void Btn_RequestQuit()
    {
        if (!manuallyPaused || returning) return;
        if (pauseChoicesRoot) pauseChoicesRoot.SetActive(false);
        if (quitConfirmationRoot) quitConfirmationRoot.SetActive(true);
    }

    public void Btn_CancelQuit()
    {
        if (!manuallyPaused || returning) return;
        if (pauseChoicesRoot) pauseChoicesRoot.SetActive(true);
        if (quitConfirmationRoot) quitConfirmationRoot.SetActive(false);
    }

    public void Btn_ConfirmQuit()
    {
        if (!manuallyPaused || returning) return;
        // Bỏ dở bài = Thua. Bridge snapshot vẫn giữ nguyên chuồng đã mở.
        Btn_ReturnToFarm();
    }
    // ===========================================================

    private TextMeshProUGUI MakeText(string name, Transform parent, Vector2 anchor, Vector2 size, float fontSize)
    {
        var text = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = anchor;
        text.rectTransform.anchoredPosition = Vector2.zero;
        text.rectTransform.sizeDelta = size;
        if (resultText && resultText.font) text.font = resultText.font;
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }
}
