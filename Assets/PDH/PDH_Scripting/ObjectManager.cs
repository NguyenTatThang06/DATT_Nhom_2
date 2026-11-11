using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ObjectManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text judgementText;
    [SerializeField] private TMP_Text comboText;
    [SerializeField] private TMP_Text appleText;
    [SerializeField] private TMP_Text highestComboText;
    [SerializeField] private TMP_Text totalAppleText;
    [SerializeField] private TMP_Text expAddedText;
    [SerializeField] private float rewardCountDuration = 1.5f;
    public GameObject win70Panel;
    public GameObject win80Panel;
    public GameObject winPanel;
    public GameObject losePanel;
    public GameObject win1stStar;
    public GameObject win2ndStar;
    public GameObject win3rdStar;

    

    [Header("OVERALL")]
    [SerializeField] private CircleNote movingCirclePrefab;
    [SerializeField] private CircleNote rottenApplePrefab;
    [SerializeField] private CircleNote unripeApplePrefab;
    
    [SerializeField] private RectTransform[] targetCircles;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private RectTransform effectParent;
    [SerializeField] private float bpm = 60f;

    [SerializeField, Range(0f, 1f)]
    private float earlyOffset = 0.5f;
    [SerializeField, Min(1)] private int maxNotes = 10;
    private int maxScore;
    
    [Range(0f, 1f)]
    [SerializeField] private float rottenAppleRate = 0.15f;
    [Range(0f, 1f)]
    [SerializeField] private float unripeAppleRate = 0.1f;

    [Min(0f)]
    [SerializeField] private float spawnSafetyMargin = 0.2f;

    private bool normalSpawningFinished = false;
    private bool rottenSpawningFinished = false;
    private bool unripeSpawningFinished = false;

    [Header("UNRIPE APPLES")]
    [SerializeField, Min(1)] private int unripeChainCount = 5;

    private int remainingUnripeApples = 0;
    private float score70 = 0f;
    private float score80 = 0f;
    private float score100 = 0f;

    public GameObject exitBtn;
    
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
    
    //private const float winScore = 8f;
    private int currentCombo = 0;
    private int highestCombo = 0;
    private int normalAppleCount = 0;
    private int totalApple = 0;
    private bool gameFinished = false;

    //private int currentIndex = 0;
    private int activeNotes = 0;
    //private bool spawningFinished = false;

    
    private void Start()
    {
        progressSlider.minValue = 0f;
        progressSlider.maxValue = maxNotes;
        progressSlider.value = 0f;

        scoreText.text = $"SCORE: 0.0/{maxNotes}";

        currentCombo = 0;
        highestCombo = 0;
        normalAppleCount = 0;

        exitBtn.SetActive(false);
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

        ResetCombo();
        ActivateUnripeChain();
        StartCoroutine(ShowJudgement("RIPENING"));
    }

    public void StartSpawning()
    {
        PrepareAppleSequence();

        normalSpawningFinished = false;
        rottenSpawningFinished = false;
        unripeSpawningFinished = false;
        //spawningFinished = false;

        StartCoroutine(SpawnNotesRoutine());
        //StartCoroutine(SpawnNotesRoutineV2());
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

    // private void SpawnNextNote()
    // {
    //     if (currentIndex >= spawnPoints.Length)
    //     {
    //         Debug.Log("NoteSpawning END!");
    //         return;
    //     }

    //     SpawnNote(currentIndex);
    //     currentIndex++;
    // }

    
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

    private void IncreaseCombo()
    {
        currentCombo++;
        if (currentCombo > highestCombo)
        {
            
            highestCombo = currentCombo;
        }
        if (comboText != null)
        {
            if(currentCombo >= 2)
            {
                comboText.text = $"Combo <color=yellow>{currentCombo}</color>";
                comboText.gameObject.SetActive(true);
            }
            else
            {
                comboText.gameObject.SetActive(false);
            }
        }

        //Debug.Log($"Current Combo: {currentCombo} | Highest Combo: {highestCombo}");
    }

    private void ResetCombo()
    {
        currentCombo = 0;

        if(comboText != null)
        {
            comboText.gameObject.SetActive(false);
        }
        //Debug.Log($"Combo Reset | Current: {currentCombo} | Highest: {highestCombo}");
    }

    private void CalculateBonus()
    {
        int bonusApple = Mathf.FloorToInt(normalAppleCount * ((float)highestCombo/maxNotes));
        totalApple = normalAppleCount + bonusApple;
    }
    public void NoteHit()
    {
        if (gameFinished) return;

        IncreaseCombo();
        UpdateScore(1f);
        StartCoroutine(ShowJudgement("PERFECT"));
        normalAppleCount++;
        appleText.text = $"Apple <color=green>{normalAppleCount}</color>";
    }

    public void NoteMiss()
    {
        if (gameFinished) return;

        ResetCombo();
        StartCoroutine(ShowJudgement("MISS"));
    }

    public void NoteGood()
    {
        if (gameFinished) return;

        ResetCombo();
        UpdateScore(0.5f);
        StartCoroutine(ShowJudgement("GOOD"));
    }
    public void RottenAppleClicked()
    {
        if (gameFinished) return;

        ResetCombo();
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


        //spawningFinished = true;
        gameFinished = true;
        CalculateBonus();
        appleText.gameObject.SetActive(false);
        comboText.gameObject.SetActive(false);

        //totalAppleText.text = $"Total: <color=red>+{totalApple} Apples</color>";
        highestComboText.text = $"Highest Combo: <color=yellow>{highestCombo}</color>";



        MusicManager music = FindFirstObjectByType<MusicManager>();

        if (music != null)
        {
            music.StopMusic();
        }

        score70 = maxScore * 0.7f;
        score80 = maxScore * 0.8f;
        score100 = maxScore;

        int earnedExp = 0;

        if(score >= score100)
        {
            earnedExp = 300;
            //expAddedText.text = $"<color=green>+300 EXP</color>";
            winPanel.SetActive(true);
            win1stStar.SetActive(false);
            win2ndStar.SetActive(false);
            win3rdStar.SetActive(true);
            // highestComboText.gameObject.SetActive(true);
            // totalAppleText.gameObject.SetActive(true);
            // PlayerDataManager.Instance.AddApple(totalApple);
            // PlayerDataManager.Instance.AddExp(300);
        }
        else if(score >= score80)
        {
            earnedExp = 200;
            //expAddedText.text = $"<color=green>+300 EXP</color>";
            winPanel.SetActive(true);
            win1stStar.SetActive(false);
            win2ndStar.SetActive(true);
            win3rdStar.SetActive(false);
            // highestComboText.gameObject.SetActive(true);
            // totalAppleText.gameObject.SetActive(true);
            // PlayerDataManager.Instance.AddApple(totalApple);
            // PlayerDataManager.Instance.AddExp(200);
        }
        else if(score >= score70)
        {
            earnedExp = 100;
            //expAddedText.text = $"<color=green>+300 EXP</color>";
            winPanel.SetActive(true);
            win1stStar.SetActive(true);
            win2ndStar.SetActive(false);
            win3rdStar.SetActive(false);
            // highestComboText.gameObject.SetActive(true);
            // totalAppleText.gameObject.SetActive(true);
            // PlayerDataManager.Instance.AddApple(totalApple);
            // PlayerDataManager.Instance.AddExp(100);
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
        
        if(score <= 0)
        {
            return;
        }
        
        if(score >= score100)
        {
            PlayerDataManager.Instance.AddApple(totalApple);
            PlayerDataManager.Instance.AddExp(300);
            exitBtn.SetActive(true);
        }
        else if(score >= score80)
        {
            PlayerDataManager.Instance.AddApple(totalApple);
            PlayerDataManager.Instance.AddExp(200);
            exitBtn.SetActive(true);
        }
        else if(score >= score70)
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


    private double AvoidNormalBeatTime(
        double candidateTime,
        double firstBeatTime,
        double beatInterval)
    {
        double margin = Mathf.Min(
            spawnSafetyMargin,
            (float)beatInterval * 0.25f
        );

        for (int i = 0; i < maxNotes; i++)
        {
            double normalBeatTime =
                firstBeatTime + i * beatInterval;

            if (System.Math.Abs(candidateTime - normalBeatTime) < margin)
            {
                candidateTime = normalBeatTime + margin;
            }
        }

        return candidateTime;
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
        note.Initialize(target, this, false, isChainApple, false, effectParent);

        RectTransform noteRect = note.GetComponent<RectTransform>();
        noteRect.position = spawnPoints[laneIndex].position;
        note.gameObject.SetActive(true);

        activeNotes++;
    }

    // private void SpawnNormalNoteAtLane(int index, int laneIndex)
    // {
    //     RectTransform target = targetCircles[laneIndex];

    //     bool isChainApple = ConsumeUnripeApple();

    //     CircleNote prefabToSpawn = isChainApple
    //         ? unripeApplePrefab
    //         : movingCirclePrefab;

    //     CircleNote note = Instantiate(prefabToSpawn, target.parent);

    //     note.gameObject.SetActive(false);
    //     note.Initialize(target, this, false, isChainApple, false);

    //     RectTransform noteRect = note.GetComponent<RectTransform>();
    //     noteRect.position = spawnPoints[laneIndex].position;

    //     note.gameObject.SetActive(true);

    //     activeNotes++;
    // }

    // private void SpawnNoteSafe(int index)
    // {
    //     int laneIndex;

    //     if (!FindSafeNormalLane(out laneIndex))
    //     {
    //         // Không có lane an toàn thì thử lại sau.
    //         StartCoroutine(RetrySpawnNormalNote(index));
    //         return;
    //     }

    //     RectTransform target = targetCircles[laneIndex];

    //     bool isChainApple = ConsumeUnripeApple();

    //     CircleNote prefabToSpawn = isChainApple
    //         ? unripeApplePrefab
    //         : movingCirclePrefab;

    //     CircleNote note = Instantiate(prefabToSpawn, target.parent);

    //     note.gameObject.SetActive(false);
    //     note.Initialize(target, this, false, isChainApple, false);

    //     RectTransform noteRect = note.GetComponent<RectTransform>();
    //     noteRect.position = spawnPoints[laneIndex].position;

    //     note.gameObject.SetActive(true);

    //     activeNotes++;
    // }

    private void SpawnRottenApple(int laneIndex)
    {
        if (targetCircles.Length == 0 ||
            spawnPoints.Length == 0 ||
            rottenApplePrefab == null)
        {
            return;
        }

        // int laneIndex = Random.Range(
        //     0,
        //     Mathf.Min(targetCircles.Length, spawnPoints.Length)
        // );

        RectTransform target = targetCircles[laneIndex];

        CircleNote note = Instantiate(
            rottenApplePrefab,
            target.parent
        );

        note.gameObject.SetActive(false);
        note.Initialize(target, this, true, effects:effectParent);

        RectTransform noteRect = note.GetComponent<RectTransform>();
        noteRect.position = spawnPoints[laneIndex].position;

        note.gameObject.SetActive(true);

        activeNotes++;
    }

    private void SpawnUnripeApple(int laneIndex)
    {
        if (targetCircles.Length == 0 ||
            spawnPoints.Length == 0 ||
            unripeApplePrefab == null)
        {
            return;
        }

        // int laneIndex = Random.Range(
        //     0,
        //     Mathf.Min(targetCircles.Length, spawnPoints.Length)
        // );

        RectTransform target = targetCircles[laneIndex];

        CircleNote note = Instantiate(
            unripeApplePrefab,
            target.parent
        );

        note.gameObject.SetActive(false);
        note.Initialize(target, this, false, true, true, effectParent);

        RectTransform noteRect = note.GetComponent<RectTransform>();
        noteRect.position = spawnPoints[laneIndex].position;

        note.gameObject.SetActive(true);

        activeNotes++;
    }

    private bool IsSpawnPositionSafe(int laneIndex)
    {
        Vector3 spawnPosition = spawnPoints[laneIndex].position;

        CircleNote[] activeNotes =
            FindObjectsByType<CircleNote>(FindObjectsSortMode.None);

        foreach (CircleNote note in activeNotes)
        {
            if (note == null || !note.gameObject.activeInHierarchy)
                continue;

            RectTransform noteRect = note.GetComponent<RectTransform>();

            if (noteRect == null)
                continue;

            float width =
                noteRect.rect.width * noteRect.lossyScale.x;

            float height =
                noteRect.rect.height * noteRect.lossyScale.y;

            float safeDistance = Mathf.Max(width, height) * 1.1f;

            float distance = Vector2.Distance(
                spawnPosition,
                noteRect.position
            );

            if (distance < safeDistance)
                return false;
        }

        return true;
    }

    private bool TryGetSafeLane(out int laneIndex)
    {
        laneIndex = -1;

        int laneCount = Mathf.Min(
            targetCircles.Length,
            spawnPoints.Length
        );

        if (laneCount == 0)
            return false;

        int startIndex = Random.Range(0, laneCount);

        for (int i = 0; i < laneCount; i++)
        {
            int candidateLane = (startIndex + i) % laneCount;

            if (IsSpawnPositionSafe(candidateLane))
            {
                laneIndex = candidateLane;
                return true;
            }
        }

        return false;
    }

    // private bool IsLaneOccupiedByHazard(int laneIndex)
    // {
    //     CircleNote[] activeNotes =
    //         FindObjectsByType<CircleNote>(FindObjectsSortMode.None);

    //     foreach (CircleNote note in activeNotes)
    //     {
    //         if (note == null || !note.gameObject.activeInHierarchy)
    //             continue;

    //         if (!note.IsRottenApple && !note.IsUnripeApple)
    //             continue;

    //         if (note.TargetCircle == targetCircles[laneIndex])
    //             return true;
    //     }

    //     return false;
    // }

    // private bool FindSafeNormalLane(out int laneIndex)
    // {
    //     laneIndex = -1;

    //     int laneCount = Mathf.Min(
    //         targetCircles.Length,
    //         spawnPoints.Length
    //     );

    //     if (laneCount == 0)
    //         return false;

    //     int startIndex = Random.Range(0, laneCount);

    //     for (int i = 0; i < laneCount; i++)
    //     {
    //         int candidateLane = (startIndex + i) % laneCount;

    //         if (!IsLaneOccupiedByHazard(candidateLane))
    //         {
    //             laneIndex = candidateLane;
    //             return true;
    //         }
    //     }

    //     return false;
    // }

    // private bool FindLowestRiskLane(out int laneIndex)
    // {
    //     laneIndex = -1;

    //     if (targetCircles == null || spawnPoints == null)
    //         return false;

    //     int laneCount = Mathf.Min(targetCircles.Length, spawnPoints.Length);

    //     if (laneCount == 0)
    //         return false;

    //     CircleNote[] activeNotes =
    //         FindObjectsByType<CircleNote>(FindObjectsSortMode.None);

    //     int lowestHazardCount = int.MaxValue;
    //     int bestLaneCount = 0;

    //     for (int i = 0; i < laneCount; i++)
    //     {
    //         if (targetCircles[i] == null)
    //             continue;

    //         int hazardCount = 0;

    //         foreach (CircleNote note in activeNotes)
    //         {
    //             if (note == null || !note.gameObject.activeInHierarchy)
    //                 continue;

    //             if (!note.IsRottenApple && !note.IsUnripeApple)
    //                 continue;

    //             if (note.TargetCircle == targetCircles[i])
    //                 hazardCount++;
    //         }

    //         if (hazardCount < lowestHazardCount)
    //         {
    //             lowestHazardCount = hazardCount;
    //             laneIndex = i;
    //             bestLaneCount = 1;
    //         }
    //         else if (hazardCount == lowestHazardCount)
    //         {
    //             bestLaneCount++;

    //             // Randomly choose between equally safe lanes
    //             if (Random.Range(0, bestLaneCount) == 0)
    //                 laneIndex = i;
    //         }
    //     }

    //     return laneIndex != -1;
    // }

    // private int FindAnyLane()
    // {
    //     int laneCount = Mathf.Min(
    //         targetCircles.Length,
    //         spawnPoints.Length
    //     );

    //     if (laneCount == 0)
    //         return -1;

    //     return Random.Range(0, laneCount);
    // }

    private IEnumerator ShowJudgement(string text)
    {
        judgementText.text = text;
        judgementText.gameObject.SetActive(true);

        yield return new WaitForSeconds(1f);

        //judgementText.gameObject.SetActive(false);
    }
    
    
    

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
            //SpawnNoteSafe(i);
            //currentIndex++;

            nextBeatTime += 60.0 / bpm;

            // while (AudioSettings.dspTime < nextBeatTime)
            //     yield return null;

            // int laneIndex;

            // while (!FindSafeNormalLane(out laneIndex))
            // {
            //     yield return null;
            // }

            // SpawnNormalNoteAtLane(i, laneIndex);

            // nextBeatTime += 60.0 / bpm;
        }

        normalSpawningFinished = true;
        CheckGameFinished();
    }

    // private IEnumerator SpawnNotesRoutineV2()
    // {
    //     MusicManager music = FindFirstObjectByType<MusicManager>();

    //     if (music == null)
    //     {
    //         normalSpawningFinished = true;
    //         CheckGameFinished();
    //         yield break;
    //     }

    //     // Wait until the song starts
    //     yield return new WaitUntil(
    //         () => AudioSettings.dspTime >= music.SongStartTime
    //     );

    //     double beatInterval = 60.0 / bpm;
    //     double nextBeatTime = music.SongStartTime
    //                         + beatInterval
    //                         - earlyOffset;

    //     for (int i = 0; i < maxNotes; i++)
    //     {
    //         // Wait for the scheduled beat
    //         while (AudioSettings.dspTime < nextBeatTime)
    //             yield return null;

    //         // Find the lowest-risk lane
    //         if (FindLowestRiskLane(out int laneIndex))
    //         {
    //             SpawnNormalNoteAtLane(i, laneIndex);
    //         }

    //         // Always advance according to the original beat schedule
    //         nextBeatTime += beatInterval;
    //     }

    //     normalSpawningFinished = true;
    //     CheckGameFinished();
    // }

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

            nextRottenTime = AvoidNormalBeatTime(
                nextRottenTime,
                firstBeatTime,
                beatInterval
            );
            
            while (AudioSettings.dspTime < nextRottenTime)
                yield return null;

            int laneIndex;

            while (!TryGetSafeLane(out laneIndex))
            {
                yield return new WaitForSeconds(0.1f);
            }

            SpawnRottenApple(laneIndex);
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

            spawnTime = AvoidNormalBeatTime(
                spawnTime,
                firstBeatTime,
                beatInterval
            );
            
            while (AudioSettings.dspTime < spawnTime)
                yield return null;

            int laneIndex;

            while (!TryGetSafeLane(out laneIndex))
            {
                yield return new WaitForSeconds(0.1f);
            }

            SpawnUnripeApple(laneIndex);
        }

        unripeSpawningFinished = true;
        CheckGameFinished();
    }

    private IEnumerator AnimateRewards(int targetExp, int targetApple)
    {
        float elapsed = 0f;

        expAddedText.text = "<color=green>+0 EXP</color>";
        totalAppleText.text = "Total: <color=red>+0 Apples</color>";

        while (elapsed < rewardCountDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(
                elapsed / rewardCountDuration
            );

            // Ease Out: chạy nhanh lúc đầu, chậm dần về cuối
            float easedProgress = 1f - Mathf.Pow(1f - progress, 3f);

            int currentExp = Mathf.RoundToInt(
                Mathf.Lerp(0, targetExp, easedProgress)
            );

            int currentApple = Mathf.RoundToInt(
                Mathf.Lerp(0, targetApple, easedProgress)
            );

            expAddedText.text = $"<color=green>+{currentExp} EXP</color>";

            totalAppleText.text =
                $"Total: <color=red>+{currentApple} Apples</color>";

            yield return null;
        }

        // Đảm bảo kết quả cuối cùng chính xác
        expAddedText.text = $"<color=green>+{targetExp} EXP</color>";

        totalAppleText.text =
            $"Total: <color=red>+{targetApple} Apples</color>";
    }

    // private IEnumerator RetrySpawnNormalNote(int index)
    // {
    //     int laneIndex = -1;

    //     while (!FindSafeNormalLane(out laneIndex))
    //     {
    //         yield return new WaitForSeconds(0.1f);
    //     }

    //     SpawnNormalNoteAtLane(index, laneIndex);
    // }
}