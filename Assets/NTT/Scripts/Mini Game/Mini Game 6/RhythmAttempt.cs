using System;

/// <summary>One attempt. All timestamps are absolute DSP seconds; no frame accumulation.</summary>
public sealed class RhythmAttempt
{
    public const double PerfectWindow = 0.15;
    public const double GoodWindow = 0.35;
    private const double Epsilon = 0.000001;
    public enum Judgment { Ignored, Perfect, Good, Miss }
    public enum Boundary { Waiting, Retry, Passed }
    public readonly RhythmSegment Segment;
    public readonly double StartDsp;
    public readonly double SecondsPerBeat;
    public double EndDsp => StartDsp + Segment.lengthBeats * SecondsPerBeat;
    public int NextNote { get; private set; }
    public bool Failed { get; private set; }
    public bool Ended { get; private set; }

    public RhythmAttempt(RhythmSegment segment, double bpm, double startDsp)
    {
        Segment = segment;
        SecondsPerBeat = 60.0 / bpm;
        StartDsp = startDsp;
    }

    public double NoteTime(int index) => StartDsp + Segment.notes[index].beatOffset * SecondsPerBeat;

    public Judgment Hit(int id, double dspTime)
    {
        if (Ended || Failed || dspTime < StartDsp - GoodWindow - Epsilon || dspTime >= EndDsp)
            return Judgment.Ignored;
        if (NextNote >= Segment.notes.Length || id != Segment.notes[NextNote].noteID)
            return Fail();
        double error = Math.Abs(dspTime - NoteTime(NextNote));
        if (error > GoodWindow + Epsilon) return Fail();
        NextNote++;
        return error <= PerfectWindow + Epsilon ? Judgment.Perfect : Judgment.Good;
    }

    public Boundary Tick(double dspTime)
    {
        if (Ended) return Boundary.Waiting;
        if (!Failed && NextNote < Segment.notes.Length && dspTime > NoteTime(NextNote) + GoodWindow + Epsilon)
            Fail();
        if (dspTime < EndDsp) return Boundary.Waiting;
        Ended = true;
        return Failed || NextNote != Segment.notes.Length ? Boundary.Retry : Boundary.Passed;
    }

    private Judgment Fail() { Failed = true; return Judgment.Miss; }

    
    public static bool Validate(MusicSheetData sheet, out string error)
    {
        error = "";

        if (!sheet || float.IsNaN(sheet.bpm) ||
            float.IsInfinity(sheet.bpm) || sheet.bpm <= 0 ||
            sheet.countInBeats < 1 ||
            sheet.segments == null || sheet.segments.Length == 0 ||
            sheet.performanceNotes == null ||
            sheet.performanceNotes.Length != 6)
        {
            error = "Missing or invalid rhythm data.";
            return false;
        }

        foreach (var clip in sheet.performanceNotes)
        {
            if (!clip)
            {
                error = "Missing performance note clip.";
                return false;
            }
        }

        double secondsPerBeat = 60.0 / sheet.bpm;
        bool fullSong = sheet.useFullSongClip;

        if (fullSong)
        {
            if (!sheet.fullSongClip ||
                float.IsNaN(sheet.songStartSeconds) ||
                float.IsInfinity(sheet.songStartSeconds) ||
                sheet.songStartSeconds < 0)
            {
                error = "Invalid full song configuration.";
                return false;
            }
        }
        else
        {
            if (!sheet.countInClip ||
                Math.Abs(sheet.countInClip.length -
                sheet.countInBeats * secondsPerBeat) > 0.02)
            {
                error = "Count-in duration does not match BPM.";
                return false;
            }
        }

        double previousEnd = 0;

        foreach (var segment in sheet.segments)
        {
            if (segment == null ||
                segment.notes == null ||
                segment.notes.Length == 0 ||
                float.IsNaN(segment.startBeat) ||
                float.IsNaN(segment.lengthBeats) ||
                float.IsInfinity(segment.startBeat) ||
                float.IsInfinity(segment.lengthBeats) ||
                segment.lengthBeats <= 0)
            {
                error = "Invalid segment data.";
                return false;
            }

            if (fullSong)
            {
                if (Math.Abs(segment.startBeat - previousEnd) > 0.001)
                {
                    error = "Full song segments must be consecutive.";
                    return false;
                }
            }
            else
            {
                if (!segment.backingClip ||
                    segment.startBeat < previousEnd ||
                    Math.Abs(segment.backingClip.length -
                    segment.lengthBeats * secondsPerBeat) > 0.02)
                {
                    error = "Invalid backing clip or segment timing.";
                    return false;
                }
            }

            double previousNote = -1;

            foreach (var note in segment.notes)
            {
                if (note.noteID < 0 || note.noteID > 5 ||
                    float.IsNaN(note.beatOffset) ||
                    float.IsInfinity(note.beatOffset) ||
                    note.beatOffset < 0 ||
                    note.beatOffset <= previousNote ||
                    note.beatOffset * secondsPerBeat + GoodWindow >=
                    segment.lengthBeats * secondsPerBeat)
                {
                    error = "Invalid note ID or beat offset.";
                    return false;
                }

                previousNote = note.beatOffset;
            }

            previousEnd = segment.startBeat + segment.lengthBeats;
        }

        if (fullSong &&
            sheet.songStartSeconds + previousEnd * secondsPerBeat >
            sheet.fullSongClip.length - 0.01)
        {
            error = "Full song is too short for the chart.";
            return false;
        }

        return true;
    }

}
