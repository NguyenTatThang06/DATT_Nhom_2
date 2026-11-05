using UnityEngine;

[CreateAssetMenu(fileName = "NewCropMinigameData", menuName = "FarmGame/Crop Minigame Data")]
public class CropMinigameData : ScriptableObject
{
    [Header("== THÔNG TIN CÂY TRỒNG ==")]
    public string cropName = "Tên cây trồng";

    [Header("== GIAO DIỆN NỐT NGẮN (CHẠM) ==")]
    [Tooltip("Kéo thả các icon bọ (nốt ngắn) của riêng cây này vào đây")]
    public Sprite[] shortNoteIcons;

    [Header("== GIAO DIỆN NỐT DÀI (VUỐT/GIỮ) ==")]
    [Tooltip("Kéo thả các icon sâu dài/sên trần (nốt dài) của riêng cây này vào đây")]
    public Sprite[] longNoteIcons;
}