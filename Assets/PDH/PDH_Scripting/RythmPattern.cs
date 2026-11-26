using System;
using System.Collections.Generic;
using UnityEngine;

public enum DrumType
{
    Kick,
    Snare,
    ClosedHiHat,
    OpenHiHat
}

[Serializable]
public class RhythmEvent
{
    [Min(0f)]
    public float beatOffset;

    public DrumType drum;
}

[Serializable]
public class RhythmSegment2
{
    public string segmentName = "Segment";

    [Min(1f)]
    public float lengthInBeats = 4f;

    public List<RhythmEvent> events = new List<RhythmEvent>();
}
