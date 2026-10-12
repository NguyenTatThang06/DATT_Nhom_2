using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewRhythmBeatmap", menuName = "Rhythm Game/Beatmap")]
public class RhythmBeatmap : ScriptableObject
{
    [Header("Music")]
    public AudioClip musicClip;

    [Header("Beatmap JSON (recommended)")]
    [Tooltip("Drag in the generated .json chart. If assigned, it is used instead of the manual Notes list.")]
    public TextAsset noteChartJson;

    [Header("Manual Notes (used only when JSON is not assigned)")]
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
