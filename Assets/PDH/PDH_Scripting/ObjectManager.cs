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
    [SerializeField, Range(0f, 1f)] private float rottenAppleChance = 0.25f;
    [SerializeField] private RectTransform[] targetCircles;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private float bpm = 60f;

    [SerializeField, Range(0f, 0.5f)]
    private float earlyOffset = 0.5f;
    [SerializeField, Min(1)] private int maxNotes = 10;

    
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

        progressSlider.value = score;
        scoreText.text = $"SCORE: {score:0.0}/{maxNotes}";
        //StartCoroutine(SpawnNotesRoutine());
    }
    
    public void StartSpawning()
    {
        StartCoroutine(SpawnNotesRoutine());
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
        score = Mathf.Clamp(score, 0f, maxNotes);

        progressSlider.value = score;

        scoreText.text = $"SCORE: {score:0.0}/{maxNotes}";

        UpdateStars();
    }

    private void UpdateStars()
    {
        star70.sprite = score >= maxNotes * 0.7f
            ? yellowStar : greenStar;

        star80_1.sprite = score >= maxNotes * 0.8f
            ? yellowStar : greenStar;
        star80_2.sprite = score >= maxNotes * 0.8f
            ? yellowStar : greenStar;

        star100_1.sprite = score >= maxNotes
            ? yellowStar : greenStar;
        star100_2.sprite = score >= maxNotes
            ? yellowStar : greenStar;
        star100_3.sprite = score >= maxNotes
            ? yellowStar : greenStar;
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

        if (!spawningFinished || activeNotes > 0)
            return;

        gameFinished = true;

        MusicManager music = FindFirstObjectByType<MusicManager>();

        if (music != null)
        {
            music.StopMusic();
        }

        float score70 = maxNotes * 0.7f;
        float score80 = maxNotes * 0.8f;
        float score100 = maxNotes;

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
        int laneIndex = Random.Range(0, targetCircles.Length);

        RectTransform target = targetCircles[laneIndex];

        // CircleNote note = Instantiate(
        //     movingCirclePrefab,
        //     target.parent
        // );

        //note.gameObject.SetActive(false);

        bool isRotten = Random.value < rottenAppleChance;

        CircleNote prefabToSpawn = isRotten
            ? rottenApplePrefab
            : movingCirclePrefab;

        CircleNote note = Instantiate(prefabToSpawn, target.parent);

        note.gameObject.SetActive(false);
        note.Initialize(target, this, isRotten);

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

        spawningFinished = true;
        CheckGameFinished();
    }

}