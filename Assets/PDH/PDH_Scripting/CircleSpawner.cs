
using System.Collections.Generic;
using UnityEngine;

public class CircleSpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    [SerializeField] private BeatCircle circlePrefab;
    [SerializeField] private RectTransform circleContainer;
    [SerializeField] private int circleCount = 5;
    [SerializeField] private float spawnMargin = 100f;

    private List<BeatCircle> circles = new List<BeatCircle>();

    private BeatCircle activeCircle;

    
    public void SpawnCircles()
    {
        circles.Clear();
        activeCircle = null;

        float width = circleContainer.rect.width;

        // Calculate spacing between circles.
        float spacing = width / (circleCount + 1);

        for (int i = 0; i < circleCount; i++)
        {
            BeatCircle circle = Instantiate(
                circlePrefab,
                circleContainer
            );

            RectTransform rect =
                circle.GetComponent<RectTransform>();

            // Place circles in one horizontal row.
            float x = -width / 2 + spacing * (i + 1);

            rect.anchoredPosition = new Vector2(x, 0f);

            circle.Initialize(this);

            circles.Add(circle);
        }
    }


    
    public bool ActivateRandomCircle()
    {
        Debug.Log(
            "Before activation - activeCircle: " +
            (activeCircle == null ? "NULL" : "EXISTS")
        );

        if (activeCircle != null)
            return false;

        List<BeatCircle> availableCircles =
            new List<BeatCircle>();

        foreach (BeatCircle circle in circles)
        {
            if (circle != null)
                availableCircles.Add(circle);
        }

        if (availableCircles.Count == 0)
        {
            SpawnCircles();
            availableCircles.AddRange(circles);
        }

        if (availableCircles.Count == 0)
            return false;

        int randomIndex = Random.Range(0, availableCircles.Count);

        activeCircle = availableCircles[randomIndex];

        activeCircle.Activate();

        Debug.Log("Circle assigned successfully!");

        return true;
    }

    public void MissActiveCircle()
    {
        Debug.Log(
            "At deadline - activeCircle: " +
            (activeCircle == null ? "NULL" : "EXISTS")
        );

        if (activeCircle == null)
        {
            Debug.LogWarning("Cannot MISS: activeCircle is NULL!");
            return;
        }

        BeatCircle missedCircle = activeCircle;

        activeCircle = null;

        missedCircle.OnMiss();

        Debug.Log("MISS!");
    }

    public void OnCircleHit(BeatCircle circle)
    {
        Debug.Log("OnCircleHit called!");

        if (activeCircle != circle)
        {
            Debug.LogWarning("HIT rejected: Circle reference mismatch!");
            return;
        }

        activeCircle = null;

        Debug.Log("HIT!");
    }

    public void TryHitActiveCircle()
    {
        if (activeCircle == null)
            return;

        activeCircle.OnClicked();
    }

}
