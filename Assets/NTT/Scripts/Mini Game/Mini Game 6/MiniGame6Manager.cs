using System.Collections.Generic;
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
        if (lifeIcons != null) foreach (var icon in lifeIcons) if (icon) icon.SetActive(false);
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
        if (!initialized || completed || returning || suspended || attempt == null) return;
        double now = AudioSettings.dspTime;
        bool wasFailed = attempt.Failed;
        var boundary = attempt.Tick(now);
        if (!wasFailed && attempt.Failed) ShowMiss("Bỏ lỡ nốt");
        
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
        string prefix = $"Đoạn {segmentIndex + 1}/{currentSheet.segments.Length}";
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
        if (!initialized || completed || returning || suspended || attempt == null || buttonID < 0 || buttonID > 5) return;
        double now = AudioSettings.dspTime;
        int index = attempt.NextNote;
        var judgment = attempt.Hit(buttonID, now);
        if (judgment == RhythmAttempt.Judgment.Ignored) return;
        // Fixed-pitch samples: overlapping notes never retune a previous voice.
        sfxSource.PlayOneShot(currentSheet.performanceNotes[buttonID], 0.85f);
        if (judgment == RhythmAttempt.Judgment.Miss) { ShowMiss("Sai nốt hoặc sai nhịp"); return; }
        spawnedNotes[index].color = Color.Lerp(NoteColor(buttonID), Color.white, 0.65f);
        spawnedNotes[index].transform.localScale = Vector3.one * 0.85f;
        feedbackText.text = judgment == RhythmAttempt.Judgment.Perfect ? "Perfect!" : "Good!";
        feedbackUntil = now + 0.45;
    }

    private void ShowMiss(string reason)
    {
        feedbackText.text = $"Miss • {reason} • Nhạc sẽ phát hết đoạn";
        if (attempt.NextNote < spawnedNotes.Count) spawnedNotes[attempt.NextNote].color = Color.gray;
    }

    private void CompleteSong()
    {
        if (completed) return;
        completed = true;
        StopAudio();
        Minigame6Bridge.lastGame6Result = true;
        if (currentSheet.victoryMusic) musicSource.PlayOneShot(currentSheet.victoryMusic);
        ShowSummary("BIỂU DIỄN THÀNH CÔNG!\nHoàn thành tất cả các đoạn.\nVật nuôi được tăng tốc sản xuất.");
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
        Minigame6Bridge.lastGame6Result = completed;
        Minigame6Bridge.isReturningFromGame6 = true;
        SceneManager.LoadScene(farmSceneName);
    }

    private void OnApplicationPause(bool paused) { applicationPaused = paused; RefreshSuspension(); }
    private void OnApplicationFocus(bool focused) { applicationUnfocused = !focused; RefreshSuspension(); }
    private void RefreshSuspension()
    {
        if (!initialized || completed || returning) return;
        bool shouldSuspend = applicationPaused || applicationUnfocused;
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
        if (initialized && !completed && !returning && !suspended) BeginSegment();
    }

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
