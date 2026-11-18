using UnityEngine;

[CreateAssetMenu(fileName = "NewAnimalData", menuName = "Farm/Animal Data")]
public class AnimalData : ScriptableObject
{
    public string animalName = "Bò Sữa";
    
    [Header("Sản Xuất")]
    public float baseProductionTime = 60f; // Thời gian mặc định cho ra sản phẩm
    public ItemData productItem; // Tham chiếu đến Item (Sữa, Trứng...) để add vào túi đồ
    public int baseYield = 1; // Số lượng mặc định mỗi lần thu hoạch

    [Header("Cơ Chế Stress")]
    [Range(0f, 100f)] public float stressChance = 30f; // Tỉ lệ bị stress (30%)

    [Header("Hệ Số Buff / Debuff (Sau Minigame)")]
    public float buffTimeMultiplier = 0.8f;
    public float debuffTimeMultiplier = 1.2f;

    public float buffYieldMultiplier = 1.1f;
    public float debuffYieldMultiplier = 0.9f; 
}