using UnityEngine;

[CreateAssetMenu(fileName = "NewMusicSheet", menuName = "Farm/MiniGame 6/Music Sheet")]
public class MusicSheetData : ScriptableObject
{
    [Header("Rhythm Performance")]
    [Min(1)] public float bpm = 100f;
    [Range(1, 8)] public int countInBeats = 4;
    public AudioClip countInClip;
    [Tooltip("Six tuned one-shot notes: C4, D4, E4, G4, A4, B4.")]
    public AudioClip[] performanceNotes;
    public RhythmSegment[] segments;

    [Header("Full Song Rhythm")]
    public bool useFullSongClip = false;

    public AudioClip fullSongClip;

    [Min(0f)]
    public float songStartSeconds = 0f;


    // Legacy fields are deliberately retained so existing assets remain intact.
    [Header("Bản Phổ (8 - 15 nốt)")]
    [Tooltip("Dữ liệu cũ, giữ để chuyển đổi; gameplay rhythm dùng segments.")]
    public int[] noteSequence; 

    [Header("Cấu Hình Thời Gian")]
    [Tooltip("Thời gian tối đa để hoàn thành bản phổ này (giây)")]
    public float timeLimit = 30f;

    [Header("Âm Thanh Vinh Danh")]
    [Tooltip("Đoạn nhạc 10-15s phát ra khi người chơi gõ đúng hết")]
    public AudioClip victoryMusic;
}

[System.Serializable]
public class RhythmSegment
{
    public AudioClip backingClip;
    [Min(0)] public float startBeat;
    [Min(1)] public float lengthBeats = 8f;
    public RhythmNote[] notes;
}

[System.Serializable]
public struct RhythmNote
{
    [Range(0, 5)] public int noteID;
    [Min(0)] public float beatOffset;
    public RhythmNote(int id, float beat) { noteID = id; beatOffset = beat; }
}
