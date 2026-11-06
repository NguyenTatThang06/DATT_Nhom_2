using UnityEngine;

[CreateAssetMenu(fileName = "FishingRodData", menuName = "MelodyFarm/Fishing Rod Data")]
public class FishingRodData : ScriptableObject
{
    [SerializeField] private ItemData itemData;
    [SerializeField] private Sprite icon;
    [Header("Puddle rarity weight adjustments")]
    [Tooltip("Giảm trọng số xuất hiện của vũng Common.")]
    [SerializeField, Min(0f)] private float commonChanceReduction;
    [Tooltip("Tăng trọng số xuất hiện của vũng Rare.")]
    [SerializeField, Min(0f)] private float rareChanceIncrease;
    [Tooltip("Tăng trọng số xuất hiện của vũng Epic.")]
    [SerializeField, Min(0f)] private float epicChanceIncrease;
    [Tooltip("Tăng trọng số xuất hiện của vũng Legend.")]
    [SerializeField, Min(0f)] private float legendChanceIncrease;

    [Header("Melody")]
    [Tooltip("Số lượt nhấn nốt nhạc giảm trên mỗi lần câu; luôn còn ít nhất một lượt.")]
    [SerializeField, Min(0)] private int musicNotesReduction;

    public ItemData ItemData => itemData;
    public Sprite Icon => icon != null ? icon : itemData != null ? itemData.itemIcon : null;
    public float CommonChanceReduction => commonChanceReduction;
    public float RareChanceIncrease => rareChanceIncrease;
    public float EpicChanceIncrease => epicChanceIncrease;
    public float LegendChanceIncrease => legendChanceIncrease;
    public int MusicNotesReduction => musicNotesReduction;

    public string GetInformation()
    {
        string rodName = itemData != null ? itemData.itemName : name;
        string notesInformation = musicNotesReduction > 0
            ? $"Giảm số nốt nhạc cần nhấn: {musicNotesReduction}"
            : "Không giảm số nốt nhạc cần nhấn";
        return $"{rodName}\n" +
               $"Common: -{commonChanceReduction:0.##}\n" +
               $"Rare: +{rareChanceIncrease:0.##}\n" +
               $"Epic: +{epicChanceIncrease:0.##}\n" +
               $"Legend: +{legendChanceIncrease:0.##}\n" +
               notesInformation;
    }
}
