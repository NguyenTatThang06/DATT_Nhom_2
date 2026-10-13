using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ObjectManager : MonoBehaviour
{
    [SerializeField] private TMP_Text judgementText;

    [SerializeField] private CircleNote movingCirclePrefab;
    [SerializeField] private RectTransform targetCircle;
    [SerializeField] private Transform[] spawnPoints;
    
    [SerializeField] private Slider progressSlider;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text resultText;

    private float score = 0f;
    private const int maxNotes = 10;
    private const float winScore = 8f;
    private bool gameFinished = false;

    private int currentIndex = 0;

    
    private void Start()
    {
        SpawnNextNote();
    }
    
    public void NoteFinished()
    {
        if (gameFinished) return;

        if (currentIndex >= maxNotes)
        {
            gameFinished = true;

            resultText.text = score >= winScore
                ? "YOU WIN!"
                : "YOU LOSE!";

            resultText.gameObject.SetActive(true);
            return;
        }
        
        SpawnNextNote();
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

    

    
    private void SpawnNote(int index)
    {
        CircleNote note = Instantiate(
            movingCirclePrefab,
            targetCircle.parent
        );

        note.gameObject.SetActive(false);

        note.Initialize(targetCircle, this);

        RectTransform noteRect = note.GetComponent<RectTransform>();
        noteRect.position = spawnPoints[index].position;

        note.gameObject.SetActive(true);
    }

    private IEnumerator ShowJudgement(string text)
    {
        judgementText.text = text;
        judgementText.gameObject.SetActive(true);

        yield return new WaitForSeconds(1f);

        judgementText.gameObject.SetActive(false);
    }
}