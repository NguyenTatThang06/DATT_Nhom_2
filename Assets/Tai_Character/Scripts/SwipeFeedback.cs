using UnityEngine;
using TMPro;
using System.Collections;

public class SwipeFeedback : MonoBehaviour
{
    public TMP_Text feedbackText;

    public float moveDistance = 80f;
    public float duration = 0.7f;

    public void Show(string result)
    {
        feedbackText.text = result;

        StartCoroutine(AnimateFeedback());
    }

    IEnumerator AnimateFeedback()
    {
        Vector3 startPos = transform.localPosition;
        Vector3 endPos = startPos + Vector3.up * moveDistance;

        Color startColor = feedbackText.color;

        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;

            float t = time / duration;

            transform.localPosition = Vector3.Lerp(startPos, endPos, t);

            Color color = startColor;
            color.a = Mathf.Lerp(1f, 0f, t);
            feedbackText.color = color;

            yield return null;
        }

        Destroy(gameObject);
    }
}