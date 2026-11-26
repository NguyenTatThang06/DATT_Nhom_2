using System;
using System.Collections.Generic;
using UnityEngine;

public class CircleSpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    [SerializeField] private BeatCircle circlePrefab;
    [SerializeField] private RectTransform circleContainer;
    [SerializeField] private float spawnMargin = 100f;

    [Header("Spawn Row")]
    [SerializeField] private float spawnRowY = 0f;
    //[SerializeField] private float spawnMargin = 50f;

    private readonly List<BeatCircle> circles =
        new List<BeatCircle>();

    public BeatCircle SpawnCircle(
        Func<BeatCircle, bool> onClicked,
        Vector2 spawnPosition)
    {
        BeatCircle circle = Instantiate(circlePrefab, circleContainer);

        RectTransform rect = circle.GetComponent<RectTransform>();
        rect.anchoredPosition = spawnPosition;

        circle.Initialize(onClicked);

        circles.Add(circle);

        return circle;
    }

    private Vector2 GetRandomPosition(int index, int total)
    {
        Rect rect = circleContainer.rect;

        float minX = rect.xMin + spawnMargin;
        float maxX = rect.xMax - spawnMargin;

        float spacing = (maxX - minX) / (total + 1);

        float x = minX + spacing * (index + 1);

        return new Vector2(x, spawnRowY);
    }

    public void RemoveCircle(BeatCircle circle)
    {
        circles.Remove(circle);
    }

    public void MissCircle(BeatCircle circle)
    {
        if (circle == null)
            return;

        circles.Remove(circle);
        circle.OnMiss();
    }

    public void ClearAll()
    {
        foreach (BeatCircle circle in circles)
        {
            if (circle != null)
                circle.RemoveWithoutResult();
        }

        circles.Clear();
    }

    public List<Vector2> GenerateSpawnPositions(int total)
    {
        List<Vector2> positions = new List<Vector2>();

        if (total <= 0)
            return positions;

        Rect rect = circleContainer.rect;

        float minX = rect.xMin + spawnMargin;
        float maxX = rect.xMax - spawnMargin;

        float availableWidth = maxX - minX;
        float spacing = availableWidth / total;

        for (int i = 0; i < total; i++)
        {
            float x = minX + spacing * (i + 0.5f);

            positions.Add(new Vector2(x, spawnRowY));
        }

        // Random thứ tự vị trí
        for (int i = 0; i < positions.Count; i++)
        {
            int randomIndex =
                UnityEngine.Random.Range(i, positions.Count);

            Vector2 temp = positions[i];
            positions[i] = positions[randomIndex];
            positions[randomIndex] = temp;
        }

        return positions;
    }
}
