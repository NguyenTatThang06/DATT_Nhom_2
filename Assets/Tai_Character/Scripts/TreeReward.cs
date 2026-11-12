
using UnityEngine;
using System.Collections.Generic;

public class TreeReward : MonoBehaviour
{
    [Header("Reward Prefabs")]
    [SerializeField] private GameObject woodPrefab;
    [SerializeField] private GameObject applePrefab;

    [Header("Tree Fruits")]
    [SerializeField] private Transform fruitsParent;

    [Header("Wood Amount")]
    [SerializeField] private int minWood = 1;
    [SerializeField] private int maxWood = 3;

    [Header("Drop Settings")]
    [SerializeField] private float dropForce = 2f;

    [Header("Spawn Position")]
    [SerializeField] private Vector2 woodSpawnOffset = new Vector2(-0.5f, 0f);
    [SerializeField] private Vector2 appleSpawnOffset = new Vector2(0.5f, 0f);

    private int appleCountOnTree = 0;
    private bool hasDropped = false;

    private void Start()
    {
        RandomizeTreeFruits();
    }

    private void RandomizeTreeFruits()
    {
        if (fruitsParent == null) return;

        List<GameObject> fruits = new List<GameObject>();

        foreach (Transform child in fruitsParent)
        {
            child.gameObject.SetActive(false);
            fruits.Add(child.gameObject);
        }

        appleCountOnTree = Random.Range(0, Mathf.Min(3, fruits.Count) + 1);

        for (int i = 0; i < appleCountOnTree; i++)
        {
            int index = Random.Range(0, fruits.Count);

            fruits[index].SetActive(true);
            fruits.RemoveAt(index);
        }

        Debug.Log("Số táo trên cây: " + appleCountOnTree);
    }

    public void DropRewards()
    {
        if (hasDropped) return;

        hasDropped = true;

        int woodAmount = Random.Range(minWood, maxWood + 1);

        SpawnItems(woodPrefab, woodAmount, woodSpawnOffset);
        SpawnItems(applePrefab, appleCountOnTree, appleSpawnOffset);

        Debug.Log($"Nhận thưởng: {woodAmount} gỗ, {appleCountOnTree} táo");
    }

    private void SpawnItems(GameObject prefab, int amount, Vector2 offset)
    {
        if (prefab == null) return;

        for (int i = 0; i < amount; i++)
        {
            GameObject item = Instantiate(
                prefab,
                transform.position + (Vector3)offset,
                Quaternion.identity
            );

            Rigidbody2D rb = item.GetComponent<Rigidbody2D>();

            if (rb != null)
            {
                Vector2 direction = Random.insideUnitCircle.normalized;
                rb.AddForce(direction * dropForce, ForceMode2D.Impulse);
            }
        }
    }
}