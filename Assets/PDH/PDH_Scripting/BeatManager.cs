using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections;
using TMPro;

public class BeatManager : MonoBehaviour
{
    public enum GamePhase
    {
        Waiting,
        Demo,
        Player,
        Completed
    }

    [Header("References")]
    [SerializeField] private DrumManager drumManager;
    [SerializeField] private CircleSpawner circleSpawner;

    [Header("Judgement UI")]
    [SerializeField] private TextMeshProUGUI judgementText;
    [SerializeField] private float judgementDisplayTime = 0.6f;

    private Coroutine judgementCoroutine;

    [Header("Combo System")]
    [SerializeField] private TextMeshProUGUI comboText;

    private int currentCombo = 0;
    private int highestCombo = 0;

    [Header("Timing")]
    [SerializeField] private float bpm = 100f;
    [SerializeField] private float activationLeadTime = 0.5f;
    [SerializeField] private float phaseGap = 1f;

    [Header("Timing Accuracy")]
    [SerializeField] private float perfectWindow = 0.25f;
    [SerializeField] private float goodWindow = 0.5f;

    [Header("Start & Countdown UI")]
    [SerializeField] private TMP_Text startText;
    [SerializeField] private GameObject startPanel;
    [SerializeField] private TMP_Text countdownText;

    [Header("Music")]
    [SerializeField] private AudioSource backgroundMusic;

    [Header("Hit Effect")]
    [SerializeField] private GameObject hitEffectPrefab;
    [SerializeField] private RectTransform effectParent;

    [Header("Apple System")]
    [SerializeField] private TMP_Text appleText;

    private int normalAppleCount = 0;
    private int bonusApple = 0;
    private int totalApple = 0;
    [Header("Result UI")]
    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameObject losePanel;

    [SerializeField] private GameObject win1stStar;
    [SerializeField] private GameObject win2ndStar;
    [SerializeField] private GameObject win3rdStar;

    [SerializeField] private TMP_Text highestComboText;
    [SerializeField] private TMP_Text totalAppleText;
    [SerializeField] private TMP_Text expAddedText;
    [SerializeField] private GameObject exitBtn;
    [SerializeField] private GameObject changeMngBtn;
    [SerializeField] private float rewardCountDuration = 1.5f;

    [Header("Progress Bar")]
    [SerializeField] private Slider progressSlider;
    [SerializeField] private TMP_Text scoreText;

    [SerializeField] private Image star70;

    [SerializeField] private Image star80_1;
    [SerializeField] private Image star80_2;

    [SerializeField] private Image star100_1;
    [SerializeField] private Image star100_2;
    [SerializeField] private Image star100_3;

    [SerializeField] private Sprite greenStar;
    [SerializeField] private Sprite yellowStar;

    private float score = 0f;
    private int maxScore = 0;

    private bool hasStarted = false;

    private List<Vector2> demoSpawnPositions =
        new List<Vector2>();

    [Header("Segments")]
    [SerializeField] private List<RhythmSegment2> segments =
        new List<RhythmSegment2>();


    [Header("Music Synchronization")]
    [SerializeField] private float introDelay = 3f;
    private GamePhase currentPhase;

    private int segmentIndex;
    private int eventIndex;

    private double phaseStartDspTime;
    private double beatDuration;

    private class PlayerEvent
    {
        public RhythmEvent rhythmEvent;
        public double targetTime;
        public BeatCircle circle;
        public bool resolved;
        public bool activated;
    }

    private readonly List<PlayerEvent> playerEvents =
        new List<PlayerEvent>();

    // Táo tương ứng với từng event trong Demo.
    private readonly List<BeatCircle> demoCircles =
        new List<BeatCircle>();

    private void Start()
    {
        if (drumManager == null || circleSpawner == null)
        {
            Debug.LogError("Missing references!");
            return;
        }

        if (segments == null || segments.Count == 0)
        {
            Debug.LogError("No rhythm segments assigned!");
            return;
        }

        if (bpm <= 0)
        {
            Debug.LogError("BPM must be greater than 0!");
            return;
        }

        beatDuration = 60.0 / bpm;

        InitializeProgressBar();

        normalAppleCount = 0;
        bonusApple = 0;
        totalApple = 0;

        if (appleText != null)
        {
            appleText.text = $"Apple <color=green>{normalAppleCount}</color>";
        }

        if (winPanel != null)
            winPanel.SetActive(false);

        if (losePanel != null)
            losePanel.SetActive(false);

        // currentPhase = GamePhase.Waiting;

        // StartCoroutine(StartAfterIntro());

        startText.gameObject.SetActive(true);
        startPanel.SetActive(true);
        countdownText.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (currentPhase == GamePhase.Demo)
            UpdateDemo();

        else if (currentPhase == GamePhase.Player)
            UpdatePlayer();
        
        // Keyboard testing in Unity Editor
        if (currentPhase == GamePhase.Player &&
            Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            foreach (PlayerEvent playerEvent in playerEvents)
            {
                if (!playerEvent.resolved &&
                    playerEvent.circle != null &&
                    playerEvent.activated)
                {
                    playerEvent.circle.OnClicked();
                    break;
                }
            }
        }

        if (currentPhase == GamePhase.Waiting && !hasStarted)
        {
            bool mouseClicked =
                Mouse.current != null &&
                Mouse.current.leftButton.wasPressedThisFrame;

            bool screenTouched =
                Touchscreen.current != null &&
                Touchscreen.current.primaryTouch.press.wasPressedThisFrame;

            if (mouseClicked || screenTouched)
            {
                hasStarted = true;
                StartCoroutine(CountdownRoutine());
            }
        }
    }

    private RhythmSegment2 CurrentSegment
    {
        get
        {
            if (segmentIndex < 0 || segmentIndex >= segments.Count)
                return null;

            return segments[segmentIndex];
        }
    }

    private double GetEventTime(
        RhythmEvent rhythmEvent,
        double startTime)
    {
        return startTime +
               rhythmEvent.beatOffset * beatDuration;
    }

    // ---------------- DEMO PHASE ----------------

    private void StartDemo()
    {
        // Chỉ xóa táo của segment trước.
        circleSpawner.ClearAll();

        demoCircles.Clear();
        playerEvents.Clear();

        demoSpawnPositions = circleSpawner.GenerateSpawnPositions(
            CurrentSegment.events.Count
        );

        eventIndex = 0;

        currentPhase = GamePhase.Demo;

        phaseStartDspTime =
            AudioSettings.dspTime + 0.5;

        Debug.Log(
            "[DEMO] " + CurrentSegment.segmentName
        );
    }

    private void UpdateDemo()
    {
        RhythmSegment2 segment = CurrentSegment;

        if (segment == null)
            return;

        double now = AudioSettings.dspTime;

        while (eventIndex < segment.events.Count)
        {
            RhythmEvent rhythmEvent =
                segment.events[eventIndex];

            double targetTime =
                GetEventTime(rhythmEvent, phaseStartDspTime);

            if (now < targetTime)
                break;

            // 1. Drum phát theo timeline chuẩn.
            drumManager.PlayAt(
                rhythmEvent.drum,
                targetTime
            );

            // 2. Spawn táo cùng event.
            // Táo vẫn Locked, chưa thể click hoặc lớn lên.
            BeatCircle circle = circleSpawner.SpawnCircle(
                null,
                demoSpawnPositions[eventIndex]
            );

            demoCircles.Add(circle);

            Debug.Log(
                "[DEMO EVENT] " +
                rhythmEvent.drum +
                " | Beat: " + rhythmEvent.beatOffset
            );

            eventIndex++;
        }

        double segmentEnd =
            phaseStartDspTime +
            segment.lengthInBeats * beatDuration;

        if (now >= segmentEnd)
        {
            StartPlayer();
        }
    }

    // ---------------- PLAYER PHASE ----------------

    private void StartPlayer()
    {
        // QUAN TRỌNG:
        // Không gọi ClearAll().
        // Không spawn thêm táo.
        // Dùng lại demoCircles.

        playerEvents.Clear();

        currentPhase = GamePhase.Player;

        phaseStartDspTime =
            AudioSettings.dspTime + phaseGap;

        RhythmSegment2 segment = CurrentSegment;

        for (int i = 0; i < segment.events.Count; i++)
        {
            RhythmEvent rhythmEvent = segment.events[i];

            BeatCircle circle = i < demoCircles.Count
                ? demoCircles[i]
                : null;

            PlayerEvent playerEvent = new PlayerEvent
            {
                rhythmEvent = rhythmEvent,
                targetTime = GetEventTime(
                    rhythmEvent,
                    phaseStartDspTime
                ),
                circle = circle,
                resolved = circle == null,
                activated = false
            };

            // Gắn callback cho táo đã có sẵn.
            if (circle != null)
            {
                circle.Initialize(OnPlayerCircleClicked);
            }

            playerEvents.Add(playerEvent);
        }

        Debug.Log(
            "[PLAYER] Reusing " +
            demoCircles.Count +
            " Demo apples."
        );
    }

    private void UpdatePlayer()
    {
        double now = AudioSettings.dspTime;

        foreach (PlayerEvent playerEvent in playerEvents)
        {
            if (playerEvent.resolved)
                continue;

            // Kích hoạt táo trước target 0.5 giây.
            double activationTime =
                playerEvent.targetTime - activationLeadTime;

            if (!playerEvent.activated &&
                now >= activationTime)
            {
                playerEvent.activated = true;

                if (playerEvent.circle != null)
                    playerEvent.circle.Activate();
            }

            // Hết hit window thì tính Miss.
            if (now > playerEvent.targetTime + goodWindow)
            {
                playerEvent.resolved = true;

                if (playerEvent.circle != null)
                {
                    circleSpawner.MissCircle(
                        playerEvent.circle
                    );

                    playerEvent.circle = null;
                }

                ResetCombo();
                ShowJudgement("MISS!", Color.red);
            }
        }

        bool allResolved = true;

        foreach (PlayerEvent playerEvent in playerEvents)
        {
            if (!playerEvent.resolved)
            {
                allResolved = false;
                break;
            }
        }

        RhythmSegment2 segment = CurrentSegment;

        double segmentEnd =
            phaseStartDspTime +
            segment.lengthInBeats * beatDuration;

        if (allResolved && now >= segmentEnd)
        {
            FinishSegment();
        }
    }

    // ---------------- PLAYER INPUT ----------------

    
    private bool OnPlayerCircleClicked(BeatCircle circle)
    {
        PlayerEvent matchedEvent = null;

        foreach (PlayerEvent playerEvent in playerEvents)
        {
            if (playerEvent.resolved ||
                playerEvent.circle != circle)
                continue;

            matchedEvent = playerEvent;
            break;
        }

        if (matchedEvent == null)
            return false;

        double now = AudioSettings.dspTime;

        double offset = now - matchedEvent.targetTime;
        double absoluteOffset = Math.Abs(offset);

        // Click quá sớm hoặc quá muộn:
        // Không xác nhận HIT, giữ nguyên cơ chế hiện tại.
        if (absoluteOffset > goodWindow)
            return false;

        matchedEvent.resolved = true;

        Vector3 hitPosition = circle.transform.position;

        circleSpawner.RemoveCircle(circle);

        // Phân loại kết quả
        if (absoluteOffset <= perfectWindow)
        {
            SpawnHitEffect(hitPosition);
            IncreaseCombo();
            IncreaseApple();
            UpdateScore(1f);
            ShowJudgement("PERFECT!", Color.green);
        }
        else
        {
            SpawnHitEffect(hitPosition);
            ResetCombo();
            UpdateScore(0.5f);
            ShowJudgement("GOOD!", Color.yellow);
        }

        drumManager.PlayImmediately(
            matchedEvent.rhythmEvent.drum
        );

        return true;
    }


    // ---------------- SEGMENT FLOW ----------------

    private void FinishSegment()
    {
        circleSpawner.ClearAll();

        demoCircles.Clear();
        playerEvents.Clear();

        Debug.Log(
            "[SEGMENT COMPLETED] " +
            CurrentSegment.segmentName
        );

        segmentIndex++;

        if (segmentIndex >= segments.Count)
        {
            currentPhase = GamePhase.Completed;

            CalculateBonusApple();

            if (appleText != null)
                appleText.gameObject.SetActive(false);

            Debug.Log("ALL RHYTHM SEGMENTS COMPLETED!");

            if (backgroundMusic != null)
                backgroundMusic.Stop();

            ShowResults();

            return;
        }

        StartDemo();
    }

    private void ShowJudgement(string message, Color color)
    {
        if (judgementText == null) return;

        if (judgementCoroutine != null)
            StopCoroutine(judgementCoroutine);

        judgementText.text = message;
        judgementText.color = color;
        judgementText.gameObject.SetActive(true);

        judgementCoroutine = StartCoroutine(HideJudgement());
    }

    private void IncreaseCombo()
    {
        currentCombo++;

        if (currentCombo > highestCombo)
        {
            highestCombo = currentCombo;
        }

        if (comboText != null)
        {
            if (currentCombo >= 2)
            {
                comboText.text = $"Combo <color=yellow>{currentCombo}</color>";
                comboText.gameObject.SetActive(true);
            }
            else
            {
                comboText.gameObject.SetActive(false);
            }
        }
    }

    private void ResetCombo()
    {
        currentCombo = 0;

        if (comboText != null)
        {
            comboText.gameObject.SetActive(false);
        }
    }

    private void IncreaseApple()
    {
        normalAppleCount++;

        if (appleText != null)
        {
            appleText.text = $"Apple <color=green>{normalAppleCount}</color>";
        }
    }

    private void CalculateBonusApple()
    {
        bonusApple = Mathf.FloorToInt(
            normalAppleCount * ((float)highestCombo / maxScore)
        );

        totalApple = normalAppleCount + bonusApple;

        Debug.Log(
            $"Normal Apple: {normalAppleCount} | " +
            $"Bonus Apple: {bonusApple} | " +
            $"Total Apple: {totalApple}"
        );
    }
    
    private void ShowResults()
    {
        CalculateBonusApple();

        if (appleText != null)
            appleText.gameObject.SetActive(false);

        if (comboText != null)
            comboText.gameObject.SetActive(false);

        if (highestComboText != null)
        {
            highestComboText.text =
                $"Highest Combo: <color=yellow>{highestCombo}</color>";
        }

        float score70 = maxScore * 0.7f;
        float score80 = maxScore * 0.8f;
        float score100 = maxScore;

        int earnedExp = 0;

        // Reset trạng thái sao trước khi hiển thị kết quả.
        if (win1stStar != null) win1stStar.SetActive(false);
        if (win2ndStar != null) win2ndStar.SetActive(false);
        if (win3rdStar != null) win3rdStar.SetActive(false);

        if (score >= score100)
        {
            earnedExp = 300;

            winPanel.SetActive(true);

            if (win3rdStar != null)
                win3rdStar.SetActive(true);
        }
        else if (score >= score80)
        {
            earnedExp = 200;

            winPanel.SetActive(true);

            if (win2ndStar != null)
                win2ndStar.SetActive(true);
        }
        else if (score >= score70)
        {
            earnedExp = 100;

            winPanel.SetActive(true);

            if (win1stStar != null)
                win1stStar.SetActive(true);
        }
        else
        {
            losePanel.SetActive(true);
        }

        if (earnedExp > 0)
        {
            StartCoroutine(AnimateRewards(earnedExp, totalApple));
        }
    }

    public void CollectRewards()
    {
        Debug.Log("CALLED ADD REWARDS");

        if (score <= 0)
        {
            return;
        }

        if (score >= maxScore)
        {
            PlayerDataManager.Instance.AddApple(totalApple);
            PlayerDataManager.Instance.AddExp(300);
            exitBtn.SetActive(true);
        }
        else if (score >= maxScore * 0.8f)
        {
            PlayerDataManager.Instance.AddApple(totalApple);
            PlayerDataManager.Instance.AddExp(200);
            exitBtn.SetActive(true);
        }
        else if (score >= maxScore * 0.7f)
        {
            PlayerDataManager.Instance.AddApple(totalApple);
            PlayerDataManager.Instance.AddExp(100);
            exitBtn.SetActive(true);
        }
        else
        {
            return;
        }
    }

    private void InitializeProgressBar()
    {
        maxScore = 0;
        score = 0f;

        // Tổng số event của tất cả Segment.
        foreach (RhythmSegment2 segment in segments)
        {
            if (segment != null && segment.events != null)
                maxScore += segment.events.Count;
        }

        progressSlider.minValue = 0f;
        progressSlider.maxValue = maxScore;
        progressSlider.value = 0f;

        //scoreText.text = $"SCORE: 0.0/{maxScore}";

        UpdateStars();
    }
    private void UpdateScore(float points)
    {
        if (currentPhase == GamePhase.Completed)
            return;

        score += points;
        score = Mathf.Clamp(score, 0f, maxScore);

        progressSlider.value = score;

        //scoreText.text = $"SCORE: {score:0.0}/{maxScore}";

        UpdateStars();
    }

    private void SpawnHitEffect(Vector3 position)
    {
        if (hitEffectPrefab == null || effectParent == null)
            return;

        GameObject effect = Instantiate(
            hitEffectPrefab,
            effectParent
        );

        RectTransform effectRect = effect.GetComponent<RectTransform>();

        if (effectRect != null)
        {
            effectRect.position = position;
            effectRect.rotation = Quaternion.identity;
        }
    }

    private void UpdateStars()
    {
        star70.sprite =
            score >= maxScore * 0.7f ? yellowStar : greenStar;

        star80_1.sprite =
            score >= maxScore * 0.8f ? yellowStar : greenStar;

        star80_2.sprite =
            score >= maxScore * 0.8f ? yellowStar : greenStar;

        star100_1.sprite =
            score >= maxScore ? yellowStar : greenStar;

        star100_2.sprite =
            score >= maxScore ? yellowStar : greenStar;

        star100_3.sprite =
            score >= maxScore ? yellowStar : greenStar;
    }
    private IEnumerator HideJudgement()
    {
        yield return new WaitForSeconds(judgementDisplayTime);

        judgementText.gameObject.SetActive(false);
        judgementCoroutine = null;
    }

    private IEnumerator StartAfterIntro()
    {
        backgroundMusic.Play();
        yield return new WaitForSeconds(introDelay);
        
        StartDemo();
    }

    private IEnumerator AnimateRewards(int targetExp, int targetApple)
    {
        float elapsed = 0f;

        if (expAddedText != null)
            expAddedText.text = "<color=green>+0 EXP</color>";

        if (totalAppleText != null)
            totalAppleText.text = "Total: <color=red>+0 Apples</color>";

        while (elapsed < rewardCountDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsed / rewardCountDuration
            );

            // Ease Out: nhanh lúc đầu, chậm dần về cuối.
            float easedProgress =
                1f - Mathf.Pow(1f - progress, 3f);

            int currentExp = Mathf.RoundToInt(
                Mathf.Lerp(0, targetExp, easedProgress)
            );

            int currentApple = Mathf.RoundToInt(
                Mathf.Lerp(0, targetApple, easedProgress)
            );

            if (expAddedText != null)
            {
                expAddedText.text =
                    $"<color=green>+{currentExp} EXP</color>";
            }

            if (totalAppleText != null)
            {
                totalAppleText.text =
                    $"Total: <color=red>+{currentApple} Apples</color>";
            }

            yield return null;
        }

        if (expAddedText != null)
            expAddedText.text = $"<color=green>+{targetExp} EXP</color>";

        if (totalAppleText != null)
        {
            totalAppleText.text =
                $"Total: <color=red>+{targetApple} Apples</color>";
        }
    }

    private IEnumerator CountdownRoutine()
    {
        startText.gameObject.SetActive(false);
        countdownText.gameObject.SetActive(true);
        changeMngBtn.SetActive(false);

        for (int i = 3; i >= 1; i--)
        {
            countdownText.text = i.ToString();
            yield return new WaitForSeconds(1f);
        }

        countdownText.text = "GO!";
        StartCoroutine(StartAfterIntro());

        yield return new WaitForSeconds(0.5f);

        countdownText.gameObject.SetActive(false);
        startPanel.SetActive(false);
    }
}
