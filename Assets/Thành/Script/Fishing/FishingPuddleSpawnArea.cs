using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class FishingPuddleSpawnArea : MonoBehaviour
{
    [Header("Puddle")]
    [Tooltip("Prefab with an enabled Collider2D so players can click the spawned puddle.")]
    [SerializeField] private GameObject puddlePrefab;
    [SerializeField, Min(1)] private int maxPuddles = 3;
    [SerializeField] private Vector2 spawnIntervalRange = new Vector2(5f, 10f);
    [SerializeField] private Vector2 puddleLifetimeRange = new Vector2(15f, 25f);
    [SerializeField] private Vector3 rarityLabelOffset = new Vector3(0f, 1f, 0f);

    [Header("Rarity Spawn Weights")]
    [SerializeField, Min(0f)] private float commonSpawnWeight = 60f;
    [SerializeField, Min(0f)] private float rareSpawnWeight = 25f;
    [SerializeField, Min(0f)] private float epicSpawnWeight = 12f;
    [SerializeField, Min(0f)] private float legendSpawnWeight = 3f;

    [Header("Melody Beat By Rarity")]
    [SerializeField, Min(0.5f)] private float commonBeatDuration = 1.5f;
    [SerializeField, Min(0.5f)] private float rareBeatDuration = 1.2f;
    [SerializeField, Min(0.5f)] private float epicBeatDuration = 0.8f;
    [SerializeField, Min(0.5f)] private float legendBeatDuration = 0.5f;

    private sealed class SpawnedPuddle
    {
        public FishingPuddle Puddle;
        public float Lifetime;
        public float Elapsed;
    }

    private readonly List<SpawnedPuddle> spawnedPuddles = new List<SpawnedPuddle>();
    private BoxCollider2D spawnBounds;
    private float spawnElapsed;
    private float nextSpawnDelay;

    private void Awake()
    {
        spawnBounds = GetComponent<BoxCollider2D>();
        if (puddlePrefab == null)
        {
            Debug.LogError("Fishing puddle spawn area needs a puddle prefab.", this);
            enabled = false;
            return;
        }

        Collider2D puddleCollider = puddlePrefab.GetComponentInChildren<Collider2D>();
        if (puddleCollider == null || !puddleCollider.enabled)
        {
            Debug.LogError("Fishing puddle prefab needs an enabled Collider2D to be clickable.", puddlePrefab);
            enabled = false;
            return;
        }

        if (GetTotalSpawnWeight() <= 0f)
        {
            Debug.LogError("Fishing puddle rarity spawn weights must have a total greater than zero.", this);
            enabled = false;
            return;
        }

        ScheduleNextSpawn();
    }

    private void Update()
    {
        UpdatePuddleLifetimes();

        if (spawnedPuddles.Count >= Mathf.Max(1, maxPuddles))
        {
            return;
        }

        spawnElapsed += Time.deltaTime;
        if (spawnElapsed >= nextSpawnDelay)
        {
            SpawnPuddle();
            ScheduleNextSpawn();
        }
    }

    private void SpawnPuddle()
    {
        Vector2 halfSize = spawnBounds.size * 0.5f;
        Vector2 localPosition = spawnBounds.offset + new Vector2(
            Random.Range(-halfSize.x, halfSize.x),
            Random.Range(-halfSize.y, halfSize.y));
        Vector3 worldPosition = spawnBounds.transform.TransformPoint(localPosition);
        GameObject instance = Instantiate(puddlePrefab, worldPosition, puddlePrefab.transform.rotation);
        FishingPuddle puddle = instance.GetComponent<FishingPuddle>();
        if (puddle == null)
        {
            puddle = instance.AddComponent<FishingPuddle>();
        }

        FishingPuddle.Rarity rarity = GetRandomRarity();
        puddle.SetRarity(rarity, GetBeatDuration(rarity), rarityLabelOffset);
        spawnedPuddles.Add(new SpawnedPuddle
        {
            Puddle = puddle,
            Lifetime = RandomRange(puddleLifetimeRange)
        });
    }

    private void UpdatePuddleLifetimes()
    {
        for (int i = spawnedPuddles.Count - 1; i >= 0; i--)
        {
            SpawnedPuddle spawned = spawnedPuddles[i];
            if (spawned.Puddle == null)
            {
                spawnedPuddles.RemoveAt(i);
                continue;
            }

            if (spawned.Puddle.IsBeingFished)
            {
                continue;
            }

            spawned.Elapsed += Time.deltaTime;
            if (spawned.Elapsed >= spawned.Lifetime)
            {
                Destroy(spawned.Puddle.gameObject);
                spawnedPuddles.RemoveAt(i);
            }
        }
    }

    private void ScheduleNextSpawn()
    {
        spawnElapsed = 0f;
        nextSpawnDelay = RandomRange(spawnIntervalRange);
    }

    private FishingPuddle.Rarity GetRandomRarity()
    {
        float roll = Random.Range(0f, GetTotalSpawnWeight());
        if (roll < commonSpawnWeight)
        {
            return FishingPuddle.Rarity.Common;
        }

        roll -= commonSpawnWeight;
        if (roll < rareSpawnWeight)
        {
            return FishingPuddle.Rarity.Rare;
        }

        roll -= rareSpawnWeight;
        if (roll < epicSpawnWeight)
        {
            return FishingPuddle.Rarity.Epic;
        }

        if (legendSpawnWeight > 0f)
        {
            return FishingPuddle.Rarity.Legend;
        }

        if (epicSpawnWeight > 0f)
        {
            return FishingPuddle.Rarity.Epic;
        }

        if (rareSpawnWeight > 0f)
        {
            return FishingPuddle.Rarity.Rare;
        }

        return FishingPuddle.Rarity.Common;
    }

    private float GetTotalSpawnWeight()
    {
        return commonSpawnWeight + rareSpawnWeight + epicSpawnWeight + legendSpawnWeight;
    }

    private float GetBeatDuration(FishingPuddle.Rarity rarity)
    {
        switch (rarity)
        {
            case FishingPuddle.Rarity.Rare:
                return rareBeatDuration;
            case FishingPuddle.Rarity.Epic:
                return epicBeatDuration;
            case FishingPuddle.Rarity.Legend:
                return legendBeatDuration;
            default:
                return commonBeatDuration;
        }
    }

    private float RandomRange(Vector2 range)
    {
        float minimum = Mathf.Max(0.1f, Mathf.Min(range.x, range.y));
        float maximum = Mathf.Max(0.1f, Mathf.Max(range.x, range.y));
        return Random.Range(minimum, maximum);
    }
}
