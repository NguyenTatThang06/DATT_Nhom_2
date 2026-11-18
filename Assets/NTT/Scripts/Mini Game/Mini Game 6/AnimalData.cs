using UnityEngine;

[CreateAssetMenu(fileName = "NewAnimalData", menuName = "Farm/Animal Data")]
public class AnimalData : ScriptableObject
{
    public string animalName = "Bò Sữa";

    [Header("Sản xuất")]
    [Min(1f)] public float baseProductionTime = 60f;
    public ItemData productItem;
    [Min(0)] public int baseYield = 1;

    [Header("Cơ chế Stress")]
    [Range(0f, 100f)] public float stressChance = 30f;

    [Header("Hệ số thời gian")]
    public float buffTimeMultiplier = 0.8f;
    public float debuffTimeMultiplier = 1.2f;

    [Header("Hệ số sản lượng")]
    public float buffYieldMultiplier = 1.1f;
    public float debuffYieldMultiplier = 0.9f;
}
