using System.Collections;
using UnityEngine;
using TMPro;

public class ObjectManager : MonoBehaviour
{
    [SerializeField] private TMP_Text judgementText;

    [SerializeField] private CircleNote movingCirclePrefab;
    [SerializeField] private RectTransform targetCircle;
    [SerializeField] private Transform[] spawnPoints;

    private int currentIndex = 0;

    
    private void Start()
    {
        SpawnNextNote();
    }
    
    public void NoteFinished()
    {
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

    public void NoteHit()
    {
        StartCoroutine(ShowJudgement("PERFECT"));
    }

    public void NoteMiss()
    {
        StartCoroutine(ShowJudgement("MISS"));
    }

    public void NoteGood()
    {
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