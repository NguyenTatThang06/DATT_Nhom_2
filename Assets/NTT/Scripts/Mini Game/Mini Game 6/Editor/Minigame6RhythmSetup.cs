using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Reproducible original music and narrowly scoped scene migration; no external samples.</summary>
public static class Minigame6RhythmSetup
{
    public const string Root = "Assets/NTT/Audio/Minigame6Rhythm";
    public const string SheetPath = "Assets/NTT/Resources/MusicSheets/Farm Morning Rhythm.asset";
    public const string ScenePath = "Assets/Scenes/Mini Game 6.unity";
    private const int Rate = 44100;
    private const double Beat = 0.6;

    [MenuItem("Tools/Minigame 6/Generate original demo and configure scene")]
    public static void BuildDemo()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory(Root);
        int[] midi = { 60, 62, 64, 67, 69, 71 };
        string[] names = { "C4", "D4", "E4", "G4", "A4", "B4" };
        for (int i = 0; i < midi.Length; i++)
        {
            var data = new float[(int)(Rate * 0.65)];
            Pluck(data, 0, midi[i], 0.62, 0.65);
            WriteWave("Note_" + names[i], data);
        }
        for (int section = 0; section < 4; section++)
        {
            var data = new float[(int)(Rate * 8 * Beat)];
            var random = new System.Random(600 + section);
            for (int b = 0; b < 8; b++)
            {
                int[] chord = Chord(section, b);
                int root = chord[0] - 12;
                Bass(data, b * Beat, root + (b % 2 == 0 ? 0 : 7));
                if (b % 2 == 1)
                    for (int n = 0; n < chord.Length; n++)
                        Pluck(data, b * Beat + n * 0.012, chord[n], 0.09, 0.48);
                if (b % 2 == 0) Kick(data, b * Beat);
                else Wood(data, b * Beat, 0.13);
                Shaker(data, b * Beat, random, 0.028);
                Shaker(data, (b + 0.5) * Beat, random, 0.045);
            }
            WriteWave("Backing_" + (section + 1), data);
        }
        var count = new float[(int)(Rate * Beat * 4)];
        for (int b = 0; b < 4; b++) Wood(count, b * Beat, b == 0 ? 0.35 : 0.24);
        WriteWave("CountIn_100BPM", count);
        var win = new float[(int)(Rate * 1.2)];
        for (int i = 0; i < 3; i++) Pluck(win, i * 0.08, new[] { 72, 76, 79 }[i], 0.25, 0.8);
        WriteWave("Success", win);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (string file in Directory.GetFiles(Root, "*.wav"))
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(file.Replace('\\', '/'));
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = false;
            importer.SaveAndReimport();
        }
        var sheet = AssetDatabase.LoadAssetAtPath<MusicSheetData>(SheetPath);
        if (!sheet) { sheet = ScriptableObject.CreateInstance<MusicSheetData>(); AssetDatabase.CreateAsset(sheet, SheetPath); }
        sheet.bpm = 100; sheet.countInBeats = 4;
        sheet.countInClip = Clip("CountIn_100BPM");
        sheet.victoryMusic = Clip("Success");
        sheet.performanceNotes = new AudioClip[6];
        for (int i = 0; i < 6; i++) sheet.performanceNotes[i] = Clip("Note_" + names[i]);
        int[][] ids = {
            new[] { 0, 2, 3, 2, 1, 2, 3, 2 },
            new[] { 4, 2, 0, 2, 3, 4, 3, 2 },
            new[] { 4, 0, 2, 0, 4, 3, 2, 0 },
            new[] { 3, 5, 1, 5, 3, 2, 1, 0 }
        };
        float[][] beats = {
            new float[] { 0, 1, 2, 3, 4, 5, 6, 7 },
            new float[] { 0, 1, 2, 3, 4, 4.5f, 6, 7 },
            new float[] { 0, 1, 2, 2.5f, 4, 5, 6, 7 },
            new float[] { 0, 1, 2, 3, 4, 5, 6, 7 }
        };
        sheet.segments = new RhythmSegment[4];
        for (int s = 0; s < 4; s++)
        {
            var segment = new RhythmSegment { startBeat = s * 8, lengthBeats = 8, backingClip = Clip("Backing_" + (s + 1)), notes = new RhythmNote[8] };
            for (int n = 0; n < 8; n++) segment.notes[n] = new RhythmNote(ids[s][n], beats[s][n]);
            sheet.segments[s] = segment;
        }
        EditorUtility.SetDirty(sheet);
        AssetDatabase.SaveAssets();
        if (!RhythmAttempt.Validate(sheet, out string error)) throw new Exception(error);

        var scene = EditorSceneManager.OpenScene(ScenePath);
        var manager = UnityEngine.Object.FindAnyObjectByType<MiniGame6Manager>();
        if (!manager) throw new Exception("Missing Minigame6Manager.");
        manager.availableSheets = new List<MusicSheetData> { sheet };
        // Keep every existing old sheet asset intact, but do not select its OST or untimed sequence.
        int migrated = 0;
        foreach (var button in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include))
        {
            var serialized = new SerializedObject(button);
            var calls = serialized.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
            for (int c = calls.arraySize - 1; c >= 0; c--)
            {
                var call = calls.GetArrayElementAtIndex(c);
                if (call.FindPropertyRelative("m_Target").objectReferenceValue != manager ||
                    call.FindPropertyRelative("m_MethodName").stringValue != "OnInputButtonPressed") continue;
                int id = call.FindPropertyRelative("m_Arguments.m_IntArgument").intValue;
                var relay = button.GetComponent<RhythmNoteButton>();
                if (!relay) relay = button.gameObject.AddComponent<RhythmNoteButton>();
                relay.manager = manager; relay.noteID = id;
                UnityEventTools.RemovePersistentListener(button.onClick, c);
                EditorUtility.SetDirty(button); EditorUtility.SetDirty(relay);
            }
            if (button.GetComponent<RhythmNoteButton>()) migrated++;
        }
        if (migrated != 6) throw new Exception("Expected six touch-down buttons, found " + migrated);
        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("MINIGAME6_SETUP_PASS: original 100 BPM score, four 4.8s backing clips, six touch-down bindings.");
        Minigame6RhythmChecks.Run();
    }

    private static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/" + name + ".wav");
    private static int[] Chord(int section, int beat)
    {
        if (section == 0 || section == 3 && beat >= 4) return new[] { 48, 52, 55 }; // C
        if (section == 1) return new[] { 45, 48, 52 }; // Am
        if (section == 2) return new[] { 41, 45, 48, 52 }; // Fmaj7
        return new[] { 43, 47, 50 }; // G
    }
    private static double Hz(int midi) => 440 * Math.Pow(2, (midi - 69) / 12.0);
    private static void Pluck(float[] data, double onset, int midi, double gain, double duration)
    {
        int start = (int)Math.Round(onset * Rate);
        double f = Hz(midi);
        for (int i = 0; i < duration * Rate && start + i < data.Length; i++)
        {
            double t = i / (double)Rate;
            double envelope = Math.Min(1, t / 0.003) * Math.Exp(-t * 7) * Math.Min(1, (duration - t) / 0.025);
            double p = 2 * Math.PI * f * t;
            double voice = Math.Sin(p) + 0.32 * Math.Sin(2 * p) * Math.Exp(-t * 4) + 0.13 * Math.Sin(3 * p) * Math.Exp(-t * 8);
            data[start + i] += (float)(gain * envelope * voice / 1.45);
        }
    }
    private static void Bass(float[] data, double onset, int midi)
    {
        int start = (int)Math.Round(onset * Rate);
        for (int i = 0; i < Rate * 0.45 && start + i < data.Length; i++)
        {
            double t = i / (double)Rate, p = 2 * Math.PI * Hz(midi) * t;
            data[start + i] += (float)(0.23 * Math.Min(1, t / 0.006) * Math.Exp(-t * 8) * (Math.Sin(p) + 0.15 * Math.Sin(2 * p)));
        }
    }
    private static void Kick(float[] data, double onset)
    {
        int start = (int)Math.Round(onset * Rate);
        for (int i = 0; i < Rate * 0.16 && start + i < data.Length; i++)
        {
            double t = i / (double)Rate;
            data[start + i] += (float)(0.18 * Math.Sin(2 * Math.PI * (55 * t + 2.3 * (1 - Math.Exp(-t * 32)))) * Math.Exp(-t * 28));
        }
    }
    private static void Wood(float[] data, double onset, double gain)
    {
        int start = (int)Math.Round(onset * Rate);
        for (int i = 0; i < Rate * 0.09 && start + i < data.Length; i++)
        {
            double t = i / (double)Rate;
            data[start + i] += (float)(gain * Math.Min(1, t / 0.001) * Math.Exp(-t * 65) *
                (Math.Sin(2 * Math.PI * 850 * t) + 0.3 * Math.Sin(2 * Math.PI * 1343 * t)));
        }
    }
    private static void Shaker(float[] data, double onset, System.Random random, double gain)
    {
        int start = (int)Math.Round(onset * Rate);
        double previous = 0;
        for (int i = 0; i < Rate * 0.07 && start + i < data.Length; i++)
        {
            double noise = random.NextDouble() * 2 - 1;
            data[start + i] += (float)(gain * (noise - previous) * Math.Exp(-i / (double)Rate * 55));
            previous = noise;
        }
    }
    private static void WriteWave(string name, float[] data)
    {
        using (var writer = new BinaryWriter(File.Create(Root + "/" + name + ".wav")))
        {
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + data.Length * 2);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16);
            writer.Write((short)1); writer.Write((short)1); writer.Write(Rate); writer.Write(Rate * 2);
            writer.Write((short)2); writer.Write((short)16);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(data.Length * 2);
            for (int i = 0; i < data.Length; i++)
            {
                double fade = Math.Min(1, (data.Length - 1 - i) / (Rate * 0.015));
                double sample = data[i] * fade;
                if (Math.Abs(sample) > 0.99) throw new Exception("Clipping in " + name);
                writer.Write((short)Math.Round(sample * 32767));
            }
        }
    }
}
