using System;
using System.Collections.Generic;
using UnityEngine;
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

    [Header("Timing")]
    [SerializeField] private float bpm = 100f;
    [SerializeField] private float activationLeadTime = 0.5f;
    [SerializeField] private float phaseGap = 1f;

    [Header("Timing Accuracy")]
    [SerializeField] private float perfectWindow = 0.05f;
    [SerializeField] private float goodWindow = 0.15f;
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

        currentPhase = GamePhase.Waiting;

        StartCoroutine(StartAfterIntro());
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

        circleSpawner.RemoveCircle(circle);

        // Phân loại kết quả
        if (absoluteOffset <= perfectWindow)
        {
            ShowJudgement("PERFECT!", Color.green);
        }
        else
        {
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

            Debug.Log("ALL RHYTHM SEGMENTS COMPLETED!");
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

    private IEnumerator HideJudgement()
    {
        yield return new WaitForSeconds(judgementDisplayTime);

        judgementText.gameObject.SetActive(false);
        judgementCoroutine = null;
    }

    private IEnumerator StartAfterIntro()
    {
        yield return new WaitForSeconds(introDelay);

        StartDemo();
    }

    
}
