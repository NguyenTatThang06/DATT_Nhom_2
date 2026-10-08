using System.Collections;
using UnityEngine;
using TMPro;

public class ObjectManager : MonoBehaviour
{
    [SerializeField] private TMP_Text judgementText;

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

    private IEnumerator ShowJudgement(string text)
    {
        judgementText.text = text;
        judgementText.gameObject.SetActive(true);

        yield return new WaitForSeconds(1f);

        judgementText.gameObject.SetActive(false);
    }
}