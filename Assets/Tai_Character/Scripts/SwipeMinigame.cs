using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.UI;

public class SwipeMinigame : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private TMP_Text directionText;
    [SerializeField] private Transform progressParent;
    [SerializeField] private Image progressStepPrefab;

    private Image[] progressSteps;
    private Vector2 startPosition;
    private float minSwipeDistance = 100f;
    private string[] directions = { "↑", "→", "↓", "←", "↑", "→" };
    private int currentIndex = 0;
    private bool isCompleted = false;

    public GameObject feedbackPrefab;
    public Transform feedbackSpawnPoint;
    public Transform feedbackParent;
    public Canvas feedbackCanvas;
    void ShowFeedback(string result)
    {
        GameObject feedback = Instantiate(
            feedbackPrefab,
            feedbackParent
        );

        Vector2 screenPosition = Camera.main.WorldToScreenPoint(
            feedbackSpawnPoint.position
        );

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            feedbackCanvas.transform as RectTransform,
            screenPosition,
            feedbackCanvas.worldCamera,
            out Vector2 localPosition
        );

        feedback.GetComponent<RectTransform>().localPosition = localPosition;

        SwipeFeedback feedbackScript = feedback.GetComponent<SwipeFeedback>();
        feedbackScript.Show(result);
    }

    private void Start()
    {
        CreateProgress();
        ShowCurrentDirection();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (isCompleted) return;

        startPosition = eventData.position;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (isCompleted) return;

        Vector2 swipe = eventData.position - startPosition;

        if (swipe.magnitude < minSwipeDistance)
        {
            Debug.Log("VUỐT QUÁ NGẮN");
            return;
        }

        string playerDirection;

        if (Mathf.Abs(swipe.x) > Mathf.Abs(swipe.y))
        {
            playerDirection = swipe.x > 0 ? "→" : "←";
        }
        else
        {
            playerDirection = swipe.y > 0 ? "↑" : "↓";
        }

        CheckDirection(playerDirection);
    }

    private void CheckDirection(string playerDirection)
    {
        if (playerDirection == directions[currentIndex])
        {
            Debug.Log("ĐÚNG! VUỐT " + playerDirection);

            ShowFeedback("PERFECT");

            currentIndex++;
            UpdateProgress();

            if (currentIndex >= directions.Length)
            {
                Debug.Log("HOÀN THÀNH CHUỖI!");
                directionText.text = "HOÀN THÀNH!";
                isCompleted = true;
            }
            else
            {
                ShowCurrentDirection();
            }
        }
        else
        {
            Debug.Log("SAI! PHẢI VUỐT " + directions[currentIndex]);

            ShowFeedback("MISS");

            directionText.text = "SAI!";

            currentIndex = 0;
            UpdateProgress();
            ShowCurrentDirection();
        }
    }

    private void ShowCurrentDirection()
    {
        directionText.text = directions[currentIndex];
    }

    private void CreateProgress()
    {
        progressSteps = new Image[directions.Length];

        for (int i = 0; i < directions.Length; i++)
        {
            progressSteps[i] = Instantiate(progressStepPrefab, progressParent);
        }

        UpdateProgress();
    }

    private void UpdateProgress()
    {
        for (int i = 0; i < progressSteps.Length; i++)
        {
            if (i < currentIndex)
            {
                progressSteps[i].transform.localScale = Vector3.one * 1.2f;
            }
            else
            {
                progressSteps[i].transform.localScale = Vector3.one;
            }
        }
    }
}