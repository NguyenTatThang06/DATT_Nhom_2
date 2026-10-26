using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ObjectManager : MonoBehaviour
{
    [Header("TEXT")]
    [SerializeField] private TMP_Text judgementText;
    public GameObject win70Panel;
    public GameObject win80Panel;
    public GameObject winPanel;
    public GameObject losePanel;

    [Header("OVERALL")]
    [SerializeField] private CircleNote movingCirclePrefab;
    [SerializeField] private CircleNote rottenApplePrefab;
    [SerializeField] private CircleNote unripeApplePrefab;
    
    [SerializeField] private RectTransform[] targetCircles;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private float bpm = 60f;

    [SerializeField, Range(0f, 0.5f)]
    private float earlyOffset = 0.5f;
    [SerializeField, Min(1)] private int maxNotes = 10;
    private int maxScore;
    
    [Range(0f, 1f)]
    [SerializeField] private float rottenAppleRate = 0.15f;
    [Range(0f, 1f)]
    [SerializeField] private float unripeAppleRate = 0.1f;

    private bool normalSpawningFinished = false;
    private bool rottenSpawningFinished = false;
    private bool unripeSpawningFinished = false;

    [Header("UNRIPE APPLES")]
    [SerializeField, Min(1)] private int unripeChainCount = 5;

    private int remainingUnripeApples = 0;

    
    
    [Header("PROGRESS BAR")]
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
    
    private const float winScore = 8f;
    private bool gameFinished = false;

    private int currentIndex = 0;
    private int activeNotes = 0;
    private bool spawningFinished = false;

    
    private void Start()
    {
        progressSlider.minValue = 0f;
        progressSlider.maxValue = maxNotes;
        progressSlider.value = 0f;

        scoreText.text = $"SCORE: 0.0/{maxNotes}";
    }

    private void PrepareAppleSequence()
    {
        // Every beat spawns one normal apple.
        maxScore = maxNotes;
        score = 0f;

        progressSlider.minValue = 0f;
        progressSlider.maxValue = maxScore;
        progressSlider.value = 0f;

        scoreText.text = $"SCORE: 0.0/{maxScore}";

        UpdateStars();
    }

    public bool ConsumeUnripeApple()
    {
        if (remainingUnripeApples <= 0)
            return false;

        remainingUnripeApples--;
        return true;
    }

    public void ActivateUnripeChain()
    {
        remainingUnripeApples = unripeChainCount;
        Debug.Log("CHAIN ACTIVATED: " + remainingUnripeApples);
    }
    
    public void UnripeAppleActivated()
    {
        if (gameFinished)
            return;

        ActivateUnripeChain();
        StartCoroutine(ShowJudgement("RIPENING"));
    }

    public void StartSpawning()
    {
        PrepareAppleSequence();

        normalSpawningFinished = false;
        rottenSpawningFinished = false;
        unripeSpawningFinished = false;
        spawningFinished = false;

        StartCoroutine(SpawnNotesRoutine());
        StartCoroutine(SpawnRottenApplesRoutine());
        StartCoroutine(SpawnUnripeApplesRoutine());
    }
    public void NoteFinished()
    {
        if (gameFinished)
        return;

        activeNotes--;

        if (activeNotes < 0)
            activeNotes = 0;

        CheckGameFinished();
    }

    private void SpawnNextNote()
    {
        if (currentIndex >= spawnPoints.Length)
        {
            Debug.Log("NoteSpawning END!");
            return;
        }

        SpawnNote(currentIndex);
        currentIndex++;
    }

    
    private void UpdateScore(float points)
    {
        if (gameFinished)
            return;

        score += points;
        score = Mathf.Clamp(score, 0f, maxScore);

        progressSlider.maxValue = maxScore;
        progressSlider.value = score;

        scoreText.text = $"SCORE: {score:0.0}/{maxScore}";

        UpdateStars();
    }

    private void UpdateStars()
    {
        star70.sprite = score >= maxScore * 0.7f ? yellowStar : greenStar;

        star80_1.sprite = score >= maxScore * 0.8f ? yellowStar : greenStar;
        star80_2.sprite = score >= maxScore * 0.8f ? yellowStar : greenStar;

        star100_1.sprite = score >= maxScore ? yellowStar : greenStar;
        star100_2.sprite = score >= maxScore ? yellowStar : greenStar;
        star100_3.sprite = score >= maxScore ? yellowStar : greenStar;
    }

    public void NoteHit()
    {
        if (gameFinished) return;

        UpdateScore(1f);
        StartCoroutine(ShowJudgement("PERFECT"));
    }

    public void NoteMiss()
    {
        if (gameFinished) return;

        
        StartCoroutine(ShowJudgement("MISS"));
    }

    public void NoteGood()
    {
        if (gameFinished) return;

        UpdateScore(0.5f);
        StartCoroutine(ShowJudgement("GOOD"));
    }
    public void RottenAppleClicked()
    {
        if (gameFinished) return;

        UpdateScore(-0.5f);
        StartCoroutine(ShowJudgement("ROTTEN!"));
    }

    private void CheckGameFinished()
    {
        if (gameFinished)
            return;

        if (!normalSpawningFinished || !rottenSpawningFinished || !unripeSpawningFinished)
            return;

        if(activeNotes > 0)
            return;


        spawningFinished = true;
        gameFinished = true;

        MusicManager music = FindFirstObjectByType<MusicManager>();

        if (music != null)
        {
            music.StopMusic();
        }

        float score70 = maxScore * 0.7f;
        float score80 = maxScore * 0.8f;
        float score100 = maxScore;

        if (score >= score100)
            winPanel.SetActive(true);
        else if (score >= score80)
            win80Panel.SetActive(true);
        else if (score >= score70)
            win70Panel.SetActive(true);
        else
            losePanel.SetActive(true);
    }

    
    private void SpawnNote(int index)
    {
        // Choose a random lane.
        int laneIndex = Random.Range(0, targetCircles.Length);
        RectTransform target = targetCircles[laneIndex];

        // Always spawn a normal apple.
        bool isChainApple = ConsumeUnripeApple();

        CircleNote prefabToSpawn = isChainApple
            ? unripeApplePrefab
            : movingCirclePrefab;

        CircleNote note = Instantiate(prefabToSpawn, target.parent);

        note.gameObject.SetActive(false);
        note.Initialize(target, this, false, isChainApple, false);

        RectTransform noteRect = note.GetComponent<RectTransform>();
        noteRect.position = spawnPoints[laneIndex].position;
        note.gameObject.SetActive(true);

        activeNotes++;
    }

    private void SpawnRottenApple()
    {
        if (targetCircles.Length == 0 ||
            spawnPoints.Length == 0 ||
            rottenApplePrefab == null)
        {
            return;
        }

        int laneIndex = Random.Range(
            0,
            Mathf.Min(targetCircles.Length, spawnPoints.Length)
        );

        RectTransform target = targetCircles[laneIndex];

        CircleNote note = Instantiate(
            rottenApplePrefab,
            target.parent
        );

        note.gameObject.SetActive(false);
        note.Initialize(target, this, true);

        RectTransform noteRect = note.GetComponent<RectTransform>();
        noteRect.position = spawnPoints[laneIndex].position;

        note.gameObject.SetActive(true);

        activeNotes++;
    }

    private void SpawnUnripeApple()
    {
        if (targetCircles.Length == 0 ||
            spawnPoints.Length == 0 ||
            unripeApplePrefab == null)
        {
            return;
        }

        int laneIndex = Random.Range(
            0,
            Mathf.Min(targetCircles.Length, spawnPoints.Length)
        );

        RectTransform target = targetCircles[laneIndex];

        CircleNote note = Instantiate(
            unripeApplePrefab,
            target.parent
        );

        note.gameObject.SetActive(false);
        note.Initialize(target, this, false, true, true);

        RectTransform noteRect = note.GetComponent<RectTransform>();
        noteRect.position = spawnPoints[laneIndex].position;

        note.gameObject.SetActive(true);

        activeNotes++;
    }

    private IEnumerator ShowJudgement(string text)
    {
        judgementText.text = text;
        judgementText.gameObject.SetActive(true);

        yield return new WaitForSeconds(1f);

        judgementText.gameObject.SetActive(false);
    }
    
    // private IEnumerator SpawnNotesRoutine()
    // {
    //     MusicManager musicManager = FindFirstObjectByType<MusicManager>();

    //     if (musicManager == null)
    //     {
    //         Debug.LogError("MusicManager not found!");
    //         yield break;
    //     }

    //     double beatInterval = 60.0 / bpm;
    //     double firstSpawnTime = musicManager.SongStartTime
    //                             + 1.0
    //                             - movingCirclePrefab.MoveTime;

    //     while (AudioSettings.dspTime < firstSpawnTime)
    //         yield return null;

    //     for (int i = 0; i < maxNotes; i++)
    //     {
    //         SpawnNote(i);
    //         currentIndex++;

    //         double nextSpawnTime = firstSpawnTime
    //                             + (i + 1) * beatInterval;

    //         while (AudioSettings.dspTime < nextSpawnTime)
    //             yield return null;
    //     }

    //     spawningFinished = true;
    //     CheckGameFinished();
    // }

    private IEnumerator SpawnNotesRoutine()
    {
        // Wait until the music starts
        MusicManager music = FindFirstObjectByType<MusicManager>();

        if (music == null)
            yield break;

        yield return new WaitUntil(
            () => AudioSettings.dspTime >= music.SongStartTime
        );

        // Skip the first beat
        double nextBeatTime = music.SongStartTime + (60.0 / bpm) - earlyOffset;

        for (int i = 0; i < maxNotes; i++)
        {
            while (AudioSettings.dspTime < nextBeatTime)
                yield return null;

            SpawnNote(i);
            currentIndex++;

            nextBeatTime += 60.0 / bpm;
        }

        normalSpawningFinished = true;
        CheckGameFinished();
    }

    private IEnumerator SpawnRottenApplesRoutine()
    {
        MusicManager music = FindFirstObjectByType<MusicManager>();

        if (music == null)
        {
            rottenSpawningFinished = true;
            CheckGameFinished();
            yield break;
        }

        yield return new WaitUntil(() =>
            AudioSettings.dspTime >= music.SongStartTime
        );

        double beatInterval = 60.0 / bpm;

        double firstBeatTime =
            music.SongStartTime + beatInterval - earlyOffset;

        int rottenCount = Mathf.RoundToInt(maxNotes * rottenAppleRate);

        if (maxNotes > 0 && rottenAppleRate > 0f)
            rottenCount = Mathf.Max(1, rottenCount);

        // No rotten apples to spawn.
        if (rottenCount <= 0)
        {
            rottenSpawningFinished = true;
            CheckGameFinished();
            yield break;
        }

        // Spread rotten apples across the whole normal-apple sequence.
        double totalDuration = (maxNotes - 1) * beatInterval;

        for (int i = 0; i < rottenCount; i++)
        {
            // Distribute hazards evenly across the song.
            double progress = (double)(i + 1) / (rottenCount + 1);

            double nextRottenTime =
                firstBeatTime + totalDuration * progress
                + beatInterval * 0.5;

            while (AudioSettings.dspTime < nextRottenTime)
                yield return null;

            SpawnRottenApple();
        }

        rottenSpawningFinished = true;
        CheckGameFinished();
    }

    private IEnumerator SpawnUnripeApplesRoutine()
    {
        MusicManager music = FindFirstObjectByType<MusicManager>();

        if (music == null)
        {
            CheckGameFinished();
            yield break;
        }

        yield return new WaitUntil(() =>
            AudioSettings.dspTime >= music.SongStartTime
        );

        double beatInterval = 60.0 / bpm;

        double firstBeatTime =
            music.SongStartTime + beatInterval - earlyOffset;

        int unripeCount = Mathf.RoundToInt(maxNotes * unripeAppleRate);

        if (maxNotes > 0 && unripeAppleRate > 0f)
            unripeCount = Mathf.Max(1, unripeCount);

        double totalDuration = Mathf.Max(0, maxNotes - 1) * beatInterval;

        for (int i = 0; i < unripeCount; i++)
        {
            double progress = (double)(i + 1) / (unripeCount + 1);

            double spawnTime =
                firstBeatTime + totalDuration * progress
                + beatInterval * 0.25;

            while (AudioSettings.dspTime < spawnTime)
                yield return null;

            SpawnUnripeApple();
        }

        unripeSpawningFinished = true;
        CheckGameFinished();
    }

}