using UnityEngine;

[CreateAssetMenu(fileName = "NewCropData", menuName = "FarmGame/Crop Minigame Data")]
public class CropMinigameData : ScriptableObject
{
    [Header("== THÔNG TIN CÂY TRỒNG ==")]
    public string cropName = "Tên cây trồng";

    [Header("== GIAO DIỆN NỐT NHẠC ==")]
    [Tooltip("Kéo thả các icon (Sâu, Bọ...) của riêng cây này vào đây")]
    public Sprite[] shortNoteIcons;
}