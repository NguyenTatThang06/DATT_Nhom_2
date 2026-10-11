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
}

[System.Serializable]
public class RhythmBeatmapJsonData
{
    public List<RhythmNoteData> notes = new List<RhythmNoteData>();
}
