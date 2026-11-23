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
    private GameObject pauseButtonObject;
    private GameObject pauseOverlay;
    private GameObject pauseChoicesRoot;
    private GameObject quitConfirmationRoot;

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
    private string transitionText = "Sẵn sàng";
    private double feedbackUntil;
    public int SegmentIndex => segmentIndex;
    public RhythmAttempt CurrentAttempt => attempt;
    public bool Completed => completed;

    private void Awake()
    {
        // targetAnimalID belongs to the caller and must survive the scene change.
        Minigame6Bridge.lastGame6Result = false;
        Minigame6Bridge.isReturningFromGame6 = false;
    }

    private void Start()
    {
        if (summaryPanel) summaryPanel.SetActive(false);
        UpdateLifeIcons();
        var valid = new List<MusicSheetData>();
        if (availableSheets != null)
            foreach (var sheet in availableSheets)
                if (RhythmAttempt.Validate(sheet, out _)) valid.Add(sheet);
        if (valid.Count == 0 || !noteContainer || !notePrefab || !musicSource || !sfxSource)
        {
            Debug.LogError("Minigame 6: missing valid rhythm sheet or scene references.", this);
            ShowSummary("Chưa cấu hình bản nhạc rhythm.\nVui lòng kiểm tra MusicSheetData.");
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
        statusText = MakeText("RhythmStatus", noteContainer,
            new Vector2(0.5f, 0.70f), new Vector2(1400, 60), 36);

        feedbackText = MakeText("RhythmFeedback", noteContainer,
            new Vector2(0.5f, 0.30f), new Vector2(1400, 50), 30);

        // Đổi màu sau khi đã tạo hai Text
        statusText.color = Color.white;
        feedbackText.color = Color.white;
        cursor = new GameObject("BeatCursor", typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<RectTransform>();
        cursor.SetParent(noteContainer, false);
        cursor.sizeDelta = new Vector2(5, 100);
        var cursorImage = cursor.GetComponent<UnityEngine.UI.Image>();
        cursorImage.color = new Color(0.25f, 0.15f, 0.07f, 0.85f);
        cursorImage.raycastTarget = false;
        if (timeSlider) { timeSlider.minValue = 0; timeSlider.maxValue = 1; timeSlider.interactable = false; }
        BuildPauseUI();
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

        feedbackText.text =
            $"Chạm đúng màu khi vạch tới nốt • " +
            $"Perfect ±{RhythmAttempt.PerfectWindow:0.00}s • " +
            $"Good ±{RhythmAttempt.GoodWindow:0.00}s";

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
            RegisterMiss("Bỏ lỡ nốt");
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

                transitionText = "Hoàn thành đoạn trước!";

                // Full Song: không dừng nhạc, không đếm nhịp lại.
                // Nhạc cũ: vẫn sử dụng cơ chế chuyển đoạn cũ.
                BeginSegment(
                    currentSheet.useFullSongClip,
                    nextStart);
            }
            else
            {
                transitionText = "Thử lại đoạn này";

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
        string prefix = $"Đoạn {segmentIndex + 1}/{currentSheet.segments.Length} • Sai {missCount}/{maxMisses}";
        if (now < attempt.StartDsp)
        {
            int remaining = Mathf.Clamp(Mathf.CeilToInt((float)((attempt.StartDsp - now) / attempt.SecondsPerBeat)), 1, currentSheet.countInBeats);
            statusText.text = $"{prefix} • {transitionText} • {remaining}";
        }
        else statusText.text = attempt.Failed ? $"{prefix} • Chờ hết đoạn để thử lại" : $"{prefix} • Biểu diễn!";
        if (now > feedbackUntil && !attempt.Failed) feedbackText.text = "Chạm khi vạch tới nốt";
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
            RegisterMiss("Sai nốt hoặc sai nhịp");
            return;
        }
        spawnedNotes[index].color = Color.Lerp(NoteColor(buttonID), Color.white, 0.65f);
        spawnedNotes[index].transform.localScale = Vector3.one * 0.85f;
        feedbackText.text = judgment == RhythmAttempt.Judgment.Perfect ? "Perfect!" : "Good!";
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
        feedbackText.text = $"Miss • {reason} • Sai {missCount}/{maxMisses} • Chơi lại đoạn";
        if (attempt != null && attempt.NextNote < spawnedNotes.Count)
            spawnedNotes[attempt.NextNote].color = Color.gray;
    }

    private void FailSong()
    {
        if (failed || completed) return;
        failed = true;
        StopAudio();
        Minigame6Bridge.lastGame6Result = false;
        if (pauseButtonObject) pauseButtonObject.SetActive(false);
        if (pauseOverlay) pauseOverlay.SetActive(false);
        ShowSummary("THẤT BẠI!\nBạn đã sai 3 lần.\nVật nuôi chưa được giải tỏa căng thẳng.\nTrở về Farm để nhận Debuff.");
    }

    private void CompleteSong()
    {
        if (completed) return;
        completed = true;
        StopAudio();
        if (pauseButtonObject) pauseButtonObject.SetActive(false);
        if (pauseOverlay) pauseOverlay.SetActive(false);
        Minigame6Bridge.lastGame6Result = true;
        if (currentSheet.victoryMusic) musicSource.PlayOneShot(currentSheet.victoryMusic);
        ShowSummary("BIỂU DIỄN THÀNH CÔNG!\nHoàn thành tất cả các đoạn.\nVật nuôi sản xuất nhanh hơn và nhiều hơn.");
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
        Minigame6Bridge.lastGame6Result = completed && !failed;
        Minigame6Bridge.isReturningFromGame6 = true;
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
        else { transitionText = "Tiếp tục — chuẩn bị lại"; BeginSegment(); }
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


    // ====================== PAUSE / QUIT UI ======================
    // UI được tạo tại runtime, không cần sửa Scene hoặc đụng GUID của Prefab.
    // Những hàm Btn_* cũng có thể nối vào Button tự thiết kế sau này.
    public void Btn_Pause()
    {
        if (!initialized || completed || failed || returning || manuallyPaused) return;
        manuallyPaused = true;
        if (pauseChoicesRoot) pauseChoicesRoot.SetActive(true);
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

    public void Btn_RestartSong()
    {
        if (!initialized || completed || failed || returning) return;
        manuallyPaused = false;
        if (pauseOverlay) pauseOverlay.SetActive(false);
        segmentIndex = 0;
        missCount = 0;
        UpdateLifeIcons();
        StopAudio();
        transitionText = "Bắt đầu lại bài";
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
        if (pauseChoicesRoot) pauseChoicesRoot.SetActive(true);
        if (quitConfirmationRoot) quitConfirmationRoot.SetActive(false);
    }

    public void Btn_ConfirmQuit()
    {
        if (!manuallyPaused || returning) return;
        // Bỏ dở bài = Thua. Bridge snapshot vẫn giữ nguyên chuồng đã mở.
        Btn_ReturnToFarm();
    }

    private void BuildPauseUI()
    {
        Canvas canvas = noteContainer.GetComponentInParent<Canvas>();
        if (!canvas)
        {
            Debug.LogWarning("Minigame 6: không tìm thấy Canvas để tạo nút Pause.", this);
            return;
        }

        Transform host = canvas.rootCanvas ? canvas.rootCanvas.transform : canvas.transform;
        var pauseButton = CreateActionButton(host, "MG6_PauseButton", "TẠM DỪNG",
            new Vector2(165, 75), new Vector2(-150, -85), Btn_Pause);
        RectTransform buttonRect = pauseButton.GetComponent<RectTransform>();
        buttonRect.anchorMin = buttonRect.anchorMax = Vector2.one;
        pauseButtonObject = pauseButton.gameObject;

        RectTransform overlay = NewColoredRect("MG6_PauseOverlay", host,
            new Color(0f, 0f, 0f, 0.72f));
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        pauseOverlay = overlay.gameObject;

        RectTransform window = NewColoredRect("PauseWindow", overlay,
            new Color(0.15f, 0.22f, 0.18f, 1f));
        window.anchorMin = window.anchorMax = new Vector2(0.5f, 0.5f);
        window.anchoredPosition = Vector2.zero;
        window.sizeDelta = new Vector2(750f, 600f);

        pauseChoicesRoot = NewPlainRect("PauseChoices", window).gameObject;
        quitConfirmationRoot = NewPlainRect("QuitConfirmation", window).gameObject;

        CreateMenuLabel(pauseChoicesRoot.transform, "PauseTitle", "TẠM DỪNG",
            new Vector2(0f, 215f), new Vector2(620f, 80f), 45);
        CreateActionButton(pauseChoicesRoot.transform, "Resume", "Tiếp tục",
            new Vector2(490f, 95f), new Vector2(0f, 100f), Btn_Resume);
        CreateActionButton(pauseChoicesRoot.transform, "Restart", "Chơi lại bài",
            new Vector2(490f, 95f), new Vector2(0f, -20f), Btn_RestartSong);
        CreateActionButton(pauseChoicesRoot.transform, "Quit", "Thoát về Farm",
            new Vector2(490f, 95f), new Vector2(0f, -140f), Btn_RequestQuit);

        CreateMenuLabel(quitConfirmationRoot.transform, "QuitWarning",
            "Thoát giữa chừng sẽ bị tính THUA!\nChuồng sẽ nhận Debuff.",
            new Vector2(0f, 105f), new Vector2(650f, 165f), 38);
        CreateActionButton(quitConfirmationRoot.transform, "CancelQuit", "Quay lại",
            new Vector2(490f, 90f), new Vector2(0f, -85f), Btn_CancelQuit);
        CreateActionButton(quitConfirmationRoot.transform, "ConfirmQuit", "Xác nhận thoát",
            new Vector2(490f, 90f), new Vector2(0f, -200f), Btn_ConfirmQuit);

        pauseOverlay.SetActive(false);
    }

    private static RectTransform NewPlainRect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(740f, 590f);
        return rect;
    }

    private static RectTransform NewColoredRect(string name, Transform parent, Color color)
    {
        var rect = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.GetComponent<Image>().color = color;
        return rect;
    }

    private Button CreateActionButton(Transform parent, string name, string label,
        Vector2 size, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        RectTransform rect = NewColoredRect(name, parent, new Color(0.24f, 0.42f, 0.31f, 1f));
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        button.onClick.AddListener(action);
        CreateMenuLabel(rect, "Label", label, Vector2.zero, size, 33);
        return button;
    }

    private void CreateMenuLabel(Transform parent, string name, string content,
        Vector2 position, Vector2 size, float fontSize)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        label.transform.SetParent(parent, false);
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        label.rectTransform.anchoredPosition = position;
        label.rectTransform.sizeDelta = size;
        label.text = content;
        label.fontSize = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        if (resultText && resultText.font) label.font = resultText.font;
        label.raycastTarget = false;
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
        text.color = new Color(0.22f, 0.12f, 0.06f);
        text.raycastTarget = false;
        return text;
    }
}
