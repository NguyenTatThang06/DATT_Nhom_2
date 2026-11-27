using UnityEngine;

public enum ItemType
{
    Seed,
    Crop,
    Harvest,
    AnimalProduct,
    ProcessedGood,
    Fertilizer,
    CD
}

[CreateAssetMenu(fileName = "NewItem", menuName = "MelodyFarm/Item Data")]
public class ItemData : ScriptableObject
{
    public string itemId;          // ID duy nhất của vật phẩm (ví dụ: "seed_wheat", "crop_tomato")
    public string itemName;        // Tên hiển thị
    [TextArea] public string description;
    public Sprite itemIcon;        // Icon hiển thị lên UI
    public ItemType itemType;      // Phân loại item
    public int maxStackSize = 9999;  // Số lượng tối đa trong 1 ô kho
    public int sellPrice = 10;     // Giá bán ra bằng Xu
}