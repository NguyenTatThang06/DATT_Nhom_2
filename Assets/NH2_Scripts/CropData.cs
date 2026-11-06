using UnityEngine;



[CreateAssetMenu(
    fileName = "CropData",
    menuName = "Crop Data"
)]
public class CropData : ScriptableObject
{
    public string cropName = "Wheat";

    public Sprite[] growthSprites;

    public Sprite stubbleSprite;

    public float plantDuration = 1f;

    public float waterDuration = 1f;

    public float growthDuration = 30f;

    public float harvestDuration = 2f;

    public float clearStubbleDuration = 1f;

    public int harvestYield = 1;

    [Header("Inventory Integration")]
    public ItemData resultingItemData; // Kéo file ItemData tương ứng (ví dụ: bắp, cà chua...) vào đây
    public CropMinigameData rhythmData;
    public int harvestQuantity = 1;    // Số lượng thu hoạch được mỗi lần
    [Header("== HÌNH ẢNH HẠT GIỐNG ==")]
    public Sprite seedSprite; // <--- THÊM DÒNG NÀY VÀO
}