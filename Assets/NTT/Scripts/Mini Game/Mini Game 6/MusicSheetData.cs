using UnityEngine;

[CreateAssetMenu(fileName = "NewMusicSheet", menuName = "Farm/MiniGame 6/Music Sheet")]
public class MusicSheetData : ScriptableObject
{
    [Header("Bản Phổ (8 - 15 nốt)")]
    [Tooltip("Nhập các số từ 0 đến 9 tương ứng với 10 nút bấm trên màn hình")]
    public int[] noteSequence; 

    [Header("Cấu Hình Thời Gian")]
    [Tooltip("Thời gian tối đa để hoàn thành bản phổ này (giây)")]
    public float timeLimit = 30f;

    [Header("Âm Thanh Vinh Danh")]
    [Tooltip("Đoạn nhạc 10-15s phát ra khi người chơi gõ đúng hết")]
    public AudioClip victoryMusic;
}