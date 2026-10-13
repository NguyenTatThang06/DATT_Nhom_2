using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New Song Data", menuName = "Rhythm Game/Song Data")]
public class SongData : ScriptableObject
{
    [Header("Music Clip")]
    public AudioClip musicClip;

    [Header("Beatmap JSON (Ưu tiên dùng)")]
    [Tooltip("Kéo file .json vào đây. Game sẽ ưu tiên đọc file này.")]
    public TextAsset noteChartJson;

    [Header("Manual Notes (Chỉ dùng khi không có JSON)")]
    public List<RhythmNoteData> notes = new List<RhythmNoteData>();
}

[System.Serializable]
public class RhythmNoteData
{
    [Min(0f)] public float hitTime = 2.5f;
    [Range(0, 3)] public int lane = 0;

    [Header("Long Note")]
    [Tooltip("Bật true để note trở thành note dài.")]
    public bool isLongNote = false;

    [Tooltip("Thời lượng long note tính bằng giây. Note thường sẽ bỏ qua giá trị này.")]
    [Min(0.1f)] public float duration = 1.25f;
}

[System.Serializable]
public class RhythmBeatmapJsonData
{
    public List<RhythmNoteData> notes = new List<RhythmNoteData>();
}