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
    [Tooltip("Tốc độ khi có Buff (VD: 0.8 = Giảm 20% thời gian)")]
    public float buffTimeMultiplier = 0.8f; 
    
    [Tooltip("Tốc độ khi bị Debuff (VD: 1.5 = Tăng 50% thời gian)")]
    public float debuffTimeMultiplier = 1.5f; 
}