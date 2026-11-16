using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Minigame6RhythmChecks
{
    private static int checks;
    private static void Check(bool value, string name)
    {
        if (!value) throw new Exception("MINIGAME6_CHECK_FAILED: " + name);
        checks++;
    }

    [MenuItem("Tools/Minigame 6/Run rhythm checks")]
    public static void Run()
    {
        checks = 0;
        var sheet = AssetDatabase.LoadAssetAtPath<MusicSheetData>(Minigame6RhythmSetup.SheetPath);
        Check(RhythmAttempt.Validate(sheet, out string error), "chart validation: " + error);
        var segment = sheet.segments[0];
        foreach (double offset in new[] { -0.2, -0.11, 0, 0.11, 0.2 })
        {
            var a = new RhythmAttempt(segment, 100, 10);
            var expected = Math.Abs(offset) <= 0.11 ? RhythmAttempt.Judgment.Perfect : RhythmAttempt.Judgment.Good;
            Check(a.Hit(segment.notes[0].noteID, 10 + offset) == expected, "inclusive hit window " + offset);
        }
        var early = new RhythmAttempt(segment, 100, 10);
        Check(early.Hit(0, 9) == RhythmAttempt.Judgment.Ignored, "count-in ignores rehearsal taps");
        Check(early.Hit(0, 10) == RhythmAttempt.Judgment.Perfect, "first note");
        Check(early.Hit(segment.notes[1].noteID, 10.3) == RhythmAttempt.Judgment.Miss, "correct ID too early");
        var late = new RhythmAttempt(segment, 100, 10);
        Check(late.Hit(0, 10.2001) == RhythmAttempt.Judgment.Miss, "correct ID too late");
        var wrong = new RhythmAttempt(segment, 100, 10);
        Check(wrong.Hit(5, 10) == RhythmAttempt.Judgment.Miss, "wrong ID");
        Check(wrong.Tick(12) == RhythmAttempt.Boundary.Waiting, "failure waits for boundary");
        Check(wrong.Tick(14.8) == RhythmAttempt.Boundary.Retry, "retry at exact boundary");
        Check(wrong.Tick(20) == RhythmAttempt.Boundary.Waiting, "boundary consumed once");
        var omitted = new RhythmAttempt(segment, 100, 10);
        omitted.Tick(10.201);
        Check(omitted.Failed, "omitted note fails");
        Check(omitted.Hit(0, 10.3) == RhythmAttempt.Judgment.Ignored, "failed attempt cannot recover");
        for (int retry = 0; retry < 1000; retry++)
        {
            double start = 20 + retry * 7.35;
            var a = new RhythmAttempt(segment, 100, start);
            Check(Math.Abs(a.NoteTime(7) - start - 4.2) < 0.000001, "no accumulated retry drift");
            a.Tick(start + 0.201);
            Check(a.Tick(start + 4.8) == RhythmAttempt.Boundary.Retry, "retry has independent state");
        }
        foreach (var s in sheet.segments)
        {
            var a = new RhythmAttempt(s, sheet.bpm, 100);
            for (int n = 0; n < s.notes.Length; n++)
                Check(a.Hit(s.notes[n].noteID, a.NoteTime(n)) == RhythmAttempt.Judgment.Perfect, "full performance");
            Check(a.Tick(a.EndDsp - 0.001) == RhythmAttempt.Boundary.Waiting, "success waits for audio end");
            Check(a.Tick(a.EndDsp) == RhythmAttempt.Boundary.Passed, "segment advances");
            Check(a.Hit(0, a.EndDsp + 1) == RhythmAttempt.Judgment.Ignored, "ended input ignored");
        }
        var extra = new RhythmAttempt(segment, 100, 10);
        for (int n = 0; n < segment.notes.Length; n++) extra.Hit(segment.notes[n].noteID, extra.NoteTime(n));
        Check(extra.Hit(0, 14.5) == RhythmAttempt.Judgment.Miss, "extra tap in final rest fails");
        foreach (var s in sheet.segments)
        {
            Check(s.backingClip.samples == 211680, "exact 4.8 second PCM backing");
            var samples = new float[s.backingClip.samples];
            Check(s.backingClip.GetData(samples, 0), "read backing samples");
            double energy = 0; float peak = 0;
            foreach (float sample in samples) { energy += sample * sample; peak = Mathf.Max(peak, Mathf.Abs(sample)); }
            Check(energy > 10 && peak < 0.99f, "audible nonclipped backing");
        }
        var scene = EditorSceneManager.OpenScene(Minigame6RhythmSetup.ScenePath);
        var manager = UnityEngine.Object.FindAnyObjectByType<MiniGame6Manager>();
        Check(manager && manager.notePrefab && manager.noteContainer && manager.summaryPanel && manager.resultText, "preserved scene UI references");
        Check(manager.farmSceneName == "NH2", "preserved Farm target");
        Check(manager.availableSheets.Count == 1 && manager.availableSheets[0] == sheet, "demo selection excludes legacy OST");
        var relays = UnityEngine.Object.FindObjectsByType<RhythmNoteButton>(FindObjectsInactive.Include);
        Check(relays.Length == 6, "six pointer-down relays");
        var ids = new System.Collections.Generic.HashSet<int>();
        foreach (var relay in relays)
        {
            ids.Add(relay.noteID);
            Check(relay.manager == manager, "button manager reference");
            Check(relay.GetComponent<UnityEngine.UI.Button>().onClick.GetPersistentEventCount() == 0, "no duplicate release callback");
        }
        Check(ids.Count == 6, "unique six note IDs");
        Check(UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>().Length == 1, "one EventSystem");
        Check(UnityEngine.Object.FindAnyObjectByType<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() != null, "New Input System UI module");
        bool farmEnabled = false, gameEnabled = false;
        foreach (var entry in EditorBuildSettings.scenes)
        {
            if (entry.enabled && entry.path == Minigame6RhythmSetup.ScenePath) gameEnabled = true;
            if (entry.enabled && Path.GetFileNameWithoutExtension(entry.path) == manager.farmSceneName) farmEnabled = true;
        }
        Check(farmEnabled && gameEnabled, "both scene build entries enabled");
        Directory.CreateDirectory("Logs");
        string report = $"MINIGAME6_CHECKS_PASS: {checks} assertions.\n" +
            "Validated judgment boundaries, wrong/early/late/omitted/extra input, 1000 independent retries, all four segments, PCM data, scene references and touch-down wiring.\n" +
            "These are deterministic Editor checks, not physical-device touch/audio latency or Farm reward end-to-end verification.\n";
        File.WriteAllText("Logs/Minigame6RhythmChecks.txt", report);
        Debug.Log(report);
    }
}
