
using System;
using System.Collections.Generic;
using UnityEngine;

public class RandomBeatNoteSpawner : MonoBehaviour
{
    [Header("Music")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private float bpm = 122f;
    [SerializeField] private float beatOffsetSeconds = 0f;
    [SerializeField] private float startDelaySeconds = 2f;

    [Header("Notes")]
    [SerializeField] private GameObject notePrefab;
    [SerializeField] private Transform noteParent;
    [SerializeField] private Transform[] laneSpawnPoints;

    // Thời gian thực tế để một nốt rơi đến vạch chạm.
    [SerializeField] private float noteFallDuration = 1.5f;

    [Header("Random Rhythm")]
    [Range(1, 4)]
    [SerializeField] private int subdivisionsPerBeat = 2;

    [Range(0f, 1f)]
    [SerializeField] private float chanceOnBeat = 0.8f;

    [Range(0f, 1f)]
    [SerializeField] private float offBeatChanceMultiplier = 0.45f;

    [Min(1)]
    [SerializeField] private int minStepsBetweenNotes = 1;

    [Min(1)]
    [SerializeField] private int maxSameLaneInRow = 2;

    // 0 = ngẫu nhiên mỗi lần khởi tạo.
    // Số khác 0 = giữ mẫu cố định để kiểm thử.
    [SerializeField] private int randomSeed = 0;

    private struct ScheduledNote
    {
        public double hitTime;
        public int lane;
    }

    private readonly List<ScheduledNote> chart =
        new List<ScheduledNote>();

    private int nextNoteIndex;
    private double musicStartDspTime;

    private void Start()
    {
        if (!ValidateSetup())
        {
            enabled = false;
            return;
        }

        GenerateChart();

        // Chừa đủ thời gian để nốt đầu tiên rơi trước nhịp đầu.
        double delay = Math.Max(
            (double)startDelaySeconds,
            (double)noteFallDuration + 0.2
        );

        musicStartDspTime = AudioSettings.dspTime + delay;

        musicSource.Stop();
        musicSource.time = 0f;
        musicSource.PlayScheduled(musicStartDspTime);
    }

    private bool ValidateSetup()
    {
        if (musicSource == null ||
            musicSource.clip == null ||
            notePrefab == null ||
            laneSpawnPoints == null ||
            laneSpawnPoints.Length == 0 ||
            bpm <= 0f ||
            noteFallDuration <= 0f)
        {
            Debug.LogError(
                "RandomBeatNoteSpawner: Thiếu thiết lập. " +
                "Hãy kiểm tra Music Source, Note Prefab, " +
                "Lane Spawn Points, BPM và Note Fall Duration."
            );
            return false;
        }

        bool isUI = notePrefab.GetComponent<RectTransform>() != null;

        if (isUI && noteParent == null)
        {
            Debug.LogError(
                "Prefab là UI. Hãy gán Note Parent trong Inspector."
            );
            return false;
        }

        return true;
    }

    private void Update()
    {
        double now = AudioSettings.dspTime;

        while (nextNoteIndex < chart.Count)
        {
            ScheduledNote note = chart[nextNoteIndex];

            double spawnTime =
                musicStartDspTime +
                note.hitTime -
                noteFallDuration;

            if (now < spawnTime)
                break;

            SpawnNote(note.lane);
            nextNoteIndex++;
        }
    }

    private void SpawnNote(int lane)
    {
        Transform spawnPoint = laneSpawnPoints[lane];

        // UI prefab cần được tạo bên trong vùng UI.
        if (notePrefab.GetComponent<RectTransform>() != null)
        {
            GameObject note = Instantiate(notePrefab, noteParent);

            note.transform.position = spawnPoint.position;
            note.transform.rotation = spawnPoint.rotation;
        }
        else
        {
            Instantiate(
                notePrefab,
                spawnPoint.position,
                spawnPoint.rotation
            );
        }
    }

    private void GenerateChart()
    {
        chart.Clear();
        nextNoteIndex = 0;

        int seed = randomSeed == 0
            ? unchecked(Environment.TickCount * 397 ^ GetInstanceID())
            : randomSeed;

        System.Random rng = new System.Random(seed);

        double beatDuration = 60.0 / bpm;
        double stepDuration =
            beatDuration / subdivisionsPerBeat;

        double songLength = musicSource.clip.length;
        double availableLength =
            songLength - beatOffsetSeconds;

        if (availableLength < 0)
        {
            Debug.LogError(
                "Beat Offset lớn hơn thời lượng bài nhạc."
            );
            return;
        }

        int totalSteps =
            (int)Math.Floor(availableLength / stepDuration) + 1;

        int lastNoteStep = -99999;
        int lastLane = -1;
        int sameLaneCount = 0;

        for (int step = 0; step < totalSteps; step++)
        {
            bool isMainBeat =
                step % subdivisionsPerBeat == 0;

            double chance = isMainBeat
                ? chanceOnBeat
                : chanceOnBeat * offBeatChanceMultiplier;

            // Luôn có một nốt đầu tiên.
            bool shouldSpawn =
                step == 0 || rng.NextDouble() < chance;

            if (!shouldSpawn)
                continue;

            if (lastNoteStep >= 0 &&
                step - lastNoteStep < minStepsBetweenNotes)
            {
                continue;
            }

            int lane = ChooseLane(
                rng,
                lastLane,
                sameLaneCount
            );

            chart.Add(new ScheduledNote
            {
                hitTime =
                    beatOffsetSeconds + step * stepDuration,
                lane = lane
            });

            if (lane == lastLane)
            {
                sameLaneCount++;
            }
            else
            {
                lastLane = lane;
                sameLaneCount = 1;
            }

            lastNoteStep = step;
        }

        Debug.Log($"Đã tạo {chart.Count} nốt ngẫu nhiên.");
    }

    private int ChooseLane(
        System.Random rng,
        int previousLane,
        int sameLaneCount)
    {
        List<int> candidates = new List<int>();

        for (int i = 0; i < laneSpawnPoints.Length; i++)
        {
            bool repeatedTooMuch =
                laneSpawnPoints.Length > 1 &&
                i == previousLane &&
                sameLaneCount >= maxSameLaneInRow;

            if (!repeatedTooMuch)
            {
                candidates.Add(i);
            }
        }

        return candidates[rng.Next(candidates.Count)];
    }
}
