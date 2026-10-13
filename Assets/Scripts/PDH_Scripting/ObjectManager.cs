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
    [SerializeField] private RectTransform targetCircle;
    [SerializeField] private Transform[] spawnPoints;
    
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

            
            if (score >= 10f)
            {
                winPanel.SetActive(true);
            }
            else if (score >= 8f)
            {
                win80Panel.SetActive(false);
            }
            else if (score >= 7f)
            {
                win70Panel.SetActive(true);
            }
            else
            {
                losePanel.SetActive(true);
            }


            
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

        UpdateStars();
    }

    private void UpdateStars()
    {
        // Mốc 70%: 1 sao
        star70.sprite = score >= 7f ? yellowStar : greenStar;

        // Mốc 80%: 2 sao
        star80_1.sprite = score >= 8f ? yellowStar : greenStar;
        star80_2.sprite = score >= 8f ? yellowStar : greenStar;

        // Mốc 100%: 3 sao
        star100_1.sprite = score >= 10f ? yellowStar : greenStar;
        star100_2.sprite = score >= 10f ? yellowStar : greenStar;
        star100_3.sprite = score >= 10f ? yellowStar : greenStar;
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