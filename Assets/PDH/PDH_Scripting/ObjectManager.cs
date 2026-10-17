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
    [SerializeField] private RectTransform[] targetCircles;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private float bpm = 120f;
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

    private void CheckGameFinished()
    {
        if (gameFinished)
            return;

        if (!spawningFinished || activeNotes > 0)
            return;

        gameFinished = true;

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

        CircleNote note = Instantiate(
            movingCirclePrefab,
            target.parent
        );

        note.gameObject.SetActive(false);

        note.Initialize(target, this);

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
    private IEnumerator SpawnNotesRoutine()
    {
        for (int i = 0; i < maxNotes; i++)
        {
            SpawnNote(i);
            currentIndex++;

            yield return new WaitForSeconds(60f / bpm);
        }

        spawningFinished = true;
        CheckGameFinished();
    }
}