using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>Opt-in real-time Play Mode smoke test. Never loads Farm or sends PlayFab data.</summary>
[InitializeOnLoad]
public static class Minigame6PlayChecks
{
    private const string Key = "Minigame6.PlayChecks";
    private static MiniGame6Manager manager;
    private static RhythmAttempt previous;
    private static int stage, assertions;
    private static double deadline, completedAt;
    private static bool injected;
    private static string originalTarget;

    static Minigame6PlayChecks()
    {
        EditorApplication.playModeStateChanged += OnState;
    }

    [MenuItem("Tools/Minigame 6/Run real-time Play Mode checks")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play Mode before running checks.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(Minigame6RhythmSetup.ScenePath);
        SessionState.SetBool(Key, true);
        EditorApplication.isPlaying = true;
    }

    private static void OnState(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Key, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            stage = 0; assertions = 0; previous = null; injected = false; manager = null;
            originalTarget = Minigame6Bridge.targetAnimalID;
            deadline = EditorApplication.timeSinceStartup + 150;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }
        if (state == PlayModeStateChange.ExitingPlayMode)
        {
            EditorApplication.update -= Tick;
            Minigame6Bridge.targetAnimalID = originalTarget;
            Minigame6Bridge.lastGame6Result = false;
            Minigame6Bridge.isReturningFromGame6 = false;
            SessionState.SetBool(Key, false);
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        assertions++;
    }

    private static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying || EditorApplication.isPaused) return;
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Timeout: Editor may not be advancing or focused.");
            if (!manager) manager = UnityEngine.Object.FindAnyObjectByType<MiniGame6Manager>();
            if (!manager || manager.CurrentAttempt == null) return;
            var attempt = manager.CurrentAttempt;
            double now = AudioSettings.dspTime;
            if (previous == null) previous = attempt;
            if (stage < 3 && !ReferenceEquals(previous, attempt))
            {
                Check(previous.Failed && previous.Ended, "failed attempt must finish before retry");
                Check(manager.SegmentIndex == 0, "retry stays on current segment");
                Check(attempt.StartDsp > previous.EndDsp, "new DSP origin after boundary");
                stage++; previous = attempt; injected = false;
            }
            if (stage == 0) return; // Deliberately omit every note for one attempt.
            if (stage == 1 && !injected && now >= attempt.StartDsp)
            {
                Press(5);
                Check(attempt.Failed, "wrong touch-down fails");
                Check(!manager.summaryPanel.activeSelf, "failure is not game over");
                injected = true;
            }
            if (stage == 2)
            {
                if (attempt.NextNote == 0 && now >= attempt.StartDsp) Press(0);
                if (!injected && now >= attempt.StartDsp + 0.30)
                {
                    Press(attempt.Segment.notes[1].noteID);
                    Check(attempt.Failed, "correct note at wrong time fails in Play Mode");
                    injected = true;
                }
            }
            if (stage == 3)
            {
                Check(!attempt.Failed, "valid live input must not fail");
                if (!manager.Completed && attempt.NextNote < attempt.Segment.notes.Length && now >= attempt.NoteTime(attempt.NextNote))
                {
                    int next = attempt.NextNote;
                    Press(attempt.Segment.notes[next].noteID);
                    Check(attempt.NextNote == next + 1, "pointer-down advances exactly one note");
                }
                if (manager.Completed)
                {
                    Check(manager.SegmentIndex == 4 && manager.summaryPanel.activeSelf, "all segments show summary");
                    Check(Minigame6Bridge.lastGame6Result, "win result written");
                    Check(!Minigame6Bridge.isReturningFromGame6, "result not delivered before Exit");
                    completedAt = now;
                    stage = 4;
                }
            }
            else if (stage == 4 && now > completedAt + 1.5)
            {
                Press(0); Press(5);
                Check(manager.Completed && manager.SegmentIndex == 4, "summary and completion remain single after extra input");
                // Exercise the existing consumer on an isolated object; Start never runs on the inactive object.
                var go = new GameObject("Minigame6RewardProbe"); go.SetActive(false);
                var pen = go.AddComponent<AnimalPenManager>(); pen.penID = "rhythm-test";
                Minigame6Bridge.targetAnimalID = pen.penID;
                Minigame6Bridge.isReturningFromGame6 = true;
                var consume = typeof(AnimalPenManager).GetMethod("CheckMinigameResult", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                consume.Invoke(pen, null);
                Check(pen.currentState == AnimalState.Buffed && !Minigame6Bridge.isReturningFromGame6, "existing consumer buffs and consumes result");
                pen.currentState = AnimalState.Normal;
                consume.Invoke(pen, null);
                Check(pen.currentState == AnimalState.Normal, "consumer does not award twice");
                UnityEngine.Object.Destroy(go);
                Minigame6Bridge.targetAnimalID = originalTarget;
                SceneManager.LoadScene("Mini Game 6");
                manager = null; previous = null; stage = 5;
            }
            else if (stage == 5)
            {
                Check(!manager.Completed && manager.SegmentIndex == 0, "new run starts at segment one");
                Check(!Minigame6Bridge.lastGame6Result && !Minigame6Bridge.isReturningFromGame6, "no stale win on scene reload");
                Check(!manager.summaryPanel.activeSelf, "new run hides previous summary");
                var beforePause = manager.CurrentAttempt;
                manager.SendMessage("OnApplicationPause", true);
                Check(!manager.musicSource.isPlaying, "backgrounding stops backing");
                manager.SendMessage("OnApplicationPause", false);
                Check(!ReferenceEquals(beforePause, manager.CurrentAttempt) && manager.SegmentIndex == 0,
                    "resume schedules fresh count-in for same segment");
                Finish(true, "Real DSP playback: omitted note, wrong touch, wrong timing, three retries, full four-segment performance, summary, isolated Farm consumer once, scene reload reset, pause/resume scheduling.");
            }
        }
        catch (Exception error) { Finish(false, error.ToString()); }
    }

    private static void Press(int id)
    {
        foreach (var relay in UnityEngine.Object.FindObjectsByType<RhythmNoteButton>())
        {
            if (relay.noteID != id) continue;
            var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(relay.gameObject, data, ExecuteEvents.pointerDownHandler);
            // Pointer release/click must not submit a second hit.
            ExecuteEvents.Execute(relay.gameObject, data, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(relay.gameObject, data, ExecuteEvents.pointerClickHandler);
            return;
        }
        throw new Exception("Missing touch relay " + id);
    }

    private static void Finish(bool passed, string message)
    {
        EditorApplication.update -= Tick;
        Directory.CreateDirectory("Logs");
        string report = $"MINIGAME6_PLAY_{(passed ? "PASS" : "FAIL")}: {assertions} assertions.\n{message}\n" +
            "Synthetic EventSystem pointer events in Windows Unity Editor; not Android hardware or device latency verification. Farm scene/PlayFab not loaded.\n";
        File.WriteAllText("Logs/Minigame6PlayChecks.txt", report);
        if (passed) Debug.Log(report); else Debug.LogError(report);
        EditorApplication.isPlaying = false;
    }
}
