using System.Collections.Generic;
using UnityEngine;

public class FishingMelodyPlayer : MonoBehaviour
{
    private static readonly float[] NoteFrequencies =
    {
        261.63f,
        293.66f,
        329.63f,
        349.23f,
        392f,
        440f,
        493.88f,
        523.25f
    };

    private static readonly int[] MelodySteps = { -2, -1, 1, 2 };
    private const int SampleRate = 44100;

    private AudioSource audioSource;
    private AudioClip[] noteClips;
    private int[] melody;
    private int nextNoteIndex;

    private void Awake()
    {
        GameObject audioObject = new GameObject("Fishing Melody Audio");
        audioObject.transform.SetParent(transform, false);
        audioSource = audioObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
    }

    public void PrepareMelody(int noteCount, float noteDuration, float volume)
    {
        EnsureNoteClips(noteDuration);
        audioSource.volume = Mathf.Clamp01(volume);
        melody = CreateMelody(Mathf.Max(1, noteCount));
        nextNoteIndex = 0;
    }

    public void PlayNextNote()
    {
        if (melody == null || nextNoteIndex >= melody.Length)
        {
            return;
        }

        audioSource.PlayOneShot(noteClips[melody[nextNoteIndex]]);
        nextNoteIndex++;
    }

    public void StopMelody()
    {
        if (audioSource != null)
        {
            audioSource.Stop();
        }
    }

    private void EnsureNoteClips(float noteDuration)
    {
        if (noteClips != null)
        {
            return;
        }

        float duration = Mathf.Max(0.1f, noteDuration);
        int sampleCount = Mathf.CeilToInt(SampleRate * duration);
        noteClips = new AudioClip[NoteFrequencies.Length];

        for (int noteIndex = 0; noteIndex < NoteFrequencies.Length; noteIndex++)
        {
            float frequency = NoteFrequencies[noteIndex];
            float[] samples = new float[sampleCount];
            for (int sampleIndex = 0; sampleIndex < sampleCount; sampleIndex++)
            {
                float time = sampleIndex / (float)SampleRate;
                float attack = Mathf.Clamp01(time / 0.02f);
                float release = Mathf.Clamp01((duration - time) / 0.08f);
                float envelope = attack * release;
                float fundamental = Mathf.Sin(2f * Mathf.PI * frequency * time);
                float secondHarmonic = Mathf.Sin(4f * Mathf.PI * frequency * time) * 0.18f;
                float thirdHarmonic = Mathf.Sin(6f * Mathf.PI * frequency * time) * 0.06f;
                samples[sampleIndex] = (fundamental + secondHarmonic + thirdHarmonic) * envelope * 0.25f;
            }

            AudioClip clip = AudioClip.Create(
                $"Fishing Note {noteIndex}",
                sampleCount,
                1,
                SampleRate,
                false);
            clip.SetData(samples, 0);
            noteClips[noteIndex] = clip;
        }
    }

    private int[] CreateMelody(int noteCount)
    {
        int[] notes = new int[noteCount];
        if (noteCount == 1)
        {
            notes[0] = 0;
            return notes;
        }

        notes[0] = new[] { 0, 2, 4 }[Random.Range(0, 3)];
        for (int i = 1; i < noteCount - 1; i++)
        {
            List<int> candidates = new List<int>(MelodySteps.Length);
            for (int stepIndex = 0; stepIndex < MelodySteps.Length; stepIndex++)
            {
                int candidate = notes[i - 1] + MelodySteps[stepIndex];
                if (candidate >= 0 && candidate < NoteFrequencies.Length &&
                    (i % 3 != 0 || IsChordTone(candidate)))
                {
                    candidates.Add(candidate);
                }
            }

            if (candidates.Count == 0)
            {
                candidates.Add(Mathf.Clamp(notes[i - 1] + 1, 0, NoteFrequencies.Length - 1));
            }

            notes[i] = candidates[Random.Range(0, candidates.Count)];
        }

        notes[noteCount - 1] = 0;
        return notes;
    }

    private bool IsChordTone(int noteIndex)
    {
        return noteIndex == 0 || noteIndex == 2 || noteIndex == 4 ||
               noteIndex == 5 || noteIndex == 7;
    }

    private void OnDestroy()
    {
        if (noteClips == null)
        {
            return;
        }

        for (int i = 0; i < noteClips.Length; i++)
        {
            if (noteClips[i] != null)
            {
                Destroy(noteClips[i]);
            }
        }
    }
}
